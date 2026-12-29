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
   - **C# 改名附加门禁**：涉及类名或命名空间重命名时，须对 `Versions/1.7/**/BodyFluid*.dll` 执行 `ilspycmd -l class,struct,enum,interface` 交叉比对全量 XML 类型引用，确认 0 缺失类型。
3. **三分类审阅输出**（有条目必含 `文件:行号 | 严重度 | 证据 | 最优修复`；无问题写「无」）：
   - **真 bug**：必须修（崩溃、越权、逻辑错误、违反硬红线）。未发布阶段的「旧档读不了」**不是**真 bug。
   - **风格问题**：应改（如 `OnGUI` 未缓存贴图、未走 `BodyFluidDefOf`、与参考文档不一致）。
   - **值得但非必需**：改进空间（仓库瘦身、性能微调等）。
4. **应用反误报豁免**：输出前对照 `docs/PROGRESS.md` 的「Won't-Do」与「技术豁免与反误报规则」，严禁把已知取舍误报为 bug 或缺口。

## 2. 进度收口规则（杜绝 `[~]` 僵尸堆叠）

- `[ ]` 未开始 / 待办
- `[x]` 代码已入库且编译/单测通过（**完成即勾，不再长期停留在 `[~]`**）
- `[-]` 取消 / 明确不做（Won't-Do）
- **仅缺进游戏目视确认的项**：直接登记到 `docs/QA_CHECKLIST.md`，主进度标记完成或附注链接。
- **拆解任务格式**：`- [ ] 动作（精确文件路径 / Def / 键名 + 验收条件）`，单步可验证。

## 3. 统一交接格式（`docs/HANDOFF.md`）

每轮工作结束或换人时，在 `docs/HANDOFF.md` 顶部追加如下块，**严格只保留最近 3 轮**（超出的旧记录滚入 Git 历史）：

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
`核心配置` / `纯计算` / `部位与权限` / `业务玩法` / `UI 与软桥` / `外部兼容与 XML` / `本地化与工具`。

## 5. RimWorld MCP 与 `Player.log` 全量体检规范

- **双 MCP 分工**：`rimworld-modder` 负责多 Mod 索引、XPath 冲突、本地化覆盖度与引用排查（调懒加载工具前先读 `C:\Users\21061\.gemini\antigravity\mcp\rimworld-modder\<tool>.json`）；`rimsage` 负责查原版源码与 Def 精确签名。
- **实机日志优先与时间戳核验**：体检必查 `C:\Users\21061\AppData\LocalLow\Ludeon Studios\RimWorld by Ludeon Studios\Player.log`，且须比对 `Player.log` 与 `ModsConfig.xml` 的修改时间，排除已由新排序解决的旧报错；`ModsConfig.xml` 的 `<knownExpansions>` 不属于 `<activeMods>` 重复项，严禁误删。
- **`rimworld-modder` 已知静态误报（禁止盲目“修复”）**：
  - `lint_xml` 对 `Abstract="True"` 父 Def 报缺 `<defName>`、对 `<shadowData><volume>(x,y,z)</volume></shadowData>` 报类型错；
  - `find_broken_references` 将 `exclusionTags` / `tradeTags` / `displayCategory` 自由标签及外部 RJW `SexFluidDef` 报为断链；
  - `find_unused_assets` 将 C# 动态拼接路径贴图（SAR 罩杯、LatexBed 状态图）报为未使用。
- **PowerShell 5.1 内联 Python 脚本规范**：跑多行或含引号/`<`/`>` 的审计脚本时，禁止用 `python -c "..."`（PS 5.1 会吞引号/重定向），一律改用单引号 here-string：`@' ... '@ | python -`。
