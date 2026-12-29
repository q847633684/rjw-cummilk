using Verse;
using Verse.AI;
using RimWorld;
using BodyFluid.Core;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

/// <summary>自挤：双开时近台（≤PreferMachineMaxCells）用机，否则手；仅机则全图找台。手挤时尽量先到私密格。</summary>
public class JobGiver_MilkSelf : ThinkNode_JobGiver
{
    protected override Job TryGiveJob(Pawn pawn)
    {
        if (pawn.GetDefaultMilkSetting() == null) return null;
        // 拒挤只拦他人；自挤仅避开失控喷发 / 泌乳痛苦
        if (LactationSocialHelper.IsUncontrolledVenting(pawn)) return null;
        if (pawn.MentalStateDef == BodyFluidDefOf.BodyFluid_LactationDistress) return null;
        bool hand = pawn.AllowSelfHand();
        bool machine = pawn.AllowSelfMachine();
        if (!hand && !machine) return null;
        if (!BodyFluid.Lactation.AccessPolicy.CanUsePort(pawn, pawn, BodyFluid.Data.UnifiedBodyPort.Breasts, out _, needsHands: true)) return null;
        if (!pawn.CanReserve(pawn, 1, -1, null, false)
            || !pawn.IsLactating()
            || pawn.Comp_BodyFluidMilkable()?.ActiveAndFull != true)
            return null;

        Building_Milking milkingSpot = NursingSpotHelper.PickMilkingSpot(pawn, pawn, hand, machine);
        if (machine && !hand && milkingSpot == null) return null;

        float yieldFactor = pawn.GetStatValue(StatDefOf.AnimalGatherYield) + (milkingSpot?.YieldOffset() ?? 0f);
        if (yieldFactor <= 0) return null;

        Job job = JobMaker.MakeJob(JobDefOf.Milk, pawn, milkingSpot);
        // 仅手挤（无台）：当前位置不私密时把 TargetB 设为私密格
        if (milkingSpot == null && hand)
        {
            IntVec3 priv = NursingSpotHelper.FindPrivateNursingSpot(pawn, null, pawn.Position);
            if (priv.IsValid && priv != pawn.Position)
                job.targetB = priv;
        }
        return job;
    }
}
