using System;
using System.Collections.Generic;
using System.IO;
using MilkCum.Core;
using MilkCum.Milk.Data;
using MilkCum.Milk.Defs;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.UI;

/// <summary>
/// <see cref="XRayOverlayDef"/> 缓存索引与零 GC 热路径渲染器。
/// 支持 Textures/ (ContentFinder) 与 Assets/ 无损 PNG 双源加载，
/// 以及多胎数量范围、建筑联动、6–8 帧轻动画、腔室 Mask 裁剪与 Dev 热重载。
/// </summary>
internal static class XRayOverlayRegistry
{
    sealed class FrameAsset
    {
        public Texture2D Tex;
        public Color32[] Pixels;
        public int W;
        public int H;
        public bool Owned;
    }

    sealed class ClippedCacheEntry
    {
        public XRayOverlayDef Def;
        public int FrameIdx;
        public XRayV2CavityIndex Mask;
        public int UvHash;
        public Texture2D Tex;
        public Color32[] Scratch;
        public float LastUsedRealtime;
    }

    const int MaxClippedCacheEntries = 16;

    static Dictionary<XRayOverlaySlot, List<XRayOverlayDef>> _bySlot;
    static readonly Dictionary<XRayOverlayDef, FrameAsset[]> FrameCache = new();
    static readonly HashSet<XRayOverlayDef> MissingTex = new();
    static readonly ClippedCacheEntry[] ClippedCache = new ClippedCacheEntry[MaxClippedCacheEntries];
    static readonly XRayOverlaySlot[] SidebarSlots =
    {
        XRayOverlaySlot.WombFetus,
        XRayOverlaySlot.WombDevice,
        XRayOverlaySlot.WombOvum,
        XRayOverlaySlot.WombParasite,
        XRayOverlaySlot.BladderDevice,
        XRayOverlaySlot.RectumDevice,
    };

    /// <summary>清空索引、销毁自建无损贴图与 Mask 裁切缓存（Dev 热重载 / 切档安全）。</summary>
    public static void ReloadAll()
    {
        foreach (var kv in FrameCache)
        {
            FrameAsset[] arr = kv.Value;
            if (arr == null) continue;
            for (int i = 0; i < arr.Length; i++)
            {
                if (arr[i] != null && arr[i].Owned && arr[i].Tex != null)
                    UnityEngine.Object.Destroy(arr[i].Tex);
            }
        }
        FrameCache.Clear();
        MissingTex.Clear();

        for (int i = 0; i < ClippedCache.Length; i++)
        {
            if (ClippedCache[i]?.Tex != null)
                UnityEngine.Object.Destroy(ClippedCache[i].Tex);
            ClippedCache[i] = null;
        }
        _bySlot = null;
    }

    static void EnsureIndex()
    {
        if (_bySlot != null) return;
        _bySlot = new Dictionary<XRayOverlaySlot, List<XRayOverlayDef>>();
        var all = DefDatabase<XRayOverlayDef>.AllDefsListForReading;
        for (int i = 0; i < all.Count; i++)
        {
            XRayOverlayDef def = all[i];
            if (def == null) continue;
            if (!_bySlot.TryGetValue(def.slot, out var list))
            {
                list = new List<XRayOverlayDef>(4);
                _bySlot[def.slot] = list;
            }
            list.Add(def);
        }

        foreach (var kv in _bySlot)
        {
            kv.Value.Sort(static (a, b) =>
            {
                int cmp = a.layerOrder.CompareTo(b.layerOrder);
                if (cmp != 0) return cmp;
                int sa = XRayOverlayMatchMath.ComputeSpecificityScore(
                    a.raceDefNames is { Count: > 0 },
                    a.xenotypeDefNames is { Count: > 0 },
                    a.requiredHediffDefNames is { Count: > 0 },
                    a.requiredGeneDefNames is { Count: > 0 },
                    a.buildingDefNames is { Count: > 0 },
                    a.minMultiCount > 0 || a.maxMultiCount > 0,
                    a.priority);
                int sb = XRayOverlayMatchMath.ComputeSpecificityScore(
                    b.raceDefNames is { Count: > 0 },
                    b.xenotypeDefNames is { Count: > 0 },
                    b.requiredHediffDefNames is { Count: > 0 },
                    b.requiredGeneDefNames is { Count: > 0 },
                    b.buildingDefNames is { Count: > 0 },
                    b.minMultiCount > 0 || b.maxMultiCount > 0,
                    b.priority);
                cmp = sb.CompareTo(sa);
                if (cmp != 0) return cmp;
                return string.CompareOrdinal(a.defName, b.defName);
            });
        }
    }

