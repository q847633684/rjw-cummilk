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
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace Cumpilation.Leaking;

public class CompProperties_ApparelSealCum : CompProperties
{
    public CompProperties_ApparelSealCum()
    {
        compClass = typeof(Comp_ApparelSealCum);
    }
}

public class Comp_ApparelSealCum : ThingComp
{
    private CompProperties_ApparelSealCum Props => (CompProperties_ApparelSealCum)props;


    public override void Notify_Equipped(Pawn pawn)
    {
        BodyPartRecord part = TryGetVaginaBodyPart(pawn);
        if (part == null) return;
        pawn.GetAnatomyComp()?.BreakHymen(fromSex: false);
        if (pawn.health.hediffSet.GetFirstHediffOfDef(DefOfs.Cumpilation_Sealed) != null) return;
        pawn.health.AddHediff(DefOfs.Cumpilation_Sealed, part);
    }

    static BodyPartRecord TryGetVaginaBodyPart(Pawn pawn)
    {
        if (pawn == null) return null;
        foreach (Hediff h in Genital_Helper.get_AllPartsHediffList(pawn))
        {
            if (Genital_Helper.is_vagina(h) && h.Part != null)
                return h.Part;
        }
        return null;
    }
    public override void Notify_Unequipped(Pawn pawn)
    {
        // BUG-03：Cumpilation_Sealed 可能已被提前移除（DevMode/其它机制），判空后再移除，避免 RemoveHediff(null) NRE。
        Hediff sealedHediff = pawn?.health?.hediffSet?.GetFirstHediffOfDef(DefOfs.Cumpilation_Sealed);
        if (sealedHediff != null)
            pawn.health.RemoveHediff(sealedHediff);
    }
}
