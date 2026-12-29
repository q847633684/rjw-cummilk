using System.Collections.Generic;
using BodyFluid.Core;
using RimWorld;
using Verse;
using Verse.AI;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.UI;

/// <summary>
/// Right-click context menus for the 4 active latex furniture buildings:
/// Recreation Pod, Latex Pool / Hot Tub (Soak &amp; Dip-Mold), and Display Pod.
/// </summary>
public class FloatMenuOptionProvider_LatexFurniture : FloatMenuOptionProvider
{
    protected override bool Drafted => false;
    protected override bool Undrafted => true;
    protected override bool Multiselect => false;
    protected override bool RequiresManipulation => false;
    protected override bool CanSelfTarget => false;
    protected override bool MechanoidCanDo => false;
    public override bool CanTargetDespawned => false;

    public override bool TargetThingValid(Thing thing, FloatMenuContext context)
    {
        if (!base.TargetThingValid(thing, context)) return false;
        return thing is Building_LatexRecreationPod
            || thing is Building_LatexPool
            || thing is Building_LatexDisplayPod
            || thing is Pawn;
    }

    public override IEnumerable<FloatMenuOption> GetOptionsFor(Thing clickedThing, FloatMenuContext context)
    {
        Pawn selPawn = context.FirstSelectedPawn;
        if (selPawn == null || !selPawn.IsColonistPlayerControlled) yield break;

        if (clickedThing is Building_LatexRecreationPod recPod)
        {
            foreach (var opt in OptionsForRecPod(selPawn, recPod)) yield return opt;
        }
        else if (clickedThing is Building_LatexPool pool)
        {
            foreach (var opt in OptionsForPool(selPawn, pool)) yield return opt;
        }
        else if (clickedThing is Building_LatexDisplayPod dispPod)
        {
            foreach (var opt in OptionsForDisplayPod(selPawn, dispPod)) yield return opt;
        }
        else if (clickedThing is Pawn target && target != selPawn && IsEscortableTarget(target))
        {
            foreach (var opt in OptionsForTargetPawn(selPawn, target)) yield return opt;
        }
    }

    static bool IsEscortableTarget(Pawn p)
        => p != null && !p.Dead && p.Spawned && p.RaceProps?.Humanlike == true
            && (p.IsPrisonerOfColony || p.IsSlaveOfColony || p.Downed);

    static IEnumerable<FloatMenuOption> OptionsForRecPod(Pawn selPawn, Building_LatexRecreationPod pod)
    {
        if (BodyFluidDefOf.BodyFluid_EnterLatexRecPod == null) yield break;
        if (!pod.IsPowered)
        {
            yield return new FloatMenuOption("BodyFluid.LatexRecPod.MenuUnpowered".Translate(), null);
            yield break;
        }
        if (pod.HasOccupant)
        {
            yield return new FloatMenuOption("BodyFluid.LatexRecPod.MenuOccupied".Translate(), null);
            yield break;
        }
        if (!selPawn.CanReserveAndReach(pod, PathEndMode.InteractionCell, Danger.Some)) yield break;
        yield return new FloatMenuOption("BodyFluid.LatexRecPod.MenuEnter".Translate(), () =>
        {
            selPawn.jobs?.TryTakeOrderedJob(JobMaker.MakeJob(BodyFluidDefOf.BodyFluid_EnterLatexRecPod, pod), JobTag.Misc);
        });
    }

    static IEnumerable<FloatMenuOption> OptionsForDisplayPod(Pawn selPawn, Building_LatexDisplayPod pod)
    {
        if (BodyFluidDefOf.BodyFluid_EnterLatexDisplayPod == null) yield break;
        if (!pod.IsPowered)
        {
            yield return new FloatMenuOption("BodyFluid.LatexDisplayPod.MenuUnpowered".Translate(), null);
            yield break;
        }
        if (pod.HasOccupant)
        {
            yield return new FloatMenuOption("BodyFluid.LatexDisplayPod.MenuOccupied".Translate(), null);
            yield break;
        }
        if (!selPawn.CanReserveAndReach(pod, PathEndMode.InteractionCell, Danger.Some)) yield break;
        yield return new FloatMenuOption("BodyFluid.LatexDisplayPod.MenuEnter".Translate(), () =>
        {
            selPawn.jobs?.TryTakeOrderedJob(JobMaker.MakeJob(BodyFluidDefOf.BodyFluid_EnterLatexDisplayPod, pod), JobTag.Misc);
        });
    }

