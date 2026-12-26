using UnityEngine;
using Verse;

namespace MilkCum.UI;

/// <summary>
/// 程序化抗锯齿 2D X 光切面贴图缓存 + 真实人体医学解剖 PNG 镂空贴图懒加载。
/// 采用「反相镂空遮罩」方案：腔室外像素与 <see cref="ColCardBg"/>（#10141B）精确一致。
/// </summary>
[StaticConstructorOnStartup]
internal static class AnatomyXRayTextures
{
    public static readonly Color ColCardBg = new(16f / 255f, 20f / 255f, 27f / 255f, 1.0f);
    public static readonly Color ColCavityVoid = new(8f / 255f, 11f / 255f, 16f / 255f, 1.0f);
    static readonly Color ColOutline = new(0.40f, 0.59f, 0.76f, 0.94f);
    static readonly Color ColInnerGlass = new(0.22f, 0.34f, 0.46f, 0.28f);

    static bool _initialized;
    static bool _realLoaded;
    static Texture2D _realMamL;
    static Texture2D _realMamR;
    static Texture2D _realPelvisF;
    static Texture2D _realPelvisM;

    public static Texture2D RealMammaryCutoutL { get { EnsureRealTextures(); return _realMamL; } }
    public static Texture2D RealMammaryCutoutR { get { EnsureRealTextures(); return _realMamR; } }
    public static Texture2D RealPelvisFemaleCutout { get { EnsureRealTextures(); return _realPelvisF; } }
    public static Texture2D RealPelvisMaleCutout { get { EnsureRealTextures(); return _realPelvisM; } }

    static void EnsureRealTextures()
    {
        if (_realLoaded) return;
        _realLoaded = true;
        _realMamL = ContentFinder<Texture2D>.Get("UI/XRay/XRay_Mammary_Cutout_L", reportFailure: false);
        _realMamR = ContentFinder<Texture2D>.Get("UI/XRay/XRay_Mammary_Cutout_R", reportFailure: false);
        _realPelvisF = ContentFinder<Texture2D>.Get("UI/XRay/XRay_Pelvis_Female_Cutout", reportFailure: false);
        _realPelvisM = ContentFinder<Texture2D>.Get("UI/XRay/XRay_Pelvis_Male_Cutout", reportFailure: false);
    }

    public static Texture2D BreastCutoutLeft { get; private set; }
    public static Texture2D BreastCutoutRight { get; private set; }
    public static Texture2D BreastRimLeft { get; private set; }
    public static Texture2D BreastRimRight { get; private set; }
    public static Texture2D BreastDuctsLeft { get; private set; }
    public static Texture2D BreastDuctsRight { get; private set; }
    public static Texture2D BreastNippleLeft { get; private set; }
    public static Texture2D BreastNippleRight { get; private set; }
    public static Texture2D BreastScarCapLeft { get; private set; }
    public static Texture2D BreastScarCapRight { get; private set; }

    public static Texture2D BladderCutout { get; private set; }
    public static Texture2D BladderRim { get; private set; }
    public static Texture2D UterusCutout { get; private set; }
    public static Texture2D UterusRim { get; private set; }
    public static Texture2D RectumCutout { get; private set; }
    public static Texture2D RectumRim { get; private set; }

    public static Texture2D UrethraMaleCurve { get; private set; }
    public static Texture2D UrethraFemaleStraight { get; private set; }

    public static Texture2D SoftGlow { get; private set; }
    public static Texture2D Droplet { get; private set; }
    public static Texture2D PlugSilhouette { get; private set; }
    public static Texture2D ClampRing { get; private set; }
    public static Texture2D TaijiMedallion { get; private set; }
    public static Texture2D FetusEarly { get; private set; }
    public static Texture2D FetusMid { get; private set; }
    public static Texture2D FetusLate { get; private set; }
    public static Texture2D PenetrationShaft { get; private set; }
    public static Texture2D DollBreastCup { get; private set; }

