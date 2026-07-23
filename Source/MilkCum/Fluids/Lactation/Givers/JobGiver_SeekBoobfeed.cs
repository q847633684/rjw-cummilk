using System.Collections.Generic;
using MilkCum.Core;
using MilkCum.Core.Settings;
using MilkCum.CattleConditioning.Needs;
using MilkCum.Fluids.Lactation.Helpers;
using RimWorld;
using Verse;
using Verse.AI;

namespace MilkCum.Fluids.Lactation.Givers;

/// <summary>
/// 本 mod 自研精简「找乳源」JobGiver（非 HC 移植；禁止依赖 Doop.HumanCattle）。
/// 默认关：<see cref="MilkCumSettings.seekBoobfeedEnabled"/>。
/// 触发：畜化安抚 Need（NursingComfort）偏低；挂现有权限后发 <see cref="MilkCumDefOf.MC_SeekBoobfeed"/>（同 ActiveSuckle 结算）。
/// 见 记忆库/design/SeekBoobfeed精简找奶.md
/// </summary>
public class JobGiver_SeekBoobfeed : ThinkNode_JobGiver
{
	private const float SeekRangeCells = 45f;
	private readonly List<Pawn> tmpPawns = new();

	public override float GetPriority(Pawn pawn)
	{
		if (!MilkCumSettings.seekBoobfeedEnabled || pawn?.Map == null || !pawn.IsColonyPawn())
			return 0f;
		if (NeedsNursingComfortSeek(pawn))
			return 9.6f;
		return 0f;
	}

	protected override Job TryGiveJob(Pawn pawn)
	{
		if (!MilkCumSettings.seekBoobfeedEnabled || pawn?.Map == null)
			return null;
		if (pawn.GetDefaultMilkSetting() == null)
			return null;
		if (!pawn.IsColonyPawn() || !NeedsNursingComfortSeek(pawn))
			return null;
		if (!pawn.CanReserve(pawn, 1, -1, null, false))
			return null;

		JobDef jobDef = MilkCumDefOf.MC_SeekBoobfeed ?? MilkCumDefOf.EM_ActiveSuckle;
		if (jobDef == null)
			return null;

		tmpPawns.Clear();
		foreach (Pawn colonyPawn in pawn.Map.AllColonyPawns())
		{
			if (colonyPawn == null || colonyPawn == pawn)
				continue;
			if (!colonyPawn.AllowedToAutoBreastFeed(pawn))
				continue;
			var lactatingHediff = colonyPawn.LactatingHediffComp();
			if (lactatingHediff == null || !lactatingHediff.CanActivate)
				continue;
			if (!colonyPawn.CanCasuallyInteractNow(false, true))
				continue;
			if (pawn.DistanceTo(colonyPawn) > SeekRangeCells)
				continue;
			if (!pawn.CanReserveAndReach(colonyPawn, PathEndMode.OnCell, Danger.Deadly))
				continue;
			tmpPawns.Add(colonyPawn);
		}

		if (tmpPawns.Count == 0)
			return null;

		tmpPawns.SortBy(x => x.PositionHeld.DistanceToSquared(pawn.PositionHeld));
		return JobMaker.MakeJob(jobDef, tmpPawns[0]);
	}

	/// <summary>畜化总闸 + NursingComfort 条过低（与 ActiveSuckle 原安抚分支同阈值；现仅本 Giver 在总闸开启时跑）。</summary>
	internal static bool NeedsNursingComfortSeek(Pawn pawn)
	{
		if (!MilkCumSettings.cattleConditioningSystemEnabled || MilkCumDefOf.MC_Need_NursingComfort == null)
			return false;
		Need need = pawn?.needs?.TryGetNeed(MilkCumDefOf.MC_Need_NursingComfort);
		return need != null && need.CurLevelPercentage < Need_MC_NursingComfort.OneDayThresholdPity;
	}
}
