using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using UnityEngine;

namespace MilkCum.Milk.Data;

/// <summary>X-Ray 2.0 骨盆解剖状态（25 组真实多档扩张贴图，1:1 仿射锁骨）。</summary>
public enum XRayV2PelvisState : byte
{
    F_Base = 0,
    F_Blad1,
    F_Blad2,
    F_Blad3,
    F_Blad4,
    F_Blad5,
    F_Womb1,
    F_Womb2,
    F_Womb3,
    F_Rect1,
    F_Rect2,
    F_Rect3,
    F_BladWomb,
    F_All3,
    F_All3Belly,

    M_Base,
    M_Blad1,
    M_Blad2,
    M_Blad3,
    M_Blad4,
    M_Blad5,
    M_Rect1,
    M_Rect2,
    M_Rect3,
    M_All3,
}

/// <summary>X-Ray 2.0 三套医学滤镜预设（供中性灰白底图无损实时着色）。</summary>
public enum XRayColorFilterPreset : byte
{
    ColdCyanMedical = 0,
    DarkBioScan = 1,
    WarmPinkSoft = 2,
}

/// <summary>器官“种类 × 材质”正交解耦的材质轴预设。</summary>
public enum XRayOrganMaterialKind : byte
{
    Organic = 0,
    LivingLatex = 1,
    BionicMetal = 2,
    SlimeExotic = 3,
}

/// <summary>像素级 Mask 反查热区结果（淘汰硬编码矩形）。</summary>
public enum XRayMaskHitKind : byte
{
    None = 0,
    Bladder = 1,
    Womb = 2,
    Rectum = 3,
    LeftBreast = 4,
    RightBreast = 5,
    MammarySinus = 6,
    MammaryAlveoli = 7,
    MammaryDuct = 8,
    OralCavity = 9,
    Pharynx = 10,
    Airway = 11,
}

/// <summary>Blender `Anchor_Nipple` 自动导出的归一化乳头锚点。</summary>
public readonly struct XRayV2NippleAnchor
{
    public readonly string CupTag;
    public readonly string ShapeTag;
    public readonly float NippleUvX;
    public readonly float NippleUvY;
    public readonly float AngleDeg;

    public XRayV2NippleAnchor(string cupTag, string shapeTag, float nippleUvX, float nippleUvY, float angleDeg)
    {
        CupTag = cupTag ?? "";
        ShapeTag = shapeTag ?? "";
        NippleUvX = nippleUvX;
        NippleUvY = nippleUvY;
        AngleDeg = angleDeg;
    }
}

/// <summary>轻量零依赖 `anchors_nipple.json` 解析器（避免反射与 AOT 兼容风险）。</summary>
public static class XRayV2NippleAnchorParser
{
    static readonly Regex EntryRegex = new(
        @"""([^""]+)""\s*:\s*\{([^{}]*)\}",
        RegexOptions.Compiled | RegexOptions.Singleline);

    static readonly Regex FloatFieldRegex = new(
        @"""(nippleUvX|nippleUvY|angleDeg)""\s*:\s*(-?\d+(?:\.\d+)?(?:[eE][+-]?\d+)?)",
        RegexOptions.Compiled);

    static readonly Regex StringFieldRegex = new(
        @"""(cupTag|shapeTag)""\s*:\s*""([^""]*)""",
        RegexOptions.Compiled);

    public static Dictionary<string, XRayV2NippleAnchor> ParseJson(string json)
    {
        var result = new Dictionary<string, XRayV2NippleAnchor>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrEmpty(json))
            return result;

        string scope = json;
        int anchorsIdx = json.IndexOf("\"anchors\"", StringComparison.OrdinalIgnoreCase);
        if (anchorsIdx >= 0)
        {
            int openBrace = json.IndexOf('{', anchorsIdx);
            if (openBrace >= 0)
            {
                int depth = 0;
                int closeBrace = -1;
                for (int i = openBrace; i < json.Length; i++)
                {
                    if (json[i] == '{') depth++;
                    else if (json[i] == '}')
                    {
                        depth--;
                        if (depth == 0) { closeBrace = i; break; }
                    }
                }
                if (closeBrace > openBrace)
                    scope = json.Substring(openBrace + 1, closeBrace - openBrace - 1);
            }
        }

        MatchCollection matches = EntryRegex.Matches(scope);
        for (int i = 0; i < matches.Count; i++)
        {
            Match m = matches[i];
            string key = m.Groups[1].Value;
            string body = m.Groups[2].Value;
            if (string.IsNullOrEmpty(key) || string.IsNullOrEmpty(body))
                continue;

            float uvX = 0.5f, uvY = 0.5f, angleDeg = 0f;
            bool hasX = false, hasY = false;
            MatchCollection floats = FloatFieldRegex.Matches(body);
            for (int f = 0; f < floats.Count; f++)
            {
                string fname = floats[f].Groups[1].Value;
                if (!float.TryParse(floats[f].Groups[2].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out float val))
                    continue;
                if (string.Equals(fname, "nippleUvX", StringComparison.Ordinal)) { uvX = val; hasX = true; }
                else if (string.Equals(fname, "nippleUvY", StringComparison.Ordinal)) { uvY = val; hasY = true; }
                else if (string.Equals(fname, "angleDeg", StringComparison.Ordinal)) { angleDeg = val; }
            }
            if (!hasX || !hasY) continue;

            string cupTag = "";
            string shapeTag = "";
            MatchCollection strings = StringFieldRegex.Matches(body);
            for (int s = 0; s < strings.Count; s++)
            {
                string sname = strings[s].Groups[1].Value;
                if (string.Equals(sname, "cupTag", StringComparison.Ordinal)) cupTag = strings[s].Groups[2].Value;
                else if (string.Equals(sname, "shapeTag", StringComparison.Ordinal)) shapeTag = strings[s].Groups[2].Value;
            }

            result[key] = new XRayV2NippleAnchor(cupTag, shapeTag, uvX, uvY, angleDeg);
        }

        return result;
    }
}

/// <summary>像素级 `*_Mask.png` RGB 采样与热区反查（零 GC）。</summary>
public static class XRayV2MaskHitTester
{
    /// <summary>
    /// 在 IMGUI 顶部原点 UV (u, vTopDown) 处采样 Mask 像素；在 radiusPx 邻域内取各通道最大值，兼顾 1/2 分辨率与细管径命中。
    /// </summary>
    public static bool SampleRgbAtUv(
        Color32[] maskPixels,
        int w,
        int h,
        float u,
        float vTopDown,
        int radiusPx,
        out byte r,
        out byte g,
        out byte b)
    {
        r = g = b = 0;
        if (maskPixels == null || w <= 0 || h <= 0 || maskPixels.Length < w * h)
            return false;

        float uc = Mathf.Clamp01(u);
        float vc = Mathf.Clamp01(vTopDown);
        int cx = Mathf.Clamp((int)(uc * w), 0, w - 1);
        int cy = Mathf.Clamp((int)((1f - vc) * h), 0, h - 1);
        int rad = radiusPx < 0 ? 0 : radiusPx;

        int x0 = Math.Max(0, cx - rad);
        int x1 = Math.Min(w - 1, cx + rad);
        int y0 = Math.Max(0, cy - rad);
        int y1 = Math.Min(h - 1, cy + rad);

        for (int y = y0; y <= y1; y++)
        {
            int row = y * w;
            for (int x = x0; x <= x1; x++)
            {
                Color32 px = maskPixels[row + x];
                if (px.r > r) r = px.r;
                if (px.g > g) g = px.g;
                if (px.b > b) b = px.b;
            }
        }
        return true;
    }

    public static XRayMaskHitKind ResolvePelvisHit(byte r, byte g, byte b, bool showMale, byte threshold = 18)
    {
        byte effG = showMale ? (byte)0 : g;
        byte maxV = r;
        XRayMaskHitKind best = XRayMaskHitKind.Bladder;
        if (effG > maxV)
        {
            maxV = effG;
            best = XRayMaskHitKind.Womb;
        }
        if (b > maxV)
        {
            maxV = b;
            best = XRayMaskHitKind.Rectum;
        }
        return maxV >= threshold ? best : XRayMaskHitKind.None;
    }

    public static XRayMaskHitKind ResolveMammaryFrontHit(byte r, byte g, byte threshold = 18)
    {
        if (r < threshold && g < threshold)
            return XRayMaskHitKind.None;
        return r > g ? XRayMaskHitKind.LeftBreast : XRayMaskHitKind.RightBreast;
    }

    public static XRayMaskHitKind ResolveMammarySideHit(byte r, byte g, byte b, byte threshold = 18)
    {
        byte maxV = r;
        XRayMaskHitKind best = XRayMaskHitKind.MammarySinus;
        if (g > maxV)
        {
            maxV = g;
            best = XRayMaskHitKind.MammaryAlveoli;
        }
        if (b > maxV)
        {
            maxV = b;
            best = XRayMaskHitKind.MammaryDuct;
        }
        return maxV >= threshold ? best : XRayMaskHitKind.None;
    }

