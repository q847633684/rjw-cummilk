using System;
using RimWorld;
using UnityEngine;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace Cumpilation.Bukkake.Visuals;

public class PawnRenderNodeProperties_BukkakeOverlay : PawnRenderNodeProperties
{
    public bool isHead;

    public PawnRenderNodeProperties_BukkakeOverlay()
    {
        nodeClass = typeof(PawnRenderNode_BukkakeOverlay);
        workerClass = typeof(PawnRenderNodeWorker_BukkakeOverlay);
    }
}

public class PawnRenderNode_BukkakeOverlay : PawnRenderNode
{
    static bool dragonHeadGeneResolved;
    static GeneDef dragonHeadGeneDef;

    Graphic[] tierGraphics;
    (HediffDef def, string folder, int opacityPct) cachedVariantKey;
    readonly float[] cachedLayerByFacing = { float.NaN, float.NaN, float.NaN, float.NaN };
    int cachedLayerTreeHash = -1;
    int cachedLayerTick = -1;

    public new PawnRenderNodeProperties_BukkakeOverlay Props => (PawnRenderNodeProperties_BukkakeOverlay)props;

    public PawnRenderNode_BukkakeOverlay(Pawn pawn, PawnRenderNodeProperties props, PawnRenderTree tree)
        : base(pawn, props, tree)
    {
    }

    static GeneDef DragonHeadGene
    {
        get
        {
            if (!dragonHeadGeneResolved)
            {
                dragonHeadGeneResolved = true;
                dragonHeadGeneDef = DefDatabase<GeneDef>.GetNamedSilentFail("BS_DragonHead");
            }
            return dragonHeadGeneDef;
        }
    }

    PawnRenderNode FindSiblingDragonHeadNode()
    {
        if (parent?.children == null || DragonHeadGene == null)
            return null;
        for (int i = 0; i < parent.children.Length; i++)
        {
            PawnRenderNode child = parent.children[i];
            if (child != null && child != this && child.gene?.def == DragonHeadGene)
                return child;
        }
        return null;
    }

    public override GraphicMeshSet MeshSetFor(Pawn pawn)
    {
        if (Props.isHead)
        {
            PawnRenderNode dragonSibling = FindSiblingDragonHeadNode();
            GraphicMeshSet siblingSet = dragonSibling?.MeshSetFor(pawn);
            if (siblingSet != null)
                return siblingSet;
            return HumanlikeMeshPoolUtility.GetHumanlikeHeadSetForPawn(pawn);
        }
        return HumanlikeMeshPoolUtility.GetHumanlikeBodySetForPawn(pawn);
    }

    public override Mesh GetMesh(PawnDrawParms parms)
    {
        if (Props.isHead && parms.pawn != null && parent != null)
        {
            PawnRenderNode dragonSibling = FindSiblingDragonHeadNode();
            GraphicMeshSet siblingSet = dragonSibling?.MeshSetFor(parms.pawn);
            if (siblingSet != null)
            {
                Mesh mesh = siblingSet.MeshAt(parms.facing);
                if (mesh != null && FlipGraphic(parms))
                    mesh = MeshPool.GridPlaneFlip(mesh);
                return mesh;
            }
        }
        return base.GetMesh(parms);
    }

    public override Color ColorFor(Pawn pawn)
    {
        float mult = Mathf.Clamp(global::Cumpilation.Settings.BukkakeOverlayOpacity, 0.1f, 1f);
        string defName = hediff?.def?.defName;
        Color c;
        if (defName == "Cumpilation_Hediff_SpunkkakeController")
            c = new Color(0.64f, 0.88f, 0.36f, 0.94f);
        else if (defName == "Cumpilation_Hediff_GirlcumkakeController")
            c = new Color(0.86f, 0.94f, 1.0f, 0.56f);
        else
            c = new Color(0.97f, 0.97f, 0.98f, 0.95f);
        c.a *= mult;
        return c;
    }

    string ResolveFolderKey(Pawn pawn)
    {
        if (Props.isHead) return "Head";
        string bt = pawn?.story?.bodyType?.defName;
        if (bt == "Female" || bt == "Thin" || bt == "Male" || bt == "Fat" || bt == "Hulk")
            return "Body/" + bt;
        return pawn != null && pawn.gender == Gender.Male ? "Body/Male" : "Body/Female";
    }

