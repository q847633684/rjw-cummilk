using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;
using RimWorld;
using BodyFluid.Core;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Latex;

public enum LatexVisualMode : byte
{
    None = 0,
    ActiveOpaque = 1,
    ActiveTransparent = 2,
    Sheer = 3,
    Glossy = 4,
}

public readonly struct ApparelVisualParams : IEquatable<ApparelVisualParams>
{
    public readonly LatexVisualMode Mode;
    public readonly LivingLatexLineage Lineage;
    public readonly float AlphaScale;
    public readonly float GlossBoost;
    public readonly float DarkenFactor;
    public readonly Color Tint;

    public ApparelVisualParams(
        LatexVisualMode mode,
        LivingLatexLineage lineage,
        float alphaScale,
        float glossBoost,
        float darkenFactor,
        Color tint)
    {
        Mode = mode;
        Lineage = lineage;
        AlphaScale = alphaScale;
        GlossBoost = glossBoost;
        DarkenFactor = darkenFactor;
        Tint = tint;
    }

    public static ApparelVisualParams FromPreset(
        LatexVisualMode mode,
        LivingLatexLineage lineage = LivingLatexLineage.None,
        DefModExtension_ApparelVisualStyle ext = null)
    {
        float defaultAlpha = mode switch
        {
            LatexVisualMode.ActiveTransparent => 0.52f,
            LatexVisualMode.Sheer => 0.45f,
            _ => 1f,
        };
        float defaultGloss = mode switch
        {
            LatexVisualMode.ActiveTransparent => 0.30f,
            LatexVisualMode.Sheer => 0.30f,
            LatexVisualMode.Glossy => 0.28f,
            _ => 0f,
        };
        float defaultDarken = mode switch
        {
            LatexVisualMode.ActiveOpaque => 0.66f,
            LatexVisualMode.ActiveTransparent => 0.68f,
            _ => 1f,
        };

        float alpha = ext != null && ext.alphaScale >= 0f ? ext.alphaScale : defaultAlpha;
        float gloss = ext != null && ext.glossBoost >= 0f ? ext.glossBoost : defaultGloss;
        float darken = ext != null && ext.darkenFactor >= 0f ? ext.darkenFactor : defaultDarken;
        Color tint = ext != null ? ext.tint : Color.white;
        return new ApparelVisualParams(mode, lineage, alpha, gloss, darken, tint);
    }

    static int Q(float v) => Mathf.RoundToInt(v * 100f);

    static bool SameColor32(Color a, Color b)
    {
        Color32 ca = a;
        Color32 cb = b;
        return ca.r == cb.r && ca.g == cb.g && ca.b == cb.b && ca.a == cb.a;
    }

    public bool Equals(ApparelVisualParams other)
        => Mode == other.Mode
           && Lineage == other.Lineage
           && Q(AlphaScale) == Q(other.AlphaScale)
           && Q(GlossBoost) == Q(other.GlossBoost)
           && Q(DarkenFactor) == Q(other.DarkenFactor)
           && SameColor32(Tint, other.Tint);

    public override bool Equals(object obj) => obj is ApparelVisualParams other && Equals(other);

    public override int GetHashCode()
    {
        unchecked
        {
            Color32 c = Tint;
            int hash = (int)Mode;
            hash = (hash * 397) ^ (int)Lineage;
            hash = (hash * 397) ^ Q(AlphaScale);
            hash = (hash * 397) ^ Q(GlossBoost);
            hash = (hash * 397) ^ Q(DarkenFactor);
            hash = (hash * 397) ^ c.GetHashCode();
            return hash;
        }
    }
}

/// <summary>
/// Apparel look driven by XML DefModExtension_ApparelVisualStyle.
/// Only BodyFluid_NanoBodysuit may override that look at runtime.
/// Pixel stylizer restores latex highlights; results are cached per source texture.
/// </summary>
public static class LatexApparelVisualCache
{
    readonly struct TexCacheKey : IEquatable<TexCacheKey>
    {
        public readonly int InstanceId;
        public readonly ApparelVisualParams Params;

        public TexCacheKey(int instanceId, ApparelVisualParams visualParams)
        {
            InstanceId = instanceId;
            Params = visualParams;
        }

        public bool Equals(TexCacheKey other)
            => InstanceId == other.InstanceId && Params.Equals(other.Params);

        public override bool Equals(object obj) => obj is TexCacheKey other && Equals(other);

        public override int GetHashCode()
        {
            unchecked
            {
                return (InstanceId * 397) ^ Params.GetHashCode();
            }
        }
    }

