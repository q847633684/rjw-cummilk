# 体液（rjw-cummilk）总进度与状态（PROGRESS）

> HEAD: `1c4dd7cf`（WIP 未提交） | 更新时间: 2026-12-29 21:44 (北京时间)
> 本文件是唯一活跃进度与状态真源。历史记录见 `docs/archive/`，多 AI 交接见 `docs/HANDOFF.md`，实机人工验收见 `docs/QA_CHECKLIST.md`，挂起贴图见 `docs/ART_BACKLOG.md`。

## 1. 近期落地（已入库 / WIP 待提交）

- **X-Ray 2.0 独立模组拆分（v5.0）— 拆出至 `Mods/rjw-anatomy-xray`（`TianTian.AnatomyXRay`），体液瘦身为纯反射软桥**：
  - 全量迁移 `Assets/XRayV2/`（642 PNG）、`Defs/XRayOverlayDefs/`、`Defs/XRayToolAnimDefs/`、27 个 X-Ray 源码/纯计算/测试文件与 3 项 X-Ray 专属设置至独立模组 `TianTian.AnatomyXRay`（零强依赖 `BodyFluid.dll`，单 Harmony ID `TianTian.AnatomyXRay`，`PrePushCheck OK` / `220/220` 单测通过）。
  - 体液侧删除全部冗余 X-Ray 资产与代码，仅新增无硬引用反射软桥 `Source/BodyFluid/Compat/AnatomyXRayCompat.cs`（对接 `AnatomyXRay.API.AnatomyXRayBridge`，推送实时泌乳/腔室/乳腺炎/导尿管/穿戴状态与右键菜单回调；未装独立模组时静默降级）。
  - X-Ray 主总纲、工具脚本（`blender_xrayv2/`、`comfy_workflows/`、`comfy_xray_runner.py`、`xray_layer_extractor.py`）与管线规范 `xray-art-pipeline.md` 已全量迁出至 `../rjw-anatomy-xray/`，本仓重定向桩与 96 张未引用旧 `Textures/UI/XRay/` PNG 已清理。
  - 双模组总单测 100% 保留：`BodyFluid.Tests` **115/115** + `AnatomyXRay.Tests` **220/220** = **335/335**，双仓 `PrePushCheck.ps1` 全绿。
- **X-Ray 2.0 历史落地（已完整迁移至 `TianTian.AnatomyXRay`）**：
  - `tools/blender_xrayv2/{schema,init_human_master,render_xrayv2}.py`、`manifest_default.json`、`README.md`（源工程 `Human_Master.blend` 隔离存放于模组包外）
  - `Assets/XRayV2/`（283 张无损 PNG、80 张 1/2 分辨率 Raw Mask、13 组 `Anchor_Nipple` 锚点，38.51 MB）
  - 数据驱动 `XRayToolAnimDef` / `XRayToolAnimRegistry` / `XRayToolAnimMatchMath` 与 `XRayOverlayDef` 扩展（`minMultiCount`/`maxMultiCount`、`clipToChamberMask`、`frameCount`/`fps`、`buildingDefNames`）
  - `XRayV2Renderer`（28 槽 LRU、Dev 热重载、三滤镜、四材质、`Growth`/`FlowS`/再生扫描、`Futa_Base`、`Head_Side`、`Breast_Front`、`_L.png` 镜像复用与右乳吸奶泵镜像缓存）
  - `Window_AnatomyXRay` / `AnatomyXRayCanvas` / `MiniXRayHudOverlay`（全局 `IsAdult` 门控、非人形回退、三滤镜持久化切换、头部选项卡、乳房正面⇄侧面切换、多对乳按对切换、`*_Mask.png` 像素热区与独立审阅 11 项修复）
  - `Defs/XRayOverlayDefs/XRayOverlays_V2Assets.xml`、`Defs/XRayToolAnimDefs/XRayToolAnims_Core.xml`
- **X-Ray 2.0 光学合成管线**：
  - `Source/BodyFluid/UI/XRayV2Renderer.cs`
  - `Source/BodyFluid/Milk/Data/XRayV2OpticalMath.cs`
  - `Source/BodyFluid.Tests/XRayV2OpticalMathTests.cs`
  - `Assets/XRayV2/`（131 张无损 PNG，22.27 MB，运行时按需直读）
- **同批业务修改与 P3 缓存修复（9 文件）**：
  - `Integrations/S16/Defs/Apparel/Apparel_Panties.xml`
  - `Source/BodyFluid.Tests/BodyFluid.Tests.csproj`
  - `Source/BodyFluid/Compat/NiceHealthTabDollOverlay.cs`
  - `Source/BodyFluid/Compat/RjwGenesCompat.cs`
  - `Source/BodyFluid/Milk/SiblingBond/Patch_SiblingBondExpansion.cs`
  - `Source/BodyFluid/UI/AnatomyXRayCanvas.cs`
  - `Source/BodyFluid/UI/SexXRayStateTracker.cs`
  - `Source/BodyFluid/Milk/Helpers/EmTransientCache.cs`
  - `Versions/1.7/Assemblies/BodyFluid.dll`