    public static XRayMaskHitKind ResolveHeadHit(byte r, byte g, byte b, byte threshold = 18)
    {
        byte maxV = r;
        XRayMaskHitKind best = XRayMaskHitKind.OralCavity;
        if (g > maxV)
        {
            maxV = g;
            best = XRayMaskHitKind.Pharynx;
        }
        if (b > maxV)
        {
            maxV = b;
            best = XRayMaskHitKind.Airway;
        }
        return maxV >= threshold ? best : XRayMaskHitKind.None;
    }
}

/// <summary>动态渲染槽 LRU 选择算法（纯函数，无 Unity 依赖）。</summary>
public static class XRayV2SlotLruMath
{
    public static int SelectSlotIndex(
        int[] keys,
        int[] widths,
        int[] heights,
        float[] lastUsed,
        bool[] occupied,
        int capacity,
        int key,
        int w,
        int h,
        out bool isHit)
    {
        isHit = false;
        int emptyIdx = -1;
        int oldestIdx = 0;
        float oldestTime = float.MaxValue;

        for (int i = 0; i < capacity; i++)
        {
            if (!occupied[i])
            {
                if (emptyIdx < 0) emptyIdx = i;
                continue;
            }
            if (keys[i] == key && widths[i] == w && heights[i] == h)
            {
                isHit = true;
                return i;
            }
            if (lastUsed[i] < oldestTime)
            {
                oldestTime = lastUsed[i];
                oldestIdx = i;
            }
        }

        return emptyIdx >= 0 ? emptyIdx : oldestIdx;
    }
}

/// <summary>X-Ray 2.0 流体光学种类（按物理密度由重到轻自然分层）。</summary>
public enum XRayV2FluidKind : byte
{
    Latex = 0,
    Blood = 1,
    Cum = 2,
    Milk = 3,
    OtherUrine = 4,
    Urine = 5,
    GirlCum = 6,
    Hindmilk = 7,
    Foremilk = 8,
    Amniotic = 9,
}

/// <summary>单个液层条目（分数占腔室总容积 [0..1]，可选自定义染色覆盖）。</summary>
public readonly struct XRayV2FluidLayer
{
    public readonly XRayV2FluidKind Kind;
    public readonly float Fraction;
    public readonly bool HasCustomTint;
    public readonly Color CustomTint;

    public XRayV2FluidLayer(XRayV2FluidKind kind, float fraction, bool hasCustomTint = false, Color customTint = default)
    {
        Kind = kind;
        Fraction = Mathf.Max(0f, fraction);
        HasCustomTint = hasCustomTint;
        CustomTint = customTint;
    }
}

/// <summary>单个液种的 Beer-Lambert 光学参数（与验证通过的 X-Ray 2.0 原型完全一致）。</summary>
public readonly struct XRayV2FluidOpticalSpec
{
    public readonly float Density;
    public readonly float R, G, B;
    public readonly float HiR, HiG, HiB;
    public readonly float Opacity;
    public readonly float Clarity;
    public readonly float CloudAmp;

    public XRayV2FluidOpticalSpec(float density, float r, float g, float b, float hiR, float hiG, float hiB, float opacity, float clarity, float cloudAmp)
    {
        Density = density;
        R = r; G = g; B = b;
        HiR = hiR; HiG = hiG; HiB = hiB;
        Opacity = opacity;
        Clarity = clarity;
        CloudAmp = cloudAmp;
    }
}

/// <summary>
/// 预计算的腔室几何与面积索引（加载蒙版时一次性构建，渲染阶段零 GC、O(log H) 面积液位反查）。
/// 采用 Unity Texture2D 坐标约定：y = 0 为图像底部，y = H - 1 为图像顶部。
/// 因此对直肠 + 上方乙状结肠第二腔室，按 y 从小到大累加面积天然实现「下腔灌满后自动溢入上方第二腔室」。
/// </summary>
public sealed class XRayV2CavityIndex
{
    public readonly int FullW;
    public readonly int FullH;
    public readonly int X0;
    public readonly int Y0;
    public readonly int Bw;
    public readonly int Bh;
    public readonly float TotalArea;
    public readonly byte[] MaskSub;      // Bw * Bh
    public readonly float[] CumFromBot;  // Bh, [0..1] monotonically increasing from bottom (ly=0) to top (ly=Bh-1)
    public readonly float[] DistEdge;    // Bw * Bh, approximate distance from cavity rim (in pixels, capped at 24)
    public readonly float[] MucLum;      // Bw * Bh, normalized underlying mucosal brightness [0..1]

    public bool IsValid => Bw > 0 && Bh > 0 && TotalArea > 16f;

    XRayV2CavityIndex(int fullW, int fullH, int x0, int y0, int bw, int bh, float totalArea,
        byte[] maskSub, float[] cumFromBot, float[] distEdge, float[] mucLum)
    {
        FullW = fullW;
        FullH = fullH;
        X0 = x0;
        Y0 = y0;
        Bw = bw;
        Bh = bh;
        TotalArea = totalArea;
        MaskSub = maskSub;
        CumFromBot = cumFromBot;
        DistEdge = distEdge;
        MucLum = mucLum;
    }

    public static XRayV2CavityIndex Empty(int fullW, int fullH)
        => new(fullW, fullH, 0, 0, 0, 0, 0f, Array.Empty<byte>(), Array.Empty<float>(), Array.Empty<float>(), Array.Empty<float>());

    /// <summary>从蒙版通道（0=R 膀胱, 1=G 子宫, 2=B 直肠+乙状结肠）及底图像素构建索引。</summary>
    public static XRayV2CavityIndex Build(Color32[] basePixels, Color32[] maskPixels, int w, int h, int channel)
    {
        if (basePixels == null || maskPixels == null || w <= 0 || h <= 0 || basePixels.Length < w * h || maskPixels.Length < w * h)
            return Empty(w, h);

        int x0 = w, y0 = h, x1 = -1, y1 = -1;
        for (int y = 0; y < h; y++)
        {
            int rowOff = y * w;
            for (int x = 0; x < w; x++)
            {
                byte mv = ReadChannel(maskPixels[rowOff + x], channel);
                if (mv > 12)
                {
                    if (x < x0) x0 = x;
                    if (x > x1) x1 = x;
                    if (y < y0) y0 = y;
                    if (y > y1) y1 = y;
                }
            }
        }
        if (x1 < x0 || y1 < y0) return Empty(w, h);

        int bw = x1 - x0 + 1;
        int bh = y1 - y0 + 1;
        int count = bw * bh;
        byte[] maskSub = new byte[count];
        float[] cumFromBot = new float[bh];
        float[] grayRaw = new float[count];
        int[] hist = new int[256];
        int insideCount = 0;
        float totalArea = 0f;

        for (int ly = 0; ly < bh; ly++)
        {
            int srcRow = (y0 + ly) * w + x0;
            int dstRow = ly * bw;
            float rowSum = 0f;
            for (int lx = 0; lx < bw; lx++)
            {
                byte mv = ReadChannel(maskPixels[srcRow + lx], channel);
                maskSub[dstRow + lx] = mv;
                rowSum += mv * (1f / 255f);
                Color32 bp = basePixels[srcRow + lx];
                float lum = 0.299f * bp.r + 0.587f * bp.g + 0.114f * bp.b;
                grayRaw[dstRow + lx] = lum;
                if (mv > 100)
                {
                    hist[Mathf.Clamp((int)lum, 0, 255)]++;
                    insideCount++;
                }
            }
            totalArea += rowSum;
            cumFromBot[ly] = totalArea;
        }

        if (totalArea <= 16f || insideCount < 16) return Empty(w, h);
        float invArea = 1f / totalArea;
        for (int ly = 0; ly < bh; ly++)
            cumFromBot[ly] *= invArea;

        // 10th & 95th percentile mucosal luminance normalization (preserves rugae folds & glossy gleams!)
        int p10Target = Mathf.Max(1, (int)(insideCount * 0.10f));
        int p95Target = Mathf.Max(p10Target + 1, (int)(insideCount * 0.95f));
        int acc = 0;
        float p10 = 30f, p95 = 160f;
        bool got10 = false;
        for (int i = 0; i < 256; i++)
        {
            acc += hist[i];
            if (!got10 && acc >= p10Target) { p10 = i; got10 = true; }
            if (acc >= p95Target) { p95 = i; break; }
        }
        float invSpan = 1f / Mathf.Max(25f, p95 - p10);
        float[] mucLum = new float[count];
        for (int i = 0; i < count; i++)
            mucLum[i] = Mathf.Clamp01((grayRaw[i] - p10) * invSpan);

        // Two-pass chamfer distance transform (0 at cavity boundary, grows inward up to 24px -> exact capillary meniscus & inner-wall AO!)
        float[] dist = new float[count];
        const float MaxD = 24f;
        for (int i = 0; i < count; i++)
            dist[i] = maskSub[i] > 114 ? MaxD : 0f;

        for (int ly = 0; ly < bh; ly++)
        {
            int row = ly * bw;
            for (int lx = 0; lx < bw; lx++)
            {
                float d = dist[row + lx];
                if (d <= 0f) continue;
                if (lx > 0) d = Mathf.Min(d, dist[row + lx - 1] + 1f);
                else d = 0f;
                if (ly > 0)
                {
                    int prev = row - bw;
                    d = Mathf.Min(d, dist[prev + lx] + 1f);
                    if (lx > 0) d = Mathf.Min(d, dist[prev + lx - 1] + 1.414f);
                    if (lx + 1 < bw) d = Mathf.Min(d, dist[prev + lx + 1] + 1.414f);
                }
                else d = 0f;
                dist[row + lx] = d;
            }
        }
        for (int ly = bh - 1; ly >= 0; ly--)
        {
            int row = ly * bw;
            for (int lx = bw - 1; lx >= 0; lx--)
            {
                float d = dist[row + lx];
                if (d <= 0f) continue;
                if (lx + 1 < bw) d = Mathf.Min(d, dist[row + lx + 1] + 1f);
                else d = 0f;
                if (ly + 1 < bh)
                {
                    int next = row + bw;
                    d = Mathf.Min(d, dist[next + lx] + 1f);
                    if (lx + 1 < bw) d = Mathf.Min(d, dist[next + lx + 1] + 1.414f);
                    if (lx > 0) d = Mathf.Min(d, dist[next + lx - 1] + 1.414f);
                }
                else d = 0f;
                dist[row + lx] = d;
            }
        }

        return new XRayV2CavityIndex(w, h, x0, y0, bw, bh, totalArea, maskSub, cumFromBot, dist, mucLum);
    }

