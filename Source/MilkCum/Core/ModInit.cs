using System;
using System.Reflection;
using HarmonyLib;
using Verse;
using RimWorld;
using MilkCum.CattleConditioning.Harmony;
using MilkCum.Core.Utils;
using MilkCum.Fluids.Cum;
using MilkCum.Fluids.Cum.Common;
using MilkCum.Fluids.Cum.Fluids.Slug;
using MilkCum.Fluids.Cum.Gathering;
using MilkCum.Fluids.Cum.Leaking;
using MilkCum.Fluids.Cum.Leaking.Patch;
using MilkCum.Fluids.Cum.Oscillation;
using MilkCum.Fluids.Cum.Reactions.Patches;
using MilkCum.Fluids.Cum.SemenPool.Patches;
using MilkCum.Fluids.Lactation.Helpers;
using MilkCum.Fluids.Nectar.Harmony;
using MilkCum.Harmony;
using MilkCum.Harmony.Compatibility;
using MilkCum.Integration.Onahole;
using MilkCum.Integration.VNPE;
using MilkCum.RJW;

namespace MilkCum.Core;

[StaticConstructorOnStartup]
public static class ModInit
{
	/// <summary>
	/// 主 Harmony 实例显式 Patch 类型表。新增带 <see cref="HarmonyPatch"/> 的类必须登记到此列表
	///（RJW/Pipe 独立实例与 ApplyIfPossible/Gates 可选补丁除外）。禁止对本 DLL 再 GetTypes 全扫 / PatchAll。
	/// 分类见 记忆库/docs/HarmonyPatch主题清单.md。
	/// </summary>
	static readonly Type[] MainHarmonyPatchTypes =
	{
		// Event / Def 生成
		typeof(Game_Patch),
		typeof(DefGenerator_Patch),

		// 挤奶 / 双池 / Comp 替换
		typeof(CompMilkable_Patch),
		typeof(CompProperties_Milkable_Patch),
		typeof(ThingWithComps_Patch),
		typeof(Hediff_Pregnant_Patch),
		typeof(Need_Food_Patch),
		typeof(HediffSet_Remove_Patch),
		typeof(HediffComp_SexPart_CompTipStringExtra_Patch),
		typeof(HediffWithComps_TipStringExtra_BreastPoolAppend_Patch),
		typeof(Bill_Production_Notify_IterationCompleted_Patch),
		typeof(ResourceCounter_TotalHumanBabyEdibleNutrition_Postfix),
		typeof(Alert_NoBabyFoodCaravan_GetReport_Postfix),

		// 哺乳 / 育儿
		typeof(FillTabPatch),
		typeof(ITab_Pawn_Feeding_Patch),
		typeof(Pawn_MindState_Patch),
		typeof(ChildcareUtility_Patch),
		typeof(JobDriver_Breastfeed_Patch),
		typeof(WorkGiver_Breastfeed_Patch),
		typeof(HediffComp_Chargeable_Patch),

		// Compatibility / Fixes
		typeof(WorkGiverPatches),
		typeof(HaulAIUtility_Patch),
		typeof(StatWorker_ShouldShowFor_Patch),
		typeof(Patch_PostIngested_PartnerAteMyProduct),

		// CattleConditioning
		typeof(Patch_ThoughtUtility_MC_DisableAtHediffStage),
		typeof(Patch_ThingComp_PostIngested_MC_HumanMilkIdeoHistory),
		typeof(Patch_StatPart_FertilityByHediffs_MC),
		typeof(Patch_Pawn_NeedsTracker_ShouldHaveNeed_MC),
		typeof(Patch_NeedFood_MC_CattleRoleHunger),

		// Cum / Gathering / Oscillation / Slug / SemenPool / Reactions
		typeof(Patch_TransferFluids_Dispatch),
		typeof(Patch_AllowedStuffsFor_noCumRuins),
		typeof(Patch_SatisfyPersonal_FillFluidGatherers),
		typeof(Patch_JobDriverCleaning_TrySpawnItem),
		typeof(Patch_CasualSexHelper_FindNearbyBucketToMasturbate),
		typeof(Patch_OnOrgasm_SpawnHediffs_And_ChangeSeverityOfHediffs),
		typeof(Patch_OnDeath_TriggerSlugExplosions),
		typeof(Patch_TransferFluids_VirtualSemenLedgerBegin),
		typeof(Patch_TransferFluids_VirtualSemenLedgerCleanup),
		typeof(Patch_IngestFluids_VirtualSemenPool),
		typeof(Patch_HediffComp_SexPart_GetFluidAmount_VirtualSemenGate),
		typeof(Patch_ITab_Pawn_Health_DrawVirtualSemenPool),
		typeof(Patch_IngestMeal_UpdateRecordAndGiveThoughts),

		// Nectar（妹汁）
		typeof(Patch_JobDriver_Sex_SexTick_Nectar),
		typeof(Patch_JobDriver_Sex_Orgasm_Nectar),
		typeof(Patch_GetFluidAmount_NectarScale),
		typeof(Patch_GetPartFilthAmount_NectarScale),
		typeof(Patch_HediffComp_SexPart_Tip_Nectar),

		// RJW 相关但挂主实例（RJW 独立实例仅 Apply 其 3 类，见 MilkCum.RJW.ApplyPatches）
		typeof(Patch_JobDriver_Sex_SexTick_SexSuckling),
		typeof(Patch_JobDriver_Sex_Orgasm_SexSuckling),
		typeof(JobDriver_Sex_End_Patch),
		typeof(PawnCapacityWorker_Fertility_Lactating_Patch),
		typeof(ChildcareHelper_SuckleFromLactatingPawn_Patch),
		typeof(ChildcareHelper_Breastfeed_Patch),
		typeof(Game_FinalizeInit_Patch),
	};

