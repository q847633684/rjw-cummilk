using System.Collections.Generic;
using BodyFluid.Bond;
using BodyFluid.UI;
using RimWorld;
using UnityEngine;
using Verse;

namespace BodyFluid.Lactation;

[StaticConstructorOnStartup]
file static class MilkGizmoTextures
{
    public static readonly Texture2D MilkIcon = ContentFinder<Texture2D>.Get("UI/Icons/Milk", true);
}

public partial class Comp_BodyFluidMilkable
{
    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo g in base.CompGetGizmosExtra())
            yield return g;

        if (parent is not Pawn pawn) yield break;

        if (FluidAccessUiHelper.NeedsSelectedFluidAccessGizmo(pawn)
            && PawnColumnWorker_ProducerRestrictions.ShouldShowFor(pawn))
        {
            yield return new Command_Action
            {
                defaultLabel = "BodyFluid.FluidAccessGizmo".Translate(),
                defaultDesc = "BodyFluid.FluidAccessGizmoTip".Translate(),
                icon = MilkGizmoTextures.MilkIcon,
                action = () =>
                {
                    EnsureAllowedLists();
                    EnsureMilkSettings();
                    PawnColumnWorker_ProducerRestrictions.InvalidateCellCache(pawn);
                    Find.WindowStack.Add(new Window_ProducerRestrictions(pawn));
                }
            };
        }

        if (SiblingBondUtility.FeatureEnabled
            && pawn.IsColonistPlayerControlled
            && SiblingBondUtility.TryGetAdultSiblingPartner(pawn, out _))
        {
            foreach (Gizmo sg in SiblingBondGizmos.GetGizmos(pawn))
                yield return sg;
        }
    }

    public override List<PawnRenderNode> CompRenderNodes()
    {
        if (parent is not Pawn pawn || pawn.RaceProps?.Humanlike != true) return null;
        PawnRenderTree tree = pawn.Drawer?.renderer?.renderTree;
        if (tree == null) return null;
        return new List<PawnRenderNode>
        {
            new PawnRenderNode_BodyFluidOverlays(pawn, PawnRenderNode_BodyFluidOverlays.DefaultProps, tree)
        };
    }
}
