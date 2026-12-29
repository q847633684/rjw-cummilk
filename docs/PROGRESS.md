# 体液（Body Fluids / TianTian.BodyFluids）总进度与状态（PROGRESS）

> HEAD: `e6ea9ab2` | 更新时间: 2026-12-29 23:45 (北京时间)
> 本文件是唯一活跃进度与状态真源。历史记录见 `docs/archive/`，多 AI 交接见 `docs/HANDOFF.md`，实机人工验收见 `docs/QA_CHECKLIST.md`，挂起贴图见 `docs/ART_BACKLOG.md`。

## 1. 近期落地（已入库）

- **`e6ea9ab2` 官方 RimWorld / C# 命名与 `Defs/` 目录全面标准化**：
  - 防撞名（Tier 1）：消除全部 10 个裸/冗余 `defName`（`Milk`、`DrugDurationMultiplier`、`Lactating_Drug`、`Lactating_Permanent`、`Heavy_Lactating_Permanent`、`Mote_MilkBit`、`Milk_Fullness`、`Milk_ProducerRestrictions`、`Milk_Dev`、`Chemical_BodyFluid_Prolactin_Chemical` → 统一 `BodyFluid_*`）与 4 个裸 `Keyed` 键（`SomeonesRoom`、`MilkFullness`、`LactatingStoppedBecauseHungry`、`Fluid_Multiplier_Zero` → 统一 `BodyFluid.*`，修复原版键劫持）。
  - 目录与元数据（Tier 2）：将 `Defs/` 根目录全部 17 个散落 XML 归入标准 `Defs/<DefType>Defs/` 子目录（根目录剩 **0** 个散落文件）；`About/About.xml` `<author>` 更新为 `TianTian (credits: Akaster, Vegapnk, Telanda)`。
  - C# 风格统一（Tier 3）：统一 `Comp_BodyFluidMilkable`、`Comp_BodyFluidMilkableInjector`、`Comp_HediffApparel`、`Comp_ShowProducer` 下划线风格；20 个顶层 Harmony 补丁类与文件名统一为 `Patch_*` 前缀。
- **`826950fe` 全仓品牌更名（`Body Fluids` / `体液` / `TianTian.BodyFluids`）与 2 段式扁平命名空间统一**：
  - 英文 **`Body Fluids`** / 中文 **`体液`**、`packageId`: **`TianTian.BodyFluids`**；同步更新 `rjw-anatomy-xray/About/About.xml` 的 `<loadAfter>`。
  - 自家命名空间全部扁平化为 2 段式：`BodyFluid.{Core,Data,Lactation,Fluids,Latex,Bond,Gear,KCD,RJW,ACI,UI,Compat}`（`KCDsPiercings` → `BodyFluid.KCD`、`rjwex` → `BodyFluid.Gear`、`BodyFluid.ACI.*` → `BodyFluid.ACI` 与 Keyed `BodyFluid.ACI.*`；仅保留外部生态例外 `Cumpilation.*`）。
  - 修复叠词类名 `HediffComp_BodyFluidBodyFluid` → `HediffComp_BodyFluidFacade`；全部 `BodyFluid_*.xml` 文件名统一为 RimWorld `<类别>_<主题>.xml` 风格（剩余 `0` 个 `BodyFluid_*.xml`）；工程与产出 DLL 统一为 `BodyFluid.dll` / `BodyFluid_PipeSystem.dll` / `BodyFluid_Onahole.dll`。
- **`6bcd61ea` 7 层纵向架构重构 + 6 页签设置页**：
  - 彻底移除旧 `Source/BodyFluid/Milk/`，重构为 7 层纵向目录：`Core/`、`Data/`（30 个纯公式）、`Lactation/`（167 文件）、`Gameplay/{Fluids(41), Latex(34), Bond(31), Gear(14)}/`、`Modules/{Cumpilation, ACI, KCD, RJW}/`、`UI/`、`Compat/`。
  - Mod 设置页按玩法重构为 **6 大页签**：`主乳池` / `种族与基因` / `多体液` / `乳胶与装备` / `同胞与血统` / `外部联动`（EN/ZH 成对新增 20 个 Keyed 键，`1657 → 1677`）。
