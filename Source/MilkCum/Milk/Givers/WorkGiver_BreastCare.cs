using System.Collections.Generic;
using MilkCum.Core;
using MilkCum.Milk.Helpers;
using RimWorld;
using Verse;
using Verse.AI;

namespace MilkCum.Milk.Givers;

/// <summary>医生/伴侣热敷疏通轻度乳腺炎或高炎症。见 记忆库/逻辑.md §12.15。</summary>
public class WorkGiver_BreastCare : WorkGiver_Scanner
{
    public override PathEndMode PathEndMode => PathEndMode.ClosestTouch;
    public override ThingRequest PotentialWorkThingRequest => ThingRequest.ForGroup(ThingRequestGroup.Pawn);

    public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn)
    {
        if (pawn?.Map == null) yield break;
        foreach (Pawn p in pawn.Map.mapPawns.FreeColonistsAndPrisonersSpawned)
            yield return p;
    }

    public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
    {
        if (!LactationSocialHelper.Enabled || MilkCumDefOf.MilkCum_BreastCare == null) return false;
        if (t is not Pawn patient || patient == pawn) return false;
        if (!LactationSocialHelper.NeedsBreastCare(patient)) return false;
        if (patient.InAggroMentalState || patient.IsForbidden(pawn)) return false;
        bool partner = LovePartnerRelationUtility.LovePartnerRelationExists(pawn, patient);
        bool canDoctor = !pawn.WorkTypeIsDisabled(WorkTypeDefOf.Doctor);
        if (!partner && !canDoctor && !forced) return false;
        if (!BreastAccess.Can(BreastAccessKind.BreastCare, pawn, patient, out string careFail))
        {
            if (forced && !careFail.NullOrEmpty())
                JobFailReason.Is(careFail.Translate());
            return false;
        }
        if (!pawn.CanReserveAndReach(patient, PathEndMode.ClosestTouch, Danger.Some, 1, -1, null, forced))
            return false;
        return true;
    }

    public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
    {
        if (!HasJobOnThing(pawn, t, forced)) return null;
        return JobMaker.MakeJob(MilkCumDefOf.MilkCum_BreastCare, t);
    }
}
