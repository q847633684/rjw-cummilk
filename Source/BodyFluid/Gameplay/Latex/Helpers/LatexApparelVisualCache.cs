using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;
using RimWorld;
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
}

/// <summary>
/// Lazy-cached C# stylizer for active and transparent latex apparel textures.
/// Lets ordinary, active-opaque, and active-transparent latex share the single
/// BodyFluid_Nano* PNG base set while preserving crisp specular highlights and subtle
/// donor-lineage pearl sheen.
/// </summary>
public static class LatexApparelVisualCache
{
    readonly struct TexCacheKey : IEquatable<TexCacheKey>
    {
        public readonly int InstanceId;
        public readonly LatexVisualMode Mode;
        public readonly LivingLatexLineage Lineage;

        public TexCacheKey(int instanceId, LatexVisualMode mode, LivingLatexLineage lineage)
        {
            InstanceId = instanceId;
            Mode = mode;
            Lineage = lineage;
        }

        public bool Equals(TexCacheKey other)
            => InstanceId == other.InstanceId && Mode == other.Mode && Lineage == other.Lineage;

        public override bool Equals(object obj) => obj is TexCacheKey other && Equals(other);

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = InstanceId;
                hash = (hash * 397) ^ (int)Mode;
                hash = (hash * 397) ^ (int)Lineage;
                return hash;
            }
        }
    }

    readonly struct GraphicCacheKey : IEquatable<GraphicCacheKey>
    {
        public readonly string Path;
        public readonly Vector2 DrawSize;
        public readonly Color Color;
        public readonly Color ColorTwo;
        public readonly LatexVisualMode Mode;
        public readonly LivingLatexLineage Lineage;

        public GraphicCacheKey(
            string path,
            Vector2 drawSize,
            Color color,
            Color colorTwo,
            LatexVisualMode mode,
            LivingLatexLineage lineage)
        {
            Path = path ?? string.Empty;
            DrawSize = drawSize;
            Color = color;
            ColorTwo = colorTwo;
            Mode = mode;
            Lineage = lineage;
        }

        public bool Equals(GraphicCacheKey other)
            => string.Equals(Path, other.Path, StringComparison.Ordinal)
               && DrawSize == other.DrawSize
               && Color == other.Color
               && ColorTwo == other.ColorTwo
               && Mode == other.Mode
               && Lineage == other.Lineage;

        public override bool Equals(object obj) => obj is GraphicCacheKey other && Equals(other);

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = Path.GetHashCode();
                hash = (hash * 397) ^ DrawSize.GetHashCode();
                hash = (hash * 397) ^ Color.GetHashCode();
                hash = (hash * 397) ^ ColorTwo.GetHashCode();
                hash = (hash * 397) ^ (int)Mode;
                hash = (hash * 397) ^ (int)Lineage;
                return hash;
            }
        }
    }

    static readonly object CacheLock = new();
    static readonly Dictionary<TexCacheKey, Texture2D> TextureCache = new();
    static readonly Dictionary<GraphicCacheKey, Graphic_LatexStylizedMulti> GraphicCache = new();

    internal static void ClearTransientCaches()
    {
        lock (CacheLock)
        {
            // 只丢引用。Graphic_ActiveLatexSingle 等会继续握着旧材质，Destroy 会粉图。
            TextureCache.Clear();
            GraphicCache.Clear();
        }
    }

    public static LatexVisualMode GetVisualMode(Apparel apparel, bool isHood = false)
    {
        if (apparel == null) return LatexVisualMode.None;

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

        return apparel.TryGetComp<Comp_LivingLatexSuit>()?.SuitProps?.visualMode ?? LatexVisualMode.None;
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

        LatexVisualMode mode = GetVisualMode(apparel, isHood);
        if (mode == LatexVisualMode.None) return graphic;

        LivingLatexLineage lineage = apparel.TryGetComp<Comp_LivingLatexSuit>()?.lineage ?? LivingLatexLineage.None;

        if (graphic is Graphic_LatexStylizedMulti existing)
        {
            if (existing.Mode == mode && existing.Lineage == lineage)
                return existing;
            graphic = existing.Source;
        }

        if (graphic is not Graphic_Multi multi)
            return graphic;

        var key = new GraphicCacheKey(multi.path, multi.drawSize, multi.color, multi.colorTwo, mode, lineage);
        lock (CacheLock)
        {
            if (GraphicCache.TryGetValue(key, out Graphic_LatexStylizedMulti cached) && cached != null)
                return cached;
        }

        var created = new Graphic_LatexStylizedMulti(multi, mode, lineage, multi.color, multi.colorTwo);
        lock (CacheLock)
        {
            GraphicCache[key] = created;
        }
        return created;
    }

    public static Texture2D GetOrCreateTexture(Texture2D src, LatexVisualMode mode, LivingLatexLineage lineage)
    {
        if (src == null || mode == LatexVisualMode.None) return src;

        var key = new TexCacheKey(src.GetInstanceID(), mode, lineage);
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

        Color tint = GetLineageTint(lineage);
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
            if (mode == LatexVisualMode.ActiveOpaque)
            {
                float darkR = Mathf.Pow(r, 1.15f) * 0.66f;
                float darkG = Mathf.Pow(g, 1.15f) * 0.66f;
                float darkB = Mathf.Pow(b, 1.15f) * 0.66f;
                float hi = Mathf.Clamp01((lum - 0.36f) / 0.30f);
                float hiR = Mathf.Clamp01(r * 1.24f);
                float hiG = Mathf.Clamp01(g * 1.24f);
                float hiB = Mathf.Clamp01(b * 1.24f);
                outR = Mathf.Clamp01(Mathf.Lerp(darkR, hiR, hi) * tint.r);
                outG = Mathf.Clamp01(Mathf.Lerp(darkG, hiG, hi) * tint.g);
                outB = Mathf.Clamp01(Mathf.Lerp(darkB, hiB, hi) * tint.b);
                outA = a;
            }
            else
            {
                float hi = Mathf.Clamp01((lum - 0.38f) / 0.30f);
                float baseR = r * 0.68f;
                float baseG = g * 0.68f;
                float baseB = b * 0.68f;
                float hiR = Mathf.Clamp01(r * 1.25f) * tint.r;
                float hiG = Mathf.Clamp01(g * 1.25f) * tint.g;
                float hiB = Mathf.Clamp01(b * 1.25f) * tint.b;
                outR = Mathf.Clamp01(Mathf.Lerp(baseR, hiR, hi));
                outG = Mathf.Clamp01(Mathf.Lerp(baseG, hiG, hi));
                outB = Mathf.Clamp01(Mathf.Lerp(baseB, hiB, hi));
                outA = Mathf.Clamp01(a * (0.52f + 0.30f * hi));
            }

            pixels[i] = new Color32(
                (byte)Mathf.RoundToInt(outR * 255f),
                (byte)Mathf.RoundToInt(outG * 255f),
                (byte)Mathf.RoundToInt(outB * 255f),
                (byte)Mathf.RoundToInt(outA * 255f));
        }

        var outTex = new Texture2D(w, h, TextureFormat.RGBA32, mipChain: true, linear: false)
        {
            name = $"{src.name}_{mode}_{lineage}",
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
    {
        if (srcTex == null) return BaseContent.BadMat;
        Texture2D stylized = GetOrCreateTexture(srcTex, mode, lineage);
        Shader shader = mode == LatexVisualMode.ActiveTransparent
            ? ShaderDatabase.Transparent
            : ShaderDatabase.Cutout;
        return MaterialPool.MatFrom(new MaterialRequest(stylized, shader, color));
    }
}

