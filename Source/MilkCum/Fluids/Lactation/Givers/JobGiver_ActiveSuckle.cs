using System.Collections.Generic;
using MilkCum.Core;
using MilkCum.Fluids.Lactation.Hediffs;
using MilkCum.Fluids.Lactation.Helpers;
using RimWorld;
using Verse;
using Verse.AI;

namespace MilkCum.Fluids.Lactation.Givers;

/// <summary>
/// 主动吸奶：饥饿时寻找允许的乳源。
/// 安抚 Need 找奶改由 <see cref="JobGiver_SeekBoobfeed"/>（默认关，见 记忆库/design/SeekBoobfeed精简找奶.md）。
/// </summary>
public class JobGiver_ActiveSuckle : JobGiver_GetFood
{
    private readonly List<Pawn> tmpPawns = new();
    public override float GetPriority(Pawn pawn)
    {
        if (pawn == null || !pawn.IsColonyPawn()) { return 0f; }
        if (pawn.IsHungryOrLowEnergy() && !FoodUtility.ShouldBeFedBySomeone(pawn)) { return 9.8f; }
        return 0f;
    }
    protected override Job TryGiveJob(Pawn pawn)
    {
		if (pawn?.Map == null || pawn.GetDefaultMilkSetting() == null) { return null; }
        bool hungry = pawn.IsHungryOrLowEnergy() && !FoodUtility.ShouldBeFedBySomeone(pawn);
        if (!pawn.IsColonyPawn() || !hungry || !pawn.CanReserve(pawn, 1, -1, null, false)) { return null; }
        if (MilkCumDefOf.EM_ActiveSuckle == null) { return null; }
        tmpPawns.Clear();
        foreach (Pawn colonyPawn in pawn.Map.AllColonyPawns())
        {
            if (colonyPawn == null || colonyPawn == pawn)
                continue;
            if (!colonyPawn.AllowedToAutoBreastFeed(pawn))
                continue;
            if (colonyPawn.LactatingHediffComp() is HediffComp_EqualMilkingLactating lactatingHediff)
            {
                if (lactatingHediff.CanActivate
                    && colonyPawn.CanCasuallyInteractNow(false, true)
                    && pawn.DistanceTo(colonyPawn) <= 30f
                    && pawn.CanReserveAndReach(colonyPawn, PathEndMode.OnCell, Danger.Deadly))
                {
                    tmpPawns.Add(colonyPawn);
                }
            }
        }
        if (tmpPawns.Count > 0)
        {
            tmpPawns.SortBy(x => x.PositionHeld.DistanceToSquared(pawn.PositionHeld));
            return JobMaker.MakeJob(MilkCumDefOf.EM_ActiveSuckle, tmpPawns[0]);
        }
        return null;
    }
}
