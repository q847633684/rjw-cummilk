> **归档说明**：本文为历史只读快照，**严禁**当作活跃待办执行。现行真源见 `docs/PROGRESS.md`、`docs/reference/` 与根目录 `AGENTS.md`。

HEAD: e9ef5975 | 更新时间: 2026-12-27 04:10 (北京时间)

# rjw-cummilk 巡检状态（STATUS）

- **基准 Commit（`origin/main`）**: `e9ef5975`（`添加动画效果`，`2026-12-27 00:21:05 +0800`）
- **上次 STATUS 基准**: `21a68ea2`（2026-12-26 15:06，含本地未提交批次 F–I）
- **巡检区间**: `6dd77818..e9ef5975`（共 13 个提交；重点核验 `21a68ea2`、`b3862226`、`4626af51`、`b36bbec4`、`330143a8`、`e3e69b39`、`e9ef5975`）
- **其他远端分支**: `origin/cursor/fix-patch-replace-value-wrappers-a361`（`6db58401`，`2026-12-24 08:49:57 +0800`，仍未删除）
- **目标版本**: RimWorld 1.7（`net10.0` / Waylith），不做旧存档迁移，不引入重型框架
- **RJW 引用策略**: 日常构建与实机测试继续用本机 **RJW 1.6 程序集回退** 编译；待附属模组普遍支持 RJW 1.7 后，再单独放入 RJW 1.7 DLL 并跑一次 `-p:RequireRjw17=true` 探路。
- **验证状态**: **静态代码推断，未经游戏内验证**。本沙箱无 `dotnet` SDK，未执行编译与单测；`Versions/1.7/Assemblies/` 下 DLL 已核对随 `e9ef5975` 更新（`MilkCum.dll` 1,753,600 B / `MilkCum_Onahole.dll` 4,608 B / `MilkCum_PipeSystem.dll` 16,896 B）。
- **现行架构**: 6 个通用真实 `BodyPartDef` + XML `AnatomyNodeDef` + `BodyPortResolver` / `AccessPolicy` / `AccessExecutor`（已统一 `[Flags] UnifiedBodyPort`，移除 `AccessGatePart` 与 `FromLegacyPart`）。唯一膀胱，权限走三模块。

## 全量静态审计指标（`e9ef5975`）

- XML 校验（含 `Defs/`、`Patches/`、`Integrations/`、`Mods/`、`About/`、`Languages/`、`LoadFolders.xml`，排除 `其他模组/`）：`503 / 503` 通过，`0` 错误
- UTF-8 / `U+FFFD` 校验：`0` 错误
- 重复 `defName`（按 DefType）：`0`
- `About.xml` `supportedVersions`：`['1.7']`；`incompatibleWith` 已解除 `RJW.GonadzReloaded`（`b36bbec4`）
- `LoadFolders.xml` `IfModActive` 相对 `About.xml` `<loadAfter>` 缺失：仅 `rim.job.world.onahole`（已知 Won't-Do，不报）
- `MilkCumDefOf` 非 `MayRequire` 缺失（计入 `Patches/` 注入）：`0`
- Keyed 本地化 1:1 校验：`ZH=1461 / EN=1461 / ZHDUP=0 / ENDUP=0 / ZH_ONLY=0 / EN_ONLY=0`
- 非测试 `.cs` 文件数：`632`
- 废弃符号残留（`TickIndependentCharge`、`pendingAddedNutritionCredit`、`TransferChargeToBreastPools`、`DrainChargeNutrition`、`Hediff_ProlactinTolerance`、`DeepReservePoolEq`、`AccessGatePart`、`FromLegacyPart`、`OptionalModuleHub`、`TickFromHediffApparel`、`TryMilkEthicsAwkward`）：`0` 命中
- 空 `CompPostTick` / `Tick` / `PostTick` 覆写：`0` 命中
- `Source/RawXRay/` 原始素材体积：`41` 个文件，合计 `61.53 MB`

## 已落地摘要

