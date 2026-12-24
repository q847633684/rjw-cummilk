using System.Collections.Generic;
using MilkCum.Milk.Comps;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.Visuals;

public class PawnRenderNodeProperties_LatexGloss : PawnRenderNodeProperties
{
    public PawnRenderNodeProperties_LatexGloss()
    {
        nodeClass = typeof(PawnRenderNode_LatexGloss);
        workerClass = typeof(PawnRenderNodeWorker_LatexGloss);
        useGraphic = false;
    }
}

/// <summary>
/// Pure C# body gloss overlay driven by overall living latex assimilation (alpha 0.05..0.24).
/// Reuses the pawn's own BodyGraphic texture with ShaderDatabase.Transparent and lineage tint,
/// requiring zero PNG assets or Biotech dependency while preserving skin tone and SAR body shapes.
/// </summary>
public class PawnRenderNode_LatexGloss : PawnRenderNode
{
    static readonly object GlossMaterialCacheLock = new();
    static readonly Dictionary<Texture2D, Material> GlossMaterialCache = new();

    public PawnRenderNode_LatexGloss(Pawn pawn, PawnRenderNodeProperties props, PawnRenderTree tree)
        : base(pawn, props, tree)
    {
    }

    public override Graphic GraphicFor(Pawn pawn) => null;

    public override GraphicMeshSet MeshSetFor(Pawn pawn)
    {
        if (pawn?.RaceProps?.Humanlike == true)
            return HumanlikeMeshPoolUtility.GetHumanlikeBodySetForPawn(pawn);
        return parent?.MeshSetFor(pawn);
    }

    public override Mesh GetMesh(PawnDrawParms parms)
    {
        if (parent != null)
        {
            Mesh parentMesh = parent.GetMesh(parms);
            if (parentMesh != null)
                return parentMesh;
        }
        return base.GetMesh(parms);
    }

    public static void ClearCache()
    {
        lock (GlossMaterialCacheLock)
            GlossMaterialCache.Clear();
    }

    internal static Material GetOrCreateTransparentMat(Texture2D tex)
    {
        if (tex == null) return null;
        Material mat;
        lock (GlossMaterialCacheLock)
        {
            GlossMaterialCache.TryGetValue(tex, out mat);
        }
        if (mat == null)
        {
            mat = MaterialPool.MatFrom(tex, ShaderDatabase.Transparent, Color.white);
            lock (GlossMaterialCacheLock)
            {
                GlossMaterialCache[tex] = mat;
            }
        }
        return mat;
    }

    internal Color GlossColor()
    {
        HediffComp_LatexAssimilation ctrl = (hediff as HediffWithComps)?.TryGetComp<HediffComp_LatexAssimilation>()
            ?? LatexAssimilationSystem.GetController(hediff?.pawn);
        if (ctrl == null) return new Color(0f, 0f, 0f, 0f);
        Color tint = Comp_LivingLatexFluid.LineageColor(ctrl.lineage);
        float progress = Mathf.Clamp01(ctrl.cachedOverallProgress);
        tint.a = Mathf.Lerp(0.05f, 0.24f, progress);
        return tint;
    }
}

public class PawnRenderNodeWorker_LatexGloss : PawnRenderNodeWorker
{
    public override bool CanDrawNow(PawnRenderNode node, PawnDrawParms parms)
    {
        if (!base.CanDrawNow(node, parms)) return false;
        if (parms.pawn == null || parms.rotDrawMode != RotDrawMode.Fresh) return false;
        if (node is not PawnRenderNode_LatexGloss) return false;

        HediffComp_LatexAssimilation ctrl = (node.hediff as HediffWithComps)?.TryGetComp<HediffComp_LatexAssimilation>()
            ?? LatexAssimilationSystem.GetController(parms.pawn);
        if (ctrl == null || ctrl.cachedOverallProgress < 0.01f) return false;

        Graphic bodyGraphic = node.parent?.PrimaryGraphic ?? parms.pawn.Drawer?.renderer?.BodyGraphic;
        return bodyGraphic != null;
    }

    public override float LayerFor(PawnRenderNode node, PawnDrawParms parms)
    {
        if (node.parent?.Props != null)
        {
            float parentLayer = node.parent.Props.drawData != null
                ? node.parent.Props.drawData.LayerForRot(parms.facing, node.parent.Props.baseLayer)
                : node.parent.Props.baseLayer;
            return parentLayer + 0.5f;
        }
        return base.LayerFor(node, parms);
    }

    protected override Material GetMaterial(PawnRenderNode node, PawnDrawParms parms)
    {
        Graphic bodyGraphic = node.parent?.PrimaryGraphic ?? parms.pawn?.Drawer?.renderer?.BodyGraphic;
        if (bodyGraphic == null) return null;

        Material bodyMat = bodyGraphic.MatAt(parms.facing);
        if (bodyMat?.mainTexture is not Texture2D tex) return null;

        Material mat = PawnRenderNode_LatexGloss.GetOrCreateTransparentMat(tex);
        if (mat != null && !parms.Portrait && parms.flags.FlagSet(PawnRenderFlags.Invisible))
            mat = InvisibilityMatPool.GetInvisibleMat(mat);
        return mat;
    }

    public override void PreDraw(PawnRenderNode node, Material mat, PawnDrawParms parms)
    {
        if (node is PawnRenderNode_LatexGloss gloss)
        {
            node.MatPropBlock.SetColor(ShaderPropertyIDs.Color, parms.tint * gloss.GlossColor());
            return;
        }
        base.PreDraw(node, mat, parms);
    }
}
