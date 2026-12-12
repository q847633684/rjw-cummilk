using Verse;

namespace MilkCum.ACI.Systems.Reproduction;

public class HediffComp_ACI_Bloodline : HediffComp
{
    public GeneDef? inheritedBloodlineGene;

    public override void CompExposeData()
    {
        base.CompExposeData();
        Scribe_Defs.Look(ref inheritedBloodlineGene, "inheritedBloodlineGene");
    }
}
