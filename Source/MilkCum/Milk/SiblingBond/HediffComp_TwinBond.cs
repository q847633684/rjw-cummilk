using RimWorld;
using Verse;

namespace MilkCum.Milk.SiblingBond;

/// <summary>深度共鸣 Hediff 低频 tick：同房分担情绪与痛感。</summary>
public class HediffComp_TwinBond : HediffComp
{
    public override void CompPostTick(ref float severityAdjustment)
    {
        base.CompPostTick(ref severityAdjustment);
    }
}

public class HediffCompProperties_TwinBond : HediffCompProperties
{
    public HediffCompProperties_TwinBond() => compClass = typeof(HediffComp_TwinBond);
}