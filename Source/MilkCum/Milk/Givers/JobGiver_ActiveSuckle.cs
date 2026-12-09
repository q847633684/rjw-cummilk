using System.Collections.Generic;
using MilkCum.Core;
using MilkCum.Milk.Helpers;
using RimWorld;
using Verse;
using Verse.AI;

namespace MilkCum.Milk.Givers;
/// <summary>
/// Allow non-humanlike to breastfeed
/// </summary>
public class JobGiver_ActiveSuckle : JobGiver_GetFood
{
    private readonly List<Pawn> tmpPawns = new();
    public override float GetPriority(Pawn pawn)
    {
        if (!pawn.IsColonyPawn()) { return 0f; }
        if (pawn.IsHungryOrLowEnergy() && !FoodUtility.ShouldBeFedBySomeone(pawn)) { return 9.8f; }
        return 0f;
    }
    protected override Job TryGiveJob(Pawn pawn)
    {
		if (pawn.GetDefaultMilkSetting() == null) { return null; }
        if (pawn.Map == null) return null;
        if (!pawn.IsColonyPawn() || !pawn.IsHungryOrLowEnergy() || !pawn.CanReserve(pawn, 1, -1, null, false)) { return null; }
        tmpPawns.Clear();
        foreach (Pawn colonyPawn in pawn.Map.AllColonyPawns())
        {
            if (!colonyPawn.AllowedToAutoBreastFeed(pawn))
                continue;
            if (colonyPawn.LactatingHediffComp() is not HediffComp_EqualMilkingLactating lactatingHediff)
                continue;
            // CanActivate 跟 Charge；再卡一层池水位，避免刚挤空仍反复派主动吸奶
            if (!lactatingHediff.CanActivate) continue;
            if ((colonyPawn.CompEquallyMilkable()?.Fullness ?? 0f) < 0.01f) continue;
            if (!colonyPawn.CanCasuallyInteractNow(false, true)
                || pawn.DistanceTo(colonyPawn) > 30f
                || !pawn.CanReserveAndReach(colonyPawn, PathEndMode.OnCell, Danger.Deadly))
                continue;
            tmpPawns.Add(colonyPawn);
        }
        if (tmpPawns.Count > 0 && EMDefOf.EM_ActiveSuckle != null)
        {
            tmpPawns.SortBy(x => x.PositionHeld.DistanceToSquared(pawn.PositionHeld));
            return JobMaker.MakeJob(EMDefOf.EM_ActiveSuckle, tmpPawns[0]);
        }
        return null;
    }
}