    readonly struct GraphicCacheKey : IEquatable<GraphicCacheKey>
    {
        public readonly string Path;
        public readonly Vector2 DrawSize;
        public readonly Color Color;
        public readonly Color ColorTwo;
        public readonly ApparelVisualParams Params;

        public GraphicCacheKey(
            string path,
            Vector2 drawSize,
            Color color,
            Color colorTwo,
            ApparelVisualParams visualParams)
        {
            Path = path ?? string.Empty;
            DrawSize = drawSize;
            Color = color;
            ColorTwo = colorTwo;
            Params = visualParams;
        }

        public bool Equals(GraphicCacheKey other)
            => string.Equals(Path, other.Path, StringComparison.Ordinal)
               && DrawSize == other.DrawSize
               && Color == other.Color
               && ColorTwo == other.ColorTwo
               && Params.Equals(other.Params);

        public override bool Equals(object obj) => obj is GraphicCacheKey other && Equals(other);

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = Path.GetHashCode();
                hash = (hash * 397) ^ DrawSize.GetHashCode();
                hash = (hash * 397) ^ Color.GetHashCode();
                hash = (hash * 397) ^ ColorTwo.GetHashCode();
                hash = (hash * 397) ^ Params.GetHashCode();
                return hash;
            }
        }
    }

    static readonly object CacheLock = new();
    static readonly Dictionary<TexCacheKey, Texture2D> TextureCache = new();
    static readonly Dictionary<GraphicCacheKey, Graphic_LatexStylizedMulti> GraphicCache = new();
    static readonly Dictionary<GroundLineageKey, Graphic> GroundLineageCache = new();

    readonly struct GroundLineageKey : IEquatable<GroundLineageKey>
    {
        public readonly string Path;
        public readonly LatexVisualMode Mode;
        public readonly LivingLatexLineage Lineage;
        public readonly Color Color;
        public readonly Vector2 DrawSize;

        public GroundLineageKey(string path, LatexVisualMode mode, LivingLatexLineage lineage, Color color, Vector2 drawSize)
        {
            Path = path ?? string.Empty;
            Mode = mode;
            Lineage = lineage;
            Color = color;
            DrawSize = drawSize;
        }

        public bool Equals(GroundLineageKey other)
            => string.Equals(Path, other.Path, StringComparison.Ordinal)
               && Mode == other.Mode
               && Lineage == other.Lineage
               && Color == other.Color
               && DrawSize == other.DrawSize;

        public override bool Equals(object obj) => obj is GroundLineageKey other && Equals(other);

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = Path.GetHashCode();
                hash = (hash * 397) ^ (int)Mode;
                hash = (hash * 397) ^ (int)Lineage;
                hash = (hash * 397) ^ Color.GetHashCode();
                hash = (hash * 397) ^ DrawSize.GetHashCode();
                return hash;
            }
        }
    }

    public static bool IsTransparent(LatexVisualMode mode)
        => mode == LatexVisualMode.ActiveTransparent || mode == LatexVisualMode.Sheer;

    internal static void ClearTransientCaches()
    {
        lock (CacheLock)
        {
            // 只丢引用。Graphic_ActiveLatexSingle 等会继续握着旧材质，Destroy 会粉图。
            TextureCache.Clear();
            GraphicCache.Clear();
            GroundLineageCache.Clear();
        }
    }

    public static LatexVisualMode GetDeclaredVisualMode(ThingDef def)
    {
        if (def == null) return LatexVisualMode.None;

        LatexVisualMode extMode = def.GetModExtension<DefModExtension_ApparelVisualStyle>()?.visualMode
            ?? LatexVisualMode.None;
        if (extMode != LatexVisualMode.None)
            return extMode;

        CompProperties_LivingLatexSuit suitProps = def.GetCompProperties<CompProperties_LivingLatexSuit>();
        return suitProps?.visualMode ?? LatexVisualMode.None;
    }

    public static NanoVisualStyle DefaultNanoStyleFor(ThingDef def)
        => IsTransparent(GetDeclaredVisualMode(def))
            ? NanoVisualStyle.Transparent
            : NanoVisualStyle.Obsidian;

    public static bool UsesRuntimeNanoStyle(ThingDef def)
    {
        string n = def?.defName;
        if (n.NullOrEmpty()) return false;
        if (n == "BodyFluid_NanoBodysuit" || n.StartsWith("BodyFluid_NanoBodysuit_"))
            return true;
        return n.StartsWith("LL_LivingLatex");
    }

    public static bool UsesFullNanoStyleMenu(ThingDef def)
    {
        string n = def?.defName;
        return n != null
            && (n == "BodyFluid_NanoBodysuit" || n.StartsWith("BodyFluid_NanoBodysuit_"));
    }

    public static LatexVisualMode GetVisualMode(Apparel apparel, bool isHood = false)
    {
        if (apparel == null) return LatexVisualMode.None;

        if (UsesRuntimeNanoStyle(apparel.def))
        {
            Comp_NanoBodysuit nano = apparel.TryGetComp<Comp_NanoBodysuit>();
            if (nano != null)
            {
                NanoVisualStyle style = isHood ? nano.HoodStyle : nano.BodyStyle;
                return style switch
                {
                    NanoVisualStyle.Base => LatexVisualMode.None,
                    NanoVisualStyle.Obsidian => LatexVisualMode.ActiveOpaque,
                    NanoVisualStyle.Transparent => LatexVisualMode.ActiveTransparent,
                    NanoVisualStyle.Invisible => LatexVisualMode.None,
                    _ => LatexVisualMode.ActiveOpaque,
                };
            }
        }

        return GetDeclaredVisualMode(apparel.def);
    }

    public static ApparelVisualParams ResolveVisualParams(Apparel apparel, bool isHood = false)
    {
        LatexVisualMode mode = GetVisualMode(apparel, isHood);
        if (mode == LatexVisualMode.None)
            return ApparelVisualParams.FromPreset(LatexVisualMode.None);

        LivingLatexLineage lineage = apparel.TryGetComp<Comp_LivingLatexSuit>()?.lineage ?? LivingLatexLineage.None;
        DefModExtension_ApparelVisualStyle ext = apparel.def?.GetModExtension<DefModExtension_ApparelVisualStyle>();
        return ApparelVisualParams.FromPreset(mode, lineage, ext);
    }

    public static Color GetLineageTint(LivingLatexLineage lineage) => lineage switch
    {
        LivingLatexLineage.HumanMilk => new Color(1.00f, 0.99f, 0.96f, 1f),
        LivingLatexLineage.Cum => new Color(0.96f, 0.98f, 1.00f, 1f),
        LivingLatexLineage.GirlCum => new Color(1.00f, 0.95f, 0.98f, 1f),
        _ => new Color(1.00f, 1.00f, 1.00f, 1f),
    };

    public static Graphic StylizeWornGraphic(Graphic graphic, Apparel apparel, bool isHood = false)
    {
        if (graphic == null || apparel == null) return graphic;

        ApparelVisualParams visualParams = ResolveVisualParams(apparel, isHood);
        if (visualParams.Mode == LatexVisualMode.None) return graphic;

        if (graphic is Graphic_LatexStylizedMulti existing)
        {
            if (existing.Params.Equals(visualParams))
                return existing;
            graphic = existing.Source;
        }

        if (graphic is not Graphic_Multi multi)
            return graphic;

        var key = new GraphicCacheKey(multi.path, multi.drawSize, multi.color, multi.colorTwo, visualParams);
        lock (CacheLock)
        {
            if (GraphicCache.TryGetValue(key, out Graphic_LatexStylizedMulti cached) && cached != null)
                return cached;
        }

        var created = new Graphic_LatexStylizedMulti(multi, visualParams, multi.color, multi.colorTwo);
        lock (CacheLock)
        {
            GraphicCache[key] = created;
        }
        return created;
    }

    public static Graphic StylizeGroundGraphic(Graphic graphic, Apparel apparel)
    {
        if (graphic == null || apparel == null) return graphic;

        LivingLatexLineage lineage = apparel.TryGetComp<Comp_LivingLatexSuit>()?.lineage ?? LivingLatexLineage.None;
        if (lineage == LivingLatexLineage.None) return graphic;

        LatexVisualMode mode = GetDeclaredVisualMode(apparel.def);
        if (mode == LatexVisualMode.None) return graphic;

        ApparelVisualParams visualParams = ApparelVisualParams.FromPreset(
            mode,
            lineage,
            apparel.def.GetModExtension<DefModExtension_ApparelVisualStyle>());
        var key = new GroundLineageKey(graphic.path, mode, lineage, graphic.color, graphic.drawSize);
        lock (CacheLock)
        {
            if (GroundLineageCache.TryGetValue(key, out Graphic cached) && cached != null)
                return cached;
        }

        Texture2D srcTex = ContentFinder<Texture2D>.Get(graphic.path, reportFailure: false);
        if (srcTex == null) return graphic;

        var created = new Graphic_LatexGroundSingle(graphic, visualParams, srcTex);
        lock (CacheLock)
        {
            GroundLineageCache[key] = created;
        }
        return created;
    }

    public static Texture2D GetOrCreateTexture(Texture2D src, LatexVisualMode mode, LivingLatexLineage lineage)
        => GetOrCreateTexture(src, ApparelVisualParams.FromPreset(mode, lineage));

    public static Texture2D GetOrCreateTexture(Texture2D src, ApparelVisualParams visualParams)
    {
        if (src == null || visualParams.Mode == LatexVisualMode.None) return src;

        var key = new TexCacheKey(src.GetInstanceID(), visualParams);
        lock (CacheLock)
        {
            if (TextureCache.TryGetValue(key, out Texture2D cached) && cached != null)
                return cached;
        }

        int w = src.width;
        int h = src.height;
        Color32[] pixels = ReadPixelsSafe(src);
        if (pixels == null || pixels.Length == 0)
            return src;

        Color lineageTint = GetLineageTint(visualParams.Lineage);
        Color combinedTint = new(
            lineageTint.r * visualParams.Tint.r,
            lineageTint.g * visualParams.Tint.g,
            lineageTint.b * visualParams.Tint.b,
            1f);

        for (int i = 0; i < pixels.Length; i++)
        {
            Color32 p = pixels[i];
            if (p.a == 0) continue;

            float r = p.r / 255f;
            float g = p.g / 255f;
            float b = p.b / 255f;
            float a = p.a / 255f;
            float lum = (r + g + b) / 3f;

            float outR, outG, outB, outA;
            switch (visualParams.Mode)
            {
                case LatexVisualMode.ActiveOpaque:
                {
                    float darkR = Mathf.Pow(r, 1.15f) * visualParams.DarkenFactor;
                    float darkG = Mathf.Pow(g, 1.15f) * visualParams.DarkenFactor;
                    float darkB = Mathf.Pow(b, 1.15f) * visualParams.DarkenFactor;
                    float hi = Mathf.Clamp01((lum - 0.36f) / 0.30f);
                    float hiR = Mathf.Clamp01(r * 1.24f);
                    float hiG = Mathf.Clamp01(g * 1.24f);
                    float hiB = Mathf.Clamp01(b * 1.24f);
                    outR = Mathf.Clamp01(Mathf.Lerp(darkR, hiR, hi) * combinedTint.r);
                    outG = Mathf.Clamp01(Mathf.Lerp(darkG, hiG, hi) * combinedTint.g);
                    outB = Mathf.Clamp01(Mathf.Lerp(darkB, hiB, hi) * combinedTint.b);
                    outA = a;
                    break;
                }
                case LatexVisualMode.ActiveTransparent:
                {
                    float hi = Mathf.Clamp01((lum - 0.38f) / 0.30f);
                    float baseR = r * visualParams.DarkenFactor * combinedTint.r;
                    float baseG = g * visualParams.DarkenFactor * combinedTint.g;
                    float baseB = b * visualParams.DarkenFactor * combinedTint.b;
                    float hiR = Mathf.Clamp01(r * 1.25f) * combinedTint.r;
                    float hiG = Mathf.Clamp01(g * 1.25f) * combinedTint.g;
                    float hiB = Mathf.Clamp01(b * 1.25f) * combinedTint.b;
                    outR = Mathf.Clamp01(Mathf.Lerp(baseR, hiR, hi));
                    outG = Mathf.Clamp01(Mathf.Lerp(baseG, hiG, hi));
                    outB = Mathf.Clamp01(Mathf.Lerp(baseB, hiB, hi));
                    outA = Mathf.Clamp01(a * (visualParams.AlphaScale + visualParams.GlossBoost * hi));
                    break;
                }
                case LatexVisualMode.Sheer:
                {
                    float hi = Mathf.Clamp01((lum - 0.50f) / 0.35f);
                    outR = Mathf.Clamp01(r * combinedTint.r);
                    outG = Mathf.Clamp01(g * combinedTint.g);
                    outB = Mathf.Clamp01(b * combinedTint.b);
                    outA = Mathf.Clamp01(a * (visualParams.AlphaScale + visualParams.GlossBoost * hi));
                    break;
                }
                case LatexVisualMode.Glossy:
                {
                    float hi = Mathf.Clamp01((lum - 0.42f) / 0.30f);
                    float boost = Mathf.Clamp01(visualParams.GlossBoost);
                    float mult = Mathf.Lerp(1f, 1f + boost, hi);
                    outR = Mathf.Clamp01(r * mult * combinedTint.r);
                    outG = Mathf.Clamp01(g * mult * combinedTint.g);
                    outB = Mathf.Clamp01(b * mult * combinedTint.b);
                    outA = a;
                    break;
                }
                default:
                    outR = r;
                    outG = g;
                    outB = b;
                    outA = a;
                    break;
            }

            pixels[i] = new Color32(
                (byte)Mathf.RoundToInt(outR * 255f),
                (byte)Mathf.RoundToInt(outG * 255f),
                (byte)Mathf.RoundToInt(outB * 255f),
                (byte)Mathf.RoundToInt(outA * 255f));
        }

        var outTex = new Texture2D(w, h, TextureFormat.RGBA32, mipChain: true, linear: false)
        {
            name = $"{src.name}_{visualParams.Mode}_{visualParams.Lineage}",
            filterMode = src.filterMode,
            wrapMode = src.wrapMode,
            anisoLevel = src.anisoLevel,
        };
        outTex.SetPixels32(pixels);
        outTex.Apply(updateMipmaps: true, makeNoLongerReadable: true);
        lock (CacheLock)
        {
            TextureCache[key] = outTex;
        }
        return outTex;
    }

    static Color32[] ReadPixelsSafe(Texture2D src)
    {
        if (src.isReadable)
            return src.GetPixels32();

        int w = src.width;
        int h = src.height;
        RenderTexture prev = RenderTexture.active;
        RenderTexture rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        Texture2D tmp = null;
        try
        {
            Graphics.Blit(src, rt);
            RenderTexture.active = rt;
            tmp = new Texture2D(w, h, TextureFormat.RGBA32, mipChain: false, linear: false);
            tmp.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tmp.Apply(updateMipmaps: false, makeNoLongerReadable: false);
            return tmp.GetPixels32();
        }
        finally
        {
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            if (tmp != null)
                UnityEngine.Object.Destroy(tmp);
        }
    }

    internal static Material BuildStylizedMaterial(Texture2D srcTex, LatexVisualMode mode, LivingLatexLineage lineage, Color color)
        => BuildStylizedMaterial(srcTex, ApparelVisualParams.FromPreset(mode, lineage), color);

    internal static Material BuildStylizedMaterial(Texture2D srcTex, ApparelVisualParams visualParams, Color color)
    {
        if (srcTex == null) return BaseContent.BadMat;
        Texture2D stylized = GetOrCreateTexture(srcTex, visualParams);
        Shader shader = IsTransparent(visualParams.Mode)
            ? ShaderDatabase.Transparent
            : ShaderDatabase.Cutout;
        return MaterialPool.MatFrom(new MaterialRequest(stylized, shader, color));
    }
}

