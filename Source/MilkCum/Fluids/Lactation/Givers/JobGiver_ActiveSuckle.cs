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
/// 主动吸奶：饥饿或（畜化开启时）哺乳安抚条过低时寻找乳源。
/// </summary>
public class JobGiver_ActiveSuckle : JobGiver_GetFood
{
    private readonly List<Pawn> tmpPawns = new();
    public override float GetPriority(Pawn pawn)
    {
        if (!pawn.IsColonyPawn()) { return 0f; }
        if (pawn.IsHungryOrLowEnergy() && !FoodUtility.ShouldBeFedBySomeone(pawn)) { return 9.8f; }
        if (NeedsNursingComfortSuckle(pawn)) { return 9.5f; }
        return 0f;
    }
    protected override Job TryGiveJob(Pawn pawn)
    {
		if (pawn.GetDefaultMilkSetting() == null) { return null; }
        bool hungry = pawn.IsHungryOrLowEnergy() && !FoodUtility.ShouldBeFedBySomeone(pawn);
        bool nursing = NeedsNursingComfortSuckle(pawn);
        if (!pawn.IsColonyPawn() || (!hungry && !nursing) || !pawn.CanReserve(pawn, 1, -1, null, false)) { return null; }
        tmpPawns.Clear();
        foreach (Pawn colonyPawn in pawn.Map.AllColonyPawns())
        {
            if (!colonyPawn.AllowedToAutoBreastFeed(pawn))
            {
                continue;
            }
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
        if (tmpPawns.Count > 0 && MilkCumDefOf.EM_ActiveSuckle != null)
        {
            tmpPawns.SortBy(x => x.PositionHeld.DistanceToSquared(pawn.PositionHeld));
            return JobMaker.MakeJob(MilkCumDefOf.EM_ActiveSuckle, tmpPawns[0]);
        }
        return null;
    }

    private static bool NeedsNursingComfortSuckle(Pawn pawn)
    {
        if (!MilkCumSettings.cattleConditioningSystemEnabled || MilkCumDefOf.MC_Need_NursingComfort == null)
            return false;
        Need need = pawn.needs?.TryGetNeed(MilkCumDefOf.MC_Need_NursingComfort);
        return need != null && need.CurLevelPercentage < Need_MC_NursingComfort.OneDayThresholdPity;
    }
}