    public static void EnsureInitialized()
    {
        if (_initialized && BreastCutoutLeft != null) return;
        _initialized = true;

        BreastCutoutLeft = BuildCutout(192, 192, (u, v) => BreastSdf(u, v), 0.022f);
        BreastCutoutRight = BuildCutout(192, 192, (u, v) => BreastSdf(1f - u, v), 0.022f);
        BreastRimLeft = BuildRimGlow(192, 192, (u, v) => BreastSdf(u, v), 0.048f);
        BreastRimRight = BuildRimGlow(192, 192, (u, v) => BreastSdf(1f - u, v), 0.048f);
        BreastDuctsLeft = BuildBreastDucts(192, 192, flipX: false);
        BreastDuctsRight = BuildBreastDucts(192, 192, flipX: true);
        BreastNippleLeft = BuildBreastNipple(192, 192, flipX: false);
        BreastNippleRight = BuildBreastNipple(192, 192, flipX: true);
        BreastScarCapLeft = BuildBreastScarCap(192, 192, flipX: false);
        BreastScarCapRight = BuildBreastScarCap(192, 192, flipX: true);

        BladderCutout = BuildCutout(128, 128, BladderSdf, 0.028f);
        BladderRim = BuildRimGlow(128, 128, BladderSdf, 0.056f);

        UterusCutout = BuildCutout(144, 144, UterusSdf, 0.026f);
        UterusRim = BuildRimGlow(144, 144, UterusSdf, 0.054f);

        RectumCutout = BuildCutout(128, 144, RectumSdf, 0.026f);
        RectumRim = BuildRimGlow(128, 144, RectumSdf, 0.054f);

        UrethraMaleCurve = BuildUrethraMaleCurve(128, 128);
        UrethraFemaleStraight = BuildUrethraFemaleStraight(128, 128);

        SoftGlow = BuildSoftGlow(64);
        Droplet = BuildDroplet(24);
        PlugSilhouette = BuildPlugSilhouette(48, 64);
        ClampRing = BuildClampRing(32);
        TaijiMedallion = BuildTaijiMedallion(96);
        FetusEarly = BuildFetusSprite(64, stage: 0);
        FetusMid = BuildFetusSprite(96, stage: 1);
        FetusLate = BuildFetusSprite(128, stage: 2);
        PenetrationShaft = BuildPenetrationShaft(48, 128);
        DollBreastCup = BuildDollBreastCup(48);
    }

