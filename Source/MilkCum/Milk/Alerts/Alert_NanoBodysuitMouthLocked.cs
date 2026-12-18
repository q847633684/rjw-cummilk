using System.Collections.Generic;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;
using RimWorld;
using Verse;

namespace MilkCum.Milk.Alerts;

public class Alert_NanoBodysuitMouthLocked : Alert
{
    readonly List<Pawn> culprits = new();

    public Alert_NanoBodysuitMouthLocked()
    {
        defaultPriority = AlertPriority.High;
    }

    public override string GetLabel() => "MilkCum.NanoMouthLockedAlert".Translate();

    public override TaggedString GetExplanation()
    {
        var sb = new System.Text.StringBuilder("MilkCum.NanoMouthLockedAlertDesc".Translate());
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
            foreach (Pawn pawn in map.mapPawns.FreeColonistsSpawned)
            {
                Comp_NanoBodysuit comp = NanoBodysuitUtility.GetWornComp(pawn);
                if (comp == null || !comp.HoodLocked || !comp.MouthCovered) continue;
                if (pawn.needs?.food == null) continue;
                if (!pawn.needs.food.Starving && pawn.needs.food.CurCategory < HungerCategory.Hungry) continue;
                culprits.Add(pawn);
            }
        }
        return culprits.Count > 0 ? AlertReport.CulpritsAre(culprits) : false;
    }
}
