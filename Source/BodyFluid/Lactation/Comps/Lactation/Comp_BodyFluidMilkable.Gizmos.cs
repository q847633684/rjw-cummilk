using System.Collections.Generic;
using BodyFluid.UI;
using RimWorld;
using UnityEngine;
using Verse;

namespace BodyFluid.Lactation;

public partial class Comp_BodyFluidMilkable
{
    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo g in base.CompGetGizmosExtra())
            yield return g;

        Pawn pawn = parent as Pawn;
        if (pawn == null) yield break;
        if (!FluidAccessUiHelper.NeedsSelectedFluidAccessGizmo(pawn)) yield break;
        if (!PawnColumnWorker_ProducerRestrictions.ShouldShowFor(pawn)) yield break;

        yield return new Command_Action
        {
            defaultLabel = "BodyFluid.FluidAccessGizmo".Translate(),
            defaultDesc = "BodyFluid.FluidAccessGizmoTip".Translate(),
            icon = ContentFinder<Texture2D>.Get("UI/Icons/Milk", true),
            action = () =>
            {
                EnsureAllowedLists();
                EnsureMilkSettings();
                PawnColumnWorker_ProducerRestrictions.InvalidateCellCache(pawn);
                Find.WindowStack.Add(new Window_ProducerRestrictions(pawn));
            }
        };
    }
}