    static Texture2D CreateTex(int w, int h, Color32[] pixels)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, mipChain: false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave
        };
        tex.SetPixels32(pixels);
        tex.Apply(updateMipmaps: false, makeNoLongerReadable: true);
        return tex;
    }

    delegate float SdfFunc(float u, float v);

    // u,v ∈ [0,1], v=0 底部, v=1 顶部
    static Texture2D BuildCutout(int w, int h, SdfFunc sdfFn, float borderW)
    {
        var px = new Color32[w * h];
        float aa = 1.5f / Mathf.Min(w, h);
        for (int y = 0; y < h; y++)
        {
            float v = (y + 0.5f) / h;
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w;
                float d = sdfFn(u, v);
                Color c;
                if (d > borderW * 0.65f + aa)
                {
                    c = ColCardBg;
                }
                else if (d < -borderW * 0.9f - aa)
                {
                    float inner = Mathf.Clamp01(1f - (-d - borderW * 0.9f) / 0.09f);
                    c = new Color(ColInnerGlass.r, ColInnerGlass.g, ColInnerGlass.b, ColInnerGlass.a * inner * inner);
                }
                else
                {
                    float outsideT = Smoothstep(-borderW * 0.2f, borderW * 0.65f + aa, d);
                    float lineAlpha = Smoothstep(-borderW * 0.9f - aa, -borderW * 0.35f, d);
                    Color wall = Color.Lerp(ColOutline, ColCardBg, outsideT);
                    wall.a = Mathf.Lerp(lineAlpha * ColOutline.a, 1f, outsideT);
                    c = wall;
                }
                px[y * w + x] = c;
            }
        }
        return CreateTex(w, h, px);
    }

    static Texture2D BuildRimGlow(int w, int h, SdfFunc sdfFn, float rimW)
    {
        var px = new Color32[w * h];
        for (int y = 0; y < h; y++)
        {
            float v = (y + 0.5f) / h;
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w;
                float d = sdfFn(u, v);
                float dist = Mathf.Abs(d);
                float a = dist < rimW ? (1f - dist / rimW) : 0f;
                a = a * a;
                px[y * w + x] = new Color(1f, 1f, 1f, a);
            }
        }
        return CreateTex(w, h, px);
    }

    // 解剖左乳（屏幕右侧卡片）：胸壁在左侧 u≈0.14，饱满水滴穹顶向外侧右下突出至 u≈0.83, v≈0.39
    static float BreastSdf(float u, float v)
    {
        // 主椭圆体
        float dx = (u - 0.44f) / 0.36f;
        float dy = (v - 0.46f) / 0.34f;
        float mainBlob = Mathf.Sqrt(dx * dx + dy * dy) - 1f;

        // 上斜胸大肌过渡
        float dUpper = SdSegment(u, v, 0.16f, 0.80f, 0.72f, 0.52f) - 0.11f;
        float dLower = SdSegment(u, v, 0.16f, 0.20f, 0.69f, 0.34f) - 0.10f;
        float dome = SmoothMin(mainBlob * 0.32f, SmoothMin(dUpper, dLower, 0.12f), 0.10f);

        // 平滑削平内侧胸壁
        float chestWall = 0.15f - u;
        return SmoothMax(dome, chestWall, 0.045f);
    }

    static Texture2D BuildBreastDucts(int w, int h, bool flipX)
    {
        var px = new Color32[w * h];
        Vector2 apex = new(0.79f, 0.41f);
        Vector2[] starts =
        {
            new(0.24f, 0.72f),
            new(0.22f, 0.58f),
            new(0.23f, 0.44f),
            new(0.26f, 0.30f),
            new(0.36f, 0.62f),
            new(0.38f, 0.49f),
            new(0.40f, 0.36f),
            new(0.50f, 0.56f),
            new(0.52f, 0.38f),
        };
        for (int y = 0; y < h; y++)
        {
            float v = (y + 0.5f) / h;
            for (int x = 0; x < w; x++)
            {
                float uRaw = (x + 0.5f) / w;
                float u = flipX ? (1f - uRaw) : uRaw;
                float dBreast = BreastSdf(u, v);
                if (dBreast > -0.025f)
                {
                    px[y * w + x] = new Color32(0, 0, 0, 0);
                    continue;
                }

                float minD = 10f;
                for (int i = 0; i < starts.Length; i++)
                {
                    Vector2 s = starts[i];
                    Vector2 ctrl = new(
                        Mathf.Lerp(s.x, apex.x, 0.48f),
                        Mathf.Lerp(s.y, apex.y, 0.36f));
                    minD = Mathf.Min(minD, SdQuadBezierApprox(u, v, s, ctrl, apex));
                }

                float tube = 1f - Smoothstep(0.004f, 0.013f, minD);
                float lobeGlow = 0f;
                for (int i = 0; i < 4; i++)
                {
                    float ld = Vector2.Distance(new Vector2(u, v), starts[i]);
                    lobeGlow = Mathf.Max(lobeGlow, (1f - Smoothstep(0.015f, 0.055f, ld)) * 0.45f);
                }
                float a = Mathf.Clamp01(tube * 0.52f + lobeGlow);
                px[y * w + x] = new Color(0.86f, 0.94f, 1.0f, a);
            }
        }
        return CreateTex(w, h, px);
    }

    static Texture2D BuildBreastNipple(int w, int h, bool flipX)
    {
        var px = new Color32[w * h];
        for (int y = 0; y < h; y++)
        {
            float v = (y + 0.5f) / h;
            for (int x = 0; x < w; x++)
            {
                float uRaw = (x + 0.5f) / w;
                float u = flipX ? (1f - uRaw) : uRaw;
                float dTip = SdSegment(u, v, 0.79f, 0.41f, 0.885f, 0.395f) - 0.036f;
                float dCanal = SdSegment(u, v, 0.77f, 0.413f, 0.895f, 0.393f) - 0.007f;
                if (dTip < 0.012f)
                {
                    float body = 1f - Smoothstep(-0.008f, 0.012f, dTip);
                    float edge = 1f - Smoothstep(0.0f, 0.014f, Mathf.Abs(dTip));
                    Color c = Color.Lerp(new Color(0.72f, 0.52f, 0.56f, body * 0.92f),
                        new Color(0.95f, 0.72f, 0.76f, 0.95f), edge * 0.65f);
                    if (dCanal < 0.005f)
                        c = Color.Lerp(c, new Color(0.98f, 0.95f, 0.86f, 0.95f), 0.72f);
                    px[y * w + x] = c;
                }
                else
                {
                    px[y * w + x] = new Color32(0, 0, 0, 0);
                }
            }
        }
        return CreateTex(w, h, px);
    }

    static Texture2D BuildBreastScarCap(int w, int h, bool flipX)
    {
        var px = new Color32[w * h];
        for (int y = 0; y < h; y++)
        {
            float v = (y + 0.5f) / h;
            for (int x = 0; x < w; x++)
            {
                float uRaw = (x + 0.5f) / w;
                float u = flipX ? (1f - uRaw) : uRaw;
                float dBar = SdSegment(u, v, 0.79f, 0.35f, 0.79f, 0.47f) - 0.018f;
                float dX1 = SdSegment(u, v, 0.76f, 0.37f, 0.84f, 0.45f) - 0.010f;
                float dX2 = SdSegment(u, v, 0.76f, 0.45f, 0.84f, 0.37f) - 0.010f;
                float d = Mathf.Min(dBar, Mathf.Min(dX1, dX2));
                if (d < 0.010f)
                {
                    float a = 1f - Smoothstep(-0.004f, 0.010f, d);
                    Color c = d == dBar
                        ? new Color(0.75f, 0.16f, 0.16f, a * 0.95f)
                        : new Color(1.0f, 0.62f, 0.28f, a * 0.98f);
                    px[y * w + x] = c;
                }
                else
                {
                    px[y * w + x] = new Color32(0, 0, 0, 0);
                }
            }
        }
        return CreateTex(w, h, px);
    }

    // 膀胱：圆润倒三角/水滴囊腔
    static float BladderSdf(float u, float v)
    {
        float cx = 0.5f;
        float widthAtV = Mathf.Lerp(0.11f, 0.34f, Smoothstep(0.10f, 0.66f, v));
        float dx = (u - cx) / Mathf.Max(0.08f, widthAtV);
        float dy = (v - 0.52f) / 0.35f;
        float sac = (Mathf.Sqrt(dx * dx + dy * dy) - 1f) * 0.26f;
        float neck = SdSegment(u, v, 0.5f, 0.10f, 0.5f, 0.28f) - 0.075f;
        return SmoothMin(sac, neck, 0.07f);
    }

    // 子宫：上宽下窄倒梨形 + 底部宫颈管
    static float UterusSdf(float u, float v)
    {
        float dx = (u - 0.5f) / 0.33f;
        float dy = (v - 0.60f) / 0.28f;
        float fundus = (Mathf.Sqrt(dx * dx + dy * dy) - 1f) * 0.28f;
        float hornL = SdSegment(u, v, 0.50f, 0.66f, 0.22f, 0.78f) - 0.075f;
        float hornR = SdSegment(u, v, 0.50f, 0.66f, 0.78f, 0.78f) - 0.075f;
        float cervix = SdSegment(u, v, 0.50f, 0.12f, 0.50f, 0.44f) - 0.105f;
        float body = SmoothMin(fundus, SmoothMin(hornL, hornR, 0.08f), 0.08f);
        return SmoothMin(body, cervix, 0.09f);
    }

    // 直肠：温和 S 弯曲壶腹 + 下端肛管
    static float RectumSdf(float u, float v)
    {
        float d1 = SdSegment(u, v, 0.56f, 0.86f, 0.46f, 0.62f) - 0.17f;
        float d2 = SdSegment(u, v, 0.46f, 0.62f, 0.52f, 0.36f) - 0.22f;
        float d3 = SdSegment(u, v, 0.52f, 0.36f, 0.49f, 0.10f) - 0.11f;
        return SmoothMin(d1, SmoothMin(d2, d3, 0.09f), 0.09f);
    }

    static Texture2D BuildUrethraMaleCurve(int w, int h)
    {
        var px = new Color32[w * h];
        Vector2 p0 = new(0.50f, 0.96f);
        Vector2 p1 = new(0.42f, 0.56f);
        Vector2 p2 = new(0.22f, 0.46f);
        Vector2 p3 = new(0.20f, 0.10f);
        for (int y = 0; y < h; y++)
        {
            float v = (y + 0.5f) / h;
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w;
                float d = Mathf.Min(
                    SdQuadBezierApprox(u, v, p0, p1, p2),
                    SdSegment(u, v, p2.x, p2.y, p3.x, p3.y));
                float outer = 1f - Smoothstep(0.036f, 0.056f, d);
                float lumen = 1f - Smoothstep(0.012f, 0.024f, d);
                Color c = Color.Lerp(new Color(0.42f, 0.72f, 0.90f, outer * 0.85f),
                    new Color(0.08f, 0.14f, 0.20f, lumen * 0.92f), lumen);
                px[y * w + x] = c;
            }
        }
        return CreateTex(w, h, px);
    }

    static Texture2D BuildUrethraFemaleStraight(int w, int h)
    {
        var px = new Color32[w * h];
        for (int y = 0; y < h; y++)
        {
            float v = (y + 0.5f) / h;
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w;
                float d = SdSegment(u, v, 0.50f, 0.96f, 0.50f, 0.34f);
                float outer = 1f - Smoothstep(0.044f, 0.064f, d);
                float lumen = 1f - Smoothstep(0.018f, 0.030f, d);
                Color c = Color.Lerp(new Color(0.42f, 0.78f, 0.94f, outer * 0.85f),
                    new Color(0.08f, 0.14f, 0.20f, lumen * 0.92f), lumen);
                px[y * w + x] = c;
            }
        }
        return CreateTex(w, h, px);
    }

    static Texture2D BuildSoftGlow(int size)
    {
        var px = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            float dy = ((y + 0.5f) / size - 0.5f) * 2f;
            for (int x = 0; x < size; x++)
            {
                float dx = ((x + 0.5f) / size - 0.5f) * 2f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(1f - r);
                a = a * a * (3f - 2f * a);
                px[y * size + x] = new Color(1f, 1f, 1f, a);
            }
        }
        return CreateTex(size, size, px);
    }

    static Texture2D BuildDroplet(int size)
    {
        var px = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            float v = (y + 0.5f) / size;
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size;
                float d = SdSegment(u, v, 0.5f, 0.34f, 0.5f, 0.70f) - Mathf.Lerp(0.24f, 0.06f, Mathf.Clamp01((v - 0.30f) / 0.45f));
                float a = 1f - Smoothstep(-0.04f, 0.06f, d);
                px[y * size + x] = new Color(1f, 1f, 1f, a);
            }
        }
        return CreateTex(size, size, px);
    }

    static Texture2D BuildPlugSilhouette(int w, int h)
    {
        var px = new Color32[w * h];
        for (int y = 0; y < h; y++)
        {
            float v = (y + 0.5f) / h;
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w;
                float bulbDx = (u - 0.5f) / 0.30f;
                float bulbDy = (v - 0.62f) / 0.25f;
                float bulb = (Mathf.Sqrt(bulbDx * bulbDx + bulbDy * bulbDy) - 1f) * 0.22f;
                float stem = SdSegment(u, v, 0.5f, 0.16f, 0.5f, 0.48f) - 0.085f;
                float baseFlange = SdSegment(u, v, 0.22f, 0.14f, 0.78f, 0.14f) - 0.055f;
                float d = SmoothMin(bulb, SmoothMin(stem, baseFlange, 0.04f), 0.05f);
                float a = 1f - Smoothstep(-0.01f, 0.03f, d);
                float highlight = 1f - Smoothstep(0.0f, 0.14f, Vector2.Distance(new Vector2(u, v), new Vector2(0.42f, 0.68f)));
                Color c = Color.Lerp(new Color(0.76f, 0.36f, 0.90f, a * 0.94f),
                    new Color(0.98f, 0.86f, 1.0f, a), highlight * 0.45f);
                px[y * w + x] = c;
            }
        }
        return CreateTex(w, h, px);
    }

    static Texture2D BuildClampRing(int size)
    {
        var px = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            float v = (y + 0.5f) / size;
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size;
                float r = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f));
                float ring = Mathf.Abs(r - 0.32f) - 0.09f;
                float slash = SdSegment(u, v, 0.24f, 0.24f, 0.76f, 0.76f) - 0.07f;
                float d = Mathf.Min(ring, slash);
                float a = 1f - Smoothstep(-0.02f, 0.04f, d);
                px[y * size + x] = new Color(1.0f, 0.42f, 0.32f, a * 0.96f);
            }
        }
        return CreateTex(size, size, px);
    }

    static Texture2D BuildTaijiMedallion(int size)
    {
        var px = new Color32[size * size];
        Color colYang = new(0.97f, 0.90f, 0.68f, 1f);
        Color colYin = new(0.18f, 0.14f, 0.28f, 1f);
        Color colRing = new(0.86f, 0.72f, 0.38f, 0.95f);

        for (int y = 0; y < size; y++)
        {
            float py = ((y + 0.5f) / size - 0.5f) * 2f;
            for (int x = 0; x < size; x++)
            {
                float pxC = ((x + 0.5f) / size - 0.5f) * 2f;
                float r = Mathf.Sqrt(pxC * pxC + py * py);
                if (r > 0.98f)
                {
                    px[y * size + x] = new Color32(0, 0, 0, 0);
                    continue;
                }

                float outerA = 1f - Smoothstep(0.90f, 0.98f, r);
                if (r > 0.84f)
                {
                    px[y * size + x] = new Color(colRing.r, colRing.g, colRing.b, colRing.a * outerA);
                    continue;
                }

                const float R = 0.84f;
                float halfR = R * 0.5f;
                float dTop = Mathf.Sqrt(pxC * pxC + (py - halfR) * (py - halfR));
                float dBot = Mathf.Sqrt(pxC * pxC + (py + halfR) * (py + halfR));

                // 右半为阳，左半为阴；上半小圆补阳，下半小圆补阴
                bool isYang = pxC > 0f;
                if (dTop < halfR) isYang = true;
                else if (dBot < halfR) isYang = false;

                // 太极鱼眼
                if (dTop < R * 0.13f) isYang = false;
                else if (dBot < R * 0.13f) isYang = true;

                Color c = isYang ? colYang : colYin;
                float innerRim = 1f - Smoothstep(0.80f, 0.85f, r);
                c = Color.Lerp(colRing, c, innerRim);
                c.a = outerA;
                px[y * size + x] = c;
            }
        }
        return CreateTex(size, size, px);
    }

    static float SdSegment(float px, float py, float ax, float ay, float bx, float by)
    {
        float pax = px - ax;
        float pay = py - ay;
        float bax = bx - ax;
        float bay = by - ay;
        float denom = bax * bax + bay * bay;
        float h = denom > 1e-6f ? Mathf.Clamp01((pax * bax + pay * bay) / denom) : 0f;
        float dx = pax - bax * h;
        float dy = pay - bay * h;
        return Mathf.Sqrt(dx * dx + dy * dy);
    }

    static float SdQuadBezierApprox(float px, float py, Vector2 p0, Vector2 p1, Vector2 p2)
    {
        float minD = 10f;
        Vector2 prev = p0;
        const int steps = 8;
        for (int i = 1; i <= steps; i++)
        {
            float t = i / (float)steps;
            float inv = 1f - t;
            Vector2 cur = inv * inv * p0 + 2f * inv * t * p1 + t * t * p2;
            minD = Mathf.Min(minD, SdSegment(px, py, prev.x, prev.y, cur.x, cur.y));
            prev = cur;
        }
        return minD;
    }

    static float Smoothstep(float edge0, float edge1, float x)
    {
        float t = Mathf.Clamp01((x - edge0) / Mathf.Max(1e-5f, edge1 - edge0));
        return t * t * (3f - 2f * t);
    }

    static float SmoothMin(float a, float b, float k)
    {
        float h = Mathf.Clamp01(0.5f + 0.5f * (b - a) / Mathf.Max(1e-5f, k));
        return Mathf.Lerp(b, a, h) - k * h * (1f - h);
    }

    static float SmoothMax(float a, float b, float k) => -SmoothMin(-a, -b, k);

    static Texture2D BuildFetusSprite(int size, int stage)
    {
        var px = new Color32[size * size];
        Color colSac = new(0.98f, 0.88f, 0.65f, 0.24f);
        Color colBody = new(1.00f, 0.84f, 0.78f, 0.94f);
        Color colRim = new(1.00f, 0.95f, 0.88f, 0.96f);

        for (int y = 0; y < size; y++)
        {
            float v = (y + 0.5f) / size;
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size;
                float sacR = Vector2.Distance(new Vector2(u, v), new Vector2(0.50f, 0.50f));
                float sacA = (1f - Smoothstep(0.36f, 0.48f, sacR)) * colSac.a;
                Color c = new(colSac.r, colSac.g, colSac.b, sacA);

                float dBody;
                if (stage == 0)
                {
                    float dEmbryo = SdQuadBezierApprox(u, v, new(0.42f, 0.60f), new(0.58f, 0.52f), new(0.46f, 0.36f)) - 0.085f;
                    float dHead = Vector2.Distance(new Vector2(u, v), new Vector2(0.43f, 0.60f)) - 0.11f;
                    dBody = SmoothMin(dEmbryo, dHead, 0.04f);
                }
                else if (stage == 1)
                {
                    float dHead = Vector2.Distance(new Vector2(u, v), new Vector2(0.42f, 0.64f)) - 0.155f;
                    float dSpine = SdQuadBezierApprox(u, v, new(0.46f, 0.56f), new(0.68f, 0.44f), new(0.44f, 0.28f)) - 0.105f;
                    float dLimb = SdSegment(u, v, 0.46f, 0.42f, 0.34f, 0.36f) - 0.045f;
                    dBody = SmoothMin(SmoothMin(dHead, dSpine, 0.05f), dLimb, 0.04f);
                }
                else
                {
                    float dHead = Vector2.Distance(new Vector2(u, v), new Vector2(0.46f, 0.30f)) - 0.18f;
                    float dSpine = SdQuadBezierApprox(u, v, new(0.48f, 0.42f), new(0.68f, 0.58f), new(0.40f, 0.72f)) - 0.135f;
                    float dLeg = SdSegment(u, v, 0.40f, 0.72f, 0.32f, 0.54f) - 0.065f;
                    float dArm = SdSegment(u, v, 0.50f, 0.48f, 0.36f, 0.42f) - 0.052f;
                    dBody = SmoothMin(SmoothMin(dHead, dSpine, 0.05f), SmoothMin(dLeg, dArm, 0.04f), 0.04f);
                }

                if (dBody < 0.03f)
                {
                    float ba = 1f - Smoothstep(-0.015f, 0.025f, dBody);
                    float edge = 1f - Smoothstep(0f, 0.03f, Mathf.Abs(dBody));
                    Color bc = Color.Lerp(colBody, colRim, edge * 0.55f);
                    bc.a *= ba;
                    c = Color.Lerp(c, bc, bc.a);
                    c.a = Mathf.Max(sacA, bc.a);
                }
                px[y * size + x] = c;
            }
        }
        return CreateTex(size, size, px);
    }

    static Texture2D BuildPenetrationShaft(int w, int h)
    {
        var px = new Color32[w * h];
        for (int y = 0; y < h; y++)
        {
            float v = (y + 0.5f) / h;
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w;
                float dShaft = SdSegment(u, v, 0.5f, 0.04f, 0.5f, 0.80f) - 0.24f;
                float dHead = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.82f)) - 0.27f;
                float d = SmoothMin(dShaft, dHead, 0.06f);
                if (d > 0.04f)
                {
                    px[y * w + x] = new Color32(0, 0, 0, 0);
                    continue;
                }
                float a = 1f - Smoothstep(-0.02f, 0.04f, d);
                float ridge = 1f - Smoothstep(0f, 0.07f, Mathf.Abs(v - 0.72f));
                float spec = 1f - Smoothstep(0f, 0.16f, Mathf.Abs(u - 0.36f));
                Color c = Color.Lerp(new Color(0.88f, 0.56f, 0.64f, a * 0.88f),
                    new Color(1.0f, 0.86f, 0.88f, a * 0.94f), Mathf.Clamp01(spec * 0.45f + ridge * 0.25f));
                px[y * w + x] = c;
            }
        }
        return CreateTex(w, h, px);
    }

    static Texture2D BuildDollBreastCup(int size)
    {
        var px = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            float v = (y + 0.5f) / size;
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size;
                float r = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.52f));
                // 下缘弧形胸线（符合二次元/纸娃娃干净风格）
                bool lowerArc = v < 0.54f;
                float dArc = lowerArc ? Mathf.Abs(r - 0.34f) : 99f;
                float arcA = 1f - Smoothstep(0.03f, 0.09f, dArc);
                float softFill = (1f - Smoothstep(0.28f, 0.36f, r)) * 0.20f;
                float areola = 1f - Smoothstep(0.05f, 0.10f, Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.50f)));

                Color c = new(0.18f, 0.18f, 0.20f, Mathf.Clamp01(arcA * 0.82f + softFill * 0.18f));
                if (areola > 0.01f)
                {
                    Color nc = new(0.62f, 0.34f, 0.30f, areola * 0.92f);
                    c = Color.Lerp(c, nc, nc.a);
                    c.a = Mathf.Max(c.a, nc.a);
                }
                px[y * size + x] = c;
            }
        }
        return CreateTex(size, size, px);
    }
}
