using System;
using System.Collections.Generic;
using System.IO;
using MilkCum.Core;
using MilkCum.Milk.Data;
using MilkCum.Milk.Fluids;
using UnityEngine;
using Verse;

namespace MilkCum.UI;

/// <summary>
/// X-Ray 2.0 资产懒加载器与实时光学合成管线。
/// 从模组根目录 Assets/XRayV2/ 按需读取无损 RGBA32 PNG（启动零显存开销、零 DXT 压缩色带），
/// 通过 <see cref="XRayV2OpticalBlender"/> 实时输出动态 <see cref="Texture2D"/> 供全窗与 Nice Health Tab 共用。
/// </summary>
internal static class XRayV2Renderer
{
    sealed class PelvisAssetPack
    {
        public int W, H;
        public Color32[] BasePixels;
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

    sealed class ThrustAssetPack
    {
        public const int FrameCount = 24;
        public int W, H;
        public Color32[][] Frames;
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
    }

    static string _rootDir;
    static bool _rootChecked;

    static readonly Dictionary<XRayV2PelvisState, PelvisAssetPack> PelvisCache = new();
    static readonly HashSet<XRayV2PelvisState> PelvisMissing = new();
    static CatheterAssetPack _cathF, _cathM;
    static bool _cathFTried, _cathMTried;
    static LinkedAssetPack _linkedPack;
    static bool _linkedTried;
    static readonly Dictionary<XRayV2ThrustKind, ThrustAssetPack> ThrustCache = new();
    static readonly HashSet<XRayV2ThrustKind> ThrustMissing = new();

    sealed class MammaryAssetPack
    {
        public int W, H;
        public Color32[] BasePixels;
        public XRayV2CavityIndex Gland;
        public Texture2D StaticPreviewTex;
    }

    static readonly Dictionary<int, MammaryAssetPack> MammaryCache = new();
    static readonly HashSet<int> MammaryMissing = new();
    static readonly List<XRayV2FluidLayer> ScratchMammary = new(4);

    static readonly RenderSlot[] Slots = new RenderSlot[8];
    static readonly List<XRayV2FluidLayer> ScratchBladder = new(8);
    static readonly List<XRayV2FluidLayer> ScratchWomb = new(8);
    static readonly List<XRayV2FluidLayer> ScratchRectum = new(8);
    static readonly List<XRayV2FluidLayer> ScratchPartnerBladder = new(8);

    public static bool IsAvailable => ResolveRootDir() != null;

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
            || !TryLoadPngPixels(Path.Combine("Pelvis", name + "_Mask.png"), out Color32[] maskPx, out int mw, out int mh)
            || mw != w || mh != h)
        {
            PelvisMissing.Add(state);
            return null;
        }