    void EnsureTiers(Pawn pawn)
    {
        int opPct = Mathf.RoundToInt(Mathf.Clamp(global::Cumpilation.Settings.BukkakeOverlayOpacity, 0.1f, 1f) * 100f);
        string folder = ResolveFolderKey(pawn);
        var key = (hediff?.def, folder, opPct);
        if (tierGraphics != null && cachedVariantKey.Equals(key)) return;

        cachedVariantKey = key;
        Color tint = ColorFor(pawn);
        Shader shader = ShaderDatabase.Transparent;
        tierGraphics = new Graphic[3];
        for (int t = 1; t <= 3; t++)
        {
            tierGraphics[t - 1] = GraphicDatabase.Get<Graphic_Multi>(
                "PW/Bukkake/" + folder + "/Splash_T" + t, shader, Vector2.one, tint);
        }
    }

    internal bool TryGetCachedLayer(Rot4 facing, int treeHash, int nowTick, out float layer)
    {
        int idx = facing.AsInt;
        if ((uint)idx < 4u && cachedLayerTreeHash == treeHash && cachedLayerTick >= 0 && nowTick - cachedLayerTick < 60)
        {
            float cached = cachedLayerByFacing[idx];
            if (!float.IsNaN(cached))
            {
                layer = cached;
                return true;
            }
        }
        layer = 0f;
        return false;
    }

    internal void StoreCachedLayer(Rot4 facing, int treeHash, int nowTick, float layer)
    {
        if (cachedLayerTreeHash != treeHash || cachedLayerTick < 0 || nowTick - cachedLayerTick >= 60)
        {
            cachedLayerByFacing[0] = float.NaN;
            cachedLayerByFacing[1] = float.NaN;
            cachedLayerByFacing[2] = float.NaN;
            cachedLayerByFacing[3] = float.NaN;
            cachedLayerTreeHash = treeHash;
            cachedLayerTick = nowTick;
        }
        int idx = facing.AsInt;
        if ((uint)idx < 4u)
            cachedLayerByFacing[idx] = layer;
    }

    public override Graphic GraphicFor(Pawn pawn)
    {
        EnsureTiers(pawn);
        return tierGraphics[0];
    }

    internal Graphic GetTierGraphic(Pawn pawn, int tier)
    {
        EnsureTiers(pawn);
        int idx = Mathf.Clamp(tier - 1, 0, 2);
        return tierGraphics[idx];
    }
}

public class PawnRenderNodeWorker_BukkakeOverlay : PawnRenderNodeWorker
{
    public override float LayerFor(PawnRenderNode node, PawnDrawParms parms)
    {
        float baseLayer = base.LayerFor(node, parms);
        if (!(node is PawnRenderNode_BukkakeOverlay overlay) || overlay.Props.isHead)
            return baseLayer;

        PawnRenderNode bodyNode = node.parent;
        int nowTick = Find.TickManager?.TicksGame ?? 0;
        int treeHash = ComputeLayerCacheHash(bodyNode, node.tree?.rootNode, parms.pawn);
        if (overlay.TryGetCachedLayer(parms.facing, treeHash, nowTick, out float cachedLayer))
            return cachedLayer;

        float maxBreastLayer = float.NegativeInfinity;
        PawnRenderNode apparelRoot = null;

        if (bodyNode?.children != null)
        {
            for (int i = 0; i < bodyNode.children.Length; i++)
            {
                PawnRenderNode child = bodyNode.children[i];
                if (child == null || child == node) continue;
                if (apparelRoot == null && child.Props?.tagDef == PawnRenderNodeTagDefOf.ApparelBody)
                {
                    apparelRoot = child;
                    continue;
                }
                if (!IsBreastNode(child, node)) continue;
                if (child.Worker != null && !child.Worker.CanDrawNow(child, parms)) continue;
                float childLayer = GetNodeLayer(child, parms);
                if (childLayer >= 0f && childLayer > maxBreastLayer)
                    maxBreastLayer = childLayer;
            }
        }

        if (apparelRoot == null)
            apparelRoot = FindChildByTag(node.tree?.rootNode, PawnRenderNodeTagDefOf.ApparelBody);

        float minApparelLayer = float.PositiveInfinity;
        float minApparelAboveBreasts = float.PositiveInfinity;
        if (apparelRoot?.children != null)
        {
            for (int i = 0; i < apparelRoot.children.Length; i++)
            {
                PawnRenderNode child = apparelRoot.children[i];
                if (child == null || child == node || !child.debugEnabled || child is PawnRenderNode_BukkakeOverlay) continue;
                if (child.Worker != null && !child.Worker.CanDrawNow(child, parms)) continue;
                float childLayer = GetNodeLayer(child, parms);
                if (childLayer < minApparelLayer)
                    minApparelLayer = childLayer;
                if (maxBreastLayer > float.NegativeInfinity && !IsBreastNode(child, node) && childLayer > maxBreastLayer && childLayer < minApparelAboveBreasts)
                    minApparelAboveBreasts = childLayer;
            }
        }

        float target = baseLayer;
        if (maxBreastLayer > float.NegativeInfinity)
            target = Mathf.Max(target, maxBreastLayer + 1.5f);

        if (minApparelLayer < float.PositiveInfinity)
        {
            float cap = (maxBreastLayer > float.NegativeInfinity && maxBreastLayer >= minApparelLayer)
                ? minApparelAboveBreasts
                : minApparelLayer;

            if (cap < float.PositiveInfinity && target >= cap)
            {
                target = (maxBreastLayer > float.NegativeInfinity && maxBreastLayer < cap)
                    ? Mathf.Min(cap - 0.25f, (maxBreastLayer + cap) * 0.5f)
                    : cap - 0.5f;
            }
        }

        overlay.StoreCachedLayer(parms.facing, treeHash, nowTick, target);
        return target;
    }

