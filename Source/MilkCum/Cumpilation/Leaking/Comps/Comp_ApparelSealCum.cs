using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using Verse;
using Verse.AI;
using RimWorld;
using Verse.Noise;
using RimWorld.QuestGen;
using rjw;
using Cumpilation.Cumflation;
using MilkCum.Milk.Helpers;

namespace Cumpilation.Leaking;

public class Comp_ApparelSealCum : ThingComp
{
    private CompProperties_ApparelSealCum Props => (CompProperties_ApparelSealCum)props;


    public override void Notify_Equipped(Pawn pawn)
    {
        pawn.health.AddHediff(DefOfs.Cumpilation_Sealed, pawn.GetGenitalsPart());
    }
    public override void Notify_Unequipped(Pawn pawn)
    {
        // BUG-03：Cumpilation_Sealed 可能已被提前移除（DevMode/其它机制），判空后再移除，避免 RemoveHediff(null) NRE。
        Hediff sealedHediff = pawn?.health?.hediffSet?.GetFirstHediffOfDef(DefOfs.Cumpilation_Sealed);
        if (sealedHediff != null)
            pawn.health.RemoveHediff(sealedHediff);
    }
}
