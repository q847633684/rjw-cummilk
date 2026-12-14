using System.Linq;
using System;
using Verse;
using rjw;

namespace rjwex;

/// <summary>Small/micro cage slowly shrinks natural penis severity. Ported from rjw-ex.</summary>
public class ChastityCage : HediffWithComps
{
    public override void TickInterval(int delta)
    {
        base.TickInterval(delta);
        if (!pawn.IsHashIntervalTick(60000, delta)) return;

        var apparel = pawn.apparel?.WornApparel;
        if (apparel == null) return;

        bool isSmall = apparel.Any(x => x.def.defName.Contains("ChastityCage") && x.def.defName.Contains("Small"));
        bool isMicro = apparel.Any(x => x.def.defName.Contains("ChastityCage") && x.def.defName.Contains("Micro"));
        if (!isSmall && !isMicro) return;

        Hediff penisHd = GetPenis();
        if (penisHd == null) return;

        if (isMicro && penisHd.Severity > 0.05f)
            penisHd.Severity -= 0.01f;
        else if (isSmall && penisHd.Severity > 0.25f)
            penisHd.Severity -= 0.01f;
    }

    Hediff GetPenis()
    {
        var list = pawn.GetGenitalsList();
        if (list.NullOrEmpty()) return null;
        // OPT-05：避免 ToLower() 分配。
        return list.FirstOrDefault(hed =>
            hed is Hediff_NaturalSexPart && hed.def.defName.IndexOf("penis", StringComparison.OrdinalIgnoreCase) >= 0);
    }
}
