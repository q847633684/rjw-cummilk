using BodyFluid.Core;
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
/// 半同化 30%~80%：解锁状态下快掉出舒适区时，靠近已许可补给源（高挂伴侣活性乳胶袋 / 地面乳胶袋 / 奶池附近）。
/// </summary>
public class JobGiver_SemiAssimResupply : ThinkNode_JobGiver
{
    protected override Job TryGiveJob(Pawn pawn)
    {
        if (pawn?.Map == null || pawn.Downed || pawn.Drafted) return null;
        if (BodyFluid.Lactation.BodyPortResolver.IsWearingArmbinder(pawn)) return null;
        if (!FluidPhysiologyUtility.NeedsAssimResupply(pawn, out _)) return null;

        if (CatheterUtility.TryGetActiveCatheter(pawn, out _, out bool locked, out _, out _))
        {
            if (locked) return null;
        }
        else if (BodyFluid.Lactation.BodyPortResolver.GetPortFacts(pawn, BodyFluid.Data.UnifiedBodyPort.Genitals).HasAnyPartOrInnerLock
            || BodyFluid.Lactation.BodyPortResolver.GetPortFacts(pawn, BodyFluid.Data.UnifiedBodyPort.Urethra).HasAnyPartOrInnerLock)
            return null;

        if (!CatheterUtility.TryGetActiveCatheter(pawn, out _, out _, out _, out _))
            return null;

        Thing bag = FindLatexBag(pawn);
        if (bag == null) return null;

        ThingOwner inv = pawn.inventory?.innerContainer;
        if (inv != null && inv.Contains(bag))
        {
            CatheterUtility.TryAttachBag(pawn, bag, byKeyholder: false, out _, notifyManual: false);
            CatheterUtility.TrySetHang(pawn, BagHangPosition.HighInfuse, byKeyholder: false);
            return null;
        }

        if (!pawn.CanReserveAndReach(bag, PathEndMode.Touch, Danger.None)) return null;
        if (BodyFluidDefOf.BodyFluid_SemiAssimAttachSterileBag == null)
            return null;
        Job job = JobMaker.MakeJob(BodyFluidDefOf.BodyFluid_SemiAssimAttachSterileBag, bag);
        job.locomotionUrgency = LocomotionUrgency.Jog;
        return job;
    }

    static bool HasLivingLatex(Comp_SterileBag bag, Pawn self)
    {
        if (bag == null || bag.IsEmpty || bag.SourceProducer == null || bag.SourceProducer == self) return false;
        var entries = bag.EntriesForProducerPurge;
        for (int i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            if (e != null && e.amount > 0.0001f && e.kind == InfusedFluidKind.LivingLatex)
                return true;
        }
        return false;
    }

    static Thing FindLatexBag(Pawn pawn)
    {
        if (pawn.inventory?.innerContainer != null)
        {
            foreach (Thing t in pawn.inventory.innerContainer)
            {
                if (HasLivingLatex(t?.TryGetComp<Comp_SterileBag>(), pawn))
                    return t;
            }
        }
        if (pawn.Map == null) return null;
        Thing best = null;
        float bestDist = 999f;
        foreach (IntVec3 cell in GenRadial.RadialCellsAround(pawn.Position, 12f, true))
        {
            if (!cell.InBounds(pawn.Map)) continue;
            var list = cell.GetThingList(pawn.Map);
            for (int i = 0; i < list.Count; i++)
            {
                Thing t = list[i];
                if (!HasLivingLatex(t?.TryGetComp<Comp_SterileBag>(), pawn)) continue;
                if (!pawn.CanReserveAndReach(t, PathEndMode.Touch, Danger.None)) continue;
                float d = pawn.Position.DistanceTo(t.Position);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = t;
                }
            }
        }
        return best;
    }
}