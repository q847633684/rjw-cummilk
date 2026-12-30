using System.Collections.Generic;
using BodyFluid.Compat;
using BodyFluid.Core;
using RimWorld;
using Verse;
using Verse.AI;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

/// <summary>医生/伴侣热敷疏通轻度乳腺炎或高炎症。见 记忆库/逻辑.md §12.15。</summary>
public class WorkGiver_BreastCare : WorkGiver_Scanner
{
    public override PathEndMode PathEndMode => PathEndMode.ClosestTouch;
    public override ThingRequest PotentialWorkThingRequest => ThingRequest.ForGroup(ThingRequestGroup.Pawn);

    public override bool ShouldSkip(Pawn pawn, bool forced = false)
    {
        if (!LactationSocialHelper.Enabled || BodyFluidDefOf.BodyFluid_BreastCare == null || pawn?.Map == null)
            return true;
        if (!forced
            && pawn.WorkTypeIsDisabled(WorkTypeDefOf.Doctor)
            && !QuirksCompat.HasLactationQuirk(pawn)
            && !LovePartnerRelationUtility.HasAnyLovePartner(pawn))
            return true;
        return false;
    }

    public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn)
    {
        if (pawn?.Map == null) yield break;
        foreach (Pawn p in pawn.Map.mapPawns.FreeColonistsAndPrisonersSpawned)
            yield return p;
    }

    /// <summary>恋乳 quirk 更优先接手护理（仍须过 HasJob 门槛）。</summary>
    public override float GetPriority(Pawn pawn, TargetInfo t)
    {
        float prio = base.GetPriority(pawn, t);
        if (QuirksCompat.HasLactationQuirk(pawn))
            prio += 2.5f;
        if (t.Thing is Pawn patient
            && LovePartnerRelationUtility.LovePartnerRelationExists(pawn, patient))
            prio += 1f;
        if (t.Thing is Pawn carePatient)
            prio += SiblingBondUtility.GetCareBonus(pawn, carePatient);
        return prio;
    }

    public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
    {
        if (!LactationSocialHelper.Enabled || BodyFluidDefOf.BodyFluid_BreastCare == null) return false;
        if (t is not Pawn patient || patient == pawn) return false;
        if (!LactationSocialHelper.NeedsBreastCare(patient)) return false;
        if (patient.InAggroMentalState || patient.IsForbidden(pawn)) return false;
        bool partner = LovePartnerRelationUtility.LovePartnerRelationExists(pawn, patient);
        bool canDoctor = !pawn.WorkTypeIsDisabled(WorkTypeDefOf.Doctor);
        bool quirk = QuirksCompat.HasLactationQuirk(pawn);
        // 恋乳 quirk：可不靠医生职务去护理（伴侣/医生门槛之外的第三条入口）
        if (!partner && !canDoctor && !quirk && !forced) return false;
        var careDecision = BodyFluid.Lactation.AccessPolicy.Evaluate(new BodyFluid.Lactation.AccessRequest
        {
            Actor = pawn,
            Target = patient,
            TargetPorts = BodyFluid.Data.UnifiedBodyPort.Breasts,
            Intent = BodyFluid.Data.AccessIntent.Use,
            NeedsHands = true,
            CheckMedicalExclusivity = true
        });
        if (!careDecision.Allowed)
        {
            if (forced && !careDecision.FailReasonKey.NullOrEmpty())
                JobFailReason.Is(careDecision.FailReasonKey.Translate());
            return false;
        }
        if (!pawn.CanReserveAndReach(patient, PathEndMode.ClosestTouch, Danger.Some, 1, -1, null, forced))
            return false;
        return true;
    }

    public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
    {
        if (!HasJobOnThing(pawn, t, forced)) return null;
        return JobMaker.MakeJob(BodyFluidDefOf.BodyFluid_BreastCare, t);
    }
}
