using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

/// <summary>伴侣协助排奶：走近 → 胸部接触准备 → 手排扣池。</summary>
public class JobDriver_PartnerEmptyAssist : JobDriver
{
    Pawn Partner => (Pawn)TargetA.Thing;

    public override bool TryMakePreToilReservations(bool errorOnFailed)
        => pawn.Reserve(Partner, job, 1, -1, null, errorOnFailed);

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedOrNull(TargetIndex.A);
        this.FailOn(() => Partner.Dead || Partner.Downed || Partner.Map != pawn.Map
            || !Partner.IsLactating()
            || !LovePartnerRelationUtility.LovePartnerRelationExists(pawn, Partner));
        this.FailOn(() => !BodyFluid.Lactation.AccessPolicy.CanUsePort(pawn, Partner, BodyFluid.Data.UnifiedBodyPort.Breasts, out _, needsHands: true));
        this.FailOn(() => !LactationSocialHelper.CanOfferPartnerEmptyAssist(pawn, Partner));
        yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
        foreach (Toil prep in BodyFluid.Lactation.AccessExecutor.PreparePortToils(pawn, Partner, BodyFluid.Data.UnifiedBodyPort.Breasts, this, needsHands: true))
            yield return prep;
        Toil wait = Toils_General.Wait(2200);
        wait.socialMode = RandomSocialMode.Off;
        wait.WithProgressBarToilDelay(TargetIndex.A);
        wait.tickIntervalAction = delegate
        {
            pawn.rotationTracker?.FaceCell(Partner.Position);
        };
        wait.FailOn(() => !LactationSocialHelper.CanOfferPartnerEmptyAssist(pawn, Partner));
        yield return wait;
        yield return Toils_General.Do(() => LactationSocialHelper.PartnerEmptyAssistFinish(pawn, Partner));
    }
}
