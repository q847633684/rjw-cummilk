using MilkCum.Compat;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Fluids;
using MilkCum.Milk.Helpers;
using RimWorld;
using Verse;
using Verse.AI;

namespace MilkCum.Milk.Givers;

/// <summary>
/// 解锁即自主：开阀排尿、低挂满袋换新、高挂不适自保。上锁后全部禁止。
/// </summary>
public class JobGiver_CatheterAutonomy : ThinkNode_JobGiver
{
    protected override Job TryGiveJob(Pawn pawn)
    {
        if (pawn?.Map == null || pawn.Downed || pawn.Drafted) return null;
        if (!CatheterUtility.TryGetActiveCatheter(pawn, out bool valveOpen, out bool locked, out Thing bag, out var hang))
            return null;
        if (locked || !CatheterUtility.WearerCanOperate(pawn)) return null;

        // 高挂不适自保：80% 起；喜好膨胀/受虐狂不触发；动作=关阀或取下高挂袋
        var bladder = FluidInfusionUtility.TryGet(pawn, FluidInfusionChamber.Bladder);
        float sev = bladder?.parent?.Severity ?? 0f;
        if (hang == BagHangPosition.HighInfuse && sev >= FluidInfusionUtility.ExtremeMin)
        {
            bool likes = false;
            try { likes = Cumpilation.Common.FluidUtility.LikesCumflation(pawn); } catch { }
            TraitDef masochistTrait = DefDatabase<TraitDef>.GetNamedSilentFail("Masochist");
            bool masochist = masochistTrait != null && pawn.story?.traits?.HasTrait(masochistTrait) == true;
            if (!likes && !masochist)
            {
                Thing detached = CatheterUtility.TryDetachBag(pawn, byKeyholder: false);
                if (detached != null)
                {
                    if (pawn.inventory?.innerContainer == null
                        || !pawn.inventory.innerContainer.TryAdd(detached, canMergeWithExistingStacks: false))
                    {
                        if (pawn.Map != null)
                            GenPlace.TryPlaceThing(detached, pawn.Position, pawn.Map, ThingPlaceMode.Near);
                    }
                    CatheterUtility.TrySetHang(pawn, BagHangPosition.None, byKeyholder: false);
                }
                else
                {
                    CatheterUtility.TrySetValve(pawn, open: false, byKeyholder: false);
                }
            }
            return null; // 即时操作，无需 Job
        }


        // 低挂满袋换新：找空袋
        Comp_SterileBag bagComp = bag?.TryGetComp<Comp_SterileBag>();
        if (hang == BagHangPosition.LowDrain && bagComp != null && bagComp.IsFull)
        {
            Thing empty = FindEmptyBag(pawn);
            if (empty != null)
            {
                // 先拆满袋回背包，再挂空袋
                Thing full = CatheterUtility.TryDetachBag(pawn, byKeyholder: false);
                if (full != null)
                {
                    if (pawn.inventory?.innerContainer == null
                        || !pawn.inventory.innerContainer.TryAdd(full, canMergeWithExistingStacks: false))
                    {
                        if (pawn.Map != null)
                            GenPlace.TryPlaceThing(full, pawn.Position, pawn.Map, ThingPlaceMode.Near);
                    }
                }
                CatheterUtility.TryAttachBag(pawn, empty, byKeyholder: false, out _);
                CatheterLinkUtility.NotifyManualBagAttach(pawn);
                return null;
            }
        }

        // 开阀排尿：DBH 尿意高或膀胱灌注高
        bool needPee = sev >= FluidInfusionUtility.FullMin;
        // soft DBH check via relieve attempt size — if bladder need high, open valve low-drain
        if (!needPee)
        {
            // 无公开 DBH 尿意读数时：仅在胀满时处理
        }
        if (needPee)
        {
            if (hang == BagHangPosition.None || hang == BagHangPosition.HighInfuse)
                CatheterUtility.TrySetHang(pawn, BagHangPosition.LowDrain, byKeyholder: false);
            if (!valveOpen)
                CatheterUtility.TrySetValve(pawn, open: true, byKeyholder: false);
        }

        return null;
    }

    static Thing FindEmptyBag(Pawn pawn)
    {
        if (pawn.inventory?.innerContainer != null)
        {
            foreach (Thing t in pawn.inventory.innerContainer)
            {
                Comp_SterileBag c = t?.TryGetComp<Comp_SterileBag>();
                if (c != null && c.IsEmpty) return t;
            }
        }
        // 附近地面空袋
        if (pawn.Map == null) return null;
        foreach (IntVec3 c in GenRadial.RadialCellsAround(pawn.Position, 5f, true))
        {
            if (!c.InBounds(pawn.Map)) continue;
            var things = c.GetThingList(pawn.Map);
            for (int i = 0; i < things.Count; i++)
            {
                Comp_SterileBag bag = things[i]?.TryGetComp<Comp_SterileBag>();
                if (bag != null && bag.IsEmpty && pawn.CanReserveAndReach(things[i], PathEndMode.Touch, Danger.None))
                    return things[i];
            }
        }
        return null;
    }
}
