using Verse;

namespace MilkCum.Milk.Comps;

public class CompProperties_ApparelLactationStim : CompProperties
{
    public float flowMult = 1.05f;
    public float letdownMult = 1.08f;

    public CompProperties_ApparelLactationStim() => compClass = typeof(Comp_ApparelLactationStim);
}

/// <summary>刺激内衣：略抬流速与喷乳，不自动抽池。</summary>
public class Comp_ApparelLactationStim : ThingComp
{
    CompProperties_ApparelLactationStim Props => (CompProperties_ApparelLactationStim)props;
    public float FlowMult => Props.flowMult;
    public float LetdownMult => Props.letdownMult;
}