#!/usr/bin/env python3
"""
tools/comfy_xray_runner.py — 本地 C:\\ComfyUI API 批量调度器（RTX 3070 8GB 兼容）

功能：
  1. 上传底图 / 轮廓蒙版 / 风格参考图至 ComfyUI /upload/image
  2. 将参数化 API 工作流 JSON 中的占位符（或节点输入覆盖）注入后提交 /prompt
  3. 轮询 /history/{prompt_id} 并下载输出 PNG 至指定目标路径

示例：
  python tools/comfy_xray_runner.py \\
    --workflow tools/comfy_workflows/sdxl_inpaint_netter_locked.json \\
    --upload base=scratch/m1_pilot/CupD_Teardrop_L_Clean.png \\
    --upload mask=scratch/m1_pilot/Areola_ROI_Mask.png \\
    --upload style=Assets/XRayV2/Mammary/CupD_Teardrop_L.png \\
    --set 1.ckpt_name=waiIllustriousSDXL_v170.safetensors \\
    --set 8.seed=42 \\
    --set 8.denoise=0.72 \\
    --out scratch/m1_pilot/out_areola.png
"""
from __future__ import annotations

import argparse
import json
import mimetypes
import os
import sys
import time
import urllib.error
import urllib.parse
import urllib.request
import uuid


LOCAL_OPENER = urllib.request.build_opener(urllib.request.ProxyHandler({}))


def http_open(req: urllib.request.Request, timeout: float = 30.0):
    url = req.full_url if hasattr(req, "full_url") else str(req)
    if "127.0.0.1" in url or "localhost" in url:
        return LOCAL_OPENER.open(req, timeout=timeout)
    return urllib.request.urlopen(req, timeout=timeout)


def http_json(url: str, data: dict | None = None, timeout: float = 30.0) -> dict:
    headers = {}
    body = None
    if data is not None:
        body = json.dumps(data).encode("utf-8")
        headers["Content-Type"] = "application/json"
    req = urllib.request.Request(url, data=body, headers=headers, method="POST" if body is not None else "GET")
    with http_open(req, timeout=timeout) as resp:
        return json.loads(resp.read().decode("utf-8"))


def upload_image(server: str, file_path: str, overwrite: bool = True, subfolder: str = "xray_v2") -> str:
    """Multipart upload to ComfyUI /upload/image, returns '<subfolder>/<name>' or '<name>'."""
    boundary = f"----XRayV2Boundary{uuid.uuid4().hex}"
    filename = os.path.basename(file_path)
    mime = mimetypes.guess_type(filename)[0] or "image/png"
    with open(file_path, "rb") as f:
        file_bytes = f.read()

    parts = []
    def add_field(name: str, value: str):
        parts.append(
            f"--{boundary}\r\n"
            f'Content-Disposition: form-data; name="{name}"\r\n\r\n'
            f"{value}\r\n".encode("utf-8")
        )

    add_field("overwrite", "true" if overwrite else "false")
    if subfolder:
        add_field("subfolder", subfolder)
    parts.append(
        f"--{boundary}\r\n"
        f'Content-Disposition: form-data; name="image"; filename="{filename}"\r\n'
        f"Content-Type: {mime}\r\n\r\n".encode("utf-8")
        + file_bytes
        + f"\r\n--{boundary}--\r\n".encode("utf-8")
    )
    body = b"".join(parts)
    req = urllib.request.Request(
        f"{server.rstrip('/')}/upload/image",
        data=body,
        headers={"Content-Type": f"multipart/form-data; boundary={boundary}"},
        method="POST",
    )
    with http_open(req, timeout=60.0) as resp:
        res = json.loads(resp.read().decode("utf-8"))
    name = res["name"]
    sub = res.get("subfolder", "")
    return f"{sub}/{name}" if sub else name


def parse_typed(val: str):
    low = val.lower()
    if low == "true":
        return True
    if low == "false":
        return False
    try:
        if "." not in val and "e" not in low:
            return int(val)
        return float(val)
    except ValueError:
        return val