- **`1a86eca3` & `4b595ac1` UI 死代码瘦身 + NHT 双条件门控修复 + 内部收编**：
  - `FluidAccessSnapshot.cs`（`1,841 → ~120` 行）与 `UiFlowLayout.cs`（`422 → ~185` 行）瘦身，合并 4 个超碎单用 UI 文件，净删约 2,000 行僵尸代码。
  - 修复 `NiceHealthTabCompat.cs` 回归 Bug：门控改为 `Installed && AnatomyXRayCompat.IsActive`，确保单装 NHT 但未装 `TianTian.AnatomyXRay` 时健康页仍保留体液按钮。
  - 4 大历史并入模块收编入 `Modules/`，清理空壳目录并将旧审阅报告归档至 `docs/archive/reviews/`。
- **`8e4b9c41` X-Ray 2.0 独立模组拆分（`TianTian.AnatomyXRay`）**：
  - 全量迁移 `Assets/XRayV2/`、`Defs/{XRayOverlayDefs,XRayToolAnimDefs}/`、27 个 X-Ray 源码/纯计算/测试文件与相关工具文档至 `../rjw-anatomy-xray`（独立 Git 仓）。
  - 本仓仅保留零硬引用反射软桥 `Source/BodyFluid/Compat/AnatomyXRayCompat.cs`，并清理 96 张未引用旧 `Textures/UI/XRay/` PNG。

## 2. 活跃待办与已知问题

### 真 bug

无（0 项；静态核验，未经游戏内验证）。

### 风格问题 / 值得改进

- [x] **P3-1 `OnGUI` 贴图逐帧查找缓存**：`Source/BodyFluid/Compat/NiceHealthTabDollOverlay.cs` 已增设静态路径字典缓存并接入 `EmTransientCache.ClearAll()`。
- [x] **P3-2 `SexXRayStateTracker` 缓存淘汰与顺位修复**：已随 X-Ray 2.0 拆分迁入独立模组 `TianTian.AnatomyXRay`。
- [x] **P3-3 仓库卫生**：过期 `cursor/*` 分支已清理；`协同工作/{RawXRay,xray,图库}/` 已加入 `.gitignore` 脱离 Git 跟踪（本地保留）。
- [x] **P3-4 `RjwPatchBootstrap.cs` 冗余扫描行**：已移除 `Source/BodyFluid/Modules/RJW/RjwPatchBootstrap.cs` 内重复的 `BodyFluid.Gear` 扫描行并更新 `PatchBootstrap.cs` 过时注释。

### 进度收口说明

- 原 `01-总待办与执行顺序.md` 中合入 `main` 的批次 1–5、UI 重构、权限三模块、`12.x`–`15.x` 及 `16.1–16.6` / `16.21` 均已归档至 `docs/archive/batches/01-legacy-master-todo.md`；需进游戏目视确认的项已统一收口到 `docs/QA_CHECKLIST.md`。
- 贴图重绘挂起项（`16.7–16.19`）维护在 `docs/ART_BACKLOG.md`。
- `13.9` 已按方案 B 收口（保留亲缘梯度、同房免疫加速与社交护短；其余裁入下方 Won't-Do）。
- `RJW.GonadzReloaded` 已改为软桥共存（`Compat/GonadzCompat.cs`）；尿道实现为 XML `AnatomyNodeDef`（`BodyFluid_Node_UrethraMale/Female`）。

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

## 5. 仓库基线指标（2026-12-29 `e6ea9ab2` 实测）

- 本地化主包 Keyed：`5` 文件，`EN=1677 / ZH=1677`（1:1 零差异，0 裸键）；`Integrations/ACI`：`103` 键（统一 `BodyFluid.ACI.*`）
- 源码与 Def 结构：`7` 层纵向目录（`Data` 30 文件 / `Lactation` 167 / `Gameplay` 120），`Defs/` 根目录 `0` 散落文件，0 裸 `defName`
- 身体架构：`6` 通用真实 `BodyPartDef` + `22` XML `AnatomyNodeDef`
- 外部兼容：`11` `Mods/*` + `11` `Integrations/*` + `Compat/AnatomyXRayCompat.cs`（独立模组无硬引用软桥）
- 目标环境：RimWorld `1.7`（`net10.0`），日常编译沿用 RJW `1.6` 程序集回退
- 最新验证：`PrePushCheck.ps1` **全部通过**（4 工程 0 警告 0 错误、`BodyFluid.Tests` **115/115** 通过、Keyed **1677** 键 1:1、XML 0 错误、DLL 反射 × XML **0** 缺失类型）
- 产出 DLL 精确路径：`Versions/1.7/Assemblies/BodyFluid.dll`、`Versions/1.7/Integrations/PipeSystem/Assemblies/BodyFluid_PipeSystem.dll`、`Versions/1.7/Integrations/Onahole/Assemblies/BodyFluid_Onahole.dll`
