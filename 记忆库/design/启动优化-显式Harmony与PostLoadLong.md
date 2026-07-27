# 启动优化：显式 Harmony 列表与 PostLoadLong Def 扫描

- **标签**：#性能 #启动 #Harmony #PostLoadLong
- **日期**：2026-07-24

## 结论

1. **P1-A**：主 Harmony（`MilkCumMod.Harmony`）改为 `ModInit.MainHarmonyPatchTypes` **显式类型列表**（当前 **54** 类），禁止对本 DLL `GetTypes` 全扫 / `PatchAll`。新增带 `[HarmonyPatch]` 的类必须登记到该列表（注释已标明）。
2. **分类**：
   - **主列表**：本模核心 + Cum/Nectar/Cattle + 挂主实例的 RJW 扩展补丁。
   - **RJW 独立实例**：仍仅 `CompAssignableToPawn_Box_Patch` / `Hediff_BasePregnancy_Patch` / `JobDriver_Sex_OrgasmMilk_Patch`。
   - **Pipe 独立实例**：仍仅 PlaceMilkThing / DrawAt / Alert_NoStorage。
   - **optional**：`ApplyIfPossible` / Gates / Cumpilation / RjwMilkHuman 等，不入主列表。
3. **P1-B**：下列原 `StaticConstructorOnStartup` 扫描挪到 `EventHelper.OnPostLoadLong`（`ModInit.BootstrapDeferredDefScans`），幂等：
   - `AddComp.AddLeakCumComp`
   - `AnimalExtractCumRecipeInjector.Inject`
   - `ThingDefsDeflate.Refresh`
4. **顺带**：为 `Pawn_MindState_Patch` 补上类级 `[HarmonyPatch(typeof(Pawn_MindState))]`（此前仅有方法级特性，全扫也匹配不到类型，实际未生效）。

## 不做（本批）

ThoughtInjector、GetDrawParms 恢复、MakeThing/DrawAt、大改计时架构。

## 相关

- 代码：`Source/MilkCum/Core/ModInit.cs`
- 文档：[HarmonyPatch主题清单](../docs/HarmonyPatch主题清单.md)、[启动期Milkable扫描收窄](启动期Milkable扫描收窄.md)
