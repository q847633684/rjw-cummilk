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

public class JobDriver_ForcedBreastfeed : JobDriver_Breastfeed
{
    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDestroyedOrNull(TargetIndex.A);
        // 胸部锁具 + 受喂者口部双向预检
        this.FailOn(() => BodyFluid.Lactation.BodyPortResolver.IsMouthBlocked(this.Baby, out _)
            || !BodyFluid.Lactation.AccessPolicy.CanUsePort(pawn, pawn, BodyFluid.Data.UnifiedBodyPort.Breasts, out _));
        bool babyTarget = this.Baby.IsBabyForNursing();
        if (babyTarget)
        {
            base.SetFinalizerJob(delegate (JobCondition condition)
            {
                if (!this.pawn.IsCarryingPawn(this.Baby))
                    return null;
                return ChildcareUtility.MakeBringBabyToSafetyJob(this.pawn, this.Baby);
            });
        }

        Toil feedingToil = ChildcareHelper.Breastfeed(this.pawn, this.Baby, ReadyForNextToil);

        if (babyTarget
            && this.Baby.CanCasuallyInteractNow(false, true)
            && this.Baby.CurJobDef?.casualInterruptible != false)
        {
            // 真婴儿：抱起来喂
            Toil jumpIfDownedOrDrafted = Toils_Jump.JumpIf(feedingToil, () => this.pawn.Downed || this.pawn.Drafted)
                .FailOn(() => !this.pawn.IsCarryingPawn(this.Baby));
            yield return Toils_Jump.JumpIf(jumpIfDownedOrDrafted, () => this.pawn.IsCarryingPawn(this.Baby))
                .FailOn(() => !this.pawn.IsCarryingPawn(this.Baby) && (this.pawn.Downed || this.pawn.Drafted));
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.ClosestTouch, false)
                .FailOnDestroyedNullOrForbidden(TargetIndex.A)
                .FailOnSomeonePhysicallyInteracting(TargetIndex.A);
            yield return Toils_Haul.StartCarryThing(TargetIndex.A, false, false, false, true, false);
            yield return jumpIfDownedOrDrafted;
        }
        else
        {
            // 成年人 / 不可抱：走近后原地喂，不抱、不送婴儿床
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.ClosestTouch, false)
                .FailOnDestroyedNullOrForbidden(TargetIndex.A)
                .FailOnSomeonePhysicallyInteracting(TargetIndex.A);
        }
        foreach (Toil prep in BodyFluid.Lactation.AccessExecutor.PreparePortToils(pawn, pawn, BodyFluid.Data.UnifiedBodyPort.Breasts, this))
            yield return prep;
        yield return feedingToil;
    }
}