    /// <summary>将自底向上的面积占比 frac ∈ [0,1] 精确映射到局部行坐标 ly ∈ [0, Bh]（Unity 底部 y=0 向上增长）。</summary>
    public float AreaFracToLocalY(float frac)
    {
        if (!IsValid || frac <= 0f) return -2f;
        if (frac >= 0.995f) return Bh + 3f;
        int lo = 0, hi = Bh - 1;
        while (lo < hi)
        {
            int mid = (lo + hi) >> 1;
            if (CumFromBot[mid] < frac) lo = mid + 1;
            else hi = mid;
        }
        if (lo == 0) return frac / Mathf.Max(1e-5f, CumFromBot[0]);
        float c0 = CumFromBot[lo - 1];
        float c1 = CumFromBot[lo];
        float t = (c1 > c0 + 1e-6f) ? Mathf.Clamp01((frac - c0) / (c1 - c0)) : 0f;
        return (lo - 1) + t;
    }

    static byte ReadChannel(Color32 c, int ch) => ch switch
    {
        0 => c.r,
        1 => c.g,
        _ => c.b,
    };

    /// <summary>
    /// 将现有镂空切面图（例如 10 档乳腺镂空 PNG）在指定腺体矩形内转换为 X-Ray 2.0 合成底图与腔室索引。
    /// 矩形内透明像素视为腺泡腔室并填充温润暗玫瑰腺体背底；矩形外像素保留原图不透明组织。
    /// </summary>
    public static XRayV2CavityIndex BuildFromAlphaCutout(
        Color32[] cutoutPixels,
        Color32[] outBasePixels,
        int w,
        int h,
        float u0,
        float v0TopDown,
        float u1,
        float v1TopDown)
    {
        if (cutoutPixels == null || outBasePixels == null || w <= 0 || h <= 0
            || cutoutPixels.Length < w * h || outBasePixels.Length < w * h)
            return Empty(w, h);

        var maskPx = new Color32[w * h];
        float invW = 1f / w;
        float invH = 1f / h;
        for (int y = 0; y < h; y++)
        {
            float vTop = 1f - (y + 0.5f) * invH;
            bool inV = vTop >= v0TopDown && vTop <= v1TopDown;
            int row = y * w;
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) * invW;
                int idx = row + x;
                Color32 cp = cutoutPixels[idx];
                bool inGland = inV && u >= u0 && u <= u1;

                if (inGland && cp.a < 248)
                {
                    float open01 = (255 - cp.a) * (1f / 255f);
                    // 细腻腺泡暗红背底：微弱明暗纹理让 Beer-Lambert 乳汁呈现自然体积感
                    float n = 0.5f + 0.5f * Mathf.Sin(x * 0.22f + y * 0.17f) * Mathf.Cos(x * 0.13f - y * 0.26f);
                    float bgR = 52f + 18f * n;
                    float bgG = 34f + 12f * n;
                    float bgB = 42f + 14f * n;
                    float ca = cp.a * (1f / 255f);
                    float inv = 1f - ca;
                    outBasePixels[idx] = new Color32(
                        (byte)Mathf.Clamp((int)(cp.r * ca + bgR * inv + 0.5f), 0, 255),
                        (byte)Mathf.Clamp((int)(cp.g * ca + bgG * inv + 0.5f), 0, 255),
                        (byte)Mathf.Clamp((int)(cp.b * ca + bgB * inv + 0.5f), 0, 255),
                        255);
                    maskPx[idx] = new Color32((byte)Mathf.Clamp((int)(open01 * 255f + 0.5f), 0, 255), 0, 0, 255);
                }
                else
                {
                    // 背景镂空外保持卡片深蓝底色，不透明组织原样保留
                    if (cp.a < 255)
                    {
                        float ca = cp.a * (1f / 255f);
                        float inv = 1f - ca;
                        outBasePixels[idx] = new Color32(
                            (byte)Mathf.Clamp((int)(cp.r * ca + 16f * inv + 0.5f), 0, 255),
                            (byte)Mathf.Clamp((int)(cp.g * ca + 20f * inv + 0.5f), 0, 255),
                            (byte)Mathf.Clamp((int)(cp.b * ca + 27f * inv + 0.5f), 0, 255),
                            255);
                    }
                    else
                    {
                        outBasePixels[idx] = cp;
                    }
                }
            }
        }
        return Build(outBasePixels, maskPx, w, h, channel: 0);
    }
}

/// <summary>X-Ray 2.0 多档形态与抽插类型纯决策器（无游戏引用，全单测覆盖）。</summary>
public static class XRayV2StateSelector
{
    public static XRayV2PelvisState SelectPelvisState(
        bool isMale,
        float bladderFill01,
        float wombFill01,
        float rectumFill01,
        bool bellyDistended = false)
    {
        float b = Mathf.Clamp01(bladderFill01);
        float w = Mathf.Clamp01(wombFill01);
        float r = Mathf.Clamp01(rectumFill01);

        if (isMale)
        {
            if (b >= 0.55f && r >= 0.55f)
                return XRayV2PelvisState.M_All3;
            if (b >= 0.25f && b >= r - 0.10f)
            {
                if (b >= 0.85f) return XRayV2PelvisState.M_Blad5;
                if (b >= 0.70f) return XRayV2PelvisState.M_Blad4;
                if (b >= 0.55f) return XRayV2PelvisState.M_Blad3;
                if (b >= 0.40f) return XRayV2PelvisState.M_Blad2;
                return XRayV2PelvisState.M_Blad1;
            }
            if (r >= 0.35f)
            {
                if (r >= 0.80f) return XRayV2PelvisState.M_Rect3;
                if (r >= 0.58f) return XRayV2PelvisState.M_Rect2;
                return XRayV2PelvisState.M_Rect1;
            }
            return XRayV2PelvisState.M_Base;
        }

        // Female multi-chamber combined & 5-tier expansion states
        if (b >= 0.45f && w >= 0.35f && r >= 0.45f)
            return (bellyDistended || (b >= 0.78f && w >= 0.72f))
                ? XRayV2PelvisState.F_All3Belly
                : XRayV2PelvisState.F_All3;

        if (b >= 0.45f && w >= 0.35f)
            return XRayV2PelvisState.F_BladWomb;

        if (w >= 0.28f && w >= b - 0.08f && w >= r - 0.10f)
        {
            if (w >= 0.80f) return XRayV2PelvisState.F_Womb3;
            if (w >= 0.54f) return XRayV2PelvisState.F_Womb2;
            return XRayV2PelvisState.F_Womb1;
        }

        if (b >= 0.25f && b >= r - 0.10f)
        {
            if (b >= 0.85f) return XRayV2PelvisState.F_Blad5;
            if (b >= 0.70f) return XRayV2PelvisState.F_Blad4;
            if (b >= 0.55f) return XRayV2PelvisState.F_Blad3;
            if (b >= 0.40f) return XRayV2PelvisState.F_Blad2;
            return XRayV2PelvisState.F_Blad1;
        }

        if (r >= 0.35f)
        {
            if (r >= 0.80f) return XRayV2PelvisState.F_Rect3;
            if (r >= 0.58f) return XRayV2PelvisState.F_Rect2;
            return XRayV2PelvisState.F_Rect1;
        }

        return XRayV2PelvisState.F_Base;
    }