    static int ComputeLayerCacheHash(PawnRenderNode bodyNode, PawnRenderNode rootNode, Pawn pawn)
    {
        unchecked
        {
            int h = 17;
            h = h * 31 + (bodyNode?.children?.Length ?? 0);
            h = h * 31 + (rootNode?.children?.Length ?? 0);
            h = h * 31 + (pawn?.apparel?.WornApparelCount ?? 0);
            return h;
        }
    }

    static PawnRenderNode FindChildByTag(PawnRenderNode root, PawnRenderNodeTagDef tag)
    {
        if (root?.children == null || tag == null) return null;
        for (int i = 0; i < root.children.Length; i++)
        {
            PawnRenderNode child = root.children[i];
            if (child?.Props?.tagDef == tag) return child;
        }
        return null;
    }

    static bool IsBreastNode(PawnRenderNode child, PawnRenderNode self)
    {
        if (child == null || child == self || !child.debugEnabled) return false;
        string tag = child.Props?.tagDef?.defName;
        if (tag == "Breasts" || tag == "Nipples") return true;
        string label = child.Props?.debugLabel;
        if (string.IsNullOrEmpty(label)) return false;
        return label == "Breasts" || label == "Nipples" || label == "Breasts2" || label == "Nipples2"
               || label.EndsWith("_Breasts", StringComparison.Ordinal)
               || label.EndsWith("_Nipples", StringComparison.Ordinal)
               || label.EndsWith("_Breasts2", StringComparison.Ordinal)
               || label.EndsWith("_Nipples2", StringComparison.Ordinal);
    }

    static float GetNodeLayer(PawnRenderNode node, PawnDrawParms parms)
    {
        if (node.Props == null) return 0f;
        return node.Props.drawData != null
            ? node.Props.drawData.LayerForRot(parms.facing, node.Props.baseLayer)
            : node.Props.baseLayer;
    }

    public override bool CanDrawNow(PawnRenderNode node, PawnDrawParms parms)
    {
        if (!base.CanDrawNow(node, parms)) return false;
        if (parms.pawn == null) return false;
        if (parms.rotDrawMode == RotDrawMode.Dessicated) return false;
        if (!(node is PawnRenderNode_BukkakeOverlay overlay) || node.hediff == null) return false;
        if (overlay.Props.isHead && !global::Cumpilation.Settings.EnableBukkakeFaceOverlay) return false;
        if (!overlay.Props.isHead && !global::Cumpilation.Settings.EnableBukkakeBodyOverlay) return false;
        return BukkakeTierCache.GetTier(parms.pawn, node.hediff, overlay.Props.isHead) > 0;
    }

    protected override Material GetMaterial(PawnRenderNode node, PawnDrawParms parms)
    {
        if (node is PawnRenderNode_BukkakeOverlay overlay && node.hediff != null)
        {
            int tier = BukkakeTierCache.GetTier(parms.pawn, node.hediff, overlay.Props.isHead);
            if (tier > 0)
            {
                Material mat = overlay.GetTierGraphic(parms.pawn, tier)?.NodeGetMat(parms);
                if (mat != null)
                {
                    mat = BukkakeOverlayDryMaterial.ApplySurfaceDry(mat, node.hediff, overlay.Props.isHead, tier);
                    if (!parms.Portrait && parms.flags.FlagSet(PawnRenderFlags.Invisible))
                        mat = InvisibilityMatPool.GetInvisibleMat(mat);
                    return mat;
                }
            }
        }
        return base.GetMaterial(node, parms);
    }
}