	static ModInit()
	{
		if (MilkCumSafeBoot.Enabled)
			return;

		// Def XML / LactatingPatch 在 CallAll 前已改 comps；必须立刻钉 hediffClass/Job，
		// 不能等 OnPostLoadLong——否则 Quickstart 进图时会造出「原版 Lactating + Equally Comp」错配。
		CompProperties_Milkable_Patch.ForceAllMilkablePropsToEqualComp();
		ApplyDefClassSwapsEarly();

		LongEventHandler.QueueLongEvent(() => { EventHelper.TriggerPostLoadLong(); }, "MilkCum_LongEvent", false, null);

		EventHelper.OnPostLoadLong += MilkCumMod.Settings.UpdateMilkCumSettings;
		EventHelper.OnPostNewGame += MilkCumMod.Settings.UpdateMilkCumSettings;
		EventHelper.OnPostLoadGame += MilkCumMod.Settings.UpdateMilkCumSettings;
		EventHelper.OnSettingsChanged += GeneHelper.ReloadImpliedGenes;
		EventHelper.OnSettingsChanged += DirtyAllBreastPoolEntryCaches;
		EventHelper.OnPostLoadLong += Init;
		EventHelper.OnPostLoadLong += BootstrapDeferredDefScans;

		HarmonyLib.Harmony harmony = MilkCumMod.Harmony;

		for (int i = 0; i < MainHarmonyPatchTypes.Length; i++)
		{
			Type type = MainHarmonyPatchTypes[i];
			try
			{
				new PatchClassProcessor(harmony, type).Patch();
			}
			catch (AmbiguousMatchException)
			{
				Log.Warning($"[MilkCum] Type {type.FullName} has multiple [HarmonyPatch] attributes; PatchClassProcessor does not support that. Skipping.");
			}
			catch (Exception ex)
			{
				Log.Error($"[MilkCum] Patch failed for {type.FullName}: {ex.Message}");
			}
		}

		// 可选 / 反射探测补丁（不入主列表）
		WorkGiver_Ingest_MilkProductFilter.ApplyOptionalPatches(MilkCumMod.Harmony);
		JobDriver_Ingest_MilkProductCheck.ApplyOptionalPatches(MilkCumMod.Harmony);
		ProlactinAddictionPatch.ApplyIfPossible(MilkCumMod.Harmony);
		Thing_GetStatValue_PartialMilkNutrition_Patch.ApplyIfPossible(MilkCumMod.Harmony);
		HealthCardUtility_GetTooltip_BreastPool_Patch.ApplyIfPossible(MilkCumMod.Harmony);
		CumpilationIntegration.ApplyPatches(MilkCumMod.Harmony);
		RjwMilkHumanWorkGiverPatch.ApplyPatches(MilkCumMod.Harmony);
		Patch_SealCum_StopLeaking_MenstruationFluids.ApplyIfPossible(MilkCumMod.Harmony);
		OnaholeMilkingCompat.ApplyIfPossible(MilkCumMod.Harmony);
		VnpeNutrientPasteCompat.ApplyIfPossible(MilkCumMod.Harmony);
	}

