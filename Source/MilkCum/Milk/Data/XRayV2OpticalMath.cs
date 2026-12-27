using System;
using System.Collections.Generic;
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

/// <summary>V7 单向推开生物力学阴道抽插序列类型（24 帧无缝循环，零内吸）。</summary>
public enum XRayV2ThrustKind : byte
{
    None = 0,
    Penis = 1,
    Vibrator = 2,
    Dilator = 3,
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

    public static XRayV2ThrustKind SelectThrustKind(bool isLiveVaginalSex, bool isMachine, bool hasVaginalVibrator, bool hasDilator)
    {
        if (hasDilator) return XRayV2ThrustKind.Dilator;
        if (isMachine) return XRayV2ThrustKind.Vibrator;
        if (isLiveVaginalSex) return XRayV2ThrustKind.Penis;
        if (hasVaginalVibrator) return XRayV2ThrustKind.Vibrator;
        return XRayV2ThrustKind.None;
    }

    /// <summary>将相位 u ∈ [0, 1) 映射到 24 帧循环帧号（射精搏动时停留在宫颈深压区间 10..14 帧微搏动）。</summary>
    public static int SelectThrustFrameIndex(float cyclePhase01, bool ejaculating, int frameCount = 24)
    {
        if (frameCount <= 1) return 0;
        float u = cyclePhase01 - Mathf.Floor(cyclePhase01);
        if (ejaculating)
        {
            // Peak cervical contact sits around frame [0.42..0.58] of the 24-frame cycle!
            float pulse = 0.44f + 0.12f * (0.5f + 0.5f * Mathf.Sin(u * Mathf.PI * 4f));
            return Mathf.Clamp(Mathf.RoundToInt(pulse * (frameCount - 1)), 0, frameCount - 1);
        }
        return Mathf.Clamp(Mathf.FloorToInt(u * frameCount), 0, frameCount - 1);
    }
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

        // Row cap: skip pixels well above surface unless full
        int lyMax = drawMeniscus ? Mathf.Min(bh - 1, (int)(ySurfBase + menRiseAmp + sloshAmp + 7f)) : (bh - 1);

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
                if (belowSurf < -3.5f) continue;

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