    /// <summary>将相位 u ∈ [0, 1) 映射到循环帧号（射精搏动时停留在宫颈深压区间微搏动）。转发至 <see cref="XRayToolAnimMatchMath.SelectToolFrameIndex"/>。</summary>
    public static int SelectThrustFrameIndex(float cyclePhase01, bool ejaculating, int frameCount = 24)
        => XRayToolAnimMatchMath.SelectToolFrameIndex(cyclePhase01, ejaculating, frameCount, pingPong: false);
}

/// <summary>
/// X-Ray 2.0 实时 Beer-Lambert 半透明黏膜体液光学合成器（纯 C#、零热路径 GC）。
/// 支持：多液种密度分层、精确面积积分液位（含直肠→乙状结肠二段自动溢流）、毛细弯月面、
/// Foley 水囊前后深度夹心（盐水囊绝不人为染色）+ 按底层实液变色的导尿管脉冲 + 双人互联定向流注。
/// </summary>
public static class XRayV2OpticalBlender
{
    static readonly XRayV2FluidOpticalSpec[] Specs =
    {
        new(1.180f,  84f,  64f, 162f, 175f, 162f, 232f, 0.82f, 0.48f, 0.08f), // Latex
        new(1.060f, 168f,  34f,  46f, 235f, 105f, 115f, 0.72f, 0.50f, 0.05f), // Blood
        new(1.045f, 224f, 232f, 242f, 250f, 253f, 255f, 0.74f, 0.55f, 0.10f), // Cum
        new(1.032f, 244f, 240f, 228f, 255f, 254f, 248f, 0.76f, 0.58f, 0.06f), // Milk
        new(1.022f, 208f, 152f,  42f, 248f, 214f, 118f, 0.58f, 0.72f, 0.04f), // OtherUrine
        new(1.015f, 234f, 194f,  68f, 255f, 238f, 165f, 0.52f, 0.78f, 0.03f), // Urine
        new(1.005f, 162f, 220f, 244f, 228f, 248f, 255f, 0.44f, 0.84f, 0.03f), // GirlCum
        new(1.036f, 246f, 214f, 114f, 255f, 246f, 192f, 0.86f, 0.28f, 0.16f), // Hindmilk
        new(1.028f, 244f, 247f, 252f, 255f, 255f, 255f, 0.78f, 0.36f, 0.12f), // Foremilk
        new(1.008f, 188f, 224f, 246f, 232f, 248f, 255f, 0.42f, 0.78f, 0.06f), // Amniotic
    };

    /// <summary>将 1/2 分辨率等数据图（Mask / FlowS / Drain）双线性上采样至视觉画幅尺寸；尺寸一致直接返回原数组。</summary>
    public static Color32[] ResamplePixelsBilinear(Color32[] src, int srcW, int srcH, int dstW, int dstH)
    {
        if (src == null || srcW <= 0 || srcH <= 0 || dstW <= 0 || dstH <= 0)
            return src;
        if (srcW == dstW && srcH == dstH)
            return src;

        var dst = new Color32[dstW * dstH];
        float scaleX = dstW > 1 ? (srcW - 1f) / (dstW - 1f) : 0f;
        float scaleY = dstH > 1 ? (srcH - 1f) / (dstH - 1f) : 0f;

        for (int y = 0; y < dstH; y++)
        {
            float sy = y * scaleY;
            int y0 = Mathf.Clamp((int)sy, 0, srcH - 1);
            int y1 = Math.Min(y0 + 1, srcH - 1);
            float fy = sy - y0;
            float iy = 1f - fy;
            int row0 = y0 * srcW;
            int row1 = y1 * srcW;
            int dRow = y * dstW;

            for (int x = 0; x < dstW; x++)
            {
                float sx = x * scaleX;
                int x0 = Mathf.Clamp((int)sx, 0, srcW - 1);
                int x1 = Math.Min(x0 + 1, srcW - 1);
                float fx = sx - x0;
                float ix = 1f - fx;

                Color32 c00 = src[row0 + x0];
                Color32 c10 = src[row0 + x1];
                Color32 c01 = src[row1 + x0];
                Color32 c11 = src[row1 + x1];

                float w00 = ix * iy;
                float w10 = fx * iy;
                float w01 = ix * fy;
                float w11 = fx * fy;

                dst[dRow + x] = new Color32(
                    (byte)Mathf.Clamp((int)(c00.r * w00 + c10.r * w10 + c01.r * w01 + c11.r * w11 + 0.5f), 0, 255),
                    (byte)Mathf.Clamp((int)(c00.g * w00 + c10.g * w10 + c01.g * w01 + c11.g * w11 + 0.5f), 0, 255),
                    (byte)Mathf.Clamp((int)(c00.b * w00 + c10.b * w10 + c01.b * w01 + c11.b * w11 + 0.5f), 0, 255),
                    (byte)Mathf.Clamp((int)(c00.a * w00 + c10.a * w10 + c01.a * w01 + c11.a * w11 + 0.5f), 0, 255));
            }
        }
        return dst;
    }

    /// <summary>水平翻转像素数组（乳房侧面剖面仅导 `_L.png` 与 `_L_Mask.png`，右乳运行时自动镜像复用）。</summary>
    public static Color32[] FlipPixelsHorizontal(Color32[] src, int w, int h)
    {
        if (src == null || w <= 0 || h <= 0 || src.Length < w * h)
            return src;
        var dst = new Color32[w * h];
        for (int y = 0; y < h; y++)
        {
            int row = y * w;
            for (int x = 0; x < w; x++)
                dst[row + (w - 1 - x)] = src[row + x];
        }
        return dst;
    }

    /// <summary>按腔室蒙版按像素裁切叠层 alpha（实现 `XRayOverlayDef.clipToChamberMask`）。</summary>
    public static void ClipOverlayToMask(
        Color32[] srcOverlay,
        int srcW,
        int srcH,
        float uvCenterX,
        float uvCenterYTopDown,
        float uvW,
        float uvH,
        XRayV2CavityIndex mask,
        Color32[] dstOut)
    {
        if (srcOverlay == null || dstOut == null || srcW <= 0 || srcH <= 0 || dstOut.Length < srcW * srcH)
            return;

        if (mask == null || !mask.IsValid || uvW <= 1e-4f || uvH <= 1e-4f)
        {
            Array.Copy(srcOverlay, dstOut, srcW * srcH);
            return;
        }

        float uMin = uvCenterX - uvW * 0.5f;
        float vTopMin = uvCenterYTopDown - uvH * 0.5f;
        int fw = mask.FullW;
        int fh = mask.FullH;
        float invSrcW = 1f / srcW;
        float invSrcH = 1f / srcH;

        for (int y = 0; y < srcH; y++)
        {
            // Unity y=0 is bottom -> top-down fraction within overlay is 1 - (y + 0.5)/srcH
            float localVTop = 1f - (y + 0.5f) * invSrcH;
            float canvasVTop = vTopMin + localVTop * uvH;
            int my = Mathf.Clamp((int)((1f - canvasVTop) * fh), 0, fh - 1);
            int ly = my - mask.Y0;
            bool inY = ly >= 0 && ly < mask.Bh;
            int row = y * srcW;

            for (int x = 0; x < srcW; x++)
            {
                Color32 px = srcOverlay[row + x];
                if (px.a == 0)
                {
                    dstOut[row + x] = px;
                    continue;
                }
                if (!inY)
                {
                    dstOut[row + x] = new Color32(px.r, px.g, px.b, 0);
                    continue;
                }
                float localU = (x + 0.5f) * invSrcW;
                float canvasU = uMin + localU * uvW;
                int mx = Mathf.Clamp((int)(canvasU * fw), 0, fw - 1);
                int lx = mx - mask.X0;
                if (lx < 0 || lx >= mask.Bw)
                {
                    dstOut[row + x] = new Color32(px.r, px.g, px.b, 0);
                    continue;
                }
                byte m = mask.MaskSub[ly * mask.Bw + lx];
                byte newA = (byte)((px.a * m + 127) / 255);
                dstOut[row + x] = new Color32(px.r, px.g, px.b, newA);
            }
        }
    }

