using RimWorld;
using Verse;

namespace BodyFluid.Latex;

public class StatPart_NanoSuitInsulationCold : StatPart
{
    public override void TransformValue(StatRequest req, ref float val)
    {
        if (req.Thing is not Apparel ap || ap.Wearer == null) return;
        if (!NanoSuitCoveragePolicy.IsDynamicMorphSuit(ap.def)) return;
        Comp_NanoBodysuit nano = ap.TryGetComp<Comp_NanoBodysuit>();
        if (nano == null) return;
        float baseXml = ap.def.GetStatValueAbstract(StatDefOf.Insulation_Cold);
        float factor = baseXml > 0.001f ? val / baseXml : 1f;
        val = NanoSuitCoveragePolicy.GetDynamicInsulation(nano, heat: false) * factor;
    }

    public override string ExplanationPart(StatRequest req) => null;
}

public class StatPart_NanoSuitInsulationHeat : StatPart
{
    public override void TransformValue(StatRequest req, ref float val)
    {
        if (req.Thing is not Apparel ap || ap.Wearer == null) return;
        if (!NanoSuitCoveragePolicy.IsDynamicMorphSuit(ap.def)) return;
        Comp_NanoBodysuit nano = ap.TryGetComp<Comp_NanoBodysuit>();
        if (nano == null) return;
        float baseXml = ap.def.GetStatValueAbstract(StatDefOf.Insulation_Heat);
        float factor = baseXml > 0.001f ? val / baseXml : 1f;
        val = NanoSuitCoveragePolicy.GetDynamicInsulation(nano, heat: true) * factor;
    }

    public override string ExplanationPart(StatRequest req) => null;
}