## 2. 活跃待办与已知问题

### 真 bug

无（0 项；静态核验，未经游戏内验证）。

### 风格问题 / 值得改进

- [x] **P3-1 `OnGUI` 贴图逐帧查找缓存**：`Source/BodyFluid/Compat/NiceHealthTabDollOverlay.cs:865-895` — 已为 `DrawNursingPad` / `DrawPump` 增设静态路径字典缓存（`SouthTexCache`、`WetPathCache`）并接入 `EmTransientCache.ClearAll()`（切档清空）。
- [x] **P3-2 `SexXRayStateTracker` 缓存淘汰与顺位修复**：`Source/BodyFluid/UI/SexXRayStateTracker.cs:76-140` — 改为按超时淘汰（>64 条按 120s 清理、>128 条兜底）并接入 `EmTransientCache.ClearAll()`；同时修复 `RecordEjaculation` 先覆盖 `EjacStartTime` 导致 `SessionCumMl` 永不重置的顺位 bug。
- [x] **P3-3 仓库卫生**：已删除 12 个过期本地 `cursor/*` 分支与 2 个过期远端 `origin/cursor/*` 分支；`协同工作/{RawXRay,xray,图库}/` 已加入 `.gitignore` 并通过 `git rm -r --cached` 脱离 Git 跟踪（本地 409 个文件完整保留）。

### 进度收口说明

- 原 `01-总待办与执行顺序.md` 中合入 `main` 的批次 1–5、UI 重构、权限三模块（`BodyPortResolver` / `AccessPolicy` / `AccessExecutor`）、`12.x` / `13.x` / `14.x` / `15.x` 及 `16.1–16.6` / `16.21` 均已核验落地并归档至 `docs/archive/batches/01-legacy-master-todo.md`；其中尚需进游戏目视确认的项已统一收口到 `docs/QA_CHECKLIST.md`。
- 贴图重绘挂起项（`16.7–16.20`、`16.22`）已剥离至 `docs/ART_BACKLOG.md`。
- `13.9` 已按方案 B 收口（保留亲缘梯度、同房免疫加速与社交护短；其余裁入下方 Won't-Do）。
- 原 `04` 文档中「`RJW.GonadzReloaded` 互斥」已过时：提交 `b36bbec4` 已解除互斥并实装 `GonadzCompat.cs` 软反射桥。
- 原 `01` `13.8` 中「尿道拆为真实 `BodyPartDef`」已过时：现行实现为 6 个通用真实 `BodyPartDef` + 22 个 XML `AnatomyNodeDef`（含 `BodyFluid_Node_UrethraMale/Female`）。

## 3. 明确不做（Won't-Do）

- 婴儿啼哭、成长缸喂养、年龄回退、尿布
- 穿刺改产量、繁殖台提纯、四段羞耻
- 派系收乳任务、商队自动装瓶、酒味留在奶里
- 双孔同塞（保持阴道塞与肛塞分离）
- `About.xml` 补回 `rim.job.world.onahole` 到 `<loadAfter>`（作者明确不做）
- 恢复旧 `Apparel/Latex` 路径或已删除的 28 件旧乳胶衣/集精腰带/体液密封衣
- 删除 `BodyFluid_Nano*` 形态穿戴图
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
- `Patches/` 注入的 `RecipeDef`（如 `BodyFluid_BottleHumanMilkToVanillaMilk`）不算 `BodyFluidDefOf` 缺失
- `Languages/English/DefInjected/` 现存 21 个乳胶系 XML（保持现状，不盲目删除或扩写）

## 5. 仓库基线指标（2026-12-29 拆分后实测）

- 本地化主包 Keyed：`5` 文件，`EN=1657 / ZH=1657`（1:1 零差异；X-Ray 专属键已迁至 `TianTian.AnatomyXRay`）
- 身体架构：`6` 通用真实 `BodyPartDef` + `22` XML `AnatomyNodeDef`
- 外部兼容：`11` `Mods/*` + `11` `Integrations/*` + `Compat/AnatomyXRayCompat.cs`（独立模组无硬引用软桥）
- 目标环境：RimWorld `1.7`（`net10.0`），日常编译沿用 RJW `1.6` 程序集回退
- 最新验证：`PrePushCheck.ps1` **全部通过**（`dotnet build` 4 工程 0 警告 0 错误、`dotnet test` **115/115** 通过，独立仓 `AnatomyXRay.Tests` **220/220** 通过、Keyed **1657** 键 1:1、XML 0 错误、无 `Versions/Assemblies/` 幽灵目录）
- 已知待跟进：`Versions/1.7/Assemblies/` 下含 `BodyFluid.dll`、`BodyFluid_PipeSystem.dll`、`BodyFluid_Onahole.dll`；独立 X-Ray 实机清单已同步建档至 `../rjw-anatomy-xray/docs/QA_CHECKLIST.md`