    /// <summary>对底图像素施加原位乘算黏膜/种族染色（接近白色时零开销跳过）。</summary>
    public static void ApplyMucosaTint(Color32[] pixels, Color tint)
    {
        if (pixels == null) return;
        float dr = Mathf.Abs(tint.r - 1f);
        float dg = Mathf.Abs(tint.g - 1f);
        float db = Mathf.Abs(tint.b - 1f);
        if (dr + dg + db < 0.02f) return;
        float tr = Mathf.Clamp01(tint.r);
        float tg = Mathf.Clamp01(tint.g);
        float tb = Mathf.Clamp01(tint.b);
        for (int i = 0; i < pixels.Length; i++)
        {
            Color32 p = pixels[i];
            if (p.a == 0) continue;
            // 仅轻度染深中亮组织，保护卡片纯暗底 (#10141B) 不偏色
            int maxC = p.r > p.g ? (p.r > p.b ? p.r : p.b) : (p.g > p.b ? p.g : p.b);
            if (maxC <= 36) continue;
            pixels[i] = new Color32(
                (byte)Mathf.Clamp((int)(p.r * tr + 0.5f), 0, 255),
                (byte)Mathf.Clamp((int)(p.g * tg + 0.5f), 0, 255),
                (byte)Mathf.Clamp((int)(p.b * tb + 0.5f), 0, 255),
                p.a);
        }
    }

    /// <summary>
    /// 一键三套医学滤镜着色（ColdCyanMedical / DarkBioScan / WarmPinkSoft）。
    /// 对中性灰白 Blender 底图施加可逆色调映射，同时保护透明底与卡片纯暗底。
    /// </summary>
    public static void ApplyColorFilter(Color32[] pixels, XRayColorFilterPreset filter)
    {
        if (pixels == null) return;
        float tr, tg, tb, liftR, liftG, liftB, contrast, blend;
        switch (filter)
        {
            case XRayColorFilterPreset.DarkBioScan:
                tr = 0.42f; tg = 1.02f; tb = 0.88f;
                liftR = 4f; liftG = 14f; liftB = 12f;
                contrast = 1.18f;
                blend = 0.72f;
                break;
            case XRayColorFilterPreset.WarmPinkSoft:
                tr = 1.06f; tg = 0.80f; tb = 0.88f;
                liftR = 14f; liftG = 6f; liftB = 10f;
                contrast = 0.96f;
                blend = 0.18f;
                break;
            case XRayColorFilterPreset.ColdCyanMedical:
            default:
                tr = 0.78f; tg = 0.95f; tb = 1.08f;
                liftR = 4f; liftG = 10f; liftB = 16f;
                contrast = 1.06f;
                blend = 0.72f;
                break;
        }

        for (int i = 0; i < pixels.Length; i++)
        {
            Color32 p = pixels[i];
            if (p.a <= 4) continue;
            // 仅对中亮灰阶像素施滤镜，保护深色卡片背景 #10141B
            int maxC = p.r > p.g ? (p.r > p.b ? p.r : p.b) : (p.g > p.b ? p.g : p.b);
            if (maxC <= 34) continue;
            float lum = (0.299f * p.r + 0.587f * p.g + 0.114f * p.b) * (1f / 255f);
            float mapped = Mathf.Clamp01((lum - 0.12f) * contrast + 0.12f);
            // WarmPinkSoft 仅轻度着色（保留 82% 医学图谱自然本色），ColdCyan / DarkBioScan 强化冷色 X-Ray 质感
            float r = Mathf.Lerp(p.r, mapped * 255f * tr + liftR, blend);
            float g = Mathf.Lerp(p.g, mapped * 255f * tg + liftG, blend);
            float b = Mathf.Lerp(p.b, mapped * 255f * tb + liftB, blend);
            pixels[i] = new Color32(
                (byte)Mathf.Clamp((int)(r + 0.5f), 0, 255),
                (byte)Mathf.Clamp((int)(g + 0.5f), 0, 255),
                (byte)Mathf.Clamp((int)(b + 0.5f), 0, 255),
                p.a);
        }
    }

    /// <summary>器官“种类 × 材质”正交解耦的材质轴着色（Organic / LivingLatex / BionicMetal / SlimeExotic）。</summary>
    public static void ApplyOrganMaterial(Color32[] pixels, XRayOrganMaterialKind material)
    {
        if (pixels == null || material == XRayOrganMaterialKind.Organic) return;
        float mr, mg, mb, specGain;
        switch (material)
        {
            case XRayOrganMaterialKind.LivingLatex:
                mr = 0.88f; mg = 0.64f; mb = 1.12f; specGain = 0.24f;
                break;
            case XRayOrganMaterialKind.BionicMetal:
                mr = 0.72f; mg = 0.90f; mb = 1.14f; specGain = 0.30f;
                break;
            case XRayOrganMaterialKind.SlimeExotic:
            default:
                mr = 0.60f; mg = 1.08f; mb = 0.92f; specGain = 0.18f;
                break;
        }
        for (int i = 0; i < pixels.Length; i++)
        {
            Color32 p = pixels[i];
            if (p.a <= 4) continue;
            int maxC = p.r > p.g ? (p.r > p.b ? p.r : p.b) : (p.g > p.b ? p.g : p.b);
            if (maxC <= 34) continue;
            float hi = maxC > 175 ? (maxC - 175) * (specGain / 80f) : 0f;
            float r = p.r * mr + 255f * hi;
            float g = p.g * mg + 255f * hi;
            float b = p.b * mb + 255f * hi;
            pixels[i] = new Color32(
                (byte)Mathf.Clamp((int)(r + 0.5f), 0, 255),
                (byte)Mathf.Clamp((int)(g + 0.5f), 0, 255),
                (byte)Mathf.Clamp((int)(b + 0.5f), 0, 255),
                p.a);
        }
    }

    /// <summary>按 `AssimProgress01` 沿 `*_Growth.png`（开口 0 → 深处 255 + 生物脉络）逐寸蔓延活体乳胶覆膜。</summary>
    public static void BlendGrowthOverlay(
        Color32[] dst,
        Color32[] growthPixels,
        int gw,
        int gh,
        int dstW,
        int dstH,
        float assimProgress01,
        float phase)
    {
        if (dst == null || growthPixels == null || assimProgress01 <= 0.01f || gw <= 0 || gh <= 0 || dstW <= 0 || dstH <= 0)
            return;
        Color32[] up = (gw == dstW && gh == dstH)
            ? growthPixels
            : ResamplePixelsBilinear(growthPixels, gw, gh, dstW, dstH);
        float thresh = Mathf.Clamp01(assimProgress01);
        float edgeWidth = 0.11f;
        float invEdge = 1f / edgeWidth;
        int n = Math.Min(dst.Length, up.Length);
        for (int i = 0; i < n; i++)
        {
            Color32 bg = dst[i];
            if (bg.a <= 4) continue;
            float gVal = up[i].r * (1f / 255f);
            if (gVal <= 0.004f) continue;
            float delta = thresh - gVal;
            if (delta < -edgeWidth) continue;

            float pulse = 0.85f + 0.15f * Mathf.Sin(phase * 2.2f + gVal * 10f);
            // 前沿带（亮紫青生物光晕）
            float front = delta >= -edgeWidth && delta <= edgeWidth
                ? (1f - Math.Abs(delta) * invEdge) * pulse
                : 0f;
            float covered = delta > 0f ? Mathf.Clamp01(delta * invEdge + 0.35f) : 0f;
            float covA = covered * 0.34f;
            float frontA = front * 0.52f;

            float oR = bg.r, oG = bg.g, oB = bg.b;
            if (covA > 0.002f)
            {
                float inv = 1f - covA;
                oR = 148f * covA + oR * inv;
                oG = 86f * covA + oG * inv;
                oB = 228f * covA + oB * inv;
            }
            if (frontA > 0.002f)
            {
                float inv = 1f - frontA;
                oR = 178f * frontA + oR * inv;
                oG = 146f * frontA + oG * inv;
                oB = 255f * frontA + oB * inv;
            }
            dst[i] = new Color32(
                (byte)Mathf.Clamp((int)(oR + 0.5f), 0, 255),
                (byte)Mathf.Clamp((int)(oG + 0.5f), 0, 255),
                (byte)Mathf.Clamp((int)(oB + 0.5f), 0, 255),
                bg.a);
        }
    }

