using System;
using System.Collections.Generic;
using System.IO;
using MilkCum.Core;
using MilkCum.Milk.Data;
using MilkCum.Milk.Defs;
using MilkCum.Milk.Fluids;
using UnityEngine;
using Verse;

namespace MilkCum.UI;

/// <summary>
/// X-Ray 2.0 资产懒加载器与实时光学合成管线。
/// 从模组根目录 Assets/XRayV2/ 按需读取无损 RGBA32 PNG（启动零显存开销、零 DXT 压缩色带），
/// 支持 1/2 分辨率数据图自动上采样、乳房 `_L.png` 镜像复用、正面双乳总览、`Anchor_Nipple` 锚点表、
/// 数据驱动 <see cref="XRayToolAnimDef"/> 工具序列、像素级 `*_Mask.png` 热区反查、LRU 动态槽上限与 Dev 热重载。
/// </summary>
internal static class XRayV2Renderer
{
    public const int MaxRenderSlots = 28;

    sealed class PelvisAssetPack
    {
        public int W, H;
        public int MaskW, MaskH;
        public int GrowthW, GrowthH;
        public Color32[] BasePixels;
        public Color32[] MaskPixels;
        public Color32[] GrowthPixels;
        public XRayV2CavityIndex Bladder;
        public XRayV2CavityIndex Womb;
        public XRayV2CavityIndex Rectum;
        public Texture2D StaticPreviewTex;
    }

    sealed class CatheterAssetPack
    {
        public int W, H;
        public Color32[] OverlayPixels;
        public byte[] DrainCore;
    }

    sealed class LinkedAssetPack
    {
        public int W, H;
        public Color32[] BasePixels;
        public Color32[] CatheterPixels;
        public XRayV2CavityIndex MaleBladder;
        public XRayV2CavityIndex FemaleBladder;
        public byte[] TubeCore;
        public byte[] TubeFlowS;
    }

    sealed class ToolAnimAssetPack
    {
        public int FrameCount;
        public int W, H;
        public Color32[][] Frames;
        public Color32[][] FlippedFrames;
        public int[] FrameMaskW;
        public int[] FrameMaskH;
        public Color32[][] FrameMaskPixels;
        public XRayV2CavityIndex[] FrameBladder;
        public XRayV2CavityIndex[] FrameWomb;
        public XRayV2CavityIndex[] FrameRectum;
        public XRayV2CavityIndex[] MirroredFrameBladder;
        public XRayV2CavityIndex[] MirroredFrameWomb;
        public XRayV2CavityIndex SharedBladder;
        public XRayV2CavityIndex SharedWomb;
        public XRayV2CavityIndex SharedRectum;
        public Color32[] SharedMaskPixels;
        public int SharedMaskW, SharedMaskH;
        public Color32[] GrowthUp;
        public Color32[] MirroredGrowthUp;
    }

    sealed class MammaryAssetPack
    {
        public int W, H;
        public int MaskW, MaskH;
        public int GrowthW, GrowthH;
        public int FlowW, FlowH;
        public Color32[] BasePixels;
        public Color32[] MaskPixels;
        public Color32[] GrowthPixels;
        public Color32[] FlowPixels;
        public XRayV2CavityIndex Gland;        // R: 浅层输乳窦（或兼容单通道全腺体）
        public XRayV2CavityIndex Alveoli;      // G: 深层腺泡群（Blender 3D 三通道 Mask 时有效）
        public bool HasDualChannelGland;
        public Texture2D StaticPreviewTex;
    }

    sealed class MammaryFrontAssetPack
    {
        public int W, H;
        public int MaskW, MaskH;
        public int GrowthW, GrowthH;
        public Color32[] BasePixels;
        public Color32[] MaskPixels;
        public Color32[] GrowthPixels;
        public XRayV2CavityIndex LeftBreast;   // R
        public XRayV2CavityIndex RightBreast;  // G
    }

    sealed class HeadOralAssetPack
    {
        public int W, H;
        public int MaskW, MaskH;
        public int GrowthW, GrowthH;
        public Color32[] BasePixels;
        public Color32[] MaskPixels;
        public Color32[] GrowthPixels;
    }

    sealed class ActiveMaskRecord
    {
        public Color32[] MaskPixels;
        public int MaskW;
        public int MaskH;
        public XRayV2CavityIndex Bladder;
        public XRayV2CavityIndex Womb;
        public XRayV2CavityIndex Rectum;
    }

    sealed class RenderSlot
    {
        public int Key;
        public int W, H;
        public Texture2D Tex;
        public Color32[] Scratch;
        public float LastUpdateRealtime;
        public float LastUsedRealtime;
        public bool Occupied;
    }

    static string _rootDir;
    static bool _rootChecked;

    static readonly Dictionary<XRayV2PelvisState, PelvisAssetPack> PelvisCache = new();
    static readonly HashSet<XRayV2PelvisState> PelvisMissing = new();
    static CatheterAssetPack _cathF, _cathM;
    static bool _cathFTried, _cathMTried;
    static LinkedAssetPack _linkedPack;
    static bool _linkedTried;
    static readonly Dictionary<string, ToolAnimAssetPack> ToolAnimCache = new(StringComparer.OrdinalIgnoreCase);
    static readonly HashSet<string> ToolAnimMissing = new(StringComparer.OrdinalIgnoreCase);
    static readonly Dictionary<string, MammaryAssetPack> MammaryCache = new(StringComparer.OrdinalIgnoreCase);
    static readonly HashSet<string> MammaryMissing = new(StringComparer.OrdinalIgnoreCase);
    sealed class SingleOrganAssetPack
    {
        public int W, H;
        public Color32[] BasePixels;
        public Color32[] MaskPixels;
        public XRayV2CavityIndex CavR;
        public XRayV2CavityIndex CavG;
        public XRayV2CavityIndex CavB;
    }
    static readonly Dictionary<string, SingleOrganAssetPack> SingleOrganCache = new(StringComparer.OrdinalIgnoreCase);
    static readonly HashSet<string> SingleOrganMissing = new(StringComparer.OrdinalIgnoreCase);
    static MammaryFrontAssetPack _mammaryFrontPack;
    static bool _mammaryFrontTried;
    static PelvisAssetPack _futaPelvisPack;
    static bool _futaPelvisTried;
    static HeadOralAssetPack _headOralPack;
    static bool _headOralTried;
    static Dictionary<string, XRayV2NippleAnchor> _nippleAnchors;
    static bool _nippleAnchorsTried;
    static readonly Dictionary<string, Texture2D> LosslessTexCache = new(StringComparer.OrdinalIgnoreCase);
    static readonly HashSet<string> LosslessTexMissing = new(StringComparer.OrdinalIgnoreCase);

    static readonly Dictionary<int, ActiveMaskRecord> LastPelvisMasks = new(16);

    static readonly RenderSlot[] Slots = new RenderSlot[MaxRenderSlots];
    static readonly int[] SlotKeys = new int[MaxRenderSlots];
    static readonly int[] SlotWidths = new int[MaxRenderSlots];
    static readonly int[] SlotHeights = new int[MaxRenderSlots];
    static readonly float[] SlotLastUsed = new float[MaxRenderSlots];
    static readonly bool[] SlotOccupied = new bool[MaxRenderSlots];

    static readonly List<XRayV2FluidLayer> ScratchBladder = new(8);
    static readonly List<XRayV2FluidLayer> ScratchWomb = new(8);
    static readonly List<XRayV2FluidLayer> ScratchRectum = new(8);
    static readonly List<XRayV2FluidLayer> ScratchPartnerBladder = new(8);
    static readonly List<XRayV2FluidLayer> ScratchMammary = new(4);
    static readonly List<XRayV2FluidLayer> ScratchMammaryLeft = new(4);
    static readonly List<XRayV2FluidLayer> ScratchMammaryRight = new(4);

    public static bool IsAvailable => ResolveRootDir() != null;

    public static bool HasMammaryFrontAsset => GetMammaryFrontPack() != null;

    public static bool HasFutaPelvisAsset => GetFutaPelvisPack() != null;

    public static bool HasHeadOralAsset => GetHeadOralPack() != null;

    public static int ActiveSlotCount
    {
        get
        {
            int count = 0;
            for (int i = 0; i < MaxRenderSlots; i++)
                if (SlotOccupied[i]) count++;
            return count;
        }
    }

    /// <summary>切档/开新档时清理瞬态动态槽与运行时热区缓存。</summary>
    internal static void ClearTransientCaches()
    {
        DestroyRenderSlots();
        LastPelvisMasks.Clear();
    }

    /// <summary>Dev 模式免重启热重载全部 XRayV2 资产、Overlay 与 ToolAnim 索引。</summary>
    public static void ReloadAllAssets()
    {
        DestroyRenderSlots();

        foreach (var kv in PelvisCache)
        {
            if (kv.Value?.StaticPreviewTex != null)
                UnityEngine.Object.Destroy(kv.Value.StaticPreviewTex);
        }
        PelvisCache.Clear();
        PelvisMissing.Clear();

        _cathF = null; _cathFTried = false;
        _cathM = null; _cathMTried = false;
        _linkedPack = null; _linkedTried = false;

        ToolAnimCache.Clear();
        ToolAnimMissing.Clear();

        foreach (var kv in MammaryCache)
        {
            if (kv.Value?.StaticPreviewTex != null)
                UnityEngine.Object.Destroy(kv.Value.StaticPreviewTex);
        }
        MammaryCache.Clear();
        MammaryMissing.Clear();
        SingleOrganCache.Clear();
        SingleOrganMissing.Clear();

        _mammaryFrontPack = null;
        _mammaryFrontTried = false;
        if (_futaPelvisPack?.StaticPreviewTex != null)
            UnityEngine.Object.Destroy(_futaPelvisPack.StaticPreviewTex);
        _futaPelvisPack = null;
        _futaPelvisTried = false;
        _headOralPack = null;
        _headOralTried = false;
        _nippleAnchors = null;
        _nippleAnchorsTried = false;

        foreach (var kv in LosslessTexCache)
        {
            if (kv.Value != null) UnityEngine.Object.Destroy(kv.Value);
        }
        LosslessTexCache.Clear();
        LosslessTexMissing.Clear();

        LastPelvisMasks.Clear();

        _rootChecked = false;
        _rootDir = null;

        XRayOverlayRegistry.ReloadAll();
        XRayToolAnimRegistry.ReloadAll();
    }

