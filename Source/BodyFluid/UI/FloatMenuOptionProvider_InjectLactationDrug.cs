using System.Collections.Generic;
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

public class FloatMenuOptionProvider_InjectLactationDrug : FloatMenuOptionProvider
{
    protected override bool Drafted => false;
    protected override bool Undrafted => true;
    protected override bool Multiselect => false;
    protected override bool RequiresManipulation => true;
    protected override bool CanSelfTarget => false;
    protected override bool MechanoidCanDo => false;
    public override bool CanTargetDespawned => true;
    public override bool TargetThingValid(Thing thing, FloatMenuContext context)
    {
        if (!base.TargetThingValid(thing, context)) { return false; }
        if (!context.FirstSelectedPawn.CanReach(thing, PathEndMode.ClosestTouch, Danger.Deadly)) { return false; }
        return thing.ShouldShowInjectMenu();
    }
    public override IEnumerable<FloatMenuOption> GetOptionsFor(Thing clickedThing, FloatMenuContext context)
    {
        return clickedThing.InjectMenuOptions(context.FirstSelectedPawn);
    }
}