    /// <summary>沿 `*_FlowS.png`（R=流速相位，G=管壁径向衰减）渲染流光。</summary>
    public static void BlendFlowOverlay(
        Color32[] dst,
        Color32[] flowPixels,
        int fw,
        int fh,
        int dstW,
        int dstH,
        float phase,
        Color tint,
        float intensity01)
    {
        if (dst == null || flowPixels == null || intensity01 <= 0.01f || fw <= 0 || fh <= 0 || dstW <= 0 || dstH <= 0)
            return;
        Color32[] up = (fw == dstW && fh == dstH)
            ? flowPixels
            : ResamplePixelsBilinear(flowPixels, fw, fh, dstW, dstH);
        float tr = tint.r * 255f, tg = tint.g * 255f, tb = tint.b * 255f;
        float gain = Mathf.Clamp01(intensity01) * 0.65f;
        int n = Math.Min(dst.Length, up.Length);
        for (int i = 0; i < n; i++)
        {
            Color32 fp = up[i];
            if (fp.g <= 8) continue;
            float s01 = fp.r * (1f / 255f);
            float radial = fp.g * (1f / 255f);
            float wave = 0.5f + 0.5f * Mathf.Sin(s01 * 22f - phase * 3.4f);
            float alpha = wave * wave * radial * gain;
            if (alpha <= 0.005f) continue;
            Color32 bg = dst[i];
            float inv = 1f - alpha;
            dst[i] = new Color32(
                (byte)Mathf.Clamp((int)(tr * alpha + bg.r * inv + 0.5f), 0, 255),
                (byte)Mathf.Clamp((int)(tg * alpha + bg.g * inv + 0.5f), 0, 255),
                (byte)Mathf.Clamp((int)(tb * alpha + bg.b * inv + 0.5f), 0, 255),
                bg.a);
        }
    }

    /// <summary>活体乳胶培养仓器官再生 3D 扫描光带。</summary>
    public static void BlendRegenScanline(Color32[] dst, int w, int h, float progress01, float phase)
    {
        if (dst == null || w <= 0 || h <= 0 || progress01 <= 0.001f)
            return;
        float p = Mathf.Clamp01(progress01);
        float scanY = (0.12f + 0.76f * (0.5f + 0.5f * Mathf.Sin(phase * 1.4f))) * h;
        float band = Math.Max(4f, h * 0.055f);
        float invBand = 1f / band;
        for (int y = 0; y < h; y++)
        {
            float dist = Math.Abs(y - scanY);
            if (dist > band) continue;
            float glow = (1f - dist * invBand) * 0.42f * (0.5f + 0.5f * p);
            float inv = 1f - glow;
            int row = y * w;
            for (int x = 0; x < w; x++)
            {
                Color32 c = dst[row + x];
                if (c.a <= 8) continue;
                dst[row + x] = new Color32(
                    (byte)Mathf.Clamp((int)(120f * glow + c.r * inv + 0.5f), 0, 255),
                    (byte)Mathf.Clamp((int)(235f * glow + c.g * inv + 0.5f), 0, 255),
                    (byte)Mathf.Clamp((int)(255f * glow + c.b * inv + 0.5f), 0, 255),
                    c.a);
            }
        }
    }

    public static XRayV2FluidOpticalSpec GetSpec(XRayV2FluidKind kind)
    {
        int idx = (int)kind;
        return (idx >= 0 && idx < Specs.Length) ? Specs[idx] : Specs[(int)XRayV2FluidKind.Urine];
    }

    struct ResolvedStratum
    {
        public float YBot;
        public float YTop;
        public float R, G, B;
        public float HiR, HiG, HiB;
        public float Opacity;
        public float Clarity;
        public float CloudAmp;
        public float Density;
    }

    /// <summary>返回最底层（密度最大，真正进入导尿管侧孔）液层的 RGB 颜色；无液体时返回 false。</summary>
    public static bool TryGetBottomFluidColor(IReadOnlyList<XRayV2FluidLayer> layers, out float r, out float g, out float b)
    {
        r = g = b = 0f;
        if (layers == null || layers.Count == 0) return false;
        float bestDensity = -1f;
        bool found = false;
        for (int i = 0; i < layers.Count; i++)
        {
            XRayV2FluidLayer lyr = layers[i];
            if (lyr.Fraction <= 0.003f) continue;
            XRayV2FluidOpticalSpec sp = GetSpec(lyr.Kind);
            if (!found || sp.Density > bestDensity)
            {
                bestDensity = sp.Density;
                if (lyr.HasCustomTint)
                {
                    r = Mathf.Lerp(sp.R, lyr.CustomTint.r * 255f, 0.50f);
                    g = Mathf.Lerp(sp.G, lyr.CustomTint.g * 255f, 0.50f);
                    b = Mathf.Lerp(sp.B, lyr.CustomTint.b * 255f, 0.50f);
                }
                else
                {
                    r = sp.R; g = sp.G; b = sp.B;
                }
                found = true;
            }
        }
        return found;
    }

