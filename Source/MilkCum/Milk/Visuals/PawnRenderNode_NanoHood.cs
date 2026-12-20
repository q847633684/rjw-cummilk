using System.Collections.Generic;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.Visuals;

public class PawnRenderNodeProperties_NanoHood : PawnRenderNodeProperties
{
    public PawnRenderNodeProperties_NanoHood()
    {
        nodeClass = typeof(PawnRenderNode_NanoHood);
        workerClass = typeof(PawnRenderNodeWorker_NanoHood);
        parentTagDef = PawnRenderNodeTagDefOf.Head;
        baseLayer = 80f;
        rotDrawMode = RotDrawMode.Fresh;
    }
}

public class PawnRenderNode_NanoHood : PawnRenderNode
{
    static readonly Dictionary<string, Graphic> BaseHoodGraphicCache = new();

    public PawnRenderNode_NanoHood(Pawn pawn, PawnRenderNodeProperties props, PawnRenderTree tree)
        : base(pawn, props, tree)
    {
    }

    public override GraphicMeshSet MeshSetFor(Pawn pawn)
        => HumanlikeMeshPoolUtility.GetHumanlikeHeadSetForPawn(pawn);

    public override Graphic GraphicFor(Pawn pawn)
    {
        Apparel suit = apparel ?? NanoBodysuitUtility.GetWornComp(pawn)?.parent as Apparel;
        Comp_NanoBodysuit comp = suit?.TryGetComp<Comp_NanoBodysuit>();
        string path = NanoBodysuitUtility.HoodPath(comp);
        if (path.NullOrEmpty()) return null;

        if (!BaseHoodGraphicCache.TryGetValue(path, out Graphic baseGraphic) || baseGraphic == null)
        {
            baseGraphic = GraphicDatabase.Get<Graphic_Multi>(path, ShaderDatabase.Cutout, Vector2.one, Color.white);
            if (baseGraphic == null) return null;
            BaseHoodGraphicCache[path] = baseGraphic;
        }

        return LatexApparelVisualCache.StylizeWornGraphic(baseGraphic, suit, isHood: true) ?? baseGraphic;
    }
}

public class PawnRenderNodeWorker_NanoHood : PawnRenderNodeWorker
{
    public override bool CanDrawNow(PawnRenderNode node, PawnDrawParms parms)
        => base.CanDrawNow(node, parms)
            && parms.pawn != null
            && parms.rotDrawMode == RotDrawMode.Fresh
            && node.PrimaryGraphic != null;
}