public sealed class Graphic_LatexStylizedMulti : Graphic_Multi
{
    public readonly Graphic_Multi Source;
    public readonly LatexVisualMode Mode;
    public readonly LivingLatexLineage Lineage;
    readonly Material[] _mats = new Material[4];

    public Graphic_LatexStylizedMulti(
        Graphic_Multi source,
        LatexVisualMode mode,
        LivingLatexLineage lineage,
        Color color,
        Color colorTwo)
    {
        Source = source;
        Mode = mode;
        Lineage = lineage;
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
                ? LatexApparelVisualCache.BuildStylizedMaterial(srcTex, mode, lineage, color)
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
        return new Graphic_LatexStylizedMulti(Source, Mode, Lineage, newColor, newColorTwo);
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
            _stylizedMat = LatexApparelVisualCache.BuildStylizedMaterial(srcTex, VisualMode, LivingLatexLineage.None, req.color);
    }

    public override Material MatSingle => _stylizedMat ?? base.MatSingle;

    public override Material MatAt(Rot4 rot, Thing thing = null) => _stylizedMat ?? base.MatAt(rot, thing);

    public override Graphic GetColoredVersion(Shader newShader, Color newColor, Color newColorTwo)
    {
        Shader shader = VisualMode == LatexVisualMode.ActiveTransparent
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
