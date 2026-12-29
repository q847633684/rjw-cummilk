using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Latex;

/// <summary>
/// Walks to a ground living latex stack (TargetA) and performs an emergency smear repair
/// on the worn suit identified by job.count (thingIDNumber).
/// </summary>
public class JobDriver_FieldRepairLivingLatex : JobDriver
{
    const int RepairDurationTicks = 90;

    Thing FluidStack => TargetA.Thing;

    Apparel FindTargetSuit()
    {
        var worn = pawn?.apparel?.WornApparel;
        if (worn == null) return null;
        for (int i = 0; i < worn.Count; i++)
        {
            if (worn[i] != null && worn[i].thingIDNumber == job.count)
                return worn[i];
        }
        return null;
    }

    public override bool TryMakePreToilReservations(bool errorOnFailed)
    {
        return pawn.Reserve(TargetA, job, 1, -1, null, errorOnFailed);
    }

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
        this.FailOn(() => BodyFluid.Lactation.BodyPortResolver.IsWearingArmbinder(pawn));
        this.FailOn(() =>
        {
            Apparel suit = FindTargetSuit();
            return suit == null
                || suit.HitPoints >= suit.MaxHitPoints
                || !Comp_LivingLatexSuit.ProducerMatches(FluidStack, suit);
        });

        yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.ClosestTouch);
        Toil wait = Toils_General.Wait(RepairDurationTicks);
        wait.WithProgressBarToilDelay(TargetIndex.A);
        yield return wait;
        yield return Toils_General.Do(() =>
        {
            Apparel suit = FindTargetSuit();
            if (suit == null || FluidStack == null) return;
            Comp_LivingLatexSuit.TryFieldRepair(pawn, FluidStack, suit);
        });
    }
}