public sealed class Graphic_LatexStylizedMulti : Graphic_Multi
{
    public readonly Graphic_Multi Source;
    public readonly ApparelVisualParams Params;
    public LatexVisualMode Mode => Params.Mode;
    public LivingLatexLineage Lineage => Params.Lineage;
    readonly Material[] _mats = new Material[4];

    public Graphic_LatexStylizedMulti(
        Graphic_Multi source,
        LatexVisualMode mode,
        LivingLatexLineage lineage,
        Color color,
        Color colorTwo)
        : this(source, ApparelVisualParams.FromPreset(mode, lineage), color, colorTwo)
    {
    }

    public Graphic_LatexStylizedMulti(
        Graphic_Multi source,
        ApparelVisualParams visualParams,
        Color color,
        Color colorTwo)
    {
        Source = source;
        Params = visualParams;
        path = source.path;
        drawSize = source.drawSize;
        data = source.data;
        this.color = color;
        this.colorTwo = colorTwo;

        Material[] srcMats =
        {
            source.MatNorth ?? source.MatAt(Rot4.North),
            source.MatEast ?? source.MatAt(Rot4.East),
            source.MatSouth ?? source.MatAt(Rot4.South),
            source.MatWest ?? source.MatAt(Rot4.West),
        };

        for (int i = 0; i < 4; i++)
        {
            Texture2D srcTex = srcMats[i]?.mainTexture as Texture2D;
            _mats[i] = srcTex != null
                ? LatexApparelVisualCache.BuildStylizedMaterial(srcTex, visualParams, color)
                : (srcMats[i] ?? BaseContent.BadMat);
        }
    }

