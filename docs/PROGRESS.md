# 乳井（rjw-cummilk）总进度与状态（PROGRESS）

> HEAD: `main`（已提交） | 更新时间: 2026-12-27 20:38 (北京时间)
> 本文件是唯一活跃进度与状态真源。历史记录见 `docs/archive/`，多 AI 交接见 `docs/HANDOFF.md`，实机人工验收见 `docs/QA_CHECKLIST.md`，挂起贴图见 `docs/ART_BACKLOG.md`。

## 1. 近期落地（已入库）

- **X-Ray 2.0 光学合成管线**：
  - `Source/MilkCum/UI/XRayV2Renderer.cs`
  - `Source/MilkCum/Milk/Data/XRayV2OpticalMath.cs`
  - `Source/MilkCum.Tests/XRayV2OpticalMathTests.cs`
  - `Assets/XRayV2/`（131 张无损 PNG，22.27 MB，运行时按需直读）
- **同批业务修改与 P3 缓存修复（9 文件）**：
  - `Integrations/S16/Defs/Apparel/Apparel_Panties.xml`
  - `Source/MilkCum.Tests/MilkCum.Tests.csproj`
  - `Source/MilkCum/Compat/NiceHealthTabDollOverlay.cs`
  - `Source/MilkCum/Compat/RjwGenesCompat.cs`
  - `Source/MilkCum/Milk/SiblingBond/Patch_SiblingBondExpansion.cs`
  - `Source/MilkCum/UI/AnatomyXRayCanvas.cs`
  - `Source/MilkCum/UI/SexXRayStateTracker.cs`
  - `Source/MilkCum/Milk/Helpers/EmTransientCache.cs`
  - `Versions/1.7/Assemblies/MilkCum.dll`

## 2. 活跃待办与已知问题

### 真 bug

无（0 项；静态核验，未经游戏内验证）。

### 月经系统深度联动（X-Ray 动图与数据全对齐）代码待办

- [ ] **排卵 / 受精 3 帧动画 / 分裂 / 着床序列帧播放器与卵巢 3 态切换**（接入 `MenstruationCompat` 状态与 `Overlays/` / `Assets/XRayV2/` 动图）。
- [ ] **人类孕期动态增强与多胎视觉**：胎动/胎心搏动呼吸微动、临产宫缩入盆切换；对接 `Hediff_MultiplePregnancy` 多胎（2–5 胎）视觉及逐胎物种/生父侧栏展示。
- [ ] **经期出血子宫壁动效与虫卵寄生多阶段渐进填充渲染**（大卵 3 档 / 小卵 5 档 / 塞满 5 档）。
- [ ] **异种/动物/机械/植物/史莱姆胎儿软桥**：装有 `rjw_menstruation` / `rjw-menstruation-resources` 时自动回退复用对方 `Fetus/*` 或走 `XRayOverlayDef`。
- [ ] **侧栏补齐 Menstruation 信息项**：生育次数统计（人/兽/卵）、`OvulationChance`/`ImplantChance` 条、性频率/易损度可选展示。
- [ ] **乳房孕期乳晕/乳头变化与仿生胸/多乳头切面切换钩子**。

### 风格问题 / 值得改进

- [x] **P3-1 `OnGUI` 贴图逐帧查找缓存**：`Source/MilkCum/Compat/NiceHealthTabDollOverlay.cs:865-895` — 已为 `DrawNursingPad` / `DrawPump` 增设静态路径字典缓存（`SouthTexCache`、`WetPathCache`）并接入 `EmTransientCache.ClearAll()`（切档清空）。
- [x] **P3-2 `SexXRayStateTracker` 缓存淘汰与顺位修复**：`Source/MilkCum/UI/SexXRayStateTracker.cs:76-140` — 改为按超时淘汰（>64 条按 120s 清理、>128 条兜底）并接入 `EmTransientCache.ClearAll()`；同时修复 `RecordEjaculation` 先覆盖 `EjacStartTime` 导致 `SessionCumMl` 永不重置的顺位 bug。
- [x] **P3-3 仓库卫生**：已删除 12 个过期本地 `cursor/*` 分支与 2 个过期远端 `origin/cursor/*` 分支；`协同工作/{RawXRay,xray,图库}/` 已加入 `.gitignore` 并通过 `git rm -r --cached` 脱离 Git 跟踪（本地 409 个文件完整保留）。

### 进度收口说明

