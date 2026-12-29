using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Latex;

public class PawnRenderNodeProperties_NanoHood : PawnRenderNodeProperties
{
    public PawnRenderNodeProperties_NanoHood()
    {
        nodeClass = typeof(PawnRenderNode_NanoHood);
        workerClass = typeof(PawnRenderNodeWorker_NanoHood);
        baseLayer = 80f;
        rotDrawMode = RotDrawMode.Fresh;
    }
}

public class PawnRenderNode_NanoHood : PawnRenderNode
{
    static readonly object BaseHoodCacheLock = new();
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

        Graphic baseGraphic;
        lock (BaseHoodCacheLock)
        {
            BaseHoodGraphicCache.TryGetValue(path, out baseGraphic);
        }
        if (baseGraphic == null)
        {
            baseGraphic = GraphicDatabase.Get<Graphic_Multi>(path, ShaderDatabase.Cutout, Vector2.one, Color.white);
            if (baseGraphic == null) return null;
            lock (BaseHoodCacheLock)
            {
                BaseHoodGraphicCache[path] = baseGraphic;
            }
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
