# 代码入口速查表（相对 `Source/BodyFluid/`）

改代码先查本表进入对应文件；公式查 `docs/reference/lactation-math.md`，设置查 `docs/reference/settings-params.md`。

| 要改什么 | 先打开 |
|---|---|
| U、Severity、维持、回乳、断奶 | `Milk/Comps/HediffComp_BodyFluidLactating.Hormone.cs`；纯公式 `Milk/Data/LactationHormoneMath.cs` |
| 给药写入 U 与 Severity | `Milk/HarmonyPatches/Patch_ProlactinAddiction.cs`；延迟 `Milk/World/WorldComponent_BodyFluidAbsorptionDelay.cs` |
| 分娩写入泌乳 | `Milk/HarmonyPatches/Patch_Hediff_Pregnant.cs`、`Milk/Helpers/PoolModelBirthHelper.cs`、`RJW/RjwBirthHelper.cs` |
| 产量档与阶段 | `Milk/Comps/HediffWithComps_BodyFluidLactating.cs`、`HediffWithComps_BodyFluidLactating.Stages.cs` |
| 生育系数 | `Milk/Helpers/LactationPhysiologyHelper.cs`；纯计算 `Milk/Data/LactationPhysiologyMath.cs`；RJW `RJW/RJWSexAndFertility.cs` |
| 剩余天数 / 表格列 | `Milk/Comps/HediffComp_BodyFluidLactating.cs`、`UI/PawnColumnWorker_MilkRemainingDays.cs`、`UI/PawnColumnWorker_Lactating.cs` |
| 进水、压力、撑大、溢出 | `Milk/Comps/Comp_BodyFluidMilkable.Pool.cs`；纯步进 `Milk/Data/LactationPoolState.cs` |
| 撑大满 0.88 脚步略沉 | `Milk/Helpers/BreastFullWalkHelper.cs`、`StatPart_BodyFluidBreastFullWalk` |
| 池 tick、条目、容量、流速 | `Milk/Comps/Comp_BodyFluidMilkable.cs`、`Milk/Helpers/BreastPoolExtensions.cs` |
| 左右侧状态 / 不对称 | `Milk/Helpers/BreastSideSync.cs`、`Milk/Data/BreastAsymmetryMath.cs` |
| 真实胸部叶节点 / 膀胱直肠 / XML 器官树 | `Defs/BodyPartDefs/BodyParts_{Breasts,Chambers}.xml`、`Defs/AnatomyNodeDefs/`、`Milk/Comps/Comp_PawnAnatomy.cs`、`Milk/Data/AnatomyRoutingMath.cs` |
| RJW 胸型特性表 | `RJW/RJWBreastTypeProfile.cs`、`Milk/Data/BreastTraitProfile.cs`、`Milk/Data/BreastTraitAggregateMath.cs` |
| RJW 视觉涨乳 / 孔道参数 | `RJW/RJWBreastVisualSync.cs`、`RJW/RJWOrificeVisualSync.cs`、`RJW/RJWSexPartExtensions.cs`、`Milk/Data/{BreastVolumeMath,RjwOrificeMath}.cs` |
| 取奶、选侧、挤奶产出 | `Milk/Comps/Comp_BodyFluidMilkable.Gather.cs`、`Milk/Data/BreastDrainMath.cs`、`Milk/Jobs/JobDriver_BodyFluidMilk.cs` |
| 亲喂 / 便携泵 / 喷乳 / 排空 | `Milk/Helpers/ChildcareHelper.cs`、`Milk/HarmonyPatches/Breastfeed.cs`、`Milk/Comps/Comp_PortableBreastPump.cs`、`HediffComp_BodyFluidLactating.Letdown.cs` |
| 挤奶台 / 寻机 / 动物站视觉 | `Core/Building_Milking.cs`、`Milk/Helpers/NursingSpotHelper.cs`、`Milk/Comps/Comp_AnimalMilkingVisual.cs` |
| 额外饥饿 / 胃容量 / Charge 镜像 | `Milk/Comps/StatPart_LactationMaxNutrition.cs`、`Milk/Data/DualMilkStoreMath.cs`、`FoodEnergyHelper.cs` |
| 奶质 / 社交 / 护理 / 停药窗 | `Milk/Helpers/MilkQualityHelper.cs`、`Milk/Helpers/LactationSocialHelper.cs`、`Comp_BodyFluidMilkable.LactationMaintain.cs` |
| 统一权限三模块 | `Milk/Permissions/{BodyPortResolver,AccessPolicy,AccessExecutor}.cs`、`Milk/Data/AccessPolicyCore.cs` |
| 意愿 / 持钥扫描 / 生殖锁 / 手术总闸 | `Milk/Helpers/AccessGate.cs`、`RJW/RjwBondageHelper.cs`、`Milk/HarmonyPatches/Patch_SurgeryAccessGate.cs` |
| 纳米衣形态、包裹、头套 | `Milk/Comps/Comp_NanoBodysuit.cs`、`Milk/Helpers/NanoBodysuitUtility.cs`、`Milk/HarmonyPatches/Patch_NanoBodysuit.cs` |
| 指定窗 UI | `UI/Window_ProducerRestrictions.cs`、`UI/Window_ProducerRestrictions.Table.cs`、`UI/PawnColumnWorker_ProducerRestrictions.cs` |
| X-Ray 1.0 / 2.0 & 健康页娃娃 | `UI/AnatomyXRayCanvas.cs`、`UI/AnatomyXRayTextures.cs`、`UI/XRayV2Renderer.cs`、`Milk/Data/XRayV2OpticalMath.cs`、`UI/SexXRayStateTracker.cs`、`Compat/NiceHealthTab*.cs` |
| 设置字段 / 预设 / 种族奶 | `Core/BodyFluidSettings.cs`、`Core/BodyFluidSettings.Ui.cs`、`Core/BodyFluidSettings.RaceMilk.cs`、`UI/Widget_AdvancedSettings.cs` |
| 体液食谱扩展 | `Milk/Helpers/FluidRecipeExtender.cs`、`Milk/HarmonyPatches/Patch_FluidRecipes.cs`、`Milk/Data/FluidRecipeMath.cs` |
| ACI 血统世代 | `ACI/Core/Utilities/BloodlineGenerationMath.cs`、`BloodlineUtility` |
| 外部软桥（含 Gonadz / Genes / NHT） | `Compat/<Mod>Compat.cs`（如 `GonadzCompat.cs`、`RjwGenesCompat.cs`、`NiceHealthTabCompat.cs`） |
| Harmony 注册与常数 | `Core/PatchBootstrap.cs`、`Core/HarmonyPatchSelfCheck.cs`、`Milk/Helpers/Constants.cs` |
| 纯公式单元测试 | `Source/BodyFluid.Tests/`（链接 `Milk/Data/`） |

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