    static void DestroyRenderSlots()
    {
        for (int i = 0; i < MaxRenderSlots; i++)
        {
            if (Slots[i]?.Tex != null)
                UnityEngine.Object.Destroy(Slots[i].Tex);
            Slots[i] = null;
            SlotKeys[i] = 0;
            SlotWidths[i] = 0;
            SlotHeights[i] = 0;
            SlotLastUsed[i] = 0f;
            SlotOccupied[i] = false;
        }
    }

    static string ResolveRootDir()
    {
        if (_rootChecked) return _rootDir;
        _rootChecked = true;
        try
        {
            string modRoot = MilkCumMod.milkCumMod?.RootDir;
            if (!string.IsNullOrEmpty(modRoot))
            {
                string dir = Path.Combine(modRoot, "Assets", "XRayV2");
                if (!Directory.Exists(dir))
                    dir = Path.Combine(modRoot, "assets", "XRayV2");
                if (Directory.Exists(dir))
                    _rootDir = dir;
            }
        }
        catch (Exception ex)
        {
            Log.WarningOnce($"[MilkCum] XRayV2 root lookup failed: {ex.Message}", 0x58525632);
        }
        return _rootDir;
    }

    static bool TryLoadPngPixels(string relPath, out Color32[] pixels, out int w, out int h)
    {
        pixels = null; w = 0; h = 0;
        string root = ResolveRootDir();
        if (root == null) return false;
        return TryLoadAbsolutePngPixels(Path.Combine(root, relPath), out pixels, out w, out h);
    }

