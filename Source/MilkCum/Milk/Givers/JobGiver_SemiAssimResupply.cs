using MilkCum.Milk.Fluids;
using MilkCum.Milk.Helpers;
using MilkCum.Milk.Comps;
using RimWorld;
using Verse;
using Verse.AI;

namespace MilkCum.Milk.Givers;

/// <summary>
/// 半同化 30%~80%：解锁状态下快掉出舒适区时，靠近已许可补给源（高挂伴侣活性乳胶袋 / 地面乳胶袋 / 奶池附近）。
/// </summary>
public class JobGiver_SemiAssimResupply : ThinkNode_JobGiver
{
    protected override Job TryGiveJob(Pawn pawn)
    {
        if (pawn?.Map == null || pawn.Downed || pawn.Drafted) return null;
        if (!FluidPhysiologyUtility.NeedsAssimResupply(pawn, out _)) return null;

        // 上锁则禁止自主补给走动（导尿管或纳米衣下体/尿道锁）
        if (CatheterUtility.TryGetActiveCatheter(pawn, out _, out bool locked, out _, out _) && locked)
            return null;
        if (PartAccessUtility.Get(pawn, BodyAccessPart.Genitals).Locked
            || PartAccessUtility.Get(pawn, BodyAccessPart.Urethra).Locked)
            return null;

        Thing bag = FindLatexBag(pawn);
        if (bag == null) return null;

        // 已有导尿管：走过去自行高挂
        if (CatheterUtility.TryGetActiveCatheter(pawn, out _, out _, out _, out _))
        {
            if (!pawn.CanReserveAndReach(bag, PathEndMode.Touch, Danger.None)) return null;
            // 使用通用 goto + 到场后挂袋（无专用 JobDriver 时用 Wait_MaintainPosture 短等并由右键同逻辑）
            Job job = JobMaker.MakeJob(JobDefOf.Goto, bag);
            job.locomotionUrgency = LocomotionUrgency.Jog;
            return job;
        }
        return null;
    }

    static bool HasLivingLatex(Comp_SterileBag bag)
    {
        if (bag == null || bag.IsEmpty || bag.SourceProducer == null) return false;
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
        // 背包
        if (pawn.inventory?.innerContainer != null)
        {
            foreach (Thing t in pawn.inventory.innerContainer)
            {
                if (HasLivingLatex(t?.TryGetComp<Comp_SterileBag>()))
                    return t;
            }
        }
        // 附近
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
                if (!HasLivingLatex(t?.TryGetComp<Comp_SterileBag>())) continue;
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