- `e9ef5975`（`添加动画效果`）：新增 `FluidFlowDeltaMath`、`FluidStratificationMath`（含单测）、`SexXRayStateTracker`（使用 `int` 键，无 `Pawn` 引用泄漏）与 `AnatomyXRayCanvas` / `AnatomyXRayTextures` 动画与贴图资源；同步更新 `NiceHealthTabDollOverlay` 与 `Versions/1.7/Assemblies/MilkCum.dll`。
- `e3e69b39` & `330143a8`：接入 Nice Health Tab（`NiceHealthTabCompat` / `NiceHealthTabDollOverlay` / `NiceHealthTabQuickMenu`）、`MenstruationCompat`、`RjwClimaxCompat`、`RjwStretchingCompat`；精简重构 `Window_ProducerRestrictions`（移除旧 `ControlTab` / `NavRail` / `WearTab` 分片）。
- `b36bbec4`：解除 `RJW.GonadzReloaded` 互斥，打通 `RimJobWorld - Parasite` 软反射桥（`GonadzCompat`）。
- `4626af51` & `a4503d68`：合并 `IsPortBlocked` / `IsPortPhysicallyBlocked` + 零分配位掩码遍历；`CatheterFlowUtility` 膀胱静默停流 `0f` 兜底。
- `b3862226`：为 `Patch_AdultSurgeryAgeGate.ReplaceAgeSixteen` 补齐 `IsAgeSixteenContext` IL 上下文锚定（关闭上轮唯一 P3 风格问题）；`Comp_PawnAnatomy` 摘除清残液与读档清理；`FindNextRegrowablePart` 跳过不可再生节点。
- `21a68ea2` & `cc5214e7`：清理 `OptionalModuleHub.cs`、5 个未引用 `MilkCumDefOf` 字段、51 个零引用方法；7 个小玩法上线生效；`HediffComp_TwinBond.ResolveKinWeight` 修复共同父母判定，`13.9` 裁剪项归入 `Won't-Do`。

## 当前活跃问题（三分类）

### 真 bug

无（0 项）。（静态代码推断，未经游戏内验证）

### 风格问题

- `Source/MilkCum/Compat/NiceHealthTabDollOverlay.cs:867-890` | P3 | `DrawNursingPad`（:867/:869）与 `DrawPump`（:888/:890）在 `OnGUI` 绘制路径内每次都执行字符串插值与 `ContentFinder<Texture2D>.Get($"{path}_south", false)`，未做字典缓存（对比同文件 :853 的 `DrawWet` 已用 `_wetFront ??=` 缓存） | 添加 `static readonly Dictionary<string, Texture2D>` 路径缓存（并在瞬态缓存清理入口清空），消除逐帧插值与资源表查找。

### 值得但非必需

- `Source/RawXRay/` | P3 | `41` 个原始 JPEG/参考图共 `61.53 MB` 直接提交进主仓库，未被 RimWorld 运行时加载，显著拖慢克隆与差异检索 | 建议将原始美术源图迁至网盘 / Git LFS / 独立素材仓库，主仓仅保留导出后的 `Textures/UI/XRay/*.png`。
- `Source/MilkCum/UI/SexXRayStateTracker.cs:76-80` | P3 | `PruneIfNeeded()` 在 `Records.Count > 128` 时会一次性清空全部记录，且未接入读档清理钩子；跨存档同会话下理论上可能复用相同 `thingIDNumber`（仅影响短时动画表现） | 改为在读档/清理瞬态缓存时调用 `Records.Clear()`，或按超时条目淘汰而非全表清空。
- `其他模组/`（未接入 `LoadFolders.xml` 的参考目录） | P3 | 仍在仓库根目录跟踪 | 建议移出仓库或加入 `.gitignore`。
- `origin/cursor/fix-patch-replace-value-wrappers-a361`（`6db58401`） | P3 | 远端分支自 `2026-12-24` 未再更新，功能已被 `main` 覆盖 | 确认无需保留后可删除该远端旧分支。

## 明确不做（Won't-Do）

- 婴儿啼哭、成长缸喂养、年龄回退、尿布
- 穿刺改产量、繁殖台提纯、四段羞耻
- 派系收乳任务、商队自动装瓶、酒味留在奶里
- 双孔同塞（保持阴道塞与肛塞分离）
- `About.xml` 补回 `rim.job.world.onahole` 到 `<loadAfter>`（作者明确不做）
- 恢复旧 `Apparel/Latex` 路径或已删除的 28 件旧乳胶衣/集精腰带/体液密封衣
- 删除 `MilkCum_Nano*` 形态穿戴图
- `13.9` 裁剪项（人传人感冒传染、共同正负基因动态放大、成年稳态基因及对应新开关；保留已落地的亲缘梯度、同房免疫加速与社交护短）

## 技术豁免与反误报规则

- 中文翻译缺口（延后处理，不报）
- `HumanMilk.tex.png` / `Integrations/` 贴图路径（`<texPath>.../Name.tex</texPath>` 对应 `Name.tex.png`）
- `net10.0` 下 `foreach (var k in dict.Keys) dict[k] = ...` 不抛异常
- `ThingComp.PostIngested` Harmony 钩子（`CompIngredients` 未覆写）
- 剩余约 40 处低频 `GetBreastPoolEntries()`
- `TransformLabel` 缓存、`FoodOptimality` 装箱、`Stuffing`/`Bukkake`/`GatheringUtility` 字典缓存
- `DBH`/`PrivacyPlease`/`RJWSexAndFertility` 委托编译
- `BloodlineMeditationPatches` ACI 计算、`Stages.cs` 162 阶段、`hungerFactor = 1f`
- `Patches/` 注入的 `RecipeDef`（如 `MilkCum_BottleHumanMilkToVanillaMilk`）不算 `MilkCumDefOf` 缺失
