# 代码入口速查表（相对 `Source/BodyFluid/`）

改代码先查本表进入对应文件；公式查 `docs/reference/lactation-math.md`，设置查 `docs/reference/settings-params.md`。

| 要改什么 | 先打开 |
|---|---|
| U、Severity、维持、回乳、断奶 | `Lactation/Comps/Lactation/HediffComp_BodyFluidLactating.Hormone.cs`；纯公式 `Data/LactationHormoneMath.cs` |
| 给药写入 U 与 Severity | `Lactation/HarmonyPatches/Lactation/Patch_ProlactinAddiction.cs`；延迟 `Lactation/World/WorldComponent_BodyFluidAbsorptionDelay.cs` |
| 分娩写入泌乳 | `Lactation/HarmonyPatches/Lactation/Patch_Hediff_Pregnant.cs`、`Lactation/Helpers/Lactation/PoolModelBirthHelper.cs` |
| 产量档与阶段 | `Lactation/Comps/Lactation/HediffWithComps_BodyFluidLactating.cs`、`HediffWithComps_BodyFluidLactating.Stages.cs` |
| 生育系数 | `Lactation/Helpers/Lactation/LactationPhysiologyHelper.cs`；纯计算 `Data/LactationPhysiologyMath.cs`；RJW `Modules/RJW/RJWSexAndFertility.cs` |
| 剩余天数 / 表格列 | `Lactation/Comps/Lactation/HediffComp_BodyFluidLactating.cs`、`UI/PawnColumnWorker_MilkRemainingDays.cs`、`UI/PawnColumnWorker_Lactating.cs` |
| 进水、压力、撑大、溢出 | `Lactation/Comps/Lactation/Comp_BodyFluidMilkable.Pool.cs`；纯步进 `Data/LactationPoolState.cs` |
| 撑大满 0.88 脚步略沉 | `Lactation/Helpers/Lactation/BreastFullWalkHelper.cs`、`StatPart_BodyFluidBreastFullWalk` |
| 池 tick、条目、容量、流速 | `Lactation/Comps/Lactation/Comp_BodyFluidMilkable.cs`、`Lactation/Helpers/Lactation/BreastPoolExtensions.cs` |
| 左右侧状态 / 不对称 | `Lactation/Helpers/Lactation/BreastSideSync.cs`、`Data/BreastAsymmetryMath.cs` |
| 真实胸部叶节点 / 膀胱直肠 / XML 器官树 | `Defs/BodyPartDefs/BodyParts_{Breasts,Chambers}.xml`、`Defs/AnatomyNodeDefs/`、`Lactation/Comps/Anatomy/Comp_PawnAnatomy.cs`、`Data/AnatomyRoutingMath.cs` |
| RJW 胸型特性表 | `Modules/RJW/RJWBreastTypeProfile.cs`、`Data/BreastTraitProfile.cs`、`Data/BreastTraitAggregateMath.cs` |
| RJW 视觉涨乳 / 孔道参数 | `Modules/RJW/RJWBreastVisualSync.cs`、`Modules/RJW/RJWOrificeVisualSync.cs`、`Modules/RJW/RJWSexPartExtensions.cs`、`Data/{BreastVolumeMath,RjwOrificeMath}.cs` |
| 取奶、选侧、挤奶产出 | `Lactation/Comps/Lactation/Comp_BodyFluidMilkable.Gather.cs`、`Data/BreastDrainMath.cs`、`Lactation/Jobs/JobDriver_BodyFluidMilk.cs` |
| 亲喂 / 便携泵 / 喷乳 / 排空 | `Lactation/Helpers/Lactation/ChildcareHelper.cs`、`Lactation/HarmonyPatches/Lactation/Breastfeed.cs`、`Lactation/Comps/Pumps/Comp_PortableBreastPump.cs`、`HediffComp_BodyFluidLactating.Letdown.cs` |
| 挤奶台 / 寻机 / 动物站视觉 | `Lactation/Buildings/Building_Milking.cs`、`Lactation/Helpers/Lactation/NursingSpotHelper.cs`、`Lactation/Comps/Pumps/Comp_AnimalMilkingVisual.cs` |
| 额外饥饿 / 胃容量 / Charge 镜像 | `Lactation/Comps/Stats/StatPart_LactationMaxNutrition.cs`、`Data/DualMilkStoreMath.cs`、`Lactation/Helpers/Lactation/FoodEnergyHelper.cs` |
| 奶质 / 社交 / 护理 / 停药窗 | `Lactation/Helpers/Lactation/MilkQualityHelper.cs`、`Lactation/Helpers/Lactation/LactationSocialHelper.cs`、`Comp_BodyFluidMilkable.LactationMaintain.cs` |
| 统一权限三模块 | `Lactation/Permissions/{BodyPortResolver,AccessPolicy,AccessExecutor}.cs`、`Data/AccessPolicyCore.cs` |
| 意愿 / 持钥扫描 / 生殖锁 / 手术总闸 | `Lactation/Helpers/Access/AccessGate.cs`、`Modules/RJW/RjwBondageHelper.cs`、`Lactation/HarmonyPatches/AgeAndAccess/Patch_SurgeryAccessGate.cs` |
| 纳米衣形态、包裹、头套 | `Gameplay/Latex/Comps/Comp_NanoBodysuit.cs`、`Gameplay/Latex/Helpers/NanoBodysuitUtility.cs`、`Gameplay/Latex/HarmonyPatches/Patch_NanoBodysuit.cs` |
| 指定窗 UI | `UI/Window_ProducerRestrictions.cs`、`UI/Window_ProducerRestrictions.Table.cs`、`UI/PawnColumnWorker_ProducerRestrictions.cs` |
| X-Ray 2.0 软桥 & 健康页娃娃 | `Compat/AnatomyXRayCompat.cs`、`Compat/NiceHealthTabCompat.cs`、`Compat/NiceHealthTabDollOverlay.cs`（X-Ray 本体已拆至 `../rjw-anatomy-xray`） |
| 设置字段 / 预设 / 种族奶 | `Core/BodyFluidSettings.cs`、`Core/BodyFluidSettings.Ui.cs`、`Core/BodyFluidSettings.RaceMilk.cs`、`UI/Widget_AdvancedSettings.cs` |
| 体液食谱扩展 | `Gameplay/Fluids/Helpers/FluidRecipeExtender.cs`、`Gameplay/Fluids/HarmonyPatches/Patch_FluidRecipes.cs`、`Data/FluidRecipeMath.cs` |
| ACI 血统世代 | `Modules/ACI/Core/Utilities/BloodlineGenerationMath.cs`（命名空间已统一为 `BodyFluid.ACI`） |
| 外部软桥（含 Gonadz / Genes / NHT） | `Compat/<Mod>Compat.cs`（如 `GonadzCompat.cs`、`RjwGenesCompat.cs`、`NiceHealthTabCompat.cs`） |
| Harmony 注册与常数 | `Core/PatchBootstrap.cs`、`Core/HarmonyPatchSelfCheck.cs`、`Lactation/Helpers/Core/Constants.cs` |
| 纯公式单元测试 | `Source/BodyFluid.Tests/`（链接 `Source/BodyFluid/Data/`） |

## 常用 Helpers 分工（原 ExtensionHelper 拆分）

| 类型 | 职责 |
|---|---|
| `PawnMilkQueryExtensions` | `IsMilkable` / `MilkDef` / `MilkAmount` / 乳状态查询 |
| `MilkPermissionExtensions` | 挤奶/吸奶权限与名单 |
| `LactationRelationHelper` | 伴侣/忙碌判定 |
| `NursingSpotHelper` | 隐私点与挤奶建筑选取 |
| `LactatingStateCache` | 泌乳状态缓存 |
| `BreastPoolExtensions` | 双池容量/流速 |
| `PawnBodyUtilExtensions` | 部位 / `Comp_BodyFluidMilkable` / 初乳记忆 / `IsBabyForNursing` |