    public static bool HasReplacingOverlay(
        Pawn pawn,
        XRayOverlaySlot slot,
        bool isMale,
        float progress01,
        bool isEggPregnancy,
        int multiCount = 1)
    {
        return TryResolveSlotTexture(pawn, slot, isMale, progress01, isEggPregnancy, out XRayOverlayDef def, multiCount) != null
            && def.replaceSlotDefault;
    }

    public static Texture2D TryResolveSlotTexture(
        Pawn pawn,
        XRayOverlaySlot slot,
        bool isMale,
        float progress01,
        bool isEggPregnancy,
        out XRayOverlayDef matchedDef,
        int multiCount = 1)
    {
        matchedDef = null;
        if (pawn == null) return null;
        EnsureIndex();
        if (!_bySlot.TryGetValue(slot, out var list) || list.Count == 0)
            return null;
        float now = Time.realtimeSinceStartup;
        for (int i = list.Count - 1; i >= 0; i--)
        {
            XRayOverlayDef def = list[i];
            if (!def.replaceSlotDefault) continue;
            if (!Matches(def, pawn, isMale, progress01, isEggPregnancy, multiCount, out _)) continue;
            FrameAsset[] frames = ResolveFrames(def);
            if (frames != null && frames.Length > 0)
            {
                int fi = XRayOverlayMatchMath.ComputeAnimFrameIndex(frames.Length, def.fps, now);
                Texture2D tex = frames[fi]?.Tex ?? frames[0]?.Tex;
                if (tex != null)
                {
                    matchedDef = def;
                    return tex;
                }
            }
        }
        return null;
    }

