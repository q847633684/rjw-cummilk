using System.Collections.Generic;
using BodyFluid.Core;
using RimWorld;
using UnityEngine;
using Verse;

namespace BodyFluid.Lactation;

public class PawnRenderNodeProperties_BodyFluidOverlays : PawnRenderNodeProperties
{
    public PawnRenderNodeProperties_BodyFluidOverlays()
    {
        nodeClass = typeof(PawnRenderNode_BodyFluidOverlays);
        workerClass = typeof(PawnRenderNodeWorker_BodyFluidOverlays);
        parentTagDef = PawnRenderNodeTagDefOf.Body;
        useGraphic = false;
        rotDrawMode = RotDrawMode.Fresh;
        pawnType = RenderNodePawnType.HumanlikeOnly;
        debugLabel = "BodyFluidOverlays";
    }
}

/// <summary>
/// 原生 PawnRenderNode 承载溢奶湿衣、便携吸奶泵液位罩与体表挂液（替代 PawnRenderer.RenderPawnAt 补丁）。
/// </summary>
public class PawnRenderNode_BodyFluidOverlays : PawnRenderNode
{
    static PawnRenderNodeProperties_BodyFluidOverlays _defaultProps;

    public static PawnRenderNodeProperties_BodyFluidOverlays DefaultProps
        => _defaultProps ??= new PawnRenderNodeProperties_BodyFluidOverlays();

    public PawnRenderNode_BodyFluidOverlays(Pawn pawn, PawnRenderNodeProperties props, PawnRenderTree tree)
        : base(pawn, props, tree)
    {
    }

    public override Graphic GraphicFor(Pawn pawn) => null;
}

public class PawnRenderNodeWorker_BodyFluidOverlays : PawnRenderNodeWorker
{
    public override bool CanDrawNow(PawnRenderNode node, PawnDrawParms parms)
    {
        if (parms.Portrait || !base.CanDrawNow(node, parms)) return false;
        Pawn pawn = parms.pawn;
        if (pawn is not { Map: not null, Spawned: true, Dead: false }
            || pawn.RaceProps?.Humanlike != true)
            return false;
        return HasAnyOverlayToDraw(pawn);
    }

    static bool HasAnyOverlayToDraw(Pawn pawn)
    {
        if (BodyFluidDefOf.BodyFluid_BodyFluidFacade != null
            && pawn.health?.hediffSet?.HasHediff(BodyFluidDefOf.BodyFluid_BodyFluidFacade) == true)
            return true;

        var milk = pawn.Comp_BodyFluidMilkable();
        if (milk != null)
        {
            if (milk.ShirtWetLeft >= 0.08f || milk.ShirtWetRight >= 0.08f)
                return true;
            if (pawn.IsLactating() && milk.Fullness > 0.01f && RealisticOverflowWetHelper.MaxWet01(milk) >= 0.08f)
                return true;
        }

        ThingDef pumpDef = BodyFluidDefOf.BodyFluid_PortableBreastPump;
        var worn = pawn.apparel?.WornApparel;
        if (pumpDef != null && worn != null)
        {
            for (int i = 0; i < worn.Count; i++)
            {
                if (worn[i]?.def == pumpDef)
                    return true;
            }
        }

        return false;
    }

    public override void AppendDrawRequests(PawnRenderNode node, PawnDrawParms parms, List<PawnGraphicDrawRequest> requests)
    {
        // 发出一笔零材质请求，使 PawnRenderTree.Draw 跳过默认网格并直接回调 PostDraw。
        requests.Add(new PawnGraphicDrawRequest(node, MeshPool.plane10, null));
    }

    public override void PostDraw(PawnRenderNode node, PawnDrawParms parms, Mesh mesh, Matrix4x4 matrix)
    {
        base.PostDraw(node, parms, mesh, matrix);
        Pawn pawn = parms.pawn;
        if (pawn?.Map == null || !pawn.Spawned || pawn.Dead || !pawn.RaceProps.Humanlike) return;
        if (!PawnRenderPoseVisualHelper.ShouldDrawChestOverlay(pawn)) return;
        PawnRenderPoseVisualHelper.SyncApparelForRenderPass(pawn);

        var milk = pawn.Comp_BodyFluidMilkable();
        if (milk != null && RealisticOverflowWetHelper.MaxWet01(milk) >= 0.08f
            && TorsoOuterApparelWetHelper.HasVisibleTorsoLayer(pawn))
        {
            float wetAlt = AltitudeLayer.Pawn.AltitudeFor() + 0.028f;
            BreastWetVisualHelper.DrawChestWetLayers(pawn, milk, wetAlt);
        }

        PortablePumpCupOverlayHelper.Draw(pawn, AltitudeLayer.Pawn.AltitudeFor() + 0.032f);

        if (BodyFluidDefOf.BodyFluid_BodyFluidFacade == null) return;
        var h = pawn.health?.hediffSet?.GetFirstHediffOfDef(BodyFluidDefOf.BodyFluid_BodyFluidFacade);
        var comp = h?.TryGetComp<HediffComp_BodyFluidFacade>();
        if (comp == null) return;
        var levels = comp.Levels;
        if (levels.Max01 < 0.06f) return;
        float flash = BodyFluidVisualHelper.ActivityFlash01(pawn);
        float fluidAlt = AltitudeLayer.Pawn.AltitudeFor() + 0.025f;
        BodyFluidMapVisualHelper.DrawBodyFluidRemind(pawn, levels, flash, fluidAlt);
    }
}
