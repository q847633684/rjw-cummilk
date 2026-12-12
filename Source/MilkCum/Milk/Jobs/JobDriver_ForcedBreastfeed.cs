using System.Collections.Generic;
using MilkCum.Milk.Helpers;
using RimWorld;
using Verse;
using Verse.AI;

namespace MilkCum.Milk.Jobs;

public class JobDriver_ForcedBreastfeed : JobDriver_Breastfeed
{
    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDestroyedOrNull(TargetIndex.A);
        // 胸部锁具：哺乳者自身被罩锁定且无钥匙/临时开锁时中断
        this.FailOn(() => BreastAccess.ShouldFail(pawn, pawn));
        bool adultTarget = this.Baby.IsAdult();
        if (!adultTarget)
        {
            base.SetFinalizerJob(delegate (JobCondition condition)
            {
                if (!this.pawn.IsCarryingPawn(this.Baby))
                    return null;
                return ChildcareUtility.MakeBringBabyToSafetyJob(this.pawn, this.Baby);
            });
        }

        Toil feedingToil = ChildcareHelper.Breastfeed(this.pawn, this.Baby, ReadyForNextToil);

        if (!adultTarget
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
        foreach (Toil prep in BreastAccess.Prepare(pawn, pawn, this))
            yield return prep;
        yield return feedingToil;
    }
}