    /// <summary>
    /// 在单个腔室边界内原位合成 Beer-Lambert 半透明液层。
    /// 当 <paramref name="catheterOverlay"/> 非空时执行完整深度夹心：后层液体(0.80×) → 导尿管覆盖 → 前层浸没薄纱与弯月面。
    /// </summary>
    public static void BlendCavity(
        Color32[] dst,
        XRayV2CavityIndex cav,
        IReadOnlyList<XRayV2FluidLayer> layers,
        float phase,
        Color32[] catheterOverlay = null)
    {
        if (dst == null || cav == null || !cav.IsValid || layers == null || layers.Count == 0)
            return;

        // 1) Collect & sort strata heaviest (bottom) -> lightest (top), normalizing if sum > 1
        Span<ResolvedStratum> strata = stackalloc ResolvedStratum[8];
        int nStrata = 0;
        float sumFrac = 0f;
        for (int i = 0; i < layers.Count && nStrata < 8; i++)
        {
            XRayV2FluidLayer lyr = layers[i];
            if (lyr.Fraction <= 0.002f) continue;
            sumFrac += lyr.Fraction;
            XRayV2FluidOpticalSpec sp = GetSpec(lyr.Kind);
            float cr = lyr.HasCustomTint ? Mathf.Lerp(sp.R, lyr.CustomTint.r * 255f, 0.45f) : sp.R;
            float cg = lyr.HasCustomTint ? Mathf.Lerp(sp.G, lyr.CustomTint.g * 255f, 0.45f) : sp.G;
            float cb = lyr.HasCustomTint ? Mathf.Lerp(sp.B, lyr.CustomTint.b * 255f, 0.45f) : sp.B;
            strata[nStrata++] = new ResolvedStratum
            {
                YBot = lyr.Fraction, // temporarily stores fraction before area mapping
                R = cr, G = cg, B = cb,
                HiR = sp.HiR, HiG = sp.HiG, HiB = sp.HiB,
                Opacity = sp.Opacity, Clarity = sp.Clarity, CloudAmp = sp.CloudAmp,
                Density = sp.Density,
            };
        }
        if (nStrata == 0 || sumFrac <= 0.002f) return;

        // Insertion sort descending by density (heaviest at index 0 = bottom!)
        for (int i = 1; i < nStrata; i++)
        {
            ResolvedStratum key = strata[i];
            int j = i - 1;
            while (j >= 0 && strata[j].Density < key.Density)
            {
                strata[j + 1] = strata[j];
                j--;
            }
            strata[j + 1] = key;
        }

        float totalFill = Mathf.Min(1f, sumFrac);
        float normScale = totalFill / sumFrac;
        float acc = 0f;
        for (int i = 0; i < nStrata; i++)
        {
            float f = strata[i].YBot * normScale;
            strata[i].YBot = cav.AreaFracToLocalY(acc);
            acc = Mathf.Min(1f, acc + f);
            strata[i].YTop = cav.AreaFracToLocalY(acc);
        }

        float ySurfBase = strata[nStrata - 1].YTop;
        ResolvedStratum topSp = strata[nStrata - 1];
        float menR = topSp.HiR * 0.85f + 255f * 0.15f;
        float menG = topSp.HiG * 0.85f + 255f * 0.15f;
        float menB = topSp.HiB * 0.85f + 255f * 0.15f;
        float topOp = topSp.Opacity;

        int fullW = cav.FullW;
        int x0 = cav.X0, y0 = cav.Y0, bw = cav.Bw, bh = cav.Bh;
        float invDepthSpan = 1f / Mathf.Max(10f, ySurfBase);
        float blendPx = Mathf.Max(3.2f, bh * 0.032f);
        float invBlendPx = 1f / blendPx;
        float kWave1 = (2f * Mathf.PI) / Mathf.Max(20f, bw);
        float kWave2 = kWave1 * 2f;
        bool drawMeniscus = totalFill < 0.965f;
        bool hasCath = catheterOverlay != null && catheterOverlay.Length == dst.Length;
        float scaleFactor = bh / 240f; // scale meniscus amplitudes relative to 536x604 vs 2K (~0.4x)
        float menRiseAmp = drawMeniscus ? Mathf.Clamp(2.8f * Mathf.Max(0.6f, scaleFactor), 1.6f, 4.2f) : 0f;
        float sloshAmp = drawMeniscus ? Mathf.Clamp(0.95f * Mathf.Max(0.6f, scaleFactor), 0.5f, 1.5f) : 0f;
        float rimSigma = Mathf.Clamp(1.3f * Mathf.Max(0.75f, scaleFactor), 1.0f, 2.0f);
        float invRim2 = 1f / (rimSigma * rimSigma);
        float invPlane2 = 1f / (Mathf.Max(2.2f, rimSigma * 2.4f) * Mathf.Max(2.2f, rimSigma * 2.4f));
        float invRefr2 = 1f / (Mathf.Max(1.2f, rimSigma * 1.15f) * Mathf.Max(1.2f, rimSigma * 1.15f));

        byte[] maskSub = cav.MaskSub;
        float[] distEdge = cav.DistEdge;
        float[] mucLum = cav.MucLum;

        // Precompute per-column slosh & interface wave once per call (stackalloc = 0 GC!)
        Span<float> colSlosh = bw <= 512 ? stackalloc float[bw] : new float[bw];
        Span<float> colIfaceWave = bw <= 512 ? stackalloc float[bw] : new float[bw];
        for (int lx = 0; lx < bw; lx++)
        {
            colSlosh[lx] = sloshAmp * (Mathf.Sin(lx * kWave1 + phase) + 0.5f * Mathf.Cos(lx * kWave2 - phase * 1.4f));
            colIfaceWave[lx] = 1.2f * Mathf.Sin(lx * 0.085f + phase * 0.7f) + 0.7f * Mathf.Cos(lx * 0.17f - phase * 0.5f);
        }

        // Row cap: skip pixels well above surface unless full OR catheter depth-sandwiched
        int lyMax = (drawMeniscus && !hasCath) ? Mathf.Min(bh - 1, (int)(ySurfBase + menRiseAmp + sloshAmp + 7f)) : (bh - 1);

        for (int ly = 0; ly <= lyMax; ly++)
        {
            int subRow = ly * bw;
            int dstRow = (y0 + ly) * fullW + x0;
            for (int lx = 0; lx < bw; lx++)
            {
                byte mByte = maskSub[subRow + lx];
                if (mByte == 0) continue;
                float m = mByte * (1f / 255f);
                float dEdge = distEdge[subRow + lx];

                // Concave capillary meniscus: rises UP (+y in Unity) near walls!
                float menRise = drawMeniscus ? menRiseAmp * Mathf.Exp(-Mathf.Pow(dEdge * (1f / 7.5f), 1.4f)) : 0f;
                float ySurf = ySurfBase + menRise + colSlosh[lx];

                // Distance BELOW surface (>0 inside liquid, <0 above surface)
                float belowSurf = ySurf - ly;
                if (belowSurf < -3.5f)
                {
                    // Empty upper cavity above meniscus: still draw depth-sandwiched catheter so upper shaft/balloon never vanish!
                    if (hasCath)
                    {
                        int cIdx = dstRow + lx;
                        Color32 cpOnly = catheterOverlay[cIdx];
                        if (cpOnly.a > 0)
                        {
                            Color32 bgOnly = dst[cIdx];
                            float ca = cpOnly.a * (1f / 255f);
                            float invC = 1f - ca;
                            dst[cIdx] = new Color32(
                                (byte)Mathf.Clamp((int)(cpOnly.r * ca + bgOnly.r * invC + 0.5f), 0, 255),
                                (byte)Mathf.Clamp((int)(cpOnly.g * ca + bgOnly.g * invC + 0.5f), 0, 255),
                                (byte)Mathf.Clamp((int)(cpOnly.b * ca + bgOnly.b * invC + 0.5f), 0, 255),
                                255);
                        }
                    }
                    continue;
                }

                float inLiq = Mathf.Clamp01((belowSurf + 1.1f) * 0.45f) * m;

                // Stratified blend across layers
                float wSum = 1e-6f;
                float cR = 0f, cG = 0f, cB = 0f, hR = 0f, hG = 0f, hB = 0f, op = 0f, cl = 0f, cld = 0f;
                float iw = colIfaceWave[lx];
                for (int si = 0; si < nStrata; si++)
                {
                    ref readonly ResolvedStratum st = ref strata[si];
                    float wBot = (si == 0) ? 1f : Mathf.Clamp01((ly - (st.YBot + iw)) * invBlendPx + 0.5f);
                    float wTop = (si == nStrata - 1) ? 1f : Mathf.Clamp01(((st.YTop + iw) - ly) * invBlendPx + 0.5f);
                    float w = wBot * wTop;
                    if (w <= 0f) continue;
                    wSum += w;
                    cR += w * st.R; cG += w * st.G; cB += w * st.B;
                    hR += w * st.HiR; hG += w * st.HiG; hB += w * st.HiB;
                    op += w * st.Opacity; cl += w * st.Clarity; cld += w * st.CloudAmp;
                }
                float invW = 1f / wSum;
                cR *= invW; cG *= invW; cB *= invW;
                hR *= invW; hG *= invW; hB *= invW;
                op *= invW; cl *= invW; cld *= invW;

                // Beer-Lambert mucosa-preserving shading
                float lm = mucLum[subRow + lx];
                float depthNorm = Mathf.Clamp01(belowSurf * invDepthSpan);
                float depthShade = 1.06f - 0.28f * (depthNorm * Mathf.Sqrt(depthNorm));
                float swirl = 0.5f * Mathf.Sin(lx * 0.062f + ly * 0.045f + phase)
                            + 0.3f * Mathf.Cos(lx * 0.12f - ly * 0.08f - phase * 0.8f);
                float wallAo = 0.82f + 0.18f * Mathf.Clamp01(dEdge * (1f / 6.0f));
                float mucMod = (1f - cl * 0.48f) + (cl * 0.80f) * lm;
                float shade = mucMod * depthShade * (1f + cld * swirl) * wallAo;

                float fR = cR * shade;
                float fG = cG * shade;
                float fB = cB * shade;

                // Glossy mucosal specular pass-through
                if (lm > 0.72f)
                {
                    float spPass = (lm - 0.72f) * (1f / 0.28f);
                    spPass = spPass * Mathf.Sqrt(spPass) * 0.45f;
                    fR += (hR - fR) * spPass;
                    fG += (hG - fG) * spPass;
                    fB += (hB - fB) * spPass;
                }

                // Meniscus sheen + subtle subsurface dark refraction line
                float menA = 0f;
                if (drawMeniscus)
                {
                    float dy2 = belowSurf * belowSurf;
                    float rimHi = Mathf.Exp(-dy2 * invRim2) * m;
                    float dPl = belowSurf - (rimSigma * 1.4f);
                    float topPl = Mathf.Exp(-(dPl * dPl) * invPlane2) * m * 0.42f;
                    float dRf = belowSurf - (rimSigma * 2.1f);
                    float refrDark = Mathf.Exp(-(dRf * dRf) * invRefr2) * m * 0.24f;
                    float mulRefr = 1f - refrDark;
                    fR *= mulRefr; fG *= mulRefr; fB *= mulRefr;
                    menA = Mathf.Clamp(rimHi * 0.78f + topPl * (0.45f + 0.35f * topOp), 0f, 0.92f);
                }

                float mainA = Mathf.Clamp(inLiq * op, 0f, 0.92f);
                int idx = dstRow + lx;
                Color32 bg = dst[idx];
                float oR = bg.r, oG = bg.g, oB = bg.b;

                if (hasCath)
                {
                    // Depth Sandwich: 80% back fluid -> Catheter (balloon) -> Front translucent veil + 100% meniscus!
                    float backA = mainA * 0.80f;
                    if (backA > 0.002f)
                    {
                        float invB = 1f - backA;
                        oR = fR * backA + oR * invB;
                        oG = fG * backA + oG * invB;
                        oB = fB * backA + oB * invB;
                    }
                    Color32 cp = catheterOverlay[idx];
                    if (cp.a > 0)
                    {
                        float ca = cp.a * (1f / 255f);
                        float invC = 1f - ca;
                        oR = cp.r * ca + oR * invC;
                        oG = cp.g * ca + oG * invC;
                        oB = cp.b * ca + oB * invC;
                    }
                    float frontVeil = mainA * 0.38f;
                    float frontA = Mathf.Clamp(frontVeil + menA * (1f - frontVeil), 0f, 0.95f);
                    if (frontA > 0.002f)
                    {
                        float wMen = Mathf.Clamp01(menA / Mathf.Max(1e-4f, frontA));
                        float frR = fR * (1f - wMen) + menR * wMen;
                        float frG = fG * (1f - wMen) + menG * wMen;
                        float frB = fB * (1f - wMen) + menB * wMen;
                        float invF = 1f - frontA;
                        oR = frR * frontA + oR * invF;
                        oG = frG * frontA + oG * invF;
                        oB = frB * frontA + oB * invF;
                    }
                }
                else
                {
                    if (mainA > 0.002f)
                    {
                        float invM = 1f - mainA;
                        oR = fR * mainA + oR * invM;
                        oG = fG * mainA + oG * invM;
                        oB = fB * mainA + oB * invM;
                    }
                    if (menA > 0.002f)
                    {
                        float invMn = 1f - menA;
                        oR = menR * menA + oR * invMn;
                        oG = menG * menA + oG * invMn;
                        oB = menB * menA + oB * invMn;
                    }
                }

                dst[idx] = new Color32(
                    (byte)Mathf.Clamp((int)(oR + 0.5f), 0, 255),
                    (byte)Mathf.Clamp((int)(oG + 0.5f), 0, 255),
                    (byte)Mathf.Clamp((int)(oB + 0.5f), 0, 255),
                    255);
            }
        }
    }

