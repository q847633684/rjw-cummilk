using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace BodyFluid.Latex;

public class PawnRenderNodeProperties_NanoRobe : PawnRenderNodeProperties
{
    public PawnRenderNodeProperties_NanoRobe()
    {
        nodeClass = typeof(PawnRenderNode_NanoRobe);
        workerClass = typeof(PawnRenderNodeWorker_NanoRobe);
        baseLayer = 40f;
        rotDrawMode = RotDrawMode.Fresh;
    }
}

public class PawnRenderNode_NanoRobe : PawnRenderNode
{
    static readonly object CacheLock = new();
    static readonly Dictionary<string, Graphic> Cache = new();

    public PawnRenderNode_NanoRobe(Pawn pawn, PawnRenderNodeProperties props, PawnRenderTree tree)
        : base(pawn, props, tree)
    {
    }

    public override Graphic GraphicFor(Pawn pawn)
    {
        Apparel suit = apparel ?? NanoBodysuitUtility.GetWornComp(pawn)?.parent as Apparel;
        Comp_NanoBodysuit comp = suit?.TryGetComp<Comp_NanoBodysuit>();
        if (comp == null || !comp.RobeWorn || comp.BodyForm == NanoBodyForm.None)
            return null;

        string path = "Things/Pawn/Humanlike/Apparel/BodyFluid_NanoRobe/LatexBodySuit";
        path = NanoBodysuitUtility.ResolveBodyGraphicPath(pawn, pawn?.story?.bodyType, path);
        Graphic baseGraphic;
        lock (CacheLock)
        {
            Cache.TryGetValue(path, out baseGraphic);
        }
        if (baseGraphic == null)
        {
            baseGraphic = GraphicDatabase.Get<Graphic_Multi>(path, ShaderDatabase.Cutout, Vector2.one, Color.white);
            if (baseGraphic == null) return null;
            lock (CacheLock)
            {
                Cache[path] = baseGraphic;
            }
        }

        return LatexApparelVisualCache.StylizeWornGraphic(baseGraphic, suit, isHood: false) ?? baseGraphic;
    }
}

public class PawnRenderNodeWorker_NanoRobe : PawnRenderNodeWorker
{
    public override bool CanDrawNow(PawnRenderNode node, PawnDrawParms parms)
        => base.CanDrawNow(node, parms)
            && parms.pawn != null
            && parms.rotDrawMode == RotDrawMode.Fresh
            && node.PrimaryGraphic != null;
}