    static IEnumerable<FloatMenuOption> OptionsForPool(Pawn selPawn, Building_LatexPool pool)
    {
        if (pool.storedAmount <= 0.01f)
        {
            yield return new FloatMenuOption("BodyFluid.LatexPool.MenuEmpty".Translate(), null);
            yield break;
        }

        if (BodyFluidDefOf.BodyFluid_SoakLatexPool != null && pool.CurrentSoakerCount() < pool.MaxSoakers)
        {
            IntVec3 soakCell = pool.GetSoakCellFor(selPawn);
            if (soakCell.IsValid && selPawn.CanReach(soakCell, PathEndMode.OnCell, Danger.Some) && selPawn.CanReserve(soakCell))
            {
                yield return new FloatMenuOption("BodyFluid.LatexPool.MenuSoak".Translate(), () =>
                {
                    selPawn.jobs?.TryTakeOrderedJob(JobMaker.MakeJob(BodyFluidDefOf.BodyFluid_SoakLatexPool, pool, soakCell), JobTag.Misc);
                });
            }
        }

        if (BodyFluidDefOf.BodyFluid_DipMoldLatexSuit != null && pool.fluidMode == PoolFluidMode.OrdinaryLatex)
        {
            if (pool.storedAmount >= Building_LatexPool.DipMoldLatexCost)
            {
                if (selPawn.CanReserveAndReach(pool, PathEndMode.Touch, Danger.Some))
                {
                    yield return new FloatMenuOption("BodyFluid.LatexPool.MenuDipMold".Translate(), () =>
                    {
                        selPawn.jobs?.TryTakeOrderedJob(JobMaker.MakeJob(BodyFluidDefOf.BodyFluid_DipMoldLatexSuit, pool), JobTag.Misc);
                    });
                }
            }
            else
            {
                yield return new FloatMenuOption("BodyFluid.LatexPool.MenuDipMoldNeedLatex".Translate(Building_LatexPool.DipMoldLatexCost.ToString("F0")), null);
            }
        }
    }

    static IEnumerable<FloatMenuOption> OptionsForTargetPawn(Pawn selPawn, Pawn target)
    {
        if (selPawn.health?.capacities?.CapableOf(PawnCapacityDefOf.Manipulation) != true) yield break;
        if (BodyFluid.Lactation.BodyPortResolver.IsWearingArmbinder(selPawn)) yield break;
        if (selPawn.Map?.listerBuildings == null) yield break;
        if (!selPawn.CanReserveAndReach(target, PathEndMode.OnCell, Danger.Some)) yield break;

        if (BodyFluidDefOf.BodyFluid_LatexRecreationPod != null && BodyFluidDefOf.BodyFluid_CarryToLatexRecPod != null)
        {
            foreach (Building b in selPawn.Map.listerBuildings.AllBuildingsColonistOfDef(BodyFluidDefOf.BodyFluid_LatexRecreationPod))
            {
                if (b is not Building_LatexRecreationPod pod || !pod.IsPowered || pod.HasOccupant) continue;
                if (!selPawn.CanReserveAndReach(pod, PathEndMode.InteractionCell, Danger.Some)) continue;
                Building_LatexRecreationPod cap = pod;
                yield return new FloatMenuOption("BodyFluid.LatexRecPod.MenuCarry".Translate(target.LabelShort), () =>
                {
                    selPawn.jobs?.TryTakeOrderedJob(JobMaker.MakeJob(BodyFluidDefOf.BodyFluid_CarryToLatexRecPod, target, cap), JobTag.Misc);
                });
                break;
            }
        }

        if (BodyFluidDefOf.BodyFluid_LatexDisplayPod != null && BodyFluidDefOf.BodyFluid_CarryToLatexDisplayPod != null)
        {
            foreach (Building b in selPawn.Map.listerBuildings.AllBuildingsColonistOfDef(BodyFluidDefOf.BodyFluid_LatexDisplayPod))
            {
                if (b is not Building_LatexDisplayPod pod || !pod.IsPowered || pod.HasOccupant) continue;
                if (!selPawn.CanReserveAndReach(pod, PathEndMode.InteractionCell, Danger.Some)) continue;
                Building_LatexDisplayPod cap = pod;
                yield return new FloatMenuOption("BodyFluid.LatexDisplayPod.MenuCarry".Translate(target.LabelShort), () =>
                {
                    selPawn.jobs?.TryTakeOrderedJob(JobMaker.MakeJob(BodyFluidDefOf.BodyFluid_CarryToLatexDisplayPod, target, cap), JobTag.Misc);
                });
                break;
            }
        }
    }
}
