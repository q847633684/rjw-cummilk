using MilkCum.Compat;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Fluids;
using MilkCum.Milk.Helpers;
using RimWorld;
using MilkCum.Milk.SiblingBond;
using Verse;
using Verse.AI;

namespace MilkCum.Milk.Givers;

/// <summary>
/// 解锁即自主：开阀排尿、低挂满袋换新、高挂不适自保、极端憋胀脱管。上锁后全部禁止。
/// </summary>
public class JobGiver_CatheterAutonomy : ThinkNode_JobGiver
{
    protected override Job TryGiveJob(Pawn pawn)
    {
        if (pawn?.Map == null || pawn.Downed || pawn.Drafted) return null;
        if (!CatheterUtility.TryGetActiveCatheter(pawn, out bool valveOpen, out bool locked, out Thing bag, out var hang))
            return null;
        if (locked || !CatheterUtility.WearerCanOperate(pawn)) return null;

        var bladder = FluidInfusionUtility.TryGet(pawn, FluidInfusionChamber.Bladder);
        float sev = bladder?.parent?.Severity ?? 0f;
        float dbh = DubsBadHygieneCompat.GetBladderNeed01(pawn);

        if (hang == BagHangPosition.HighInfuse && sev >= FluidInfusionUtility.ExtremeMin)
        {
            bool likes = false;
            try { likes = Cumpilation.Common.FluidUtility.LikesCumflation(pawn); }
            catch (System.Exception ex)
            {
                Log.WarningOnce("[MilkCum] LikesCumflation lookup failed: " + ex.Message, 0x4D434C43);
            }
            TraitDef masochistTrait = DefDatabase<TraitDef>.GetNamedSilentFail("Masochist");
            bool masochist = masochistTrait != null && pawn.story?.traits?.HasTrait(masochistTrait) == true;
            if (!likes && !masochist)
            {
                Thing detached = CatheterUtility.TryDetachBag(pawn, byKeyholder: false);
                StoreBag(pawn, detached);
                if (detached != null)
                    CatheterUtility.TrySetHang(pawn, BagHangPosition.None, byKeyholder: false);
                else
                    CatheterUtility.TrySetValve(pawn, open: false, byKeyholder: false);
            }
            return null;
        }

        Comp_SterileBag bagComp = bag?.TryGetComp<Comp_SterileBag>();
        if (hang == BagHangPosition.LowDrain && bagComp != null && bagComp.IsFull)
        {
            Thing empty = FindEmptyBag(pawn);
            if (empty != null)
            {
                Thing full = CatheterUtility.TryDetachBag(pawn, byKeyholder: false);
                StoreBag(pawn, full);
                if (!CatheterUtility.TryAttachBag(pawn, empty, byKeyholder: false, out _, notifyManual: false))
                {
                    CatheterUtility.TrySetHang(pawn, BagHangPosition.None, byKeyholder: false);
                    return null;
                }
                return null;
            }
        }

        bool needPee = sev >= FluidInfusionUtility.FullMin || dbh >= 0.80f;
        if (needPee && bag != null)
        {
            if (hang == BagHangPosition.None)
                CatheterUtility.TrySetHang(pawn, BagHangPosition.LowDrain, byKeyholder: false);
            if (!valveOpen)
                CatheterUtility.TrySetValve(pawn, open: true, byKeyholder: false);
        }

        if (sev >= 0.95f || dbh >= 0.95f)
        {
            Thing detached = CatheterUtility.TryDetachBag(pawn, byKeyholder: false);
            StoreBag(pawn, detached);
            Comp_Catheter worn = CatheterUtility.GetWornCatheterComp(pawn);
            Apparel cath = worn?.Apparel;
            if (cath != null && pawn.apparel != null)
            {
                pawn.apparel.Remove(cath);
                if (pawn.Map != null)
                    GenPlace.TryPlaceThing(cath, pawn.Position, pawn.Map, ThingPlaceMode.Near);
            }
            else
            {
                CatheterUtility.TrySetValve(pawn, open: false, byKeyholder: false);
            }
        }

        return null;
    }

    static void StoreBag(Pawn pawn, Thing bag)
    {
        if (bag == null) return;
        if (pawn.inventory?.innerContainer == null
            || !pawn.inventory.innerContainer.TryAdd(bag, canMergeWithExistingStacks: false))
        {
            if (pawn.Map != null)
                GenPlace.TryPlaceThing(bag, pawn.Position, pawn.Map, ThingPlaceMode.Near);
        }
    }

    static Thing FindEmptyBag(Pawn pawn)
    {
        if (pawn.inventory?.innerContainer == null) return null;
        foreach (Thing t in pawn.inventory.innerContainer)
        {
            Comp_SterileBag c = t?.TryGetComp<Comp_SterileBag>();
            if (c != null && c.IsEmpty) return t;
        }
        return null;
    }
}

/// <summary>对连且空闲时，走到伴侣当前工作格附近。</summary>
public class JobGiver_CatheterLinkWorkBias : ThinkNode_JobGiver
{
    protected override Job TryGiveJob(Pawn pawn)
    {
        if (pawn?.Map == null || pawn.Downed || pawn.Drafted) return null;
        if (pawn.CurJob != null && pawn.CurJob.def != JobDefOf.Wait && pawn.CurJob.def != JobDefOf.Wait_Wander)
            return null;
        if (CatheterLinkUtility.TryGetActiveLink(pawn, out Pawn partner) && partner != null && partner.Spawned)
        {
            // linked — bias toward partner work cell
        }
        else if (SiblingBondCatheterHelper.WantsReconnectBias(pawn)
            && SiblingBondUtility.TryGetAdultSiblingPartner(pawn, out partner) && partner.Spawned)
        {
            // idle, unlinked sibling — walk back to re-link
        }
        else return null;
        if (partner.Map != pawn.Map) return null;
        IntVec3 cell = partner.CurJob?.targetA.Cell ?? IntVec3.Invalid;
        if (!cell.IsValid) cell = partner.Position;
        if (!cell.IsValid || cell == pawn.Position) return null;
        if (!pawn.CanReach(cell, PathEndMode.OnCell, Danger.Some)) return null;
        if (pawn.Position.DistanceToSquared(cell) <= 9) return null;
        return JobMaker.MakeJob(JobDefOf.Goto, cell);
    }
}
