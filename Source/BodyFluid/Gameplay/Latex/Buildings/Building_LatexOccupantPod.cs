using System.Collections.Generic;
using RimWorld;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Latex;

/// <summary>
/// Shared abstract base for single-occupant active latex pod buildings
/// (Immersion Tube, Display Pod, Recreation Pod).
/// </summary>
public abstract class Building_LatexOccupantPod : Building, IThingHolder
{
    protected ThingOwner<Thing> innerContainer;
    protected CompPowerTrader powerComp;
    protected CompBreakdownable breakdownComp;

    protected Building_LatexOccupantPod()
    {
        innerContainer = new ThingOwner<Thing>(this, oneStackOnly: false, LookMode.Deep);
    }

    public Pawn Occupant => innerContainer != null && innerContainer.Count > 0 ? innerContainer[0] as Pawn : null;
    public bool HasOccupant => Occupant != null;
    public bool IsPowered => BodyFluid.Lactation.BuildingPowerUtility.IsPowered(this, checkBreakdown: true);
    protected IntVec3 DropCell => Map != null && def.hasInteractionCell && InteractionCell.Walkable(Map) ? InteractionCell : Position;

    public override void SpawnSetup(Map map, bool respawningAfterLoad)
    {
        base.SpawnSetup(map, respawningAfterLoad);
        powerComp = GetComp<CompPowerTrader>();
        breakdownComp = GetComp<CompBreakdownable>();
    }

    public ThingOwner GetDirectlyHeldThings() => innerContainer;

    public void GetChildHolders(List<IThingHolder> outChildren)
    {
        ThingOwnerUtility.AppendThingHoldersFromThings(outChildren, GetDirectlyHeldThings());
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Deep.Look(ref innerContainer, "innerContainer", this);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
            innerContainer ??= new ThingOwner<Thing>(this, oneStackOnly: false, LookMode.Deep);
    }

    public bool TryAcceptPawn(Pawn pawn)
    {
        if (pawn == null || pawn.Destroyed || pawn.Dead || HasOccupant) return false;

        if (pawn.Spawned)
            pawn.DeSpawn(DestroyMode.WillReplace);
        pawn.holdingOwner?.Remove(pawn);

        if (!innerContainer.TryAdd(pawn, canMergeWithExistingStacks: false))
        {
            if (Map != null)
                GenSpawn.Spawn(pawn, InteractionCell.IsValid ? InteractionCell : Position, Map);
            return false;
        }

        OnPawnAccepted(pawn);
        return true;
    }

    protected virtual void OnPawnAccepted(Pawn pawn)
    {
    }

    protected void DropInnerContents()
    {
        if (innerContainer != null && innerContainer.Count > 0 && Map != null)
            innerContainer.TryDropAll(DropCell, Map, ThingPlaceMode.Near);
    }
}
