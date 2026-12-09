using System.Collections.Generic;
using Cumpilation.Cumflation;
using Cumpilation.Gathering;
using Cumpilation.Leaking;
using HarmonyLib;
using MilkCum.Milk.Comps;
using RimWorld;
using rjw;
using Verse;
using Verse.AI;

namespace MilkCum.Milk.HarmonyPatches;

/// <summary>
/// 本 Mod 已合并 Cumpilation：为精液物品打产主(producer)，食用规则与奶制品一致。
/// 桶可关联床：仅床主可用空桶；共享卧室=混合精液。归属过滤在 JobGiver_Deflate.TryFindBucketFor。
/// </summary>
public static class CumpilationIntegration
{
	internal static Pawn CumProducerForNextSpawn;

	public static void ApplyPatches(Harmony harmony)
	{
		// SpawnCum 为 private，仍用 AccessTools；同程序集公开方法可直接 typeof。
		var spawnCumExtract = AccessTools.Method(typeof(Recipe_ExtractCum), "SpawnCum");
		if (spawnCumExtract != null)
		{
			harmony.Patch(spawnCumExtract,
				prefix: new HarmonyMethod(typeof(CumpilationIntegration), nameof(ExtractCum_SpawnCum_Prefix)),
				postfix: new HarmonyMethod(typeof(CumpilationIntegration), nameof(ExtractCum_SpawnCum_Postfix)));
		}

		var spawnCumBucket = AccessTools.Method(typeof(JobDriver_DeflateBucket), "SpawnCum");
		if (spawnCumBucket != null)
		{
			harmony.Patch(spawnCumBucket,
				prefix: new HarmonyMethod(typeof(CumpilationIntegration), nameof(DeflateBucket_SpawnCum_Prefix)),
				postfix: new HarmonyMethod(typeof(CumpilationIntegration), nameof(DeflateBucket_SpawnCum_Postfix)));
		}

		var makeThing = AccessTools.Method(typeof(ThingMaker), nameof(ThingMaker.MakeThing), new[] { typeof(ThingDef), typeof(ThingDef) });
		if (makeThing != null)
			harmony.Patch(makeThing, postfix: new HarmonyMethod(typeof(CumpilationIntegration), nameof(ThingMaker_MakeThing_Postfix)));
		else
			Log.Warning("[MilkCum] ThingMaker.MakeThing(ThingDef, ThingDef) not found; cum producer tags skipped.");

		harmony.Patch(
			AccessTools.Method(typeof(GatheringUtility), nameof(GatheringUtility.HandleFluidGatherer)),
			prefix: new HarmonyMethod(typeof(CumpilationIntegration), nameof(Gathering_HandleFluidGatherer_Prefix)),
			postfix: new HarmonyMethod(typeof(CumpilationIntegration), nameof(Gathering_HandleFluidGatherer_Postfix)));
	}

	/// <summary>集液：共享房清空产主；有床主则记床主；否则记性交方。</summary>
	static void Gathering_HandleFluidGatherer_Prefix(Building gatherer, SexProps props, int numberOfBuildings)
	{
		var link = gatherer?.TryGetComp<CompCumBucketLink>();
		Pawn fromProps = props?.pawn;
		if (link != null && link.IsSharedRoom)
			CumProducerForNextSpawn = null;
		else if (link != null && link.Owner != null)
			CumProducerForNextSpawn = link.Owner;
		else
			CumProducerForNextSpawn = fromProps;
	}

	static void Gathering_HandleFluidGatherer_Postfix()
	{
		CumProducerForNextSpawn = null;
	}

	static void ExtractCum_SpawnCum_Prefix(Pawn pawn)
	{
		CumProducerForNextSpawn = pawn;
	}

	static void ExtractCum_SpawnCum_Postfix()
	{
		CumProducerForNextSpawn = null;
	}

	static void DeflateBucket_SpawnCum_Prefix(JobDriver_DeflateBucket __instance, SexFluidDef fluid)
	{
		Thing bucket = __instance.job?.GetTarget(TargetIndex.A).Thing;
		Pawn pawn = __instance.pawn;
		var link = bucket?.TryGetComp<CompCumBucketLink>();
		if (link != null && pawn != null)
		{
			link.NotifyPawnUsed(pawn);
			if (link.Owner != null)
			{
				CumProducerForNextSpawn = link.Owner;
				return;
			}
			if (link.IsMixed)
			{
				CumProducerForNextSpawn = null;
				return;
			}
		}
		CumProducerForNextSpawn = GetProducerFromBucketDeflate(__instance, fluid);
	}

	static void DeflateBucket_SpawnCum_Postfix()
	{
		CumProducerForNextSpawn = null;
	}

	static Pawn GetProducerFromBucketDeflate(JobDriver_DeflateClean driver, SexFluidDef fluid)
	{
		if (driver == null || fluid == null)
			return null;
		var sources = driver.cumflationHediff?.TryGetComp<HediffComp_SourceStorage>()?.sources;
		if (sources == null || sources.Count == 0)
			return null;

		var withThisFluid = new List<(Pawn p, float w)>();
		foreach (FluidSource s in sources)
		{
			if (s == null || s.fluid == null || !ReferenceEquals(s.fluid, fluid))
				continue;
			if (s.pawn != null)
				withThisFluid.Add((s.pawn, s.amount));
		}
		if (withThisFluid.Count == 0)
			return null;
		if (withThisFluid.Count == 1)
			return withThisFluid[0].p;
		return withThisFluid.RandomElementByWeight(x => x.w).p;
	}

	static void ThingMaker_MakeThing_Postfix(Thing __result)
	{
		if (__result == null || CumProducerForNextSpawn == null) return;
		var show = __result.TryGetComp<CompShowProducer>();
		if (show != null)
			show.producer = CumProducerForNextSpawn;
	}
}