def run_workflow(
    server: str,
    workflow_path: str,
    uploads: dict[str, str] | None = None,
    placeholders: dict[str, str] | None = None,
    overrides: dict[str, str] | None = None,
    out_path: str | None = None,
    timeout_s: float = 300.0,
) -> list[str]:
    server = server.rstrip("/")
    with open(workflow_path, "r", encoding="utf-8") as f:
        raw = f.read()

    uploaded_names: dict[str, str] = {}
    if uploads:
        for key, path in uploads.items():
            uploaded_names[key] = upload_image(server, path)

    # Replace {{PLACEHOLDER}} tokens in raw JSON text safely via json-escaped string inner value
    all_ph: dict[str, str] = {}
    if placeholders:
        all_ph.update(placeholders)
    for key, name in uploaded_names.items():
        all_ph[f"UPLOAD_{key.upper()}"] = name

    for k, v in all_ph.items():
        token = "{{" + k + "}}"
        if token in raw:
            escaped = json.dumps(str(v))[1:-1]
            raw = raw.replace(token, escaped)

    wf = json.loads(raw)

    # Apply dot-overrides: "nodeId.inputKey=value"
    if overrides:
        for spec, val in overrides.items():
            if "." not in spec:
                raise ValueError(f"Invalid override '{spec}', expected NodeId.inputKey")
            node_id, inp_key = spec.split(".", 1)
            if node_id not in wf:
                raise KeyError(f"Node '{node_id}' not found in workflow")
            wf[node_id].setdefault("inputs", {})[inp_key] = parse_typed(val)

    client_id = uuid.uuid4().hex
    try:
        queued = http_json(f"{server}/prompt", {"prompt": wf, "client_id": client_id}, timeout=30.0)
    except urllib.error.HTTPError as e:
        err_body = e.read().decode("utf-8", errors="replace")
        raise RuntimeError(f"ComfyUI /prompt HTTP {e.code}: {err_body}") from e

    prompt_id = queued.get("prompt_id")
    if not prompt_id:
        raise RuntimeError(f"No prompt_id returned: {queued}")

    t0 = time.time()
    while time.time() - t0 < timeout_s:
        hist = http_json(f"{server}/history/{prompt_id}", timeout=15.0)
        if prompt_id in hist:
            entry = hist[prompt_id]
            status = entry.get("status", {})
            if status.get("status_str") == "error":
                raise RuntimeError(f"ComfyUI execution error: {json.dumps(status, ensure_ascii=False)}")
            outputs = entry.get("outputs", {})
            saved_paths: list[str] = []
            for _nid, nout in outputs.items():
                for img in nout.get("images", []):
                    q = urllib.parse.urlencode({
                        "filename": img["filename"],
                        "subfolder": img.get("subfolder", ""),
                        "type": img.get("type", "output"),
                    })
                    img_url = f"{server}/view?{q}"
                    with http_open(urllib.request.Request(img_url), timeout=60.0) as r:
                        img_bytes = r.read()
                    if out_path and not saved_paths:
                        target = out_path
                    else:
                        base_dir = os.path.dirname(out_path) if out_path else "."
                        target = os.path.join(base_dir, img["filename"])
                    os.makedirs(os.path.dirname(os.path.abspath(target)), exist_ok=True)
                    with open(target, "wb") as f:
                        f.write(img_bytes)
                    saved_paths.append(target)
            if saved_paths:
                return saved_paths
            raise RuntimeError(f"Workflow finished without image outputs: {json.dumps(entry, ensure_ascii=False)[:600]}")
        time.sleep(1.5)
    raise TimeoutError(f"ComfyUI prompt {prompt_id} timed out after {timeout_s}s")


def main() -> int:
    ap = argparse.ArgumentParser(description="Run parameterized ComfyUI API workflow")
    ap.add_argument("--server", default="http://127.0.0.1:8188")
    ap.add_argument("--workflow", required=True)
    ap.add_argument("--upload", action="append", default=[], help="key=path")
    ap.add_argument("--ph", action="append", default=[], help="PLACEHOLDER=value")
    ap.add_argument("--set", action="append", default=[], help="nodeId.inputKey=value")
    ap.add_argument("--out", required=True, help="Primary output PNG path")
    ap.add_argument("--timeout", type=float, default=300.0)
    args = ap.parse_args()

    uploads = dict(item.split("=", 1) for item in args.upload)
    phs = dict(item.split("=", 1) for item in args.ph)
    overrides = dict(item.split("=", 1) for item in args.set)

    paths = run_workflow(args.server, args.workflow, uploads, phs, overrides, args.out, args.timeout)
    print("SAVED:", "; ".join(paths))
    return 0


if __name__ == "__main__":
    sys.exit(main())
