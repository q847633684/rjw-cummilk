using System.Collections.Generic;
using RimWorld;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Latex;

public class Alert_NanoBodysuitMouthLocked : Alert
{
    readonly List<Pawn> culprits = new();

    public Alert_NanoBodysuitMouthLocked()
    {
        defaultPriority = AlertPriority.High;
    }

    public override string GetLabel() => "BodyFluid.NanoMouthLockedAlert".Translate();

    public override TaggedString GetExplanation()
    {
        var sb = new System.Text.StringBuilder("BodyFluid.NanoMouthLockedAlertDesc".Translate());
        for (int i = 0; i < culprits.Count; i++)
        {
            sb.AppendLine();
            sb.Append("  - ").Append(culprits[i].LabelShort);
        }
        return sb.ToString();
    }

    public override AlertReport GetReport()
    {
        culprits.Clear();
        if (Find.Maps == null) return false;
        for (int m = 0; m < Find.Maps.Count; m++)
        {
            Map map = Find.Maps[m];
            if (map?.mapPawns == null) continue;
            foreach (Pawn pawn in map.mapPawns.FreeColonistsAndPrisonersSpawned)
            {
                if (!BodyFluid.Lactation.BodyPortResolver.IsMouthBlocked(pawn, out _)) continue;
                if (pawn.needs?.food == null) continue;
                if (!pawn.needs.food.Starving && pawn.needs.food.CurCategory < HungerCategory.Hungry) continue;
                culprits.Add(pawn);
            }
        }
        return culprits.Count > 0 ? AlertReport.CulpritsAre(culprits) : false;
    }
}
