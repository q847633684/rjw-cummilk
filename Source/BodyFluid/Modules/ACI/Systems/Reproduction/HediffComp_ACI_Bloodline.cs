using Verse;

namespace BodyFluid.ACI.Systems.Reproduction;

public class HediffCompProperties_ACI_Bloodline : HediffCompProperties
{
    public HediffCompProperties_ACI_Bloodline()
    {
        compClass = typeof(HediffComp_ACI_Bloodline);
    }
}

public class HediffComp_ACI_Bloodline : HediffComp
{
    public GeneDef? inheritedBloodlineGene;

    public override void CompExposeData()
    {
        base.CompExposeData();
        Scribe_Defs.Look(ref inheritedBloodlineGene, "inheritedBloodlineGene");
    }
}