        var pack = new PelvisAssetPack
        {
            W = w,
            H = h,
            BasePixels = basePx,
            Bladder = XRayV2CavityIndex.Build(basePx, maskPx, w, h, channel: 0),
            Womb = XRayV2CavityIndex.Build(basePx, maskPx, w, h, channel: 1),
            Rectum = XRayV2CavityIndex.Build(basePx, maskPx, w, h, channel: 2),
        };
        PelvisCache[state] = pack;
        return pack;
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
        if (TryLoadPngPixels(Path.Combine("Catheter", tag + "_Drain.png"), out Color32[] drPx, out int dw, out int dh)
            && dw == w && dh == h)
            drain = ExtractGrayChannel(drPx);
        return new CatheterAssetPack { W = w, H = h, OverlayPixels = ovPx, DrainCore = drain };
    }

    static LinkedAssetPack GetLinkedPack()
    {
        if (_linkedTried) return _linkedPack;
        _linkedTried = true;
        if (!TryLoadPngPixels(Path.Combine("Linked", "Linked_Base.png"), out Color32[] basePx, out int w, out int h)
            || !TryLoadPngPixels(Path.Combine("Linked", "Linked_Catheter.png"), out Color32[] cathPx, out int cw, out int ch)
            || !TryLoadPngPixels(Path.Combine("Linked", "Linked_Mask.png"), out Color32[] maskPx, out int mw, out int mh)
            || !TryLoadPngPixels(Path.Combine("Linked", "Linked_FlowS.png"), out Color32[] flowPx, out int fw, out int fh)
            || cw != w || ch != h || mw != w || mh != h || fw != w || fh != h)
            return null;

        _linkedPack = new LinkedAssetPack
        {
            W = w,
            H = h,
            BasePixels = basePx,
            CatheterPixels = cathPx,
            MaleBladder = XRayV2CavityIndex.Build(basePx, maskPx, w, h, channel: 0),
            FemaleBladder = XRayV2CavityIndex.Build(basePx, maskPx, w, h, channel: 1),
            TubeCore = ExtractChannel(maskPx, 2),
            TubeFlowS = ExtractGrayChannel(flowPx),
        };
        return _linkedPack;
    }

    static ThrustAssetPack GetThrustPack(XRayV2ThrustKind kind)
    {
        if (kind == XRayV2ThrustKind.None) return null;
        if (ThrustCache.TryGetValue(kind, out ThrustAssetPack cached)) return cached;
        if (ThrustMissing.Contains(kind)) return null;

        string tag = kind.ToString();
        var frames = new Color32[ThrustAssetPack.FrameCount][];
        int w = 0, h = 0;
        for (int i = 0; i < ThrustAssetPack.FrameCount; i++)
        {
            if (!TryLoadPngPixels(Path.Combine("Frames", $"{tag}_{i:00}.png"), out Color32[] px, out int fw, out int fh))
            {
                ThrustMissing.Add(kind);
                return null;
            }
            if (i == 0) { w = fw; h = fh; }
            else if (fw != w || fh != h) { ThrustMissing.Add(kind); return null; }
            frames[i] = px;
        }

        XRayV2CavityIndex blad = XRayV2CavityIndex.Empty(w, h);
        XRayV2CavityIndex womb = XRayV2CavityIndex.Empty(w, h);
        XRayV2CavityIndex rect = XRayV2CavityIndex.Empty(w, h);
        if (TryLoadPngPixels(Path.Combine("Frames", "SexMask_F_Base.png"), out Color32[] smPx, out int sw, out int sh)
            && sw == w && sh == h)
        {
            blad = XRayV2CavityIndex.Build(frames[0], smPx, w, h, 0);
            womb = XRayV2CavityIndex.Build(frames[0], smPx, w, h, 1);
            rect = XRayV2CavityIndex.Build(frames[0], smPx, w, h, 2);
        }

        var pack = new ThrustAssetPack
        {
            W = w,
            H = h,
            Frames = frames,
            Bladder = blad,
            Womb = womb,
            Rectum = rect,
        };
        ThrustCache[kind] = pack;
        return pack;
    }

    static RenderSlot AcquireSlot(int key, int w, int h, float minIntervalSec, out bool needsUpdate)
    {
        float now = Time.realtimeSinceStartup;
        RenderSlot found = null;
        int emptyIdx = -1;
        int oldestIdx = 0;
        float oldestTime = float.MaxValue;

        for (int i = 0; i < Slots.Length; i++)
        {
            RenderSlot s = Slots[i];
            if (s == null)
            {
                if (emptyIdx < 0) emptyIdx = i;
                continue;
            }
            if (s.Key == key && s.W == w && s.H == h && s.Tex != null)
            {
                found = s;
                break;
            }
            if (s.LastUsedRealtime < oldestTime)
            {
                oldestTime = s.LastUsedRealtime;
                oldestIdx = i;
            }
        }

        if (found != null)
        {
            found.LastUsedRealtime = now;
            needsUpdate = (now - found.LastUpdateRealtime) >= minIntervalSec;
            return found;
        }

        int slotIdx = emptyIdx >= 0 ? emptyIdx : oldestIdx;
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
        target.LastUsedRealtime = now;
        needsUpdate = true;
        return target;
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
        Color? mucosaTint = null)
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

        XRayV2PelvisState state = XRayV2StateSelector.SelectPelvisState(showMale, bFill01, effWombFill, rFill01, bellyDistended);
        PelvisAssetPack pack = GetPelvisPack(state) ?? GetPelvisPack(showMale ? XRayV2PelvisState.M_Base : XRayV2PelvisState.F_Base);
        if (pack == null) return null;

        int slotKey = (pawn.thingIDNumber * 31) ^ (showMale ? 0x101 : 0x202) ^ (compact ? 0x404 : 0x808);
        RenderSlot slot = AcquireSlot(slotKey, pack.W, pack.H, compact ? 0.085f : 0.055f, out bool needsUpdate);
        if (!needsUpdate) return slot.Tex;

        float phase = Time.realtimeSinceStartup * 2.1f;
        FillLayersFromChamber(snap?.BladderChamber, 1f, ScratchBladder);
        FillLayersFromChamber(snap?.RectumChamber, 1f, ScratchRectum);
        ScratchWomb.Clear();
        if (!showMale)
        {
            FillLayersFromChamber(snap?.WombChamber, liveWombFillScale, ScratchWomb);
            if (!isEggPreg && pregProg > 0.04f && !ContainsKind(ScratchWomb, XRayV2FluidKind.Amniotic))
                ScratchWomb.Add(new XRayV2FluidLayer(XRayV2FluidKind.Amniotic, Mathf.Lerp(0.18f, 0.72f, pregProg)));
            if (isBleeding && !ContainsKind(ScratchWomb, XRayV2FluidKind.Blood))
                ScratchWomb.Add(new XRayV2FluidLayer(XRayV2FluidKind.Blood, 0.14f));
        }

        Color32[] dst = slot.Scratch;
        Array.Copy(pack.BasePixels, dst, dst.Length);
        if (mucosaTint.HasValue)
            XRayV2OpticalBlender.ApplyMucosaTint(dst, mucosaTint.Value);

        if (!showMale && ScratchWomb.Count > 0)
            XRayV2OpticalBlender.BlendCavity(dst, pack.Womb, ScratchWomb, phase + 0.9f);
        if (ScratchRectum.Count > 0)
            XRayV2OpticalBlender.BlendCavity(dst, pack.Rectum, ScratchRectum, phase + 1.8f);

        CatheterAssetPack cath = hasCatheter ? GetCatheterPack(showMale) : null;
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

        slot.Tex.SetPixels32(dst);
        slot.Tex.Apply(updateMipmaps: false, makeNoLongerReadable: false);
        slot.LastUpdateRealtime = Time.realtimeSinceStartup;
        return slot.Tex;
    }

    /// <summary>实时合成 24 帧 V7 单向推开生物力学阴道抽插序列（支持阴茎/震动棒/扩阴器 + 实时膀胱/子宫射精充盈/直肠体液叠加）。</summary>
    public static Texture2D RenderFemaleThrustAnimation(
        Pawn pawn,
        FluidAccessSnapshot snap,
        XRayV2ThrustKind thrustKind,
        bool ejaculating,
        bool isMachine,
        bool isBleeding,
        bool compact,
        float liveWombFillScale = 1f)
    {
        if (pawn == null || thrustKind == XRayV2ThrustKind.None || !IsAvailable) return null;
        ThrustAssetPack pack = GetThrustPack(thrustKind);
        if (pack == null) return null;

        int slotKey = (pawn.thingIDNumber * 37) ^ ((int)thrustKind << 12) ^ (compact ? 0x55 : 0xAA);
        RenderSlot slot = AcquireSlot(slotKey, pack.W, pack.H, compact ? 0.055f : 0.038f, out bool needsUpdate);
        if (!needsUpdate) return slot.Tex;

        float speedHz = isMachine ? 1.45f : (ejaculating ? 1.05f : 0.85f);
        float cycle01 = Time.realtimeSinceStartup * speedHz;
        int fi = XRayV2StateSelector.SelectThrustFrameIndex(cycle01, ejaculating, ThrustAssetPack.FrameCount);

        Color32[] dst = slot.Scratch;
        Array.Copy(pack.Frames[fi], dst, dst.Length);

        float phase = Time.realtimeSinceStartup * 2.4f;
        FillLayersFromChamber(snap?.BladderChamber, 1f, ScratchBladder);
        FillLayersFromChamber(snap?.WombChamber, liveWombFillScale, ScratchWomb);
        if (isBleeding && !ContainsKind(ScratchWomb, XRayV2FluidKind.Blood))
            ScratchWomb.Add(new XRayV2FluidLayer(XRayV2FluidKind.Blood, 0.14f));
        FillLayersFromChamber(snap?.RectumChamber, 1f, ScratchRectum);

        if (ScratchBladder.Count > 0) XRayV2OpticalBlender.BlendCavity(dst, pack.Bladder, ScratchBladder, phase);
        if (ScratchWomb.Count > 0) XRayV2OpticalBlender.BlendCavity(dst, pack.Womb, ScratchWomb, phase + 0.8f);
        if (ScratchRectum.Count > 0) XRayV2OpticalBlender.BlendCavity(dst, pack.Rectum, ScratchRectum, phase + 1.6f);

        slot.Tex.SetPixels32(dst);
        slot.Tex.Apply(updateMipmaps: false, makeNoLongerReadable: false);
        slot.LastUpdateRealtime = Time.realtimeSinceStartup;
        return slot.Tex;
    }

    /// <summary>实时合成双人互联导尿管输液 X-Ray（左男右女双膀胱深度夹心 + 沿管居中定向脉冲，自动映射 CatheterLinkUtility 真实流向）。</summary>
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

    static MammaryAssetPack GetMammaryPack(int cupIndex, bool isLeft, float g0, float g1, float g2, float g3)
    {
        int key = (Mathf.Clamp(cupIndex, 0, 9) << 1) | (isLeft ? 1 : 0);
        if (MammaryCache.TryGetValue(key, out MammaryAssetPack cached)) return cached;
        if (MammaryMissing.Contains(key)) return null;

        string side = isLeft ? "L" : "R";
        string tag = AnatomyXRayTextures.MammaryCupTags[Mathf.Clamp(cupIndex, 0, 9)];
        MammaryAssetPack pack = null;

        // 1) 优先直读 Assets/XRayV2/Mammary/ 下的无损专门资产
        if (TryLoadPngPixels(Path.Combine("Mammary", $"Cup{tag}_{side}.png"), out Color32[] bPx, out int bw, out int bh)
            && TryLoadPngPixels(Path.Combine("Mammary", $"Cup{tag}_{side}_Mask.png"), out Color32[] mPx, out int mw, out int mh)
            && mw == bw && mh == bh)
        {
            pack = new MammaryAssetPack
            {
                W = bw,
                H = bh,
                BasePixels = bPx,
                Gland = XRayV2CavityIndex.Build(bPx, mPx, bw, bh, channel: 0),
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
                    {
                        pack = new MammaryAssetPack { W = cw, H = ch, BasePixels = baseOut, Gland = cav };
                    }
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

    /// <summary>乳腺 X-Ray 2.0 Beer-Lambert 前后奶光学合成。</summary>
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
        bool compact)
    {
        if (pawn == null) return null;
        MammaryAssetPack pack = GetMammaryPack(cupIndex, isLeft, g0, g1, g2, g3);
        if (pack == null) return null;

        int slotKey = (pawn.thingIDNumber * 43) ^ (isLeft ? 0x1101 : 0x1202) ^ (cupIndex << 4) ^ (compact ? 0x33 : 0x77);
        RenderSlot slot = AcquireSlot(slotKey, pack.W, pack.H, compact ? 0.095f : 0.060f, out bool needsUpdate);
        if (!needsUpdate) return slot.Tex;

        Color32[] dst = slot.Scratch;
        Array.Copy(pack.BasePixels, dst, dst.Length);
        XRayV2OpticalBlender.ApplyMucosaTint(dst, mucosaTint);
        if (hasMastitis)
            XRayV2OpticalBlender.ApplyMucosaTint(dst, new Color(1.00f, 0.78f, 0.76f, 1f));

        ScratchMammary.Clear();
        float fill = Mathf.Clamp01(stretchFill01);
        if (fill > 0.005f)
        {
            float hr = Mathf.Clamp(hindmilkRatio, 0.05f, 0.95f);
            bool customTint = Mathf.Abs(milkTint.r - 1f) + Mathf.Abs(milkTint.g - 1f) + Mathf.Abs(milkTint.b - 1f) > 0.15f;
            float hindF = fill * hr;
            float foreF = fill * (1f - hr);
            if (hindF > 0.003f)
                ScratchMammary.Add(new XRayV2FluidLayer(XRayV2FluidKind.Hindmilk, hindF, customTint, milkTint));
            if (foreF > 0.003f)
                ScratchMammary.Add(new XRayV2FluidLayer(XRayV2FluidKind.Foremilk, foreF, customTint, milkTint));
            XRayV2OpticalBlender.BlendCavity(dst, pack.Gland, ScratchMammary, Time.realtimeSinceStartup * 1.9f + (isLeft ? 1.1f : 0f));
        }

        slot.Tex.SetPixels32(dst);
        slot.Tex.Apply(updateMipmaps: false, makeNoLongerReadable: false);
        slot.LastUpdateRealtime = Time.realtimeSinceStartup;
        return slot.Tex;
    }
}