    static bool TryLoadAbsolutePngPixels(string fullPath, out Color32[] pixels, out int w, out int h)
    {
        pixels = null; w = 0; h = 0;
        if (string.IsNullOrEmpty(fullPath) || !File.Exists(fullPath)) return false;

        Texture2D tmp = null;
        try
        {
            byte[] bytes = File.ReadAllBytes(fullPath);
            tmp = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: false)
            {
                hideFlags = HideFlags.HideAndDontSave
            };
            if (!ImageConversion.LoadImage(tmp, bytes, markNonReadable: false))
                return false;
            w = tmp.width;
            h = tmp.height;
            pixels = tmp.GetPixels32();
            return pixels != null && pixels.Length == w * h;
        }
        catch (Exception ex)
        {
            Log.WarningOnce($"[MilkCum] XRayV2 PNG load failed ({Path.GetFileName(fullPath)}): {ex.Message}", fullPath.GetHashCode());
            return false;
        }
        finally
        {
            if (tmp != null) UnityEngine.Object.Destroy(tmp);
        }
    }

    static Color32[] EnsureMaskSize(Color32[] maskPx, int mw, int mh, int targetW, int targetH)
    {
        if (maskPx == null || mw <= 0 || mh <= 0) return null;
        return (mw == targetW && mh == targetH)
            ? maskPx
            : XRayV2OpticalBlender.ResamplePixelsBilinear(maskPx, mw, mh, targetW, targetH);
    }

    static byte[] ExtractGrayChannel(Color32[] pixels)
    {
        byte[] arr = new byte[pixels.Length];
        for (int i = 0; i < pixels.Length; i++) arr[i] = pixels[i].r;
        return arr;
    }

    static byte[] ExtractChannel(Color32[] pixels, int ch)
    {
        byte[] arr = new byte[pixels.Length];
        for (int i = 0; i < pixels.Length; i++)
        {
            Color32 c = pixels[i];
            arr[i] = ch == 0 ? c.r : (ch == 1 ? c.g : c.b);
        }
        return arr;
    }

    static PelvisAssetPack GetPelvisPack(XRayV2PelvisState state)
    {
        if (PelvisCache.TryGetValue(state, out PelvisAssetPack cached)) return cached;
        if (PelvisMissing.Contains(state)) return null;

        string name = state.ToString();
        if (!TryLoadPngPixels(Path.Combine("Pelvis", name + ".png"), out Color32[] basePx, out int w, out int h)
            || !TryLoadPngPixels(Path.Combine("Pelvis", name + "_Mask.png"), out Color32[] rawMaskPx, out int mw, out int mh))
        {
            PelvisMissing.Add(state);
            return null;
        }

        Color32[] growthPx = null;
        int gw = 0, gh = 0;
        if (TryLoadPngPixels(Path.Combine("Pelvis", name + "_Growth.png"), out Color32[] rawG, out int rgw, out int rgh))
        {
            growthPx = EnsureMaskSize(rawG, rgw, rgh, w, h);
            gw = w; gh = h;
        }

        Color32[] upMask = EnsureMaskSize(rawMaskPx, mw, mh, w, h);
        var pack = new PelvisAssetPack
        {
            W = w,
            H = h,
            MaskW = mw,
            MaskH = mh,
            GrowthW = gw,
            GrowthH = gh,
            BasePixels = basePx,
            MaskPixels = rawMaskPx,
            GrowthPixels = growthPx,
            Bladder = XRayV2CavityIndex.Build(basePx, upMask, w, h, channel: 0),
            Womb = XRayV2CavityIndex.Build(basePx, upMask, w, h, channel: 1),
            Rectum = XRayV2CavityIndex.Build(basePx, upMask, w, h, channel: 2),
        };
        PelvisCache[state] = pack;
        return pack;
    }

    static PelvisAssetPack GetFutaPelvisPack()
    {
        if (_futaPelvisTried) return _futaPelvisPack;
        _futaPelvisTried = true;
        if (!TryLoadPngPixels(Path.Combine("Pelvis", "Futa_Base.png"), out Color32[] basePx, out int w, out int h)
            || !TryLoadPngPixels(Path.Combine("Pelvis", "Futa_Base_Mask.png"), out Color32[] rawMaskPx, out int mw, out int mh))
            return null;
        Color32[] futaG = null; int fgw = 0, fgh = 0;
        if (TryLoadPngPixels(Path.Combine("Pelvis", "Futa_Base_Growth.png"), out Color32[] rawFG, out int rfgw, out int rfgh))
        {
            futaG = EnsureMaskSize(rawFG, rfgw, rfgh, w, h);
            fgw = w; fgh = h;
        }
        Color32[] upMask = EnsureMaskSize(rawMaskPx, mw, mh, w, h);
        _futaPelvisPack = new PelvisAssetPack
        {
            W = w, H = h, MaskW = mw, MaskH = mh, GrowthW = fgw, GrowthH = fgh,
            BasePixels = basePx, MaskPixels = rawMaskPx, GrowthPixels = futaG,
            Bladder = XRayV2CavityIndex.Build(basePx, upMask, w, h, channel: 0),
            Womb = XRayV2CavityIndex.Build(basePx, upMask, w, h, channel: 1),
            Rectum = XRayV2CavityIndex.Build(basePx, upMask, w, h, channel: 2),
        };
        return _futaPelvisPack;
    }

    static HeadOralAssetPack GetHeadOralPack()
    {
        if (_headOralTried) return _headOralPack;
        _headOralTried = true;
        if (!TryLoadPngPixels(Path.Combine("Head", "Head_Side.png"), out Color32[] basePx, out int w, out int h)
            || !TryLoadPngPixels(Path.Combine("Head", "Head_Side_Mask.png"), out Color32[] rawMaskPx, out int mw, out int mh))
            return null;
        Color32[] headG = null; int hgw = 0, hgh = 0;
        if (TryLoadPngPixels(Path.Combine("Head", "Head_Side_Growth.png"), out Color32[] rawHG, out int rhgw, out int rhgh))
        {
            headG = EnsureMaskSize(rawHG, rhgw, rhgh, w, h);
            hgw = w; hgh = h;
        }
        _headOralPack = new HeadOralAssetPack
        {
            W = w, H = h, MaskW = mw, MaskH = mh, GrowthW = hgw, GrowthH = hgh,
            BasePixels = basePx, MaskPixels = rawMaskPx, GrowthPixels = headG,
        };
        return _headOralPack;
    }

    /// <summary>按相对 Assets/XRayV2/ 路径懒加载无损贴图（用于 Nipples / Areolas / FX），随热重载统一销毁。</summary>
    public static Texture2D GetLosslessAssetTexture(string relPath)
    {
        if (string.IsNullOrEmpty(relPath)) return null;
        if (LosslessTexCache.TryGetValue(relPath, out Texture2D cached)) return cached;
        if (LosslessTexMissing.Contains(relPath)) return null;

        string root = ResolveRootDir();
        if (root == null) { LosslessTexMissing.Add(relPath); return null; }
        string full = Path.Combine(root, relPath.Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar));
        if (!File.Exists(full)) { LosslessTexMissing.Add(relPath); return null; }
        try
        {
            byte[] bytes = File.ReadAllBytes(full);
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
            };
            if (!ImageConversion.LoadImage(tex, bytes, markNonReadable: true))
            {
                UnityEngine.Object.Destroy(tex);
                LosslessTexMissing.Add(relPath);
                return null;
            }
            LosslessTexCache[relPath] = tex;
            return tex;
        }
        catch
        {
            LosslessTexMissing.Add(relPath);
            return null;
        }
    }

    static CatheterAssetPack GetCatheterPack(bool isMale)
    {
        if (isMale)
        {
            if (_cathMTried) return _cathM;
            _cathMTried = true;
            _cathM = LoadCatheterPack("Catheter_M");
            return _cathM;
        }
        if (_cathFTried) return _cathF;
        _cathFTried = true;
        _cathF = LoadCatheterPack("Catheter_F");
        return _cathF;
    }

    static CatheterAssetPack LoadCatheterPack(string tag)
    {
        if (!TryLoadPngPixels(Path.Combine("Catheter", tag + ".png"), out Color32[] ovPx, out int w, out int h))
            return null;
        byte[] drain = null;
        if (TryLoadPngPixels(Path.Combine("Catheter", tag + "_Drain.png"), out Color32[] drPx, out int dw, out int dh))
        {
            Color32[] upDrain = EnsureMaskSize(drPx, dw, dh, w, h);
            if (upDrain != null) drain = ExtractGrayChannel(upDrain);
        }
        return new CatheterAssetPack { W = w, H = h, OverlayPixels = ovPx, DrainCore = drain };
    }

    static LinkedAssetPack GetLinkedPack()
    {
        if (_linkedTried) return _linkedPack;
        _linkedTried = true;
        if (!TryLoadPngPixels(Path.Combine("Linked", "Linked_Base.png"), out Color32[] basePx, out int w, out int h)
            || !TryLoadPngPixels(Path.Combine("Linked", "Linked_Catheter.png"), out Color32[] cathPx, out int cw, out int ch)
            || !TryLoadPngPixels(Path.Combine("Linked", "Linked_Mask.png"), out Color32[] rawMaskPx, out int mw, out int mh)
            || !TryLoadPngPixels(Path.Combine("Linked", "Linked_FlowS.png"), out Color32[] rawFlowPx, out int fw, out int fh)
            || cw != w || ch != h)
            return null;

        Color32[] upMask = EnsureMaskSize(rawMaskPx, mw, mh, w, h);
        Color32[] upFlow = EnsureMaskSize(rawFlowPx, fw, fh, w, h);
        _linkedPack = new LinkedAssetPack
        {
            W = w,
            H = h,
            BasePixels = basePx,
            CatheterPixels = cathPx,
            MaleBladder = XRayV2CavityIndex.Build(basePx, upMask, w, h, channel: 0),
            FemaleBladder = XRayV2CavityIndex.Build(basePx, upMask, w, h, channel: 1),
            TubeCore = ExtractChannel(upMask, 2),
            TubeFlowS = ExtractGrayChannel(upFlow),
        };
        return _linkedPack;
    }

    static ToolAnimAssetPack GetToolAnimPack(XRayToolAnimDef def)
    {
        if (def == null || string.IsNullOrEmpty(def.defName)) return null;
        if (ToolAnimCache.TryGetValue(def.defName, out ToolAnimAssetPack cached)) return cached;
        if (ToolAnimMissing.Contains(def.defName)) return null;

        string dir = string.IsNullOrEmpty(def.framesDir) ? "Frames" : def.framesDir.Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar);
        string prefix = string.IsNullOrEmpty(def.framePrefix) ? "Frame" : def.framePrefix;
        int fc = Mathf.Max(1, def.frameCount);

        var frames = new Color32[fc][];
        int w = 0, h = 0;
        for (int i = 0; i < fc; i++)
        {
            if (!TryLoadPngPixels(Path.Combine(dir, $"{prefix}_{i:00}.png"), out Color32[] px, out int fw, out int fh))
            {
                ToolAnimMissing.Add(def.defName);
                return null;
            }
            if (i == 0) { w = fw; h = fh; }
            else if (fw != w || fh != h) { ToolAnimMissing.Add(def.defName); return null; }
            frames[i] = px;
        }

        var pack = new ToolAnimAssetPack
        {
            FrameCount = fc,
            W = w,
            H = h,
            Frames = frames,
            SharedBladder = XRayV2CavityIndex.Empty(w, h),
            SharedWomb = XRayV2CavityIndex.Empty(w, h),
            SharedRectum = XRayV2CavityIndex.Empty(w, h),
        };

        if (!string.IsNullOrEmpty(def.dynamicMaskPrefix))
        {
            bool anyDyn = false;
            var fMasks = new Color32[fc][];
            var fmw = new int[fc];
            var fmh = new int[fc];
            var fBlad = new XRayV2CavityIndex[fc];
            var fWomb = new XRayV2CavityIndex[fc];
            var fRect = new XRayV2CavityIndex[fc];
            for (int i = 0; i < fc; i++)
            {
                if (TryLoadPngPixels(Path.Combine(dir, $"{def.dynamicMaskPrefix}_{i:00}.png"), out Color32[] mPx, out int mw, out int mh))
                {
                    anyDyn = true;
                    fMasks[i] = mPx;
                    fmw[i] = mw;
                    fmh[i] = mh;
                    Color32[] up = EnsureMaskSize(mPx, mw, mh, w, h);
                    fBlad[i] = XRayV2CavityIndex.Build(frames[i], up, w, h, 0);
                    fWomb[i] = XRayV2CavityIndex.Build(frames[i], up, w, h, 1);
                    fRect[i] = XRayV2CavityIndex.Build(frames[i], up, w, h, 2);
                }
            }
            if (anyDyn)
            {
                pack.FrameMaskPixels = fMasks;
                pack.FrameMaskW = fmw;
                pack.FrameMaskH = fmh;
                pack.FrameBladder = fBlad;
                pack.FrameWomb = fWomb;
                pack.FrameRectum = fRect;
            }
        }

        if (!string.IsNullOrEmpty(def.staticMaskRelPath))
        {
            string smRel = def.staticMaskRelPath.Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar);
            if (TryLoadPngPixels(smRel, out Color32[] smPx, out int sw, out int sh))
            {
                pack.SharedMaskPixels = smPx;
                pack.SharedMaskW = sw;
                pack.SharedMaskH = sh;
                Color32[] up = EnsureMaskSize(smPx, sw, sh, w, h);
                pack.SharedBladder = XRayV2CavityIndex.Build(frames[0], up, w, h, 0);
                pack.SharedWomb = XRayV2CavityIndex.Build(frames[0], up, w, h, 1);
                pack.SharedRectum = XRayV2CavityIndex.Build(frames[0], up, w, h, 2);
            }
        }

        ToolAnimCache[def.defName] = pack;
        return pack;
    }

    static RenderSlot AcquireSlot(int key, int w, int h, float minIntervalSec, out bool needsUpdate)
    {
        float now = Time.realtimeSinceStartup;
        int slotIdx = XRayV2SlotLruMath.SelectSlotIndex(
            SlotKeys, SlotWidths, SlotHeights, SlotLastUsed, SlotOccupied,
            MaxRenderSlots, key, w, h, out bool isHit);

        if (isHit && Slots[slotIdx]?.Tex != null)
        {
            RenderSlot found = Slots[slotIdx];
            found.LastUsedRealtime = now;
            SlotLastUsed[slotIdx] = now;
            needsUpdate = (now - found.LastUpdateRealtime) >= minIntervalSec;
            return found;
        }

        RenderSlot target = Slots[slotIdx];
        if (target == null)
        {
            target = new RenderSlot();
            Slots[slotIdx] = target;
        }
        if (target.Tex == null || target.W != w || target.H != h)
        {
            if (target.Tex != null) UnityEngine.Object.Destroy(target.Tex);
            target.Tex = new Texture2D(w, h, TextureFormat.RGBA32, mipChain: false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
            };
            target.Scratch = new Color32[w * h];
            target.W = w;
            target.H = h;
        }
        target.Key = key;
        target.Occupied = true;
        target.LastUsedRealtime = now;
        SlotKeys[slotIdx] = key;
        SlotWidths[slotIdx] = w;
        SlotHeights[slotIdx] = h;
        SlotLastUsed[slotIdx] = now;
        SlotOccupied[slotIdx] = true;
        needsUpdate = true;
        return target;
    }

    static void RecordActivePelvisMask(
        Pawn pawn,
        Color32[] maskPixels,
        int maskW,
        int maskH,
        XRayV2CavityIndex bladder,
        XRayV2CavityIndex womb,
        XRayV2CavityIndex rectum,
        bool compact)
    {
        if (pawn == null) return;
        // Never let a compact thumbnail clobber the main window's active mask used for hit-testing & clipping
        if (compact && LastPelvisMasks.ContainsKey(pawn.thingIDNumber))
            return;
        if (LastPelvisMasks.Count > 64) LastPelvisMasks.Clear();
        if (!LastPelvisMasks.TryGetValue(pawn.thingIDNumber, out ActiveMaskRecord rec))
        {
            rec = new ActiveMaskRecord();
            LastPelvisMasks[pawn.thingIDNumber] = rec;
        }
        rec.MaskPixels = maskPixels;
        rec.MaskW = maskW;
        rec.MaskH = maskH;
        rec.Bladder = bladder;
        rec.Womb = womb;
        rec.Rectum = rectum;
    }

    /// <summary>按光标归一化 UV (u, vTopDown) 在当前帧骨盆 `*_Mask.png` 上像素级反查器官热区。</summary>
    public static XRayMaskHitKind HitTestPelvis(Pawn pawn, bool showMale, float u, float vTopDown)
    {
        if (pawn == null || !LastPelvisMasks.TryGetValue(pawn.thingIDNumber, out ActiveMaskRecord rec))
            return XRayMaskHitKind.None;
        if (rec.MaskPixels == null || !XRayV2MaskHitTester.SampleRgbAtUv(rec.MaskPixels, rec.MaskW, rec.MaskH, u, vTopDown, 2, out byte r, out byte g, out byte b))
            return XRayMaskHitKind.None;
        return XRayV2MaskHitTester.ResolvePelvisHit(r, g, b, showMale);
    }

    /// <summary>获取当前帧骨盆活跃腔室索引（供 `XRayOverlayDef.clipToChamberMask` 像素裁切）。</summary>
    public static bool TryGetActivePelvisCavity(Pawn pawn, XRayMaskHitKind kind, out XRayV2CavityIndex cav)
    {
        cav = null;
        if (pawn == null || !LastPelvisMasks.TryGetValue(pawn.thingIDNumber, out ActiveMaskRecord rec))
            return false;
        cav = kind switch
        {
            XRayMaskHitKind.Bladder => rec.Bladder,
            XRayMaskHitKind.Womb => rec.Womb,
            XRayMaskHitKind.Rectum => rec.Rectum,
            _ => null,
        };
        return cav != null && cav.IsValid;
    }

    public static XRayMaskHitKind HitTestMammaryFront(float u, float vTopDown)
    {
        MammaryFrontAssetPack pack = GetMammaryFrontPack();
        if (pack?.MaskPixels == null) return XRayMaskHitKind.None;
        if (!XRayV2MaskHitTester.SampleRgbAtUv(pack.MaskPixels, pack.MaskW, pack.MaskH, u, vTopDown, 2, out byte r, out byte g, out _))
            return XRayMaskHitKind.None;
        return XRayV2MaskHitTester.ResolveMammaryFrontHit(r, g);
    }

    public static XRayMaskHitKind HitTestMammarySide(int cupIndex, bool isLeft, float u, float vTopDown, string shapeTag = "Teardrop")
    {
        string tag = AnatomyXRayTextures.MammaryCupTags[Mathf.Clamp(cupIndex, 0, 9)];
        string key = $"{tag}_{(string.IsNullOrEmpty(shapeTag) ? "Teardrop" : shapeTag)}_{(isLeft ? "L" : "R")}";
        if (!MammaryCache.TryGetValue(key, out MammaryAssetPack pack) || pack?.MaskPixels == null)
        {
            string fb = $"{tag}_Teardrop_{(isLeft ? "L" : "R")}";
            if (!MammaryCache.TryGetValue(fb, out pack) || pack?.MaskPixels == null)
                return XRayMaskHitKind.None;
        }
        if (!XRayV2MaskHitTester.SampleRgbAtUv(pack.MaskPixels, pack.MaskW, pack.MaskH, u, vTopDown, 2, out byte r, out byte g, out byte b))
            return XRayMaskHitKind.None;
        if (!pack.HasDualChannelGland)
            return r >= 18 ? XRayMaskHitKind.MammaryAlveoli : XRayMaskHitKind.None;
        return XRayV2MaskHitTester.ResolveMammarySideHit(r, g, b);
    }

    public static XRayMaskHitKind HitTestHeadOral(float u, float vTopDown)
    {
        HeadOralAssetPack pack = GetHeadOralPack();
        if (pack?.MaskPixels == null) return XRayMaskHitKind.None;
        if (!XRayV2MaskHitTester.SampleRgbAtUv(pack.MaskPixels, pack.MaskW, pack.MaskH, u, vTopDown, 2, out byte r, out byte g, out byte b))
            return XRayMaskHitKind.None;
        return XRayV2MaskHitTester.ResolveHeadHit(r, g, b);
    }

    /// <summary>查询 Blender 导出的 `Anchor_Nipple` 索引（右乳自动水平镜像）。</summary>
    public static bool TryGetNippleAnchor(string cupTag, string shapeTag, bool isLeft, out float uvX, out float uvY, out float angleDeg)
    {
        uvX = 0.5f; uvY = 0.5f; angleDeg = 0f;
        EnsureNippleAnchors();
        if (_nippleAnchors == null || _nippleAnchors.Count == 0)
            return false;

        string ct = string.IsNullOrEmpty(cupTag) ? "D" : cupTag;
        string st = string.IsNullOrEmpty(shapeTag) ? "Teardrop" : shapeTag;
        XRayV2NippleAnchor anchor = default;
        bool found = _nippleAnchors.TryGetValue($"Cup{ct}_{st}_L", out anchor)
            || _nippleAnchors.TryGetValue($"Cup{ct}_{st}", out anchor)
            || _nippleAnchors.TryGetValue($"Cup{ct}_Teardrop_L", out anchor)
            || _nippleAnchors.TryGetValue($"Cup{ct}_L", out anchor)
            || _nippleAnchors.TryGetValue($"Cup{ct}", out anchor);

        if (!found) return false;
        uvX = isLeft ? anchor.NippleUvX : (1f - anchor.NippleUvX);
        uvY = anchor.NippleUvY;
        angleDeg = isLeft ? anchor.AngleDeg : (180f - anchor.AngleDeg);
        return true;
    }

    static void EnsureNippleAnchors()
    {
        if (_nippleAnchorsTried) return;
        _nippleAnchorsTried = true;
        string root = ResolveRootDir();
        if (root == null) return;
        string path = Path.Combine(root, "Mammary", "anchors_nipple.json");
        if (!File.Exists(path)) return;
        try
        {
            string json = File.ReadAllText(path);
            _nippleAnchors = XRayV2NippleAnchorParser.ParseJson(json);
        }
        catch (Exception ex)
        {
            Log.WarningOnce($"[MilkCum] anchors_nipple.json load failed: {ex.Message}", 0x414E4348);
        }
    }

    /// <summary>获取静态 2.0 骨盆底图预览（用于 Nice Health Tab 缩略图标）。</summary>
    public static Texture2D GetStaticPreviewTexture(bool isMale)
    {
        PelvisAssetPack pack = GetPelvisPack(isMale ? XRayV2PelvisState.M_Base : XRayV2PelvisState.F_Base);
        if (pack == null) return null;
        if (pack.StaticPreviewTex == null)
        {
            var tex = new Texture2D(pack.W, pack.H, TextureFormat.RGBA32, mipChain: false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
            };
            tex.SetPixels32(pack.BasePixels);
            tex.Apply(updateMipmaps: false, makeNoLongerReadable: true);
            pack.StaticPreviewTex = tex;
        }
        return pack.StaticPreviewTex;
    }

    /// <summary>实时合成单人骨盆 X-Ray 2.0（支持 25 档扩张、三腔室透明体液分层、乙状结肠二段溢流、像素锁死导尿管与水囊夹心）。</summary>
    public static Texture2D RenderSinglePelvis(
        Pawn pawn,
        FluidAccessSnapshot snap,
        bool showMale,
        bool isBleeding,
        bool hasCatheter,
        bool catheterValveOpen,
        bool catheterInfusing,
        bool compact,
        float liveWombFillScale = 1f,
        float pregProg = 0f,
        bool isEggPreg = false,
        Color? mucosaTint = null,
        bool useFuta = false,
        float assimProgress01 = 0f,
        XRayOrganMaterialKind materialKind = XRayOrganMaterialKind.Organic)
    {
        if (pawn == null || !IsAvailable) return null;

        float bOcc = snap?.BladderChamber?.OccupiedMl ?? 0f;
        float bCap = Mathf.Max(1f, snap?.BladderChamber?.CapacityMl ?? 1000f);
        float wOcc = snap?.WombChamber?.OccupiedMl ?? 0f;
        float wCap = Mathf.Max(1f, snap?.WombChamber?.CapacityMl ?? 100f);
        float rOcc = snap?.RectumChamber?.OccupiedMl ?? 0f;
        float rCap = Mathf.Max(1f, snap?.RectumChamber?.CapacityMl ?? 500f);

        float bFill01 = Mathf.Clamp01(bOcc / bCap);
        float wFill01 = showMale ? 0f : Mathf.Clamp01((wOcc / wCap) * liveWombFillScale);
        float rFill01 = Mathf.Clamp01(rOcc / rCap);
        float effWombFill = (!showMale && pregProg > 0.005f)
            ? Mathf.Max(wFill01, Mathf.Clamp01(pregProg * 1.05f))
            : wFill01;
        bool bellyDistended = !showMale && (bOcc + wOcc + rOcc >= 1350f || pregProg >= 0.48f);

        PelvisAssetPack pack;
        if (useFuta)
        {
            pack = GetFutaPelvisPack() ?? GetPelvisPack(XRayV2PelvisState.F_Base);
        }
        else
        {
            XRayV2PelvisState state = XRayV2StateSelector.SelectPelvisState(showMale, bFill01, effWombFill, rFill01, bellyDistended);
            pack = GetPelvisPack(state) ?? GetPelvisPack(showMale ? XRayV2PelvisState.M_Base : XRayV2PelvisState.F_Base);
        }
        if (pack == null) return null;

        RecordActivePelvisMask(pawn, pack.MaskPixels, pack.MaskW, pack.MaskH, pack.Bladder, pack.Womb, pack.Rectum, compact);

        XRayColorFilterPreset filter = MilkCumSettings.xrayColorFilter;
        int slotKey = (pawn.thingIDNumber * 31) ^ (useFuta ? 0x303 : (showMale ? 0x101 : 0x202))
            ^ (compact ? 0x404 : 0x808) ^ ((int)filter << 18) ^ ((int)materialKind << 21);
        RenderSlot slot = AcquireSlot(slotKey, pack.W, pack.H, compact ? 0.085f : 0.055f, out bool needsUpdate);
        if (!needsUpdate) return slot.Tex;

        float phase = Time.realtimeSinceStartup * 2.1f;
        FillLayersFromChamber(snap?.BladderChamber, 1f, ScratchBladder);
        FillLayersFromChamber(snap?.RectumChamber, 1f, ScratchRectum);
        ScratchWomb.Clear();
        if (!showMale || useFuta)
        {
            FillLayersFromChamber(snap?.WombChamber, liveWombFillScale, ScratchWomb);
            if (!isEggPreg && pregProg > 0.04f && !ContainsKind(ScratchWomb, XRayV2FluidKind.Amniotic))
                ScratchWomb.Add(new XRayV2FluidLayer(XRayV2FluidKind.Amniotic, Mathf.Lerp(0.18f, 0.72f, pregProg)));
            if (isBleeding && !ContainsKind(ScratchWomb, XRayV2FluidKind.Blood))
                ScratchWomb.Add(new XRayV2FluidLayer(XRayV2FluidKind.Blood, 0.14f));
        }

        Color32[] dst = slot.Scratch;
        Array.Copy(pack.BasePixels, dst, dst.Length);
        XRayV2OpticalBlender.ApplyColorFilter(dst, filter);
        XRayV2OpticalBlender.ApplyOrganMaterial(dst, materialKind);
        if (mucosaTint.HasValue)
            XRayV2OpticalBlender.ApplyMucosaTint(dst, mucosaTint.Value);

        if ((!showMale || useFuta) && ScratchWomb.Count > 0)
            XRayV2OpticalBlender.BlendCavity(dst, pack.Womb, ScratchWomb, phase + 0.9f);
        if (ScratchRectum.Count > 0)
            XRayV2OpticalBlender.BlendCavity(dst, pack.Rectum, ScratchRectum, phase + 1.8f);

        CatheterAssetPack cath = hasCatheter ? GetCatheterPack(showMale && !useFuta) : null;
        bool validCath = cath != null && cath.W == pack.W && cath.H == pack.H;

        if (ScratchBladder.Count > 0)
            XRayV2OpticalBlender.BlendCavity(dst, pack.Bladder, ScratchBladder, phase, validCath ? cath.OverlayPixels : null);

        if (validCath)
        {
            float fr = 0f, fg = 0f, fb = 0f;
            bool hasPulse = catheterValveOpen && XRayV2OpticalBlender.TryGetBottomFluidColor(ScratchBladder, out fr, out fg, out fb);
            XRayV2OpticalBlender.CompositeSingleCatheterAndPulse(
                dst, pack.W, pack.H, cath.OverlayPixels, cath.DrainCore,
                ScratchBladder.Count > 0 ? pack.Bladder : null,
                fr, fg, fb, hasPulse, catheterInfusing, phase);
        }

        if (!compact && assimProgress01 > 0.02f && pack.GrowthPixels != null)
            XRayV2OpticalBlender.BlendGrowthOverlay(dst, pack.GrowthPixels, pack.GrowthW, pack.GrowthH, pack.W, pack.H, assimProgress01, phase);

        slot.Tex.SetPixels32(dst);
        slot.Tex.Apply(updateMipmaps: false, makeNoLongerReadable: false);
        slot.LastUpdateRealtime = Time.realtimeSinceStartup;
        return slot.Tex;
    }

    /// <summary>渲染头部/口腔/咽喉剖面 X-Ray（支持三滤镜、活体乳胶 Growth 蔓延）。</summary>
    public static Texture2D RenderHeadOral(Pawn pawn, float assimProgress01, bool compact)
    {
        if (pawn == null || !IsAvailable) return null;
        HeadOralAssetPack pack = GetHeadOralPack();
        if (pack == null) return null;

        XRayColorFilterPreset filter = MilkCumSettings.xrayColorFilter;
        int slotKey = (pawn.thingIDNumber * 61) ^ 0x4E01 ^ (compact ? 0x13 : 0x29) ^ ((int)filter << 18);
        RenderSlot slot = AcquireSlot(slotKey, pack.W, pack.H, compact ? 0.12f : 0.075f, out bool needsUpdate);
        if (!needsUpdate) return slot.Tex;

        Color32[] dst = slot.Scratch;
        Array.Copy(pack.BasePixels, dst, dst.Length);
        XRayV2OpticalBlender.ApplyColorFilter(dst, filter);
        if (!compact && assimProgress01 > 0.02f && pack.GrowthPixels != null)
            XRayV2OpticalBlender.BlendGrowthOverlay(dst, pack.GrowthPixels, pack.GrowthW, pack.GrowthH, pack.W, pack.H, assimProgress01, Time.realtimeSinceStartup * 2.0f);

        slot.Tex.SetPixels32(dst);
        slot.Tex.Apply(updateMipmaps: false, makeNoLongerReadable: false);
        slot.LastUpdateRealtime = Time.realtimeSinceStartup;
        return slot.Tex;
    }

    /// <summary>渲染乳房工具生物力学序列（如 12 帧 Ping-Pong 吸奶泵负压拉长）。</summary>
    public static Texture2D RenderMammaryToolAnimation(
        Pawn pawn,
        XRayToolAnimDef toolDef,
        bool isLeft,
        float stretchFill01,
        float hindmilkRatio,
        Color milkTint,
        bool hasMastitis,
        float assimProgress01,
        bool compact)
    {
        if (pawn == null || toolDef == null || !IsAvailable) return null;
        ToolAnimAssetPack pack = GetToolAnimPack(toolDef);
        if (pack == null) return null;

        float tickMult = Find.TickManager?.TickRateMultiplier ?? 1f;
        float speedScale = tickMult <= 0.001f ? 0.35f : XRayToolAnimMatchMath.ComputeClampedToolSpeedScale(tickMult, toolDef.maxTimeScaleCap);
        float cycle01 = Time.realtimeSinceStartup * Mathf.Max(0.05f, toolDef.speedHz) * speedScale;
        int fi = XRayToolAnimMatchMath.SelectToolFrameIndex(cycle01, false, pack.FrameCount, toolDef.pingPong);

        XRayColorFilterPreset filter = MilkCumSettings.xrayColorFilter;
        int slotKey = (pawn.thingIDNumber * 67) ^ (toolDef.defName.GetHashCode() & 0x7FFF00) ^ (isLeft ? 0x11 : 0x22) ^ ((int)filter << 18);
        RenderSlot slot = AcquireSlot(slotKey, pack.W, pack.H, compact ? 0.075f : 0.048f, out bool needsUpdate);
        if (!needsUpdate) return slot.Tex;

        Color32[] frameSrc;
        XRayV2CavityIndex sinus = null;
        XRayV2CavityIndex alveoli = null;
        if (isLeft)
        {
            frameSrc = pack.Frames[fi];
            if (pack.FrameBladder != null && fi < pack.FrameBladder.Length) sinus = pack.FrameBladder[fi];
            if (pack.FrameWomb != null && fi < pack.FrameWomb.Length) alveoli = pack.FrameWomb[fi];
        }
        else
        {
            pack.FlippedFrames ??= new Color32[pack.FrameCount][];
            if (pack.FlippedFrames[fi] == null)
                pack.FlippedFrames[fi] = XRayV2OpticalBlender.FlipPixelsHorizontal(pack.Frames[fi], pack.W, pack.H);
            frameSrc = pack.FlippedFrames[fi];

            if (pack.FrameMaskPixels != null && fi < pack.FrameMaskPixels.Length && pack.FrameMaskPixels[fi] != null)
            {
                pack.MirroredFrameBladder ??= new XRayV2CavityIndex[pack.FrameCount];
                pack.MirroredFrameWomb ??= new XRayV2CavityIndex[pack.FrameCount];
                if (pack.MirroredFrameBladder[fi] == null)
                {
                    Color32[] flipRaw = XRayV2OpticalBlender.FlipPixelsHorizontal(pack.FrameMaskPixels[fi], pack.FrameMaskW[fi], pack.FrameMaskH[fi]);
                    Color32[] flipUp = EnsureMaskSize(flipRaw, pack.FrameMaskW[fi], pack.FrameMaskH[fi], pack.W, pack.H);
                    pack.MirroredFrameBladder[fi] = XRayV2CavityIndex.Build(frameSrc, flipUp, pack.W, pack.H, 0);
                    pack.MirroredFrameWomb[fi] = XRayV2CavityIndex.Build(frameSrc, flipUp, pack.W, pack.H, 1);
                }
                sinus = pack.MirroredFrameBladder[fi];
                alveoli = pack.MirroredFrameWomb[fi];
            }
        }

        Color32[] dst = slot.Scratch;
        Array.Copy(frameSrc, dst, dst.Length);
        XRayV2OpticalBlender.ApplyColorFilter(dst, filter);
        if (hasMastitis)
            XRayV2OpticalBlender.ApplyMucosaTint(dst, new Color(1.00f, 0.78f, 0.76f, 1f));

        float phase = Time.realtimeSinceStartup * 2.4f;
        if (!compact && stretchFill01 > 0.01f)
        {
            float hr = Mathf.Clamp(hindmilkRatio, 0.05f, 0.95f);
            bool customTint = Mathf.Abs(milkTint.r - 1f) + Mathf.Abs(milkTint.g - 1f) + Mathf.Abs(milkTint.b - 1f) > 0.15f;
            if (sinus != null && sinus.IsValid)
            {
                ScratchMammary.Clear();
                ScratchMammary.Add(new XRayV2FluidLayer(XRayV2FluidKind.Foremilk, Mathf.Clamp01(stretchFill01 * (1f - hr) * 1.3f), customTint, milkTint));
                XRayV2OpticalBlender.BlendCavity(dst, sinus, ScratchMammary, phase);
            }
            if (alveoli != null && alveoli.IsValid)
            {
                ScratchMammary.Clear();
                ScratchMammary.Add(new XRayV2FluidLayer(XRayV2FluidKind.Hindmilk, Mathf.Clamp01(stretchFill01 * hr * 1.3f), customTint, milkTint));
                XRayV2OpticalBlender.BlendCavity(dst, alveoli, ScratchMammary, phase + 0.5f);
            }
        }
        if (!compact && assimProgress01 > 0.02f)
        {
            if (pack.GrowthUp == null && TryLoadPngPixels(Path.Combine("Mammary", "CupD_Teardrop_L_Growth.png"), out Color32[] rawMG, out int rmgw, out int rmgh))
            {
                pack.GrowthUp = EnsureMaskSize(rawMG, rmgw, rmgh, pack.W, pack.H);
                pack.MirroredGrowthUp = XRayV2OpticalBlender.FlipPixelsHorizontal(pack.GrowthUp, pack.W, pack.H);
            }
            Color32[] gBuf = isLeft ? pack.GrowthUp : pack.MirroredGrowthUp;
            if (gBuf != null)
                XRayV2OpticalBlender.BlendGrowthOverlay(dst, gBuf, pack.W, pack.H, pack.W, pack.H, assimProgress01, phase);
        }

        slot.Tex.SetPixels32(dst);
        slot.Tex.Apply(updateMipmaps: false, makeNoLongerReadable: false);
        slot.LastUpdateRealtime = Time.realtimeSinceStartup;
        return slot.Tex;
    }

    /// <summary>实时合成数据驱动工具生物力学动画（取代硬编码 `XRayV2ThrustKind`，支持逐帧动态 Mask 与 Ping-Pong）。</summary>
    public static Texture2D RenderToolAnimation(
        Pawn pawn,
        FluidAccessSnapshot snap,
        XRayToolAnimDef toolDef,
        bool ejaculating,
        bool isMachine,
        bool isBleeding,
        bool compact,
        float liveWombFillScale = 1f)
    {
        if (pawn == null || toolDef == null || !IsAvailable) return null;
        ToolAnimAssetPack pack = GetToolAnimPack(toolDef);
        if (pack == null) return null;

        float baseHz = isMachine ? toolDef.machineSpeedHz : (ejaculating ? toolDef.ejacSpeedHz : toolDef.speedHz);
        float tickMult = Find.TickManager?.TickRateMultiplier ?? 1f;
        float speedScale = tickMult <= 0.001f ? 0.35f : XRayToolAnimMatchMath.ComputeClampedToolSpeedScale(tickMult, toolDef.maxTimeScaleCap);
        float cycle01 = Time.realtimeSinceStartup * Mathf.Max(0.05f, baseHz) * speedScale;
        int fi = XRayToolAnimMatchMath.SelectToolFrameIndex(
            cycle01, ejaculating, pack.FrameCount, toolDef.pingPong, toolDef.ejacDwellMin01, toolDef.ejacDwellMax01);

        bool hasDynFrame = pack.FrameMaskPixels != null && fi < pack.FrameMaskPixels.Length && pack.FrameMaskPixels[fi] != null;
        Color32[] activeMaskPx = hasDynFrame ? pack.FrameMaskPixels[fi] : pack.SharedMaskPixels;
        int activeMaskW = hasDynFrame ? pack.FrameMaskW[fi] : pack.SharedMaskW;
        int activeMaskH = hasDynFrame ? pack.FrameMaskH[fi] : pack.SharedMaskH;
        XRayV2CavityIndex blad = hasDynFrame ? pack.FrameBladder[fi] : pack.SharedBladder;
        XRayV2CavityIndex womb = hasDynFrame ? pack.FrameWomb[fi] : pack.SharedWomb;
        XRayV2CavityIndex rect = hasDynFrame ? pack.FrameRectum[fi] : pack.SharedRectum;

        RecordActivePelvisMask(pawn, activeMaskPx, activeMaskW, activeMaskH, blad, womb, rect, compact);

        XRayColorFilterPreset filter = MilkCumSettings.xrayColorFilter;
        int slotKey = (pawn.thingIDNumber * 37) ^ (toolDef.defName.GetHashCode() & 0x7FFF00) ^ (compact ? 0x55 : 0xAA) ^ ((int)filter << 18);
        RenderSlot slot = AcquireSlot(slotKey, pack.W, pack.H, compact ? 0.055f : 0.038f, out bool needsUpdate);
        if (!needsUpdate) return slot.Tex;

        Color32[] dst = slot.Scratch;
        Array.Copy(pack.Frames[fi], dst, dst.Length);
        XRayV2OpticalBlender.ApplyColorFilter(dst, filter);

        float phase = Time.realtimeSinceStartup * 2.4f;
        FillLayersFromChamber(snap?.BladderChamber, 1f, ScratchBladder);
        FillLayersFromChamber(snap?.WombChamber, liveWombFillScale, ScratchWomb);
        if (isBleeding && !ContainsKind(ScratchWomb, XRayV2FluidKind.Blood))
            ScratchWomb.Add(new XRayV2FluidLayer(XRayV2FluidKind.Blood, 0.14f));
        FillLayersFromChamber(snap?.RectumChamber, 1f, ScratchRectum);

        if (ScratchBladder.Count > 0) XRayV2OpticalBlender.BlendCavity(dst, blad, ScratchBladder, phase);
        if (ScratchWomb.Count > 0) XRayV2OpticalBlender.BlendCavity(dst, womb, ScratchWomb, phase + 0.8f);
        if (ScratchRectum.Count > 0) XRayV2OpticalBlender.BlendCavity(dst, rect, ScratchRectum, phase + 1.6f);

        slot.Tex.SetPixels32(dst);
        slot.Tex.Apply(updateMipmaps: false, makeNoLongerReadable: false);
        slot.LastUpdateRealtime = Time.realtimeSinceStartup;
        return slot.Tex;
    }

    /// <summary>实时合成双人互联导尿管输液 X-Ray（左男右女双膀胱深度夹心 + 沿管居中定向脉冲）。</summary>
    public static Texture2D RenderLinkedTransfer(
        Pawn leftPawn,
        FluidAccessSnapshot leftSnap,
        Pawn rightPawn,
        FluidAccessSnapshot rightSnap,
        int flowDirectionLeftToRight,
        bool compact)
    {
        if (leftPawn == null || rightPawn == null || !IsAvailable) return null;
        LinkedAssetPack pack = GetLinkedPack();
        if (pack == null) return null;

        int slotKey = (leftPawn.thingIDNumber * 17) ^ (rightPawn.thingIDNumber * 29) ^ (compact ? 0x701 : 0x702);
        RenderSlot slot = AcquireSlot(slotKey, pack.W, pack.H, compact ? 0.085f : 0.050f, out bool needsUpdate);
        if (!needsUpdate) return slot.Tex;

        FillLayersFromChamber(leftSnap?.BladderChamber, 1f, ScratchBladder);
        FillLayersFromChamber(rightSnap?.BladderChamber, 1f, ScratchPartnerBladder);

        float phase = Time.realtimeSinceStartup * 2.4f;
        XRayV2OpticalBlender.CompositeLinkedTransfer(
            slot.Scratch,
            pack.BasePixels,
            pack.CatheterPixels,
            pack.TubeCore,
            pack.TubeFlowS,
            pack.MaleBladder,
            pack.FemaleBladder,
            ScratchBladder,
            ScratchPartnerBladder,
            flowDirectionLeftToRight,
            phase);

        slot.Tex.SetPixels32(slot.Scratch);
        slot.Tex.Apply(updateMipmaps: false, makeNoLongerReadable: false);
        slot.LastUpdateRealtime = Time.realtimeSinceStartup;
        return slot.Tex;
    }

    static MammaryFrontAssetPack GetMammaryFrontPack()
    {
        if (_mammaryFrontTried) return _mammaryFrontPack;
        _mammaryFrontTried = true;
        if (!TryLoadPngPixels(Path.Combine("Mammary", "Breast_Front.png"), out Color32[] bPx, out int w, out int h)
            || !TryLoadPngPixels(Path.Combine("Mammary", "Breast_Front_Mask.png"), out Color32[] rawMaskPx, out int mw, out int mh))
            return null;

        Color32[] frontG = null; int fgw = 0, fgh = 0;
        if (TryLoadPngPixels(Path.Combine("Mammary", "Breast_Front_Growth.png"), out Color32[] rawFG, out int rfgw, out int rfgh))
        {
            frontG = EnsureMaskSize(rawFG, rfgw, rfgh, w, h);
            fgw = w; fgh = h;
        }
        Color32[] upMask = EnsureMaskSize(rawMaskPx, mw, mh, w, h);
        _mammaryFrontPack = new MammaryFrontAssetPack
        {
            W = w,
            H = h,
            MaskW = mw,
            MaskH = mh,
            GrowthW = fgw,
            GrowthH = fgh,
            BasePixels = bPx,
            MaskPixels = rawMaskPx,
            GrowthPixels = frontG,
            LeftBreast = XRayV2CavityIndex.Build(bPx, upMask, w, h, channel: 0),
            RightBreast = XRayV2CavityIndex.Build(bPx, upMask, w, h, channel: 1),
        };
        return _mammaryFrontPack;
    }

    /// <summary>渲染正面双乳总览 X-Ray 2.0（R=左乳，G=右乳，支持不对称独立液位、三滤镜与 Growth）。</summary>
    public static Texture2D RenderMammaryFront(
        Pawn pawn,
        float leftFill01,
        float leftHindRatio,
        Color leftTint,
        bool leftMastitis,
        float rightFill01,
        float rightHindRatio,
        Color rightTint,
        bool rightMastitis,
        bool compact,
        float assimProgress01 = 0f)
    {
        if (pawn == null) return null;
        MammaryFrontAssetPack pack = GetMammaryFrontPack();
        if (pack == null) return null;

        XRayColorFilterPreset filter = MilkCumSettings.xrayColorFilter;
        int slotKey = (pawn.thingIDNumber * 53) ^ 0x2F01 ^ (compact ? 0x11 : 0x22) ^ ((int)filter << 18);
        RenderSlot slot = AcquireSlot(slotKey, pack.W, pack.H, compact ? 0.095f : 0.060f, out bool needsUpdate);
        if (!needsUpdate) return slot.Tex;

        Color32[] dst = slot.Scratch;
        Array.Copy(pack.BasePixels, dst, dst.Length);
        XRayV2OpticalBlender.ApplyColorFilter(dst, filter);
        if (leftMastitis || rightMastitis)
            XRayV2OpticalBlender.ApplyMucosaTint(dst, new Color(1.00f, 0.86f, 0.84f, 1f));

        float phase = Time.realtimeSinceStartup * 1.9f;
        FillMammaryLayers(leftFill01, leftHindRatio, leftTint, ScratchMammaryLeft);
        FillMammaryLayers(rightFill01, rightHindRatio, rightTint, ScratchMammaryRight);

        if (ScratchMammaryLeft.Count > 0)
            XRayV2OpticalBlender.BlendCavity(dst, pack.LeftBreast, ScratchMammaryLeft, phase + 0.7f);
        if (ScratchMammaryRight.Count > 0)
            XRayV2OpticalBlender.BlendCavity(dst, pack.RightBreast, ScratchMammaryRight, phase);
        if (!compact && assimProgress01 > 0.02f && pack.GrowthPixels != null)
            XRayV2OpticalBlender.BlendGrowthOverlay(dst, pack.GrowthPixels, pack.GrowthW, pack.GrowthH, pack.W, pack.H, assimProgress01, phase);

        slot.Tex.SetPixels32(dst);
        slot.Tex.Apply(updateMipmaps: false, makeNoLongerReadable: false);
        slot.LastUpdateRealtime = Time.realtimeSinceStartup;
        return slot.Tex;
    }

    static void FillMammaryLayers(float fill01, float hindmilkRatio, Color milkTint, List<XRayV2FluidLayer> dst)
    {
        dst.Clear();
        float fill = Mathf.Clamp01(fill01);
        if (fill <= 0.005f) return;
        float hr = Mathf.Clamp(hindmilkRatio, 0.05f, 0.95f);
        bool customTint = Mathf.Abs(milkTint.r - 1f) + Mathf.Abs(milkTint.g - 1f) + Mathf.Abs(milkTint.b - 1f) > 0.15f;
        float hindF = fill * hr;
        float foreF = fill * (1f - hr);
        if (hindF > 0.003f)
            dst.Add(new XRayV2FluidLayer(XRayV2FluidKind.Hindmilk, hindF, customTint, milkTint));
        if (foreF > 0.003f)
            dst.Add(new XRayV2FluidLayer(XRayV2FluidKind.Foremilk, foreF, customTint, milkTint));
    }

    static void FillLayersFromChamber(ChamberVm vm, float fillScale, List<XRayV2FluidLayer> dst)
    {
        dst.Clear();
        if (vm == null || vm.CapacityMl <= 0.01f || vm.OccupiedMl <= 0.05f || vm.Segments == null || vm.Segments.Count == 0)
            return;

        float totalFill = Mathf.Clamp01((vm.OccupiedMl / vm.CapacityMl) * Mathf.Clamp01(fillScale));
        if (totalFill <= 0.003f) return;

        float sumSeg = 0f;
        for (int i = 0; i < vm.Segments.Count; i++)
            sumSeg += Mathf.Max(0f, vm.Segments[i].Fraction);
        if (sumSeg <= 1e-4f) return;

        float scale = totalFill / sumSeg;
        for (int i = 0; i < vm.Segments.Count; i++)
        {
            FluidSegmentVm seg = vm.Segments[i];
            float frac = Mathf.Max(0f, seg.Fraction) * scale;
            if (frac <= 0.002f) continue;

            XRayV2FluidKind kind;
            bool customTint = false;
            if (seg.IsBlood)
            {
                kind = XRayV2FluidKind.Blood;
            }
            else
            {
                switch (seg.Kind)
                {
                    case InfusedFluidKind.LivingLatex: kind = XRayV2FluidKind.Latex; break;
                    case InfusedFluidKind.Cum: kind = XRayV2FluidKind.Cum; customTint = !seg.IsSelf; break;
                    case InfusedFluidKind.Milk: kind = XRayV2FluidKind.Milk; customTint = true; break;
                    case InfusedFluidKind.GirlCum: kind = XRayV2FluidKind.GirlCum; break;
                    case InfusedFluidKind.Urine:
                    default:
                        kind = seg.IsSelf ? XRayV2FluidKind.Urine : XRayV2FluidKind.OtherUrine;
                        customTint = !seg.IsSelf;
                        break;
                }
            }
            dst.Add(new XRayV2FluidLayer(kind, frac, customTint, seg.Color));
        }
    }

    static bool ContainsKind(List<XRayV2FluidLayer> list, XRayV2FluidKind kind)
    {
        for (int i = 0; i < list.Count; i++)
            if (list[i].Kind == kind) return true;
        return false;
    }

    static MammaryAssetPack GetMammaryPack(int cupIndex, bool isLeft, float g0, float g1, float g2, float g3, string shapeTag = "Teardrop")
    {
        string side = isLeft ? "L" : "R";
        string tag = AnatomyXRayTextures.MammaryCupTags[Mathf.Clamp(cupIndex, 0, 9)];
        string shape = string.IsNullOrEmpty(shapeTag) ? "Teardrop" : shapeTag;
        string key = $"{tag}_{shape}_{side}";
        if (MammaryCache.TryGetValue(key, out MammaryAssetPack cached)) return cached;
        if (MammaryMissing.Contains(key)) return null;

        MammaryAssetPack pack = null;

        // 1) 优先直读 Assets/XRayV2/Mammary/ 无损资产（支持胸型变体，缺省回退 Teardrop；仅导 _L.png 时右乳自动水平镜像复用）
        bool loadedMirrored = false;
        Color32[] bPx = null, rawMPx = null;
        int bw = 0, bh = 0, mw = 0, mh = 0;
        string chosenStem = null;

        string[] baseCandidates = isLeft
            ? new[] { $"Cup{tag}_{shape}_L", $"Cup{tag}_Teardrop_L", $"Cup{tag}_L" }
            : new[] { $"Cup{tag}_{shape}_R", $"Cup{tag}_Teardrop_R", $"Cup{tag}_R", $"Cup{tag}_{shape}_L", $"Cup{tag}_Teardrop_L", $"Cup{tag}_L" };

        for (int i = 0; i < baseCandidates.Length; i++)
        {
            string stem = baseCandidates[i];
            if (TryLoadPngPixels(Path.Combine("Mammary", stem + ".png"), out Color32[] tb, out int tw, out int th)
                && TryLoadPngPixels(Path.Combine("Mammary", stem + "_Mask.png"), out Color32[] tm, out int tmw, out int tmh))
            {
                bPx = tb; bw = tw; bh = th;
                rawMPx = tm; mw = tmw; mh = tmh;
                chosenStem = stem;
                loadedMirrored = !isLeft && stem.EndsWith("_L", StringComparison.Ordinal);
                break;
            }
        }

        if (bPx != null && rawMPx != null)
        {
            Color32[] gPx = null, fPx = null;
            int gw = 0, gh = 0, fw = 0, fh = 0;
            if (!TryLoadPngPixels(Path.Combine("Mammary", chosenStem + "_Growth.png"), out gPx, out gw, out gh))
                TryLoadPngPixels(Path.Combine("Mammary", "CupD_Teardrop_L_Growth.png"), out gPx, out gw, out gh);
            if (!TryLoadPngPixels(Path.Combine("Mammary", chosenStem + "_FlowS.png"), out fPx, out fw, out fh))
                TryLoadPngPixels(Path.Combine("Mammary", "CupD_Teardrop_L_FlowS.png"), out fPx, out fw, out fh);

            if (loadedMirrored)
            {
                bPx = XRayV2OpticalBlender.FlipPixelsHorizontal(bPx, bw, bh);
                rawMPx = XRayV2OpticalBlender.FlipPixelsHorizontal(rawMPx, mw, mh);
                if (gPx != null) gPx = XRayV2OpticalBlender.FlipPixelsHorizontal(gPx, gw, gh);
                if (fPx != null) fPx = XRayV2OpticalBlender.FlipPixelsHorizontal(fPx, fw, fh);
            }
            if (gPx != null) { gPx = EnsureMaskSize(gPx, gw, gh, bw, bh); gw = bw; gh = bh; }
            if (fPx != null) { fPx = EnsureMaskSize(fPx, fw, fh, bw, bh); fw = bw; fh = bh; }
            Color32[] upMask = EnsureMaskSize(rawMPx, mw, mh, bw, bh);
            XRayV2CavityIndex sinus = XRayV2CavityIndex.Build(bPx, upMask, bw, bh, channel: 0);
            XRayV2CavityIndex alveoli = XRayV2CavityIndex.Build(bPx, upMask, bw, bh, channel: 1);
            pack = new MammaryAssetPack
            {
                W = bw,
                H = bh,
                MaskW = mw,
                MaskH = mh,
                GrowthW = gw,
                GrowthH = gh,
                FlowW = fw,
                FlowH = fh,
                BasePixels = bPx,
                MaskPixels = rawMPx,
                GrowthPixels = gPx,
                FlowPixels = fPx,
                Gland = sinus,
                Alveoli = alveoli,
                HasDualChannelGland = sinus.IsValid && alveoli.IsValid,
            };
        }

        // 2) 回退：直读 10 档乳腺镂空 PNG 并自动转为 X-Ray 2.0 光学腺体底图与蒙版
        if (pack == null)
        {
            string modRoot = MilkCumMod.milkCumMod?.RootDir;
            if (!string.IsNullOrEmpty(modRoot))
            {
                string cupPath = Path.Combine(modRoot, "Textures", "UI", "XRay", $"XRay_Mammary_Cup{tag}_Cutout_{side}.png");
                string fallbackPath = Path.Combine(modRoot, "Textures", "UI", "XRay", $"XRay_Mammary_Cutout_{side}.png");
                string chosen = File.Exists(cupPath) ? cupPath : (File.Exists(fallbackPath) ? fallbackPath : null);
                if (chosen != null && TryLoadAbsolutePngPixels(chosen, out Color32[] cPx, out int cw, out int ch))
                {
                    var baseOut = new Color32[cw * ch];
                    float u0 = isLeft ? g0 : (1f - g2);
                    float u1 = isLeft ? g2 : (1f - g0);
                    XRayV2CavityIndex cav = XRayV2CavityIndex.BuildFromAlphaCutout(cPx, baseOut, cw, ch, u0, g1, u1, g3);
                    if (cav.IsValid)
                        pack = new MammaryAssetPack { W = cw, H = ch, BasePixels = baseOut, Gland = cav };
                }
            }
        }

        if (pack == null)
        {
            MammaryMissing.Add(key);
            return null;
        }
        MammaryCache[key] = pack;
        return pack;
    }

    /// <summary>获取静态乳腺 2.0 预览图（用于 Nice Health Tab 缩略图标）。</summary>
    public static Texture2D GetStaticMammaryPreviewTexture(int cupIndex, bool isLeft)
    {
        MammaryAssetPack pack = GetMammaryPack(cupIndex, isLeft, 0.22f, 0.26f, 0.72f, 0.74f);
        if (pack == null) return null;
        if (pack.StaticPreviewTex == null)
        {
            var tex = new Texture2D(pack.W, pack.H, TextureFormat.RGBA32, mipChain: false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
            };
            tex.SetPixels32(pack.BasePixels);
            tex.Apply(updateMipmaps: false, makeNoLongerReadable: true);
            pack.StaticPreviewTex = tex;
        }
        return pack.StaticPreviewTex;
    }

    /// <summary>乳腺 X-Ray 2.0 Beer-Lambert 前后奶光学合成（支持三通道 Mask、三滤镜、材质轴、FlowS 流光、Growth 蔓延与再生扫描）。</summary>
    public static Texture2D RenderMammary(
        Pawn pawn,
        int cupIndex,
        bool isLeft,
        float g0,
        float g1,
        float g2,
        float g3,
        float stretchFill01,
        float hindmilkRatio,
        Color milkTint,
        bool hasMastitis,
        Color mucosaTint,
        bool compact,
        string shapeTag = "Teardrop",
        float assimProgress01 = 0f,
        float flowIntensity01 = 0f,
        float regenProgress01 = 0f,
        XRayOrganMaterialKind materialKind = XRayOrganMaterialKind.Organic)
    {
        if (pawn == null) return null;
        MammaryAssetPack pack = GetMammaryPack(cupIndex, isLeft, g0, g1, g2, g3, shapeTag);
        if (pack == null) return null;

        XRayColorFilterPreset filter = MilkCumSettings.xrayColorFilter;
        int slotKey = (pawn.thingIDNumber * 43) ^ (isLeft ? 0x1101 : 0x1202) ^ (cupIndex << 4)
            ^ (compact ? 0x33 : 0x77) ^ ((int)filter << 18) ^ ((int)materialKind << 21) ^ ((shapeTag?.GetHashCode() ?? 0) & 0xF00);
        RenderSlot slot = AcquireSlot(slotKey, pack.W, pack.H, compact ? 0.095f : 0.060f, out bool needsUpdate);
        if (!needsUpdate) return slot.Tex;

        Color32[] dst = slot.Scratch;
        Array.Copy(pack.BasePixels, dst, dst.Length);
        XRayV2OpticalBlender.ApplyColorFilter(dst, filter);
        XRayV2OpticalBlender.ApplyOrganMaterial(dst, materialKind);
        XRayV2OpticalBlender.ApplyMucosaTint(dst, mucosaTint);
        if (hasMastitis)
            XRayV2OpticalBlender.ApplyMucosaTint(dst, new Color(1.00f, 0.78f, 0.76f, 1f));

        float phase = Time.realtimeSinceStartup * 1.9f + (isLeft ? 1.1f : 0f);
        float fill = Mathf.Clamp01(stretchFill01);
        if (fill > 0.005f)
        {
            float hr = Mathf.Clamp(hindmilkRatio, 0.05f, 0.95f);
            bool customTint = Mathf.Abs(milkTint.r - 1f) + Mathf.Abs(milkTint.g - 1f) + Mathf.Abs(milkTint.b - 1f) > 0.15f;

            if (pack.HasDualChannelGland)
            {
                float foreF = Mathf.Clamp01(fill * (1f - hr) * 1.35f);
                float hindF = Mathf.Clamp01(fill * hr * 1.35f);
                if (foreF > 0.003f)
                {
                    ScratchMammary.Clear();
                    ScratchMammary.Add(new XRayV2FluidLayer(XRayV2FluidKind.Foremilk, foreF, customTint, milkTint));
                    XRayV2OpticalBlender.BlendCavity(dst, pack.Gland, ScratchMammary, phase);
                }
                if (hindF > 0.003f)
                {
                    ScratchMammary.Clear();
                    ScratchMammary.Add(new XRayV2FluidLayer(XRayV2FluidKind.Hindmilk, hindF, customTint, milkTint));
                    XRayV2OpticalBlender.BlendCavity(dst, pack.Alveoli, ScratchMammary, phase + 0.6f);
                }
            }
            else
            {
                FillMammaryLayers(fill, hr, milkTint, ScratchMammary);
                XRayV2OpticalBlender.BlendCavity(dst, pack.Gland, ScratchMammary, phase);
            }
        }

        if (!compact)
        {
            if (flowIntensity01 > 0.01f && pack.FlowPixels != null)
                XRayV2OpticalBlender.BlendFlowOverlay(dst, pack.FlowPixels, pack.FlowW, pack.FlowH, pack.W, pack.H, phase, new Color(0.95f, 0.97f, 1f, 1f), flowIntensity01);
            if (assimProgress01 > 0.02f && pack.GrowthPixels != null)
                XRayV2OpticalBlender.BlendGrowthOverlay(dst, pack.GrowthPixels, pack.GrowthW, pack.GrowthH, pack.W, pack.H, assimProgress01, phase);
            if (regenProgress01 > 0.005f)
                XRayV2OpticalBlender.BlendRegenScanline(dst, pack.W, pack.H, regenProgress01, phase);
        }

        slot.Tex.SetPixels32(dst);
        slot.Tex.Apply(updateMipmaps: false, makeNoLongerReadable: false);
        slot.LastUpdateRealtime = Time.realtimeSinceStartup;
        return slot.Tex;
    }

    /// <summary>获取全身正面医学图谱总览无损纹理（女 / 男 / 双性 Futa）。</summary>
    public static Texture2D GetFullBodyTexture(bool isMale, bool isFuta)
    {
        string file = isFuta ? "FullBody/FullBody_Futa.png" : (isMale ? "FullBody/FullBody_M.png" : "FullBody/FullBody_F.png");
        return GetLosslessAssetTexture(file);
    }

    static SingleOrganAssetPack GetSingleOrganPack(string organKey)
    {
        if (string.IsNullOrEmpty(organKey)) return null;
        if (SingleOrganCache.TryGetValue(organKey, out SingleOrganAssetPack cached)) return cached;
        if (SingleOrganMissing.Contains(organKey)) return null;

        if (!TryLoadPngPixels(Path.Combine("Organs", organKey + ".png"), out Color32[] basePx, out int w, out int h)
            || !TryLoadPngPixels(Path.Combine("Organs", organKey + "_Mask.png"), out Color32[] rawMaskPx, out int mw, out int mh))
        {
            SingleOrganMissing.Add(organKey);
            return null;
        }

        Color32[] maskPx = EnsureMaskSize(rawMaskPx, mw, mh, w, h);
        var pack = new SingleOrganAssetPack
        {
            W = w,
            H = h,
            BasePixels = basePx,
            MaskPixels = maskPx,
            CavR = XRayV2CavityIndex.Build(basePx, maskPx, w, h, channel: 0),
            CavG = XRayV2CavityIndex.Build(basePx, maskPx, w, h, channel: 1),
            CavB = XRayV2CavityIndex.Build(basePx, maskPx, w, h, channel: 2),
        };
        SingleOrganCache[organKey] = pack;
        return pack;
    }

    public static bool HasSingleOrganAsset(string organKey) => GetSingleOrganPack(organKey) != null;

    /// <summary>渲染单器官独立剖面（内腔精准 Mask + 自底向上流体弯月面 + 三套医学滤镜）。</summary>
    public static Texture2D RenderSingleOrgan(
        Pawn pawn,
        string organKey,
        int maskChannel,
        IReadOnlyList<XRayV2FluidLayer> layers,
        XRayOrganMaterialKind materialKind = XRayOrganMaterialKind.Organic)
    {
        if (pawn == null || string.IsNullOrEmpty(organKey)) return null;
        SingleOrganAssetPack pack = GetSingleOrganPack(organKey);
        if (pack == null) return null;

        XRayColorFilterPreset filter = MilkCumSettings.xrayColorFilter;
        int slotKey = (pawn.thingIDNumber * 53) ^ (organKey.GetHashCode() & 0xFFFF)
            ^ (maskChannel << 16) ^ ((int)filter << 18) ^ ((int)materialKind << 21);
        RenderSlot slot = AcquireSlot(slotKey, pack.W, pack.H, 0.075f, out bool needsUpdate);
        if (!needsUpdate) return slot.Tex;

        Color32[] dst = slot.Scratch;
        Array.Copy(pack.BasePixels, dst, dst.Length);
        XRayV2OpticalBlender.ApplyColorFilter(dst, filter);
        XRayV2OpticalBlender.ApplyOrganMaterial(dst, materialKind);

        if (layers != null && layers.Count > 0)
        {
            XRayV2CavityIndex cav = maskChannel == 1 ? pack.CavG : (maskChannel == 2 ? pack.CavB : pack.CavR);
            if (cav.IsValid)
                XRayV2OpticalBlender.BlendCavity(dst, cav, layers, Time.realtimeSinceStartup * 1.6f);
        }

        slot.Tex.SetPixels32(dst);
        slot.Tex.Apply(updateMipmaps: false, makeNoLongerReadable: false);
        slot.LastUpdateRealtime = Time.realtimeSinceStartup;
        return slot.Tex;
    }
}