    public override Material MatNorth => _mats[Rot4.NorthInt];
    public override Material MatEast => _mats[Rot4.EastInt];
    public override Material MatSouth => _mats[Rot4.SouthInt];
    public override Material MatWest => _mats[Rot4.WestInt];
    public override Material MatSingle => _mats[Rot4.SouthInt];
    public override bool WestFlipped => Source.WestFlipped;
    public override bool EastFlipped => Source.EastFlipped;
    public override bool ShouldDrawRotated => Source.ShouldDrawRotated;
    public override float DrawRotatedExtraAngleOffset => Source.DrawRotatedExtraAngleOffset;

    public override Material MatAt(Rot4 rot, Thing thing = null)
        => _mats[rot.AsInt & 3];

    public override Graphic GetColoredVersion(Shader newShader, Color newColor, Color newColorTwo)
    {
        if (color == newColor && colorTwo == newColorTwo)
            return this;
        return new Graphic_LatexStylizedMulti(Source, Params, newColor, newColorTwo);
    }
}

public abstract class Graphic_LatexStylizedSingleBase : Graphic_Single
{
    Material _stylizedMat;

    protected abstract LatexVisualMode VisualMode { get; }

    public override void Init(GraphicRequest req)
    {
        base.Init(req);
        Texture2D srcTex = base.MatSingle?.mainTexture as Texture2D
                           ?? ContentFinder<Texture2D>.Get(req.path, reportFailure: false);
        if (srcTex != null)
        {
            ApparelVisualParams visualParams = ApparelVisualStyleRegistry.ResolveGroundParams(req.path, VisualMode);
            _stylizedMat = LatexApparelVisualCache.BuildStylizedMaterial(srcTex, visualParams, req.color);
        }
    }

