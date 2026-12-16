using Verse;

namespace MilkCum.Milk.Comps;

public class CompProperties_ApparelLatexThickness : CompProperties
{
    public float insulationHeat = 0.12f;

    public CompProperties_ApparelLatexThickness() => compClass = typeof(Comp_ApparelLatexThickness);
}

/// <summary>乳胶厚度：只体现闷热与灵活性，无额外机制。</summary>
public class Comp_ApparelLatexThickness : ThingComp
{
    CompProperties_ApparelLatexThickness Props => (CompProperties_ApparelLatexThickness)props;

    public override string CompInspectStringExtra()
    {
        float heat = Props.insulationHeat;
        if (heat > 0.2f) return "MilkCum.LatexThick".Translate();
        if (heat > 0.1f) return "MilkCum.LatexMedium".Translate();
        return "MilkCum.LatexThin".Translate();
    }
}