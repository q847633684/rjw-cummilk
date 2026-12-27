---
name: multi-ai-handoff
description: Run code reviews, pre-push verification, task breakdown, and multi-AI handoffs using docs/PROGRESS.md, docs/HANDOFF.md, and docs/QA_CHECKLIST.md. Use when reviewing commits, closing tasks, updating progress, or handing off work between AIs.
---

# 多 AI 协同、代码核验与交接规范

多 AI（Antigravity / Cursor / Claude / Codex / Gemini / ChatGPT）协同推进时，统一使用本 Skill 与 `docs/{PROGRESS,HANDOFF,QA_CHECKLIST}.md`，**不再按 AI 名字各自建收件箱**。

## 1. 四步代码核验法（防旧文档误导）

1. **看真实 Git 状态**：先执行 `git status -sb` 与 `git log -n 10 --oneline`；若 `docs/PROGRESS.md` 的 `HEAD` 落后于实际提交，必须先核对源码再下结论。
2. **跑预检脚本**：
   ```powershell
   powershell -ExecutionPolicy Bypass -File Scripts\PrePushCheck.ps1
   # 仅在放入 RJW 1.7 DLL 探路时显式开启：
   # powershell -ExecutionPolicy Bypass -File Scripts\PrePushCheck.ps1 -RequireRjw17
   ```
   检查项：`dotnet build -c 1.7 -m:1`、`dotnet test`、Keyed EN/ZH 1:1、全量 XML 解析、无 `Versions/Assemblies/` 幽灵目录。
3. **三分类审阅输出**（有条目必含 `文件:行号 | 严重度 | 证据 | 最优修复`；无问题写「无」）：
   - **真 bug**：必须修（崩溃、越权、逻辑错误、违反硬红线）。未发布阶段的「旧档读不了」**不是**真 bug。
   - **风格问题**：应改（如 `OnGUI` 未缓存贴图、未走 `MilkCumDefOf`、与参考文档不一致）。
   - **值得但非必需**：改进空间（仓库瘦身、性能微调等）。
4. **应用反误报豁免**：输出前对照 `docs/PROGRESS.md` 的「Won't-Do」与「技术豁免与反误报规则」，严禁把已知取舍误报为 bug 或缺口。

## 2. 进度收口规则（杜绝 `[~]` 僵尸堆叠）

- `[ ]` 未开始 / 待办
- `[x]` 代码已入库且编译/单测通过（**完成即勾，不再长期停留在 `[~]`**）
- `[-]` 取消 / 明确不做（Won't-Do）
- **仅缺进游戏目视确认的项**：直接登记到 `docs/QA_CHECKLIST.md`，主进度标记完成或附注链接。
- **拆解任务格式**：`- [ ] 动作（精确文件路径 / Def / 键名 + 验收条件）`，单步可验证。

## 3. 统一交接格式（`docs/HANDOFF.md`）

每轮工作结束或换人时，在 `docs/HANDOFF.md` 顶部追加如下块，**只保留最近 3 轮**（更早的交给 Git 历史）：

```markdown
## [YYYY-MM-DD HH:mm] <AI/执行者> | Domain: <改动域> | Base: <8位HEAD> -> <新HEAD或WIP>
- **完成内容**：（条目 + 关联进度编号）
- **改动文件**：（精确路径列表）
- **验证证据**：`dotnet build` / `dotnet test` / XML & Keyed 实际输出摘要（未运行须注明原因）
- **遗留 / 交给下一棒**：（唯一入口与注意事项）
- **待实机验证**：（若有，同步登记到 `docs/QA_CHECKLIST.md`）
```

## 4. 并行开发 Domain 边界

同一时刻一个 Domain 只允许一个 AI 修改（详单见 `AGENTS.md` §4）：
`核心配置` / `纯计算` / `部位与权限` / `业务玩法` / `UI 与 X-Ray` / `外部兼容与 XML` / `本地化与工具`。