    public override Material MatSingle => _stylizedMat ?? base.MatSingle;

    public override Material MatAt(Rot4 rot, Thing thing = null) => _stylizedMat ?? base.MatAt(rot, thing);

    public override Graphic GetColoredVersion(Shader newShader, Color newColor, Color newColorTwo)
    {
        Shader shader = LatexApparelVisualCache.IsTransparent(VisualMode)
            ? ShaderDatabase.Transparent
            : ShaderDatabase.Cutout;
        return GraphicDatabase.Get(GetType(), path, shader, drawSize, newColor, newColorTwo, data, null);
    }
}

public sealed class Graphic_ActiveLatexSingle : Graphic_LatexStylizedSingleBase
{
    protected override LatexVisualMode VisualMode => LatexVisualMode.ActiveOpaque;
}

public sealed class Graphic_TransparentLatexSingle : Graphic_LatexStylizedSingleBase
{
    protected override LatexVisualMode VisualMode => LatexVisualMode.ActiveTransparent;
}

public sealed class Graphic_SheerApparelSingle : Graphic_LatexStylizedSingleBase
{
    protected override LatexVisualMode VisualMode => LatexVisualMode.Sheer;
}

public sealed class Graphic_GlossyApparelSingle : Graphic_LatexStylizedSingleBase
{
    protected override LatexVisualMode VisualMode => LatexVisualMode.Glossy;
}

public sealed class Graphic_LatexGroundSingle : Graphic_Single
{
    readonly Material _mat;

    public Graphic_LatexGroundSingle(Graphic source, ApparelVisualParams visualParams, Texture2D srcTex)
    {
        path = source.path;
        drawSize = source.drawSize;
        data = source.data;
        color = source.color;
        colorTwo = source.colorTwo;
        _mat = LatexApparelVisualCache.BuildStylizedMaterial(srcTex, visualParams, source.color);
    }

    public override Material MatSingle => _mat ?? BaseContent.BadMat;

    public override Material MatAt(Rot4 rot, Thing thing = null) => MatSingle;
}
