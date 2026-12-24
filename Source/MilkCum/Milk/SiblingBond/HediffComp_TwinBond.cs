using RimWorld;
using Verse;

namespace MilkCum.Milk.SiblingBond;

/// <summary>深度共鸣 Hediff 低频 tick：同房分担情绪与痛感。</summary>
public class HediffComp_TwinBond : HediffComp
{
    public override void CompPostTick(ref float severityAdjustment)
    {
        base.CompPostTick(ref severityAdjustment);
        if (!SiblingBondUtility.FeatureEnabled) return;
        Pawn pawn = Pawn;
        if (pawn == null || !pawn.Spawned) return;
        int tick = Find.TickManager.TicksGame;
        if ((tick + pawn.thingIDNumber) % 250 != 0) return;
        if (!SiblingBondUtility.TryGetAdultSiblingPartner(pawn, out Pawn partner)) return;
        if (partner.Map != pawn.Map) return;
        TwinBondUtility.TickEmpathyPainShare(pawn, partner);
        TwinBondUtility.TryNearDeathProtect(pawn);
    }
}

public class HediffCompProperties_TwinBond : HediffCompProperties
{
    public HediffCompProperties_TwinBond() => compClass = typeof(HediffComp_TwinBond);
}