    /// <summary>绘制槽位所有匹配的自定义图层；若任一已绘制图层设置了 replaceSlotDefault 则返回 true。</summary>
    public static bool DrawSlotOverlays(
        Rect canvasRect,
        Pawn pawn,
        XRayOverlaySlot slot,
        bool isMale,
        float progress01,
        bool isEggPregnancy,
        int multiCount = 1,
        XRayV2CavityIndex clipMask = null)
    {
        if (pawn == null || canvasRect.width < 4f || canvasRect.height < 4f) return false;
        EnsureIndex();
        if (!_bySlot.TryGetValue(slot, out var list) || list.Count == 0)
            return false;

        bool replacedDefault = false;
        float now = Time.realtimeSinceStartup;
        Color prevColor = GUI.color;
        Matrix4x4 prevMatrix = GUI.matrix;

        try
        {
            for (int i = 0; i < list.Count; i++)
            {
                XRayOverlayDef def = list[i];
                if (!Matches(def, pawn, isMale, progress01, isEggPregnancy, multiCount, out float effProg))
                    continue;
                FrameAsset[] frames = ResolveFrames(def);
                if (frames == null || frames.Length == 0)
                    continue;

                int fi = XRayOverlayMatchMath.ComputeAnimFrameIndex(frames.Length, def.fps, now);
                FrameAsset asset = frames[fi] ?? frames[0];
                if (asset?.Tex == null)
                    continue;

                if (def.replaceSlotDefault)
                    replacedDefault = true;

                float scale = XRayOverlayMatchMath.ComputeProgressScale(effProg, def.scaleWithProgress, def.minScale, def.maxScale);
                float alpha = XRayOverlayMatchMath.ComputePulseAlpha(def.tint.a, def.pulseSpeed, def.pulseAmplitude, now);
                GUI.color = new Color(def.tint.r, def.tint.g, def.tint.b, alpha);

                int count = def.repeatForMultiCount ? Mathf.Clamp(multiCount, 1, 6) : 1;
                bool rotate = Mathf.Abs(def.rotationDeg) > 0.1f;
                bool wantsClip = def.clipToChamberMask && clipMask != null && clipMask.IsValid;
                bool anchorToMask = wantsClip && def.anchorToClipMask && clipMask.FullW > 0 && clipMask.FullH > 0;

                float baseCenterU = def.uvX;
                float baseCenterV = def.uvY;
                float effUvW = def.uvW * scale;
                float effUvH = def.uvH * scale;
                if (anchorToMask)
                {
                    float cMinU = clipMask.X0 / (float)clipMask.FullW;
                    float cMaxU = (clipMask.X0 + clipMask.Bw) / (float)clipMask.FullW;
                    float cMinV = 1f - (clipMask.Y0 + clipMask.Bh) / (float)clipMask.FullH;
                    float cMaxV = 1f - clipMask.Y0 / (float)clipMask.FullH;
                    XRayOverlayMatchMath.ComputeClipAnchoredPlacement(
                        cMinU, cMinV, cMaxU, cMaxV, scale, 0f, 0f,
                        out baseCenterU, out baseCenterV, out effUvW, out effUvH);
                }
                float drawW = canvasRect.width * effUvW;
                float drawH = canvasRect.height * effUvH;

                Rect clipGroupRect = default;
                bool usingGuiClip = false;
                if (wantsClip && asset.Pixels == null && clipMask.FullW > 0 && clipMask.FullH > 0)
                {
                    float u0 = clipMask.X0 / (float)clipMask.FullW;
                    float u1 = (clipMask.X0 + clipMask.Bw) / (float)clipMask.FullW;
                    float vTop0 = 1f - (clipMask.Y0 + clipMask.Bh) / (float)clipMask.FullH;
                    float vTop1 = 1f - clipMask.Y0 / (float)clipMask.FullH;
                    clipGroupRect = new Rect(
                        canvasRect.x + canvasRect.width * u0,
                        canvasRect.y + canvasRect.height * vTop0,
                        canvasRect.width * (u1 - u0),
                        canvasRect.height * (vTop1 - vTop0));
                    GUI.BeginClip(clipGroupRect);
                    usingGuiClip = true;
                }

                try
                {
                    for (int n = 0; n < count; n++)
                    {
                        XRayOverlayMatchMath.ComputeMultiInstanceOffset(n, count, def.multiSpreadX, def.multiSpreadY, out float dx, out float dy);
                        float normX = baseCenterU + dx;
                        float normY = baseCenterV + dy;
                        float cx = canvasRect.x + canvasRect.width * normX;
                        float cy = canvasRect.y + canvasRect.height * normY;
                        Rect drawRect = new(cx - drawW * 0.5f, cy - drawH * 0.5f, drawW, drawH);

                        Texture2D drawTex = asset.Tex;
                        if (wantsClip && asset.Pixels != null)
                        {
                            drawTex = GetOrBuildClippedTexture(
                                def, fi, asset, clipMask, normX, normY, effUvW, effUvH, now);
                        }
                        else if (usingGuiClip)
                        {
                            drawRect = new Rect(drawRect.x - clipGroupRect.x, drawRect.y - clipGroupRect.y, drawRect.width, drawRect.height);
                            cx -= clipGroupRect.x;
                            cy -= clipGroupRect.y;
                        }

                        if (rotate)
                        {
                            Vector2 pivot = new(cx, cy);
                            GUI.matrix = prevMatrix
                                * Matrix4x4.Translate(new Vector3(pivot.x, pivot.y, 0f))
                                * Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, def.rotationDeg))
                                * Matrix4x4.Translate(new Vector3(-pivot.x, -pivot.y, 0f));
                            GUI.DrawTexture(drawRect, drawTex);
                            GUI.matrix = prevMatrix;
                        }
                        else
                        {
                            GUI.DrawTexture(drawRect, drawTex);
                        }
                    }
                }
                finally
                {
                    if (usingGuiClip)
                        GUI.EndClip();
                }
            }
        }
        finally
        {
            GUI.matrix = prevMatrix;
            GUI.color = prevColor;
        }
        return replacedDefault;
    }

    static Texture2D GetOrBuildClippedTexture(
        XRayOverlayDef def,
        int frameIdx,
        FrameAsset asset,
        XRayV2CavityIndex mask,
        float normX,
        float normY,
        float normW,
        float normH,
        float now)
    {
        int uvHash = HashCode.Combine(
            Mathf.RoundToInt(normX * 512f),
            Mathf.RoundToInt(normY * 512f),
            Mathf.RoundToInt(normW * 512f),
            Mathf.RoundToInt(normH * 512f));

        int emptyIdx = -1;
        int oldestIdx = 0;
        float oldestTime = float.MaxValue;
        for (int i = 0; i < ClippedCache.Length; i++)
        {
            ClippedCacheEntry e = ClippedCache[i];
            if (e == null)
            {
                if (emptyIdx < 0) emptyIdx = i;
                continue;
            }
            if (ReferenceEquals(e.Def, def) && e.FrameIdx == frameIdx && ReferenceEquals(e.Mask, mask) && e.UvHash == uvHash && e.Tex != null)
            {
                e.LastUsedRealtime = now;
                return e.Tex;
            }
            if (e.LastUsedRealtime < oldestTime)
            {
                oldestTime = e.LastUsedRealtime;
                oldestIdx = i;
            }
        }

        int slotIdx = emptyIdx >= 0 ? emptyIdx : oldestIdx;
        ClippedCacheEntry target = ClippedCache[slotIdx];
        if (target == null)
        {
            target = new ClippedCacheEntry();
            ClippedCache[slotIdx] = target;
        }
        if (target.Tex == null || target.Tex.width != asset.W || target.Tex.height != asset.H)
        {
            if (target.Tex != null) UnityEngine.Object.Destroy(target.Tex);
            target.Tex = new Texture2D(asset.W, asset.H, TextureFormat.RGBA32, mipChain: false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
            };
            target.Scratch = new Color32[asset.W * asset.H];
        }

        XRayV2OpticalBlender.ClipOverlayToMask(asset.Pixels, asset.W, asset.H, normX, normY, normW, normH, mask, target.Scratch);
        target.Tex.SetPixels32(target.Scratch);
        target.Tex.Apply(updateMipmaps: false, makeNoLongerReadable: false);
        target.Def = def;
        target.FrameIdx = frameIdx;
        target.Mask = mask;
        target.UvHash = uvHash;
        target.LastUsedRealtime = now;
        return target.Tex;
    }

    public static void CollectSidebarBadges(
        Pawn pawn,
        bool isMale,
        float progress01,
        bool isEggPregnancy,
        List<(string label, Color color)> outBadges,
        int multiCount = 1)
    {
        if (outBadges == null) return;
        outBadges.Clear();
        if (pawn == null) return;
        EnsureIndex();

        for (int s = 0; s < SidebarSlots.Length; s++)
        {
            if (!_bySlot.TryGetValue(SidebarSlots[s], out var list))
                continue;
            for (int i = 0; i < list.Count; i++)
            {
                XRayOverlayDef def = list[i];
                if (string.IsNullOrEmpty(def.sidebarBadge)) continue;
                if (!Matches(def, pawn, isMale, progress01, isEggPregnancy, multiCount, out _)) continue;
                bool dup = false;
                for (int j = 0; j < outBadges.Count; j++)
                {
                    if (string.Equals(outBadges[j].label, def.sidebarBadge, StringComparison.Ordinal))
                    {
                        dup = true;
                        break;
                    }
                }
                if (!dup)
                {
                    outBadges.Add((def.sidebarBadge, def.sidebarBadgeColor));
                    if (outBadges.Count >= 4) return;
                }
            }
        }
    }

    internal static bool MatchesActiveBuilding(Pawn pawn, List<string> defNames)
    {
        if (pawn == null || defNames == null || defNames.Count == 0)
            return true;

        if (pawn.ParentHolder is Thing holder && holder.def?.defName != null
            && MatchesPatternList(defNames, holder.def.defName))
            return true;

        Building_Bed bed = pawn.CurrentBed();
        if (bed?.def?.defName != null && MatchesPatternList(defNames, bed.def.defName))
            return true;

        var job = pawn.CurJob;
        if (job != null)
        {
            string a = job.targetA.Thing?.def?.defName;
            if (a != null && MatchesPatternList(defNames, a)) return true;
            string b = job.targetB.Thing?.def?.defName;
            if (b != null && MatchesPatternList(defNames, b)) return true;
        }

        if (pawn.Spawned && pawn.Map != null)
        {
            Building ed = pawn.Position.GetEdifice(pawn.Map);
            if (ed?.def?.defName != null && MatchesPatternList(defNames, ed.def.defName))
                return true;
        }
        return false;
    }

    internal static bool MatchesPatternList(IReadOnlyList<string> allowList, string actual)
    {
        if (allowList == null || allowList.Count == 0)
            return true;
        if (string.IsNullOrEmpty(actual))
            return false;
        for (int i = 0; i < allowList.Count; i++)
        {
            string entry = allowList[i];
            if (string.IsNullOrEmpty(entry)) continue;
            if (entry.Length >= 2 && entry[0] == '*' && entry[entry.Length - 1] == '*')
            {
                string sub = entry.Substring(1, entry.Length - 2);
                if (sub.Length > 0 && actual.IndexOf(sub, StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            }
            else if (string.Equals(entry, actual, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }

    static bool Matches(
        XRayOverlayDef def,
        Pawn pawn,
        bool isMale,
        float progress01,
        bool isEggPregnancy,
        int multiCount,
        out float effectiveProgress)
    {
        effectiveProgress = progress01;
        if (!XRayOverlayMatchMath.MatchesSex(def.sexFilter, isMale))
            return false;
        if (def.onlyEggPregnancy && !isEggPregnancy)
            return false;
        if (def.excludeEggPregnancy && isEggPregnancy)
            return false;
        if (!XRayOverlayMatchMath.MatchesMultiCount(multiCount, def.minMultiCount, def.maxMultiCount))
            return false;

        if (!XRayOverlayMatchMath.MatchesStringList(def.raceDefNames, pawn.def?.defName))
            return false;

        if (def.buildingDefNames is { Count: > 0 } && !MatchesActiveBuilding(pawn, def.buildingDefNames))
            return false;

        if (def.xenotypeDefNames is { Count: > 0 })
        {
            string xenoName = ModsConfig.BiotechActive ? pawn.genes?.Xenotype?.defName : null;
            if (!XRayOverlayMatchMath.MatchesStringList(def.xenotypeDefNames, xenoName))
                return false;
        }

        if (def.requiredHediffDefNames is { Count: > 0 })
        {
            var hediffs = pawn.health?.hediffSet?.hediffs;
            if (hediffs == null) return false;
            bool found = false;
            float matchedSev = 0f;
            for (int i = 0; i < hediffs.Count; i++)
            {
                Hediff h = hediffs[i];
                if (h?.def?.defName == null) continue;
                if (MatchesPatternList(def.requiredHediffDefNames, h.def.defName))
                {
                    found = true;
                    if (h.Severity > matchedSev) matchedSev = h.Severity;
                }
            }
            if (!found) return false;
            if (effectiveProgress <= 0f) effectiveProgress = matchedSev;
        }

        if (def.requiredGeneDefNames is { Count: > 0 })
        {
            if (!ModsConfig.BiotechActive || pawn.genes == null)
                return false;
            var genes = pawn.genes.GenesListForReading;
            if (genes == null) return false;
            bool found = false;
            for (int i = 0; i < genes.Count; i++)
            {
                Gene g = genes[i];
                if (g?.def?.defName == null) continue;
                if (XRayOverlayMatchMath.MatchesStringList(def.requiredGeneDefNames, g.def.defName))
                {
                    found = true;
                    break;
                }
            }
            if (!found) return false;
        }

        return XRayOverlayMatchMath.MatchesProgress(effectiveProgress, def.minProgress, def.maxProgress);
    }

    static FrameAsset[] ResolveFrames(XRayOverlayDef def)
    {
        if (def == null) return null;
        if (FrameCache.TryGetValue(def, out FrameAsset[] cached)) return cached;
        if (MissingTex.Contains(def)) return null;

        int fc = Mathf.Max(1, def.frameCount);
        FrameAsset[] loaded = null;

        if (!string.IsNullOrEmpty(def.assetRelPath))
        {
            if (fc > 1)
            {
                var list = new List<FrameAsset>(fc);
                for (int i = 0; i < fc; i++)
                {
                    string rel = FormatFrameRelPath(def.assetRelPath, i);
                    FrameAsset fa = TryLoadLosslessAsset(def, rel, keepPixels: def.clipToChamberMask);
                    if (fa == null) break;
                    list.Add(fa);
                }
                if (list.Count > 0)
                    loaded = list.ToArray();
            }
            if (loaded == null)
            {
                FrameAsset single = TryLoadLosslessAsset(def, def.assetRelPath, keepPixels: def.clipToChamberMask);
                if (single != null)
                    loaded = new[] { single };
            }
        }

        if (loaded == null && !string.IsNullOrEmpty(def.texPath))
        {
            if (fc > 1)
            {
                var list = new List<FrameAsset>(fc);
                for (int i = 0; i < fc; i++)
                {
                    string tp = def.texPath.Contains("{0}", StringComparison.Ordinal)
                        ? string.Format(def.texPath, i)
                        : $"{def.texPath}_{i:00}";
                    Texture2D t = ContentFinder<Texture2D>.Get(tp, reportFailure: false);
                    if (t == null) break;
                    list.Add(new FrameAsset { Tex = t, W = t.width, H = t.height, Owned = false });
                }
                if (list.Count > 0)
                    loaded = list.ToArray();
            }
            if (loaded == null)
            {
                Texture2D single = ContentFinder<Texture2D>.Get(def.texPath, reportFailure: false);
                if (single != null)
                    loaded = new[] { new FrameAsset { Tex = single, W = single.width, H = single.height, Owned = false } };
            }
        }

        if (loaded != null)
            FrameCache[def] = loaded;
        else
            MissingTex.Add(def);
        return loaded;
    }

    static string FormatFrameRelPath(string baseRel, int frameIdx)
    {
        if (baseRel.Contains("{0}", StringComparison.Ordinal))
            return string.Format(baseRel, frameIdx);
        int dot = baseRel.LastIndexOf('.');
        if (dot <= 0)
            return $"{baseRel}_{frameIdx:00}";
        return $"{baseRel.Substring(0, dot)}_{frameIdx:00}{baseRel.Substring(dot)}";
    }

    static FrameAsset TryLoadLosslessAsset(XRayOverlayDef def, string relPath, bool keepPixels)
    {
        try
        {
            string rel = relPath.Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar);
            string modRoot = def.modContentPack?.RootDir;
            string fullPath = !string.IsNullOrEmpty(modRoot) ? Path.Combine(modRoot, "Assets", rel) : null;
            if (string.IsNullOrEmpty(fullPath) || !File.Exists(fullPath))
            {
                string milkRoot = LoadedModManager.GetMod<MilkCumMod>()?.Content?.RootDir;
                if (!string.IsNullOrEmpty(milkRoot))
                    fullPath = Path.Combine(milkRoot, "Assets", rel);
            }
            if (string.IsNullOrEmpty(fullPath) || !File.Exists(fullPath))
                return null;

            byte[] bytes = File.ReadAllBytes(fullPath);
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: false)
            {
                hideFlags = HideFlags.HideAndDontSave,
            };
            if (!ImageConversion.LoadImage(tex, bytes, markNonReadable: !keepPixels))
            {
                UnityEngine.Object.Destroy(tex);
                return null;
            }
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            Color32[] px = keepPixels ? tex.GetPixels32() : null;
            return new FrameAsset { Tex = tex, Pixels = px, W = tex.width, H = tex.height, Owned = true };
        }
        catch (Exception ex)
        {
            Log.WarningOnce($"[MilkCum] XRayOverlayDef asset load failed ({def.defName}): {ex.Message}", def.defName.GetHashCode());
            return null;
        }
    }
}
