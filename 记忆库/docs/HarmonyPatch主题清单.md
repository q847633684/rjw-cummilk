# Harmony Patch 主题清单

主 mod 与各集成 mod 的 Harmony Patch 按**主题**分类，便于维护与「按主题合并」时参考。

**注册方式（2026-07-24）**：主实例用 `ModInit.MainHarmonyPatchTypes` **显式类型列表**（当前 **54** 类）+ `PatchClassProcessor`；**禁止**对本 DLL `GetTypes` 全扫 / `PatchAll`。新增带 `[HarmonyPatch]` 的类必须登记到该列表（RJW/Pipe 独立实例与 `ApplyIfPossible`/Gates 除外）。

**RJW 热点（性行为/流体）权威细表**：见 [RJW热点补丁登记.md](RJW热点补丁登记.md)（含勿双重结算）。写面见 [RJW写面清单.md](RJW写面清单.md)。

---

## 一、主 mod（`MilkCumMod.Harmony` / `ModInit.MainHarmonyPatchTypes`）

### 1. Event / Def 生成

| 类型 | 文件 |
|------|------|
| `Game_Patch` | EventTrigger.cs |
| `DefGenerator_Patch` | EventTrigger.cs |

### 2. Milking（挤奶 / 双池 / 原版替换）

| 类型 | 文件 |
|------|------|
| `CompMilkable_Patch` | MilkingPatch.CompSwap.cs |
| `CompProperties_Milkable_Patch` | MilkingPatch.CompSwap.cs |
| `ThingWithComps_Patch` | MilkingPatch.CompSwap.cs |
| `Hediff_Pregnant_Patch` | MilkingPatch.Lifecycle.cs |
| `Need_Food_Patch` | MilkingPatch.Lifecycle.cs |
| `HediffSet_Remove_Patch` | MilkingPatch.Lifecycle.cs |
| `HediffComp_SexPart_CompTipStringExtra_Patch` | MilkingPatch.Tooltips.cs |
| `HediffWithComps_TipStringExtra_BreastPoolAppend_Patch` | MilkingPatch.Tooltips.cs |
| `Bill_Production_Notify_IterationCompleted_Patch` | RecipeProductProducerPatch.cs |
| `ResourceCounter_TotalHumanBabyEdibleNutrition_Postfix` | MapBabyFoodNutritionPatch.cs |
| `Alert_NoBabyFoodCaravan_GetReport_Postfix` | CaravanBabyFoodAlertPatch.cs |
| `ProlactinAddictionPatch` 等 | **手动** `ApplyIfPossible`（不入主列表） |

### 3. Breastfeed（哺乳 / 育儿）

| 类型 | 文件 |
|------|------|
| `FillTabPatch` | BreastfeedPatch.cs |
| `ITab_Pawn_Feeding_Patch` | BreastfeedPatch.cs |
| `Pawn_MindState_Patch` | BreastfeedPatch.cs |
| `ChildcareUtility_Patch` | BreastfeedPatch.cs |
| `JobDriver_Breastfeed_Patch` | BreastfeedPatch.cs |
| `WorkGiver_Breastfeed_Patch` | BreastfeedPatch.cs |
| `HediffComp_Chargeable_Patch` | BreastfeedPatch.cs |
| `TargetingParameters_Patch` | BreastfeedPatch.cs（仅 `#if v1_5`，1.6 不注册） |

### 4. Compatibility / Cattle / Cum / Nectar / 主实例 RJW 扩展

见 `ModInit.MainHarmonyPatchTypes` 源码分区注释（WorkGiverPatches、HaulAIUtility、CattleConditioning×5、TransferFluids/Gathering/SemenPool/Nectar、SexSuckling/Sex_End/Fertility/Lust/FinalizeInit 等）。完整枚举以代码列表为准。

### 5. 手动 Apply（不入主列表）

| 入口 | 说明 |
|------|------|
| `WorkGiver_Ingest_MilkProductFilter` / `JobDriver_Ingest_MilkProductCheck` | 可选进食过滤 |
| `ProlactinAddictionPatch` / `Thing_GetStatValue_*` / `HealthCardUtility_GetTooltip_*` | ApplyIfPossible |
| `CumpilationIntegration` / `RjwMilkHumanWorkGiverPatch` | ApplyPatches |
| `Patch_SealCum_StopLeaking_MenstruationFluids` / Onahole / VNPE | ApplyIfPossible + Gates |
| `Patch_GetDrawParms` | **有意不做**（勿恢复） |

---

## 二、RJW（独立 Harmony：`com.akaster.rimworld.mod.equalmilking.rjw`）

仅显式 Patch 以下三类（`ApplyPatches` 内 `PatchClassProcessor`），不 PatchAll：

| 类型 | 文件 | 目标 |
|------|------|------|
| `CompAssignableToPawn_Box_Patch` | RJW.cs | MilkAmount / MilkDef |
| `Hediff_BasePregnancy_Patch` | RJW.cs | PostBirth |
| `JobDriver_Sex_OrgasmMilk_Patch` | RJW.cs | Orgasm → 乳池 |

同程序集内其它 RJW 相关 Patch（SexTick 吸奶、Sex_End、生育力、妹汁/虚精池等）由**主列表**应用到主 Harmony。细表见热点补丁登记。

---

## 三、PipeSystem（独立 Harmony：`com.akaster.rimworld.mod.equalmilking.pipe`）

显式三类（勿 PatchAll）：

| 类型 | 目标 |
|------|------|
| `Building_Milking_PlaceMilkThing_Patch` | PlaceMilkThing |
| `ThingWithComps_DrawAt_Patch` | DrawAt |
| `Alert_NoStorage_Patch` | ThingsList |

---

## 四、PostLoadLong Def 扫描（非 Harmony）

减轻 `StaticConstructorOnStartup` / CallAll：`AddComp`、`AnimalExtractCumRecipeInjector`、`ThingDefsDeflate` 挂 `ModInit.BootstrapDeferredDefScans`（OnPostLoadLong）。见 [启动优化-显式Harmony与PostLoadLong](../design/启动优化-显式Harmony与PostLoadLong.md)。
