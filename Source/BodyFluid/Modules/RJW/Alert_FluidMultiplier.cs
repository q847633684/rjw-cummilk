using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace BodyFluid.RJW;

public class Alert_FluidMultiplier : Alert
{
    public static HashSet<Pawn> Culprits = new();
    public override AlertReport GetReport()
    {
        if (Culprits.Count > 0)
            Culprits.RemoveWhere(p => p == null || p.Destroyed || p.Dead);
        return AlertReport.CulpritsAre(Culprits.ToList());
    }

    public override string GetLabel()
    {
        return "BodyFluid.FluidMultiplierZero".Translate();
    }

    public override TaggedString GetExplanation()
    {
        return "BodyFluid.AlertLactatingButFluidZero".Translate();
    }
}