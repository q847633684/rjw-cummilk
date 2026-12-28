# X-Ray 2.0 Blender 无头批渲染管线

对应设计规范：`xrayv2_blender3d_design_spec.md`。  
**源工程隔离铁律**：`Human_Master.blend`、Z-Anatomy `Startup.blend`、MPFB2 模型与渲染中间缓存存放在本地独立资产库 / Google Drive，**禁止**提交进主模组发布包。

## 1. 初始化 `Human_Master.blend`（含 Z-Anatomy 导入）

```powershell
blender --background --python tools/blender_xrayv2/init_human_master.py -- `
  --clear-scene `
  --output "D:\XRayAssets\Human_Master.blend" `
  --zanatomy "C:\Users\21061\Downloads\Z-Anatomy\Z-Anatomy\Startup.blend"
```

脚本会自动完成：
- 创建全部规范集合（`Body_Shell`、`Skeleton`、`Head_Oral`、`Mammary_L/R`、`Pelvis_Urinary`、`Pelvis_Female`、`Pelvis_Digestive`、`Pelvis_Male`、`Overlays_Devices`、`Tool_Slot`、`Cameras_XRay`、`Anchors_XRay`）。
- 从 Z-Anatomy `Startup.blend` 导入 `.Skeletal system` 与 `.Visceral systems` 网格（自动跳过 `-txt` / `.t` / `.j` 标签），并按解剖关键词分拣至对应集合。
- 创建 7 组标准正交相机（`Cam_FullBody`、`Cam_BreastFront`、`Cam_BreastSide_L`、`Cam_PelvisFront`、`Cam_PelvisSide`、`Cam_HeadSide`、`Cam_Linked`）与 `Anchor_Nipple*` 空物体。
- 创建中性 X 光视觉材质（`AgX/Filmic` 不烤死色相）与 `Raw/Non-Color` 数据材质（`Mat_Data_ThicknessMask`、`Mat_Data_FlowS`、`Mat_Data_Growth`）。

## 2. 双管线批渲染输出

```powershell
blender --background "D:\XRayAssets\Human_Master.blend" `
  --python tools/blender_xrayv2/render_xrayv2.py -- `
  --manifest tools/blender_xrayv2/manifest_default.json `
  --out "Assets/XRayV2" `
  --jobs "pelvis_f_base,breast_front,breast_cup_d_teardrop_l"
```

每条任务自动输出两套严格隔离的管线结果：
1. **视觉底图**：`AgX`/`Filmic`、`CompositorNodePremulKey (PREMUL_TO_STRAIGHT)` 严格 **Straight Alpha** RGBA8 PNG。
2. **数据图（1/2 分辨率）**：切至 `Raw` / `Non-Color` 线性无色调映射：
   - R / G / B 通道各自隔离渲染厚度图后在内存打包为 `*_Mask.png`（零串色，运行时由 `XRayV2Renderer` 双线性上采样）。
   - 可选导出 `*_FlowS.png`、`*_Growth.png` 与 `Mammary/anchors_nipple.json`。

## 3. 离线校验（无需启动 Blender）

```powershell
python tools/blender_xrayv2/render_xrayv2.py --validate-manifest tools/blender_xrayv2/manifest_default.json --selftest
```

## 4. 游戏内热重载闭环

渲染完成后，在 RimWorld 开启 **Dev 模式**，打开 X-Ray 窗点击顶栏 **「重载 XRay」** 按钮即可免重启刷新 `Assets/XRayV2`、Overlay 与 `XRayToolAnimDef`。

## 5. 署名提醒

- **Z-Anatomy**（底层基于 **BodyParts3D**）：CC 协议（骨骼/男性盆腔/头颅）。
- **NIH / HuBMAP Human Reference Atlas (HRA)** 3D Reference Object Library（`humanatlas.io/3d-reference-library`）：**CC BY 4.0**（女性左右乳腺、子宫、卵巢、输卵管、膀胱、直肠/乙状结肠与女性骨盆参考）。
- 源 `.blend` 与 `.glb` 文件均隔离存放于模组包外（`C:\Users\21061\Downloads\XRayV2_Master\`），**仅分发渲染出的 2D PNG**，发布模组时请保留对应 CC 署名信息。
