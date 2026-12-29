using System.Collections.Generic;
using BodyFluid.Compat;
using BodyFluid.RJW;
using Verse;
using Verse.AI;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

/// <summary>TargetA=护理对象（自护时也可为自己）。</summary>
public class JobDriver_BreastCare : JobDriver
{
    Pawn Patient => (Pawn)(TargetA.Thing ?? pawn);
    bool HasPrivateSpot => TargetB.IsValid && !TargetB.HasThing;

    public override bool TryMakePreToilReservations(bool errorOnFailed)
    {
        if (Patient == pawn)
            return pawn.Reserve(pawn, job, 1, -1, null, errorOnFailed);
        return pawn.Reserve(Patient, job, 1, -1, null, errorOnFailed);
    }

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
        this.FailOn(() => Patient.Dead || !Patient.IsLactating());
        this.FailOn(() => RjwBondageHelper.WearingArmbinder(pawn));
        this.FailOn(() => !BodyFluid.Lactation.AccessPolicy.CanUsePort(pawn, Patient, BodyFluid.Data.UnifiedBodyPort.Breasts, out _, needsHands: true));
        if (Patient != pawn)
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.ClosestTouch);
        else if (HasPrivateSpot)
            yield return Toils_Goto.GotoCell(TargetIndex.B, PathEndMode.OnCell);
        foreach (Toil prep in BodyFluid.Lactation.AccessExecutor.PreparePortToils(pawn, Patient, BodyFluid.Data.UnifiedBodyPort.Breasts, this, needsHands: true))
            yield return prep;
        Toil wait = Toils_General.Wait(1500);
        wait.WithProgressBarToilDelay(TargetIndex.A);
        yield return wait;
        yield return Toils_General.Do(() =>
        {
            LactationSocialHelper.BreastCareFinish(pawn, Patient);
            BodyFluid.Compat.SexperienceCompat.LearnFromMilking(pawn, QuirksCompat.HasLactationQuirk(pawn) ? 35f : 22f);
        });
    }
}
