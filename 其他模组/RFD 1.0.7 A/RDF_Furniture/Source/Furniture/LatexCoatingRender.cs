using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace RDF.Furniture
{
    // v0.17g15 coating renderer.
    //
    // Compatibility rules:
    // - Nodes remain owned by RDF_LiquidLatexCoating through HediffDef.renderNodeProperties.
    // - No global PawnRenderTree / PawnRenderer masking patch is used.
    // - Body/head/hair reuse the pawn's CURRENT graphics so the coating base always matches the pawn.
    // - Gloss is selected separately by BodyTypeDef (Female/Male/Thin/Fat/Hulk) instead of averaging shapes.
    // - Body coating and its gloss remain below body apparel.
    // - At stages 14-15 the pawn's own current head texture is copied into a separate cached
    //   coating texture with a transparent upper-face window. The source face keeps rendering
    //   normally underneath; no NL/Facial Animation render nodes are patched or promoted.
    // - Stages 1-13 retain the original p1 behavior: no head coating node is drawn at all.
    // - Sized Apparel anatomy stays authoritative and is handled by its existing optional bridge.
    public static class RDFLatexCoatingRenderUtility
    {
        public static readonly Color FallbackPurple = new Color(0.46f, 0.20f, 0.68f, 1f);

        public static int Stage(Pawn pawn)
        {
            return RDFLatexCoatingUtility.CoverageStage(pawn);
        }

        public static Color CoatingColor(Pawn pawn)
        {
            if (pawn != null && ModsConfig.IdeologyActive && pawn.story != null
                && pawn.story.favoriteColor != null)
            {
                Color favorite = pawn.story.favoriteColor.color;
                favorite.a = 1f;
                return favorite;
            }

            return FallbackPurple;
        }

        public static float BodyOpacityForStage(int stage)
        {
            if (stage <= 0) return 0f;
            if (stage <= 3) return 0.22f;
            if (stage <= 6) return 0.38f;
            if (stage <= 9) return 0.55f;
            if (stage <= 12) return 0.72f;
            if (stage == 13) return 0.82f;
            if (stage == 14) return 0.90f;
            return 0.98f;
        }

        public static float HeadOpacityForStage(int stage)
        {
            if (stage < 14) return 0f;
            // Use the normal head overlay at full opacity for 14-15 so it covers
            // Facial Animation eye details without any extra face-mask geometry.
            return 1.0f;
        }

        // Stronger gloss ramp using dedicated aligned highlight textures rather than
        // whitening the pawn's whole silhouette. This keeps the favorite color visible
        // while still giving a clear glossy/reflective latex look.
        public static float SheenOpacityForStage(int stage)
        {
            if (stage <= 0) return 0f;
            if (stage <= 3) return 0.28f;
            if (stage <= 6) return 0.42f;
            if (stage <= 9) return 0.58f;
            if (stage <= 12) return 0.74f;
            if (stage == 13) return 0.84f;
            if (stage == 14) return 0.93f;
            return 1.00f;
        }

        public static Graphic RecoloredTransparent(Graphic source, Pawn pawn, float opacity)
        {
            if (source == null || pawn == null || opacity <= 0f)
            {
                return null;
            }

            Color color = CoatingColor(pawn);
            color.a = Mathf.Clamp01(opacity);

            try
            {
                return source.GetColoredVersion(
                    ShaderTypeDefOf.Transparent.Shader,
                    color,
                    color
                );
            }
            catch
            {
                return null;
            }
        }

        public static Graphic SheenGraphic(string texPath, Graphic source, float opacity)
        {
            if (source == null || opacity <= 0f || string.IsNullOrEmpty(texPath))
            {
                return null;
            }

            try
            {
                Color shine = Color.white;
                shine.a = Mathf.Clamp01(opacity);
                return GraphicDatabase.Get<Graphic_Multi>(
                    texPath,
                    ShaderDatabase.TransparentPostLight,
                    source.drawSize,
                    shine
                );
            }
            catch
            {
                try
                {
                    Color fallback = Color.white;
                    fallback.a = Mathf.Clamp01(opacity);
                    return GraphicDatabase.Get<Graphic_Multi>(
                        texPath,
                        ShaderTypeDefOf.Transparent.Shader,
                        source.drawSize,
                        fallback
                    );
                }
                catch
                {
                    return null;
                }
            }
        }

        // Used by the optional Sized Apparel bridge. This preserves the source anatomy shader
        // and alpha silhouette, and changes only its color toward the coating color. The anatomy
        // itself is never made transparent and its exact current texture/type remains authoritative.
        public static Graphic RecoloredOpaqueBlend(Graphic source, Pawn pawn, float blend)
        {
            if (source == null || pawn == null || blend <= 0f)
            {
                return source;
            }

            try
            {
                float t = Mathf.Clamp01(blend);
                Color coat = CoatingColor(pawn);
                coat.a = 1f;

                Color c1 = Color.Lerp(source.Color, coat, t);
                Color c2 = Color.Lerp(source.ColorTwo, coat, t);
                c1.a = 1f;
                c2.a = 1f;

                return source.GetColoredVersion(source.Shader, c1, c2);
            }
            catch
            {
                return source;
            }
        }

        public static Graphic BodyGraphic(Pawn pawn, PawnRenderTree tree)
        {
            if (pawn == null || tree == null)
            {
                return null;
            }

            PawnRenderNode node;
            if (tree.TryGetNodeByTag(PawnRenderNodeTagDefOf.Body, out node) && node != null)
            {
                return node.GraphicFor(pawn);
            }
            return null;
        }

        public static Graphic HeadGraphic(Pawn pawn, PawnRenderTree tree)
        {
            if (pawn == null || tree == null)
            {
                return null;
            }

            PawnRenderNode node;
            if (tree.TryGetNodeByTag(PawnRenderNodeTagDefOf.Head, out node) && node != null)
            {
                return node.GraphicFor(pawn);
            }
            return null;
        }



        public static string BodyTypeGlossPath(Pawn pawn)
        {
            string bodyType = "Female";
            try
            {
                if (pawn != null && pawn.story != null && pawn.story.bodyType != null
                    && !string.IsNullOrEmpty(pawn.story.bodyType.defName))
                {
                    bodyType = pawn.story.bodyType.defName;
                }
            }
            catch
            {
                bodyType = "Female";
            }

            if (bodyType == "Male") return "RDF/Coating/BodyTypeGloss/Male";
            if (bodyType == "Thin") return "RDF/Coating/BodyTypeGloss/Thin";
            if (bodyType == "Fat") return "RDF/Coating/BodyTypeGloss/Fat";
            if (bodyType == "Hulk") return "RDF/Coating/BodyTypeGloss/Hulk";
            return "RDF/Coating/BodyTypeGloss/Female";
        }

        public static Graphic BodyTypeGlossGraphic(Pawn pawn, PawnRenderTree tree, float opacity)
        {
            if (pawn == null || tree == null || opacity <= 0f)
            {
                return null;
            }

            Graphic body = BodyGraphic(pawn, tree);
            if (body == null)
            {
                return null;
            }

            try
            {
                Color shine = Color.white;
                shine.a = Mathf.Clamp01(opacity);
                return GraphicDatabase.Get<Graphic_Multi>(
                    BodyTypeGlossPath(pawn),
                    ShaderDatabase.TransparentPostLight,
                    body.drawSize,
                    shine
                );
            }
            catch
            {
                try
                {
                    Color shine = Color.white;
                    shine.a = Mathf.Clamp01(opacity);
                    return GraphicDatabase.Get<Graphic_Multi>(
                        BodyTypeGlossPath(pawn),
                        ShaderTypeDefOf.Transparent.Shader,
                        body.drawSize,
                        shine
                    );
                }
                catch
                {
                    return null;
                }
            }
        }

        public static Graphic HairGraphic(Pawn pawn, PawnRenderTree tree)
        {
            if (pawn == null || tree == null || tree.rootNode == null)
            {
                return null;
            }

            PawnRenderNode hair = FindFirstHairNode(tree.rootNode);
            return hair == null ? null : hair.GraphicFor(pawn);
        }

        private static PawnRenderNode FindFirstHairNode(PawnRenderNode node)
        {
            if (node == null)
            {
                return null;
            }

            if (node is PawnRenderNode_Hair)
            {
                return node;
            }

            if (node.children != null)
            {
                for (int i = 0; i < node.children.Length; i++)
                {
                    PawnRenderNode result = FindFirstHairNode(node.children[i]);
                    if (result != null)
                    {
                        return result;
                    }
                }
            }

            return null;
        }
    }


    // Stage-14/15 face-window implementation (p11e much lower upper edge / eyebrow-level opening).
    //
    // This does NOT edit Facial Animation, the pawn render tree, or the source head graphic.
    // It creates a separate cached Texture2D from the exact current head material texture,
    // cuts a transparent goggle-shaped window into that copy, and tints the copy with the
    // normal RDF coating color. The face underneath therefore remains authoritative.
    public static class RDFLatexHeadWindowGraphicCache
    {
        private static readonly Dictionary<string, Graphic> GraphicCache = new Dictionary<string, Graphic>();
        private static readonly Dictionary<string, Texture2D> TextureCache = new Dictionary<string, Texture2D>();

        public static Graphic Get(Graphic source, Pawn pawn)
        {
            if (source == null || pawn == null) return null;

            Color coat = RDFLatexCoatingRenderUtility.CoatingColor(pawn);
            coat.a = 1f;
            Color32 c = (Color32)coat;
            string key = SourceKey(source) + "_" + c.r + "_" + c.g + "_" + c.b + "_" + c.a;

            Graphic cached;
            if (GraphicCache.TryGetValue(key, out cached)) return cached;

            try
            {
                cached = new Graphic_RDFLatexHeadWindow(source, coat, TextureCache);
                GraphicCache[key] = cached;
                return cached;
            }
            catch (Exception ex)
            {
                Log.WarningOnce("[RDF] Could not build latex head-window graphic; using sealed p1 head fallback. " + ex.Message, 58149203);
                return RDFLatexCoatingRenderUtility.RecoloredTransparent(source, pawn, 1f);
            }
        }

        private static string SourceKey(Graphic source)
        {
            try
            {
                Material south = source.MatAt(Rot4.South);
                Material east = source.MatAt(Rot4.East);
                Material north = source.MatAt(Rot4.North);
                int s = south != null && south.mainTexture != null ? south.mainTexture.GetInstanceID() : 0;
                int e = east != null && east.mainTexture != null ? east.mainTexture.GetInstanceID() : 0;
                int n = north != null && north.mainTexture != null ? north.mainTexture.GetInstanceID() : 0;
                return s + "_" + e + "_" + n + "_" + source.drawSize.x + "_" + source.drawSize.y;
            }
            catch
            {
                return source.GetHashCode().ToString();
            }
        }
    }

    public sealed class Graphic_RDFLatexHeadWindow : Graphic
    {
        private readonly Graphic source;
        private readonly Graphic fallback;
        private readonly Color coatColor;
        private readonly Dictionary<string, Texture2D> textureCache;
        private Material north;
        private Material east;
        private Material south;
        private Material west;

        public Graphic_RDFLatexHeadWindow(Graphic source, Color coatColor, Dictionary<string, Texture2D> textureCache)
        {
            this.source = source;
            this.coatColor = coatColor;
            this.textureCache = textureCache;
            this.drawSize = source.drawSize;
            this.data = source.data;
            this.path = source.path;
            this.maskPath = source.maskPath;
            this.color = coatColor;
            this.colorTwo = coatColor;
            this.fallback = source.GetColoredVersion(ShaderTypeDefOf.Transparent.Shader, coatColor, coatColor);
        }

        public override Material MatNorth { get { return north ?? (north = BuildMaterial(Rot4.North)); } }
        public override Material MatEast  { get { return east  ?? (east  = BuildMaterial(Rot4.East));  } }
        public override Material MatSouth { get { return south ?? (south = BuildMaterial(Rot4.South)); } }
        public override Material MatWest  { get { return west  ?? (west  = BuildMaterial(Rot4.West));  } }
        public override Material MatSingle { get { return MatSouth; } }
        public override bool WestFlipped { get { return source.WestFlipped; } }
        public override bool EastFlipped { get { return source.EastFlipped; } }
        public override bool ShouldDrawRotated { get { return source.ShouldDrawRotated; } }
        public override float DrawRotatedExtraAngleOffset { get { return source.DrawRotatedExtraAngleOffset; } }
        public override Mesh MeshAt(Rot4 rot) { return source.MeshAt(rot); }

        private Material BuildMaterial(Rot4 rot)
        {
            try
            {
                // Back view has no face, so retain the original sealed p1 coating there.
                if (rot == Rot4.North) return fallback.MatAt(rot);

                Material sourceMat = source.MatAt(rot);
                Texture2D sourceTex = sourceMat == null ? null : sourceMat.mainTexture as Texture2D;
                if (sourceTex == null) return fallback.MatAt(rot);

                string texKey = sourceTex.GetInstanceID() + "_" + (rot.IsHorizontal ? "side" : "south");
                Texture2D cutout;
                if (!textureCache.TryGetValue(texKey, out cutout))
                {
                    cutout = MakeCutoutCopy(sourceTex, rot);
                    textureCache[texKey] = cutout;
                }
                if (cutout == null) return fallback.MatAt(rot);

                MaterialRequest req = default(MaterialRequest);
                req.mainTex = cutout;
                req.shader = ShaderTypeDefOf.Transparent.Shader;
                req.color = coatColor;
                req.colorTwo = coatColor;
                return MaterialPool.MatFrom(req);
            }
            catch
            {
                return fallback.MatAt(rot);
            }
        }

        private static Texture2D MakeCutoutCopy(Texture2D sourceTex, Rot4 rot)
        {
            int width = sourceTex.width;
            int height = sourceTex.height;
            if (width <= 0 || height <= 0) return null;

            Color32[] pixels = null;
            try
            {
                pixels = sourceTex.GetPixels32();
            }
            catch
            {
                // Some game textures are not CPU-readable. Copy through a RenderTexture so
                // the original vanilla/current head asset remains untouched.
                RenderTexture previous = RenderTexture.active;
                RenderTexture rt = null;
                try
                {
                    rt = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32);
                    Graphics.Blit(sourceTex, rt);
                    RenderTexture.active = rt;
                    Texture2D readable = new Texture2D(width, height, TextureFormat.ARGB32, false);
                    readable.ReadPixels(new Rect(0f, 0f, width, height), 0, 0, false);
                    readable.Apply(false, false);
                    pixels = readable.GetPixels32();
                    UnityEngine.Object.Destroy(readable);
                }
                finally
                {
                    RenderTexture.active = previous;
                    if (rt != null) RenderTexture.ReleaseTemporary(rt);
                }
            }

            if (pixels == null || pixels.Length != width * height) return null;

            for (int y = 0; y < height; y++)
            {
                float v = (y + 0.5f) / height;
                for (int x = 0; x < width; x++)
                {
                    float u = (x + 0.5f) / width;
                    if (InsideFaceWindow(u, v, rot))
                    {
                        int index = y * width + x;
                        Color32 px = pixels[index];
                        px.a = 0;
                        pixels[index] = px;
                    }
                }
            }

            Texture2D result = new Texture2D(width, height, TextureFormat.ARGB32, false);
            result.name = "RDF_LatexHeadWindow_" + sourceTex.name + "_" + rot.AsInt;
            result.filterMode = sourceTex.filterMode;
            result.wrapMode = sourceTex.wrapMode;
            result.SetPixels32(pixels);
            result.Apply(false, true);
            return result;
        }

        private static bool InsideFaceWindow(float u, float v, Rot4 rot)
        {
            if (rot == Rot4.South)
            {
                // p11e: keep the width and lower underside, but move the upper edge much farther down
                // so the opening starts around the eyebrows instead of the forehead.
                bool left = Ellipse(u, v, 0.37f, 0.455f, 0.165f, 0.065f);
                bool right = Ellipse(u, v, 0.63f, 0.455f, 0.165f, 0.065f);
                bool bridge = u >= 0.458f && u <= 0.542f && v >= 0.455f && v <= 0.490f;
                bool noseDrop = u >= 0.482f && u <= 0.518f && v >= 0.425f && v <= 0.485f;
                return left || right || bridge || noseDrop;
            }

            if (rot.IsHorizontal)
            {
                // p11e: same idea for the side view; keep the lower edge but pull the upper edge down strongly.
                bool eye = Ellipse(u, v, 0.50f, 0.455f, 0.180f, 0.065f);
                bool nose = u >= 0.458f && u <= 0.602f && v >= 0.435f && v <= 0.485f;
                return eye || nose;
            }

            return false;
        }

        private static bool Ellipse(float u, float v, float cx, float cy, float rx, float ry)
        {
            float dx = (u - cx) / rx;
            float dy = (v - cy) / ry;
            return dx * dx + dy * dy <= 1f;
        }
    }

    public abstract class PawnRenderNode_LatexCoatingBase : PawnRenderNode
    {
        protected PawnRenderNode_LatexCoatingBase(Pawn pawn, PawnRenderNodeProperties props, PawnRenderTree tree)
            : base(pawn, props, tree)
        {
        }

        protected abstract Graphic SourceGraphic(Pawn pawn);
        protected abstract float Opacity(Pawn pawn);

        public override Graphic GraphicFor(Pawn pawn)
        {
            return RDFLatexCoatingRenderUtility.RecoloredTransparent(
                SourceGraphic(pawn),
                pawn,
                Opacity(pawn)
            );
        }
    }

    public class PawnRenderNode_LatexCoatingBody : PawnRenderNode_LatexCoatingBase
    {
        public PawnRenderNode_LatexCoatingBody(Pawn pawn, PawnRenderNodeProperties props, PawnRenderTree tree)
            : base(pawn, props, tree) { }

        protected override Graphic SourceGraphic(Pawn pawn)
        {
            return RDFLatexCoatingRenderUtility.BodyGraphic(pawn, tree);
        }

        protected override float Opacity(Pawn pawn)
        {
            return RDFLatexCoatingRenderUtility.BodyOpacityForStage(RDFLatexCoatingRenderUtility.Stage(pawn));
        }
    }

    public class PawnRenderNode_LatexCoatingBodySheen : PawnRenderNode
    {
        public PawnRenderNode_LatexCoatingBodySheen(Pawn pawn, PawnRenderNodeProperties props, PawnRenderTree tree)
            : base(pawn, props, tree) { }

        public override Graphic GraphicFor(Pawn pawn)
        {
            int stage = RDFLatexCoatingRenderUtility.Stage(pawn);
            return RDFLatexCoatingRenderUtility.BodyTypeGlossGraphic(
                pawn,
                tree,
                RDFLatexCoatingRenderUtility.SheenOpacityForStage(stage)
            );
        }
    }

    public class PawnRenderNode_LatexCoatingHead : PawnRenderNode_LatexCoatingBase
    {
        public PawnRenderNode_LatexCoatingHead(Pawn pawn, PawnRenderNodeProperties props, PawnRenderTree tree)
            : base(pawn, props, tree) { }

        protected override Graphic SourceGraphic(Pawn pawn)
        {
            return RDFLatexCoatingRenderUtility.HeadGraphic(pawn, tree);
        }

        protected override float Opacity(Pawn pawn)
        {
            return RDFLatexCoatingRenderUtility.HeadOpacityForStage(RDFLatexCoatingRenderUtility.Stage(pawn));
        }

        public override Graphic GraphicFor(Pawn pawn)
        {
            if (pawn == null || RDFLatexCoatingRenderUtility.Stage(pawn) < 14) return null;
            Graphic source = SourceGraphic(pawn);
            return RDFLatexHeadWindowGraphicCache.Get(source, pawn);
        }
    }

    public class PawnRenderNode_LatexCoatingHeadSheen : PawnRenderNode
    {
        public PawnRenderNode_LatexCoatingHeadSheen(Pawn pawn, PawnRenderNodeProperties props, PawnRenderTree tree)
            : base(pawn, props, tree) { }

        public override Graphic GraphicFor(Pawn pawn)
        {
            int stage = RDFLatexCoatingRenderUtility.Stage(pawn);
            if (stage < 14)
            {
                return null;
            }

            return RDFLatexCoatingRenderUtility.SheenGraphic(
                "RDF/Coating/HeadGloss",
                RDFLatexCoatingRenderUtility.HeadGraphic(pawn, tree),
                RDFLatexCoatingRenderUtility.SheenOpacityForStage(stage)
            );
        }
    }


    public class PawnRenderNode_LatexCoatingHair : PawnRenderNode_LatexCoatingBase
    {
        public PawnRenderNode_LatexCoatingHair(Pawn pawn, PawnRenderNodeProperties props, PawnRenderTree tree)
            : base(pawn, props, tree) { }

        protected override Graphic SourceGraphic(Pawn pawn)
        {
            return RDFLatexCoatingRenderUtility.HairGraphic(pawn, tree);
        }

        protected override float Opacity(Pawn pawn)
        {
            return RDFLatexCoatingRenderUtility.HeadOpacityForStage(RDFLatexCoatingRenderUtility.Stage(pawn));
        }
    }

    public class PawnRenderNodeWorker_LatexCoatingBody : PawnRenderNodeWorker
    {
        public override bool CanDrawNow(PawnRenderNode node, PawnDrawParms parms)
        {
            if (!base.CanDrawNow(node, parms))
            {
                return false;
            }

            return parms.pawn != null
                && RDFLatexCoatingRenderUtility.Stage(parms.pawn) > 0;
        }
    }

    public class PawnRenderNodeWorker_LatexCoatingHead : PawnRenderNodeWorker
    {
        public override bool CanDrawNow(PawnRenderNode node, PawnDrawParms parms)
        {
            if (!base.CanDrawNow(node, parms))
            {
                return false;
            }

            return parms.pawn != null
                && RDFLatexCoatingRenderUtility.Stage(parms.pawn) >= 14;
        }
    }
}
