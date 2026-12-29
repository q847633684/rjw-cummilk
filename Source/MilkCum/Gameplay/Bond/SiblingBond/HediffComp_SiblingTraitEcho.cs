using RimWorld;
using Verse;

namespace MilkCum.Milk.SiblingBond;

public class HediffComp_SiblingTraitEcho : HediffComp
{
    public int donorId = -1;

    public override void CompExposeData()
    {
        base.CompExposeData();
        Scribe_Values.Look(ref donorId, "donorId", -1);
    }
}

public class HediffCompProperties_SiblingTraitEcho : HediffCompProperties
{
    public HediffCompProperties_SiblingTraitEcho() => compClass = typeof(HediffComp_SiblingTraitEcho);
}