    /// <summary>在单人导尿管主干（排除水囊与 Y 型充水支管）叠加与最底层液体一致的定向流注脉冲。</summary>
    public static void CompositeSingleCatheterAndPulse(
        Color32[] dst,
        int w,
        int h,
        Color32[] catheterOverlay,
        byte[] drainCoreMask,
        XRayV2CavityIndex bladderCav,
        float fluidR,
        float fluidG,
        float fluidB,
        bool hasFluidPulse,
        bool reverseInfuse,
        float phase)
    {
        if (dst == null || catheterOverlay == null || catheterOverlay.Length != dst.Length) return;

        // Alpha-over catheter pixels OUTSIDE the bladder cavity (inside bladder already sandwiched!)
        int bx0 = bladderCav != null && bladderCav.IsValid ? bladderCav.X0 : -1;
        int by0 = bladderCav != null && bladderCav.IsValid ? bladderCav.Y0 : -1;
        int bx1 = bx0 >= 0 ? bx0 + bladderCav.Bw : -1;
        int by1 = by0 >= 0 ? by0 + bladderCav.Bh : -1;
        byte[] bMask = bladderCav?.MaskSub;
        int bBw = bladderCav?.Bw ?? 0;

        float dirSign = reverseInfuse ? -1f : 1f; // Unity y=0 is bottom: +phase moves downward (drain), -phase moves upward (infuse)!
        for (int y = 0; y < h; y++)
        {
            int row = y * w;
            float pSin = hasFluidPulse ? (0.5f + 0.5f * Mathf.Sin(y * 0.11f + dirSign * phase * 2.8f)) : 0f;
            float pulse = hasFluidPulse ? (pSin * pSin * 0.52f + 0.14f) : 0f;
            bool inBladY = (y >= by0 && y < by1);

            for (int x = 0; x < w; x++)
            {
                int idx = row + x;
                Color32 cp = catheterOverlay[idx];
                if (cp.a > 0)
                {
                    bool alreadySandwiched = inBladY && x >= bx0 && x < bx1 && bMask[(y - by0) * bBw + (x - bx0)] > 0;
                    if (!alreadySandwiched)
                    {
                        Color32 bg = dst[idx];
                        float ca = cp.a * (1f / 255f);
                        float inv = 1f - ca;
                        dst[idx] = new Color32(
                            (byte)Mathf.Clamp((int)(cp.r * ca + bg.r * inv + 0.5f), 0, 255),
                            (byte)Mathf.Clamp((int)(cp.g * ca + bg.g * inv + 0.5f), 0, 255),
                            (byte)Mathf.Clamp((int)(cp.b * ca + bg.b * inv + 0.5f), 0, 255),
                            255);
                    }
                }

                if (hasFluidPulse && drainCoreMask != null)
                {
                    byte dc = drainCoreMask[idx];
                    if (dc > 2)
                    {
                        float ga = (dc * (1f / 255f)) * pulse;
                        Color32 cur = dst[idx];
                        float keep = 1f - ga * 0.58f;
                        float add = ga * 0.78f;
                        dst[idx] = new Color32(
                            (byte)Mathf.Clamp((int)(cur.r * keep + fluidR * add + 0.5f), 0, 255),
                            (byte)Mathf.Clamp((int)(cur.g * keep + fluidG * add + 0.5f), 0, 255),
                            (byte)Mathf.Clamp((int)(cur.b * keep + fluidB * add + 0.5f), 0, 255),
                            255);
                    }
                }
            }
        }
    }

    /// <summary>
    /// 双人互联导尿管实时合成：男/女双膀胱深度夹心 + 零阴影互联导管 + 沿弧长 s 的定向脉冲（排除双水囊与不透明三通阀）。
    /// flowDirection: +1 = Male→Female, -1 = Female→Male, 0 = Balanced bidirectional gentle wave.
    /// </summary>
    public static void CompositeLinkedTransfer(
        Color32[] dst,
        Color32[] linkedBase,
        Color32[] linkedCatheter,
        byte[] tubeCoreMask,
        byte[] tubeArcLengthS,
        XRayV2CavityIndex maleBladder,
        XRayV2CavityIndex femaleBladder,
        IReadOnlyList<XRayV2FluidLayer> maleLayers,
        IReadOnlyList<XRayV2FluidLayer> femaleLayers,
        int flowDirection,
        float phase)
    {
        if (dst == null || linkedBase == null || dst.Length != linkedBase.Length) return;
        Array.Copy(linkedBase, dst, dst.Length);

        // 1) Depth-sandwiched fluids in both bladders (male & female)
        bool mHas = maleLayers != null && maleLayers.Count > 0;
        bool fHas = femaleLayers != null && femaleLayers.Count > 0;
        if (mHas) BlendCavity(dst, maleBladder, maleLayers, phase, linkedCatheter);
        if (fHas) BlendCavity(dst, femaleBladder, femaleLayers, -phase * 0.8f, linkedCatheter);

        // 2) Alpha-over linked catheter everywhere outside already-sandwiched bladder pixels
        if (linkedCatheter != null && linkedCatheter.Length == dst.Length)
        {
            int w = maleBladder.FullW;
            int h = maleBladder.FullH;
            for (int y = 0; y < h; y++)
            {
                int row = y * w;
                for (int x = 0; x < w; x++)
                {
                    int idx = row + x;
                    Color32 cp = linkedCatheter[idx];
                    if (cp.a == 0) continue;
                    if (mHas && IsInsideCavity(maleBladder, x, y)) continue;
                    if (fHas && IsInsideCavity(femaleBladder, x, y)) continue;
                    Color32 bg = dst[idx];
                    float ca = cp.a * (1f / 255f);
                    float inv = 1f - ca;
                    dst[idx] = new Color32(
                        (byte)Mathf.Clamp((int)(cp.r * ca + bg.r * inv + 0.5f), 0, 255),
                        (byte)Mathf.Clamp((int)(cp.g * ca + bg.g * inv + 0.5f), 0, 255),
                        (byte)Mathf.Clamp((int)(cp.b * ca + bg.b * inv + 0.5f), 0, 255),
                        255);
                }
            }
        }

        // 3) Directional flow pulses strictly along snapped centerline tubeCoreMask (zero glow on balloons & opaque stopcock!)
        if (tubeCoreMask == null || tubeArcLengthS == null) return;
        float fr = 234f, fg = 194f, fb = 68f;
        bool gotCol = (flowDirection >= 0)
            ? (TryGetBottomFluidColor(maleLayers, out fr, out fg, out fb) || TryGetBottomFluidColor(femaleLayers, out fr, out fg, out fb))
            : (TryGetBottomFluidColor(femaleLayers, out fr, out fg, out fb) || TryGetBottomFluidColor(maleLayers, out fr, out fg, out fb));
        if (!gotCol) return;

        for (int i = 0; i < dst.Length; i++)
        {
            byte tc = tubeCoreMask[i];
            if (tc <= 2) continue;
            byte sByte = tubeArcLengthS[i];
            if (sByte == 0) continue;
            float s01 = sByte * (1f / 255f);
            float wave;
            if (flowDirection > 0)
                wave = 0.5f + 0.5f * Mathf.Sin(s01 * 32f - phase * 3.0f);
            else if (flowDirection < 0)
                wave = 0.5f + 0.5f * Mathf.Sin(s01 * 32f + phase * 3.0f);
            else
                wave = 0.5f + 0.5f * Mathf.Sin(s01 * 24f) * Mathf.Cos(phase * 2.2f);
            float pulse = wave * wave * 0.62f + 0.16f;
            float ga = (tc * (1f / 255f)) * pulse;
            Color32 cur = dst[i];
            float keep = 1f - ga * 0.60f;
            float add = ga * 0.84f;
            dst[i] = new Color32(
                (byte)Mathf.Clamp((int)(cur.r * keep + fr * add + 0.5f), 0, 255),
                (byte)Mathf.Clamp((int)(cur.g * keep + fg * add + 0.5f), 0, 255),
                (byte)Mathf.Clamp((int)(cur.b * keep + fb * add + 0.5f), 0, 255),
                255);
        }
    }

    static bool IsInsideCavity(XRayV2CavityIndex cav, int x, int y)
    {
        if (cav == null || !cav.IsValid) return false;
        int lx = x - cav.X0;
        int ly = y - cav.Y0;
        if (lx < 0 || lx >= cav.Bw || ly < 0 || ly >= cav.Bh) return false;
        return cav.MaskSub[ly * cav.Bw + lx] > 0;
    }
}
