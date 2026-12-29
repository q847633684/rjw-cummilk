using System.Collections.Generic;
using MilkCum.Compat;
using MilkCum.Milk.Helpers;
using MilkCum.RJW;
using Verse;
using Verse.AI;

namespace MilkCum.Milk.Jobs;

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
        this.FailOn(() => !MilkCum.Milk.Permissions.AccessPolicy.CanUsePort(pawn, Patient, MilkCum.Milk.Data.UnifiedBodyPort.Breasts, out _, needsHands: true));
        if (Patient != pawn)
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.ClosestTouch);
        else if (HasPrivateSpot)
            yield return Toils_Goto.GotoCell(TargetIndex.B, PathEndMode.OnCell);
        foreach (Toil prep in MilkCum.Milk.Permissions.AccessExecutor.PreparePortToils(pawn, Patient, MilkCum.Milk.Data.UnifiedBodyPort.Breasts, this, needsHands: true))
            yield return prep;
        Toil wait = Toils_General.Wait(1500);
        wait.WithProgressBarToilDelay(TargetIndex.A);
        yield return wait;
        yield return Toils_General.Do(() =>
        {
            LactationSocialHelper.BreastCareFinish(pawn, Patient);
            MilkCum.Compat.SexperienceCompat.LearnFromMilking(pawn, QuirksCompat.HasLactationQuirk(pawn) ? 35f : 22f);
        });
    }
}