- 原 `01-总待办与执行顺序.md` 中合入 `main` 的批次 1–5、UI 重构、权限三模块（`BodyPortResolver` / `AccessPolicy` / `AccessExecutor`）、`12.x` / `13.x` / `14.x` / `15.x` 及 `16.1–16.6` / `16.21` 均已核验落地并归档至 `docs/archive/batches/01-legacy-master-todo.md`；其中尚需进游戏目视确认的项已统一收口到 `docs/QA_CHECKLIST.md`。
- 贴图重绘挂起项（`16.7–16.20`、`16.22`）已剥离至 `docs/ART_BACKLOG.md`。
- `13.9` 已按方案 B 收口（保留亲缘梯度、同房免疫加速与社交护短；其余裁入下方 Won't-Do）。
- 原 `04` 文档中「`RJW.GonadzReloaded` 互斥」已过时：提交 `b36bbec4` 已解除互斥并实装 `GonadzCompat.cs` 软反射桥。
- 原 `01` `13.8` 中「尿道拆为真实 `BodyPartDef`」已过时：现行实现为 6 个通用真实 `BodyPartDef` + 22 个 XML `AnatomyNodeDef`（含 `MilkCum_Node_UrethraMale/Female`）。

## 3. 明确不做（Won't-Do）

- 婴儿啼哭、成长缸喂养、年龄回退、尿布
- 穿刺改产量、繁殖台提纯、四段羞耻
- 派系收乳任务、商队自动装瓶、酒味留在奶里
- 双孔同塞（保持阴道塞与肛塞分离）
- `About.xml` 补回 `rim.job.world.onahole` 到 `<loadAfter>`（作者明确不做）
- 恢复旧 `Apparel/Latex` 路径或已删除的 28 件旧乳胶衣/集精腰带/体液密封衣
- 删除 `MilkCum_Nano*` 形态穿戴图
- `13.9` 裁剪项（人传人感冒传染、共同正负基因动态放大、成年稳态基因及对应新开关）
- 旧存档兼容 / 迁移垫片（未发布阶段不做）
- RimWorld 1.6 / 1.5 多版本兼容分支

## 4. 技术豁免与反误报规则

- 中文翻译缺口（延后处理，不报）
- `HumanMilk.tex.png` / `Integrations/` 贴图路径（`<texPath>.../Name.tex</texPath>` 对应 `Name.tex.png`）
- `net10.0` 下 `foreach (var k in dict.Keys) dict[k] = ...` 不抛异常
- `ThingComp.PostIngested` Harmony 钩子（`CompIngredients` 未覆写）
- 剩余约 40 处低频 `GetBreastPoolEntries()`
- `TransformLabel` 缓存、`FoodOptimality` 装箱、`Stuffing`/`Bukkake`/`GatheringUtility` 字典缓存
- `DBH`/`PrivacyPlease`/`RJWSexAndFertility` 委托编译
- `BloodlineMeditationPatches` ACI 计算、`Stages.cs` 162 阶段、`hungerFactor = 1f`
- `Patches/` 注入的 `RecipeDef`（如 `MilkCum_BottleHumanMilkToVanillaMilk`）不算 `MilkCumDefOf` 缺失
- `Languages/English/DefInjected/` 现存 21 个乳胶系 XML（保持现状，不盲目删除或扩写）

## 5. 仓库基线指标（2026-12-27 实测）

- 源码：`635` `.cs`（`MilkCum` 612 + `MilkCum.Tests` 20 + `PipeSystem` 2 + `OnaholeIntegration` 1），解决方案 `Source/MilkCum.sln` 共 4 工程
- 本地化主包 Keyed：`5` 文件，`EN=1586 / ZH=1586`（1:1 零差异）
- 身体架构：`6` 通用真实 `BodyPartDef` + `22` XML `AnatomyNodeDef`
- 外部兼容：`11` `Mods/*` + `11` `Integrations/*`
- 目标环境：RimWorld `1.7`（`net10.0`），日常编译沿用 RJW `1.6` 程序集回退
- 最新验证：`PrePushCheck.ps1` **全部通过**（`dotnet build` 4 工程 0 警告 0 错误、`dotnet test` 144/144 通过、Keyed 1586 键 1:1、XML 0 错误、无 `Versions/Assemblies/` 幽灵目录）
- 已知待跟进：`Versions/1.7/Assemblies/` 下含 `MilkCum.dll`、`MilkCum_PipeSystem.dll`、`MilkCum_Onahole.dll`
