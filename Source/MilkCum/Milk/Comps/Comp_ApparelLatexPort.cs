using Verse;

namespace MilkCum.Milk.Comps;

public class CompProperties_ApparelLatexPort : CompProperties
{
    public bool chestPort;
    public bool crotchPort;

    public CompProperties_ApparelLatexPort() => compClass = typeof(Comp_ApparelLatexPort);
}

/// <summary>乳胶开口：胸/裆可接便携泵或管路（不自动抽池）。</summary>
public class Comp_ApparelLatexPort : ThingComp
{
    CompProperties_ApparelLatexPort Props => (CompProperties_ApparelLatexPort)props;
    public bool ChestPort => Props.chestPort;
    public bool CrotchPort => Props.crotchPort;

    public override string CompInspectStringExtra()
    {
        if (Props.chestPort && Props.crotchPort)
            return "MilkCum.LatexPortChestCrotch".Translate();
        if (Props.chestPort) return "MilkCum.LatexPortChest".Translate();
        if (Props.crotchPort) return "MilkCum.LatexPortCrotch".Translate();
        return null;
    }
}