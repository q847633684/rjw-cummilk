using System.Collections.Generic;
using BodyFluid.Core;
using BodyFluid.RJW;
using RimWorld;
using Verse;
using Verse.AI;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;

namespace BodyFluid.Gear;

/// <summary>提案 E：走向持钥人请求开启带锁吸奶泵（按伴侣或好感 ≥10 决定同意/拒绝）。</summary>
public class JobDriver_AskKeyholderUnlockPump : JobDriver
{
    Pawn Keyholder => job.GetTarget(TargetIndex.A).Thing as Pawn;

    public override bool TryMakePreToilReservations(bool errorOnFailed) => true;

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
        this.FailOnDowned(TargetIndex.A);
        yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
        yield return Toils_General.Wait(60, TargetIndex.A).WithProgressBarToilDelay(TargetIndex.A);
        yield return Toils_General.Do(ResolveRequest);
    }

    void ResolveRequest()
    {
        Pawn kh = Keyholder;
        if (kh == null || kh.Dead || pawn == null) return;
        bool accept = kh.IsLovePartnerOf(pawn)
            || LatexDualResonanceHelper.GetMutualTier(pawn, out Pawn mp, out _) != LatexMutualTier.None && mp == kh
            || (kh.relations?.OpinionOf(pawn) ?? 0) >= 10;

        if (accept)
        {
            Apparel bp = Comp_PortableBreastPump.GetWornBreastPump(pawn);
            var bpc = bp?.TryGetComp<Comp_PortableBreastPump>();
            if (bpc != null && bpc.IsLockedPump && !bpc.AutoPump)
                bpc.SetAutoPump(true, byKeyholder: true);
            Comp_NanoBodysuit nano = NanoBodysuitUtility.GetWornComp(pawn);
            if (nano != null && nano.BreastsLocked && !nano.OpenBreasts && nano.BreastPumpMode == NanoPumpMode.Off)
                nano.SetBreastPumpMode(NanoPumpMode.Basic, byKeyholder: true);

            RjwBondageHelper.TryGiveKeyholderRelief(kh, pawn);
            Messages.Message("BodyFluid.AskUnlockAccepted".Translate(pawn.LabelShort, kh.LabelShort), pawn, MessageTypeDefOf.PositiveEvent, false);
        }
        else
        {
            if (BodyFluidDefOf.BodyFluid_AskUnlockRejected != null)
                pawn.needs?.mood?.thoughts?.memories?.TryGainMemory(BodyFluidDefOf.BodyFluid_AskUnlockRejected, kh);
            Messages.Message("BodyFluid.AskUnlockRejectedMsg".Translate(pawn.LabelShort, kh.LabelShort), pawn, MessageTypeDefOf.NeutralEvent, false);
        }
    }
}