	/// <summary>
	/// AllDefs 扫描类启动工作：从 StaticConstructorOnStartup 挪到 PostLoadLong，减轻 CallAll。
	/// Job/菜单依赖这些列表时通常已过 PostLoadLong，幂等可重复调用。
	/// </summary>
	static void BootstrapDeferredDefScans()
	{
		AddComp.AddLeakCumComp();
		AnimalExtractCumRecipeInjector.Inject();
		ThingDefsDeflate.Refresh();
	}

	/// <summary>改拓扑设置后脏化全图乳池条目缓存，触发键迁移（ADR-007）。</summary>
	static void DirtyAllBreastPoolEntryCaches()
	{
		if (Current.ProgramState != ProgramState.Playing || Find.Maps == null)
			return;
		for (int m = 0; m < Find.Maps.Count; m++)
		{
			Map map = Find.Maps[m];
			if (map?.mapPawns?.AllPawnsSpawned == null) continue;
			var pawns = map.mapPawns.AllPawnsSpawned;
			for (int i = 0; i < pawns.Count; i++)
				pawns[i]?.CompEquallyMilkable()?.SetEntriesCacheDirty();
		}
	}

	public static void Init()
	{
		ApplyDefClassSwapsEarly();

		if (DefDatabase<ThingDef>.GetNamedSilentFail("VCE_Cheese") is ThingDef cheese
			&& DefDatabase<ThingDef>.GetNamedSilentFail("VCE_HumanMilkCheese") is ThingDef humanMilkCheese)
		{
			humanMilkCheese.label = Lang.Join(Lang.Human, Lang.Milk, cheese.label);
			humanMilkCheese.description = cheese.description;
		}
	}

	/// <summary>
	/// 与 <c>Patches/LactatingPatch.xml</c>（已替换 Lactating 的 Comp）必须同帧就绪。
	/// CallAll 时立刻执行，避免地图生成早于 PostLoadLong。
	/// </summary>
	static void ApplyDefClassSwapsEarly()
	{
		if (JobDefOf.Milk != null)
			JobDefOf.Milk.driverClass = typeof(JobDriver_MilkCumMilk);
		WorkGiverDef milkWg = DefDatabase<WorkGiverDef>.GetNamedSilentFail("Milk");
		if (milkWg != null)
			milkWg.giverClass = typeof(WorkGiver_MilkCumMilk);
		if (MilkCumDefOf.EM_MilkEntity != null)
			MilkCumDefOf.EM_MilkEntity.giverClass = typeof(WorkGiver_MilkCumMilkEntity);
		if (HediffDefOf.Lactating != null)
			HediffDefOf.Lactating.hediffClass = typeof(HediffWithComps_MilkCumLactating);
		if (MilkCumDefOf.EM_Prolactin_Tolerance != null)
			MilkCumDefOf.EM_Prolactin_Tolerance.hediffClass = typeof(Hediff_ProlactinTolerance);
		if (MilkCumDefOf.EM_LactatingGain != null)
			MilkCumDefOf.EM_LactatingGain.hediffClass = typeof(Hediff_LactatingGain);
	}
}
