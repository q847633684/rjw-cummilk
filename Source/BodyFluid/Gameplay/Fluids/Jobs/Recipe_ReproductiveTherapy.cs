using System.Collections.Generic;
using RimWorld;
using rjw;
using UnityEngine;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;

namespace BodyFluid.Fluids;

/// <summary>
/// 4.6 可逆输精管复通手术（同时兼容原版 Biotech Vasectomy Hediff 与本模组 Comp_PawnAnatomy 输精管结扎标记）。
/// 严格遵循 AdultSurgeryAge（零未成年人）与 XML DefModExtension_SurgeryAccess。
/// </summary>
public class Recipe_ReproductiveVasectomyReversal : Recipe_Surgery
{
    public override bool AvailableOnNow(Thing thing, BodyPartRecord part = null)
    {
        if (thing is not Pawn pawn || pawn.Dead || !pawn.RaceProps.Humanlike) return false;
        if (AdultSurgeryAge.TooYoung(pawn)) return false;

        bool hasAnatomyVas = GenitalStateSync.IsVasectomized(pawn);
        HediffDef vanillaVas = DefDatabase<HediffDef>.GetNamedSilentFail("Vasectomy");
        bool hasVanillaVas = vanillaVas != null && pawn.health?.hediffSet?.HasHediff(vanillaVas) == true;
        if (!hasAnatomyVas && !hasVanillaVas) return false;
        return base.AvailableOnNow(thing, part);
    }

    public override void ApplyOnPawn(Pawn pawn, BodyPartRecord part, Pawn billDoer, List<Thing> ingredients, Bill bill)
    {
        if (pawn == null || billDoer == null || AdultSurgeryAge.TooYoung(pawn)) return;

        Comp_PawnAnatomy anatomy = pawn.GetAnatomyComp();
        if (anatomy != null)
        {
            anatomy.SyncFromRjwParts();
            anatomy.SetAllVasectomized(false);
            anatomy.RelieveGlandCongestion(grantReliefEvenIfMild: false);
        }

        HediffDef vanillaVas = DefDatabase<HediffDef>.GetNamedSilentFail("Vasectomy");
        if (vanillaVas != null && pawn.health?.hediffSet != null)
        {
            Hediff h = pawn.health.hediffSet.GetFirstHediffOfDef(vanillaVas);
            if (h != null) pawn.health.RemoveHediff(h);
        }

        GenitalStateSync.Sync(pawn);
        Messages.Message("BodyFluid.AnatomyTherapy.VasectomyReversalDone".Translate(pawn.LabelShort), pawn, MessageTypeDefOf.PositiveEvent);
        TaleRecorder.RecordTale(TaleDefOf.DidSurgery, billDoer, pawn);
    }
}

/// <summary>
/// 4.6 高活力采精预处理：为具备可育阴茎的成年人形提供短时高活力采精状态，
/// 清除腺体郁结并在采精/灌装冻精管时显著提升精子活力下限与提示。
/// </summary>
public class Recipe_HighVitalitySemenPrep : Recipe_Surgery
{
    public const string HediffDefName = "BodyFluid_HighVitalitySemenPrep";

    public override bool AvailableOnNow(Thing thing, BodyPartRecord part = null)
    {
        if (thing is not Pawn pawn || pawn.Dead || !pawn.RaceProps.Humanlike) return false;
        if (AdultSurgeryAge.TooYoung(pawn)) return false;
        if (GenitalStateSync.IsVasectomized(pawn)) return false;
        bool fertile = false;
        try { fertile = Genital_Helper.has_penis_fertile(pawn); }
        catch { fertile = false; }
        if (!fertile) return false;
        return base.AvailableOnNow(thing, part);
    }

    public override void ApplyOnPawn(Pawn pawn, BodyPartRecord part, Pawn billDoer, List<Thing> ingredients, Bill bill)
    {
        if (pawn == null || billDoer == null || AdultSurgeryAge.TooYoung(pawn)) return;

        pawn.GetAnatomyComp()?.RelieveGlandCongestion(grantReliefEvenIfMild: false);
        HediffDef def = DefDatabase<HediffDef>.GetNamedSilentFail(HediffDefName);
        if (def != null && pawn.health != null)
        {
            Hediff existing = pawn.health.hediffSet.GetFirstHediffOfDef(def);
            if (existing == null)
                pawn.health.AddHediff(def);
            else
                existing.TryGetComp<HediffComp_Disappears>()?.ResetElapsedTicks();
        }

        GenitalStateSync.Sync(pawn);
        Messages.Message("BodyFluid.AnatomyTherapy.HighVitalityPrepDone".Translate(pawn.LabelShort), pawn, MessageTypeDefOf.PositiveEvent);
        TaleRecorder.RecordTale(TaleDefOf.DidSurgery, billDoer, pawn);
    }
}

/// <summary>
/// 4.6 腔室适应与腺体舒缓理疗：清除腺体轻度郁结、减轻当前腔室刺激/不适，并赋予短时腔室适应与舒缓增益。
/// </summary>
public class Recipe_ChamberAdaptationTherapy : Recipe_Surgery
{
    public const string HediffDefName = "BodyFluid_ChamberAdaptationBuff";

    public override bool AvailableOnNow(Thing thing, BodyPartRecord part = null)
    {
        if (thing is not Pawn pawn || pawn.Dead || !pawn.RaceProps.Humanlike) return false;
        if (AdultSurgeryAge.TooYoung(pawn)) return false;
        return base.AvailableOnNow(thing, part);
    }

    public override void ApplyOnPawn(Pawn pawn, BodyPartRecord part, Pawn billDoer, List<Thing> ingredients, Bill bill)
    {
        if (pawn == null || billDoer == null || AdultSurgeryAge.TooYoung(pawn)) return;

        pawn.GetAnatomyComp()?.RelieveGlandCongestion(grantReliefEvenIfMild: true);

        HediffDef adaptDef = DefDatabase<HediffDef>.GetNamedSilentFail(HediffDefName);
        if (adaptDef != null && pawn.health != null)
        {
            Hediff existing = pawn.health.hediffSet.GetFirstHediffOfDef(adaptDef);
            if (existing == null)
                pawn.health.AddHediff(adaptDef);
            else
                existing.TryGetComp<HediffComp_Disappears>()?.ResetElapsedTicks();
        }

        // 缓解腔室刺激负面记忆
        var memories = pawn.needs?.mood?.thoughts?.memories;
        if (memories != null)
        {
            if (BodyFluid.Core.BodyFluidDefOf.BodyFluid_FluidInfusionIrritation != null)
                memories.RemoveMemoriesOfDef(BodyFluid.Core.BodyFluidDefOf.BodyFluid_FluidInfusionIrritation);
            if (BodyFluid.Core.BodyFluidDefOf.BodyFluid_FluidFullnessDiscomfort != null)
                memories.RemoveMemoriesOfDef(BodyFluid.Core.BodyFluidDefOf.BodyFluid_FluidFullnessDiscomfort);
        }

        Messages.Message("BodyFluid.AnatomyTherapy.ChamberTherapyDone".Translate(pawn.LabelShort), pawn, MessageTypeDefOf.PositiveEvent);
        TaleRecorder.RecordTale(TaleDefOf.DidSurgery, billDoer, pawn);
    }
}
