using System;
using System.Collections.Generic;
using System.IO;
using MilkCum.Core;
using MilkCum.Milk.Data;
using MilkCum.Milk.Defs;
using UnityEngine;
using Verse;

namespace MilkCum.UI;

/// <summary>
/// <see cref="XRayOverlayDef"/> 缓存索引与零 GC 热路径渲染器。
/// 支持 Textures/ (ContentFinder) 与 Assets/ 无损 PNG 双源加载，匹配条件按种族/异种/Hediff/基因/进度实时裁决。
/// </summary>
internal static class XRayOverlayRegistry
{
    static Dictionary<XRayOverlaySlot, List<XRayOverlayDef>> _bySlot;
    static readonly Dictionary<XRayOverlayDef, Texture2D> TexCache = new();
    static readonly HashSet<XRayOverlayDef> MissingTex = new();
    static readonly XRayOverlaySlot[] SidebarSlots =
    {
        XRayOverlaySlot.WombFetus,
        XRayOverlaySlot.WombDevice,
        XRayOverlaySlot.WombOvum,
        XRayOverlaySlot.WombParasite,
        XRayOverlaySlot.BladderDevice,
        XRayOverlaySlot.RectumDevice,
    };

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
                    a.priority);
                int sb = XRayOverlayMatchMath.ComputeSpecificityScore(
                    b.raceDefNames is { Count: > 0 },
                    b.xenotypeDefNames is { Count: > 0 },
                    b.requiredHediffDefNames is { Count: > 0 },
                    b.requiredGeneDefNames is { Count: > 0 },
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
        bool isEggPregnancy)
    {
        return TryResolveSlotTexture(pawn, slot, isMale, progress01, isEggPregnancy, out XRayOverlayDef def) != null
            && def.replaceSlotDefault;
    }

    public static Texture2D TryResolveSlotTexture(
        Pawn pawn,
        XRayOverlaySlot slot,
        bool isMale,
        float progress01,
        bool isEggPregnancy,
        out XRayOverlayDef matchedDef)
    {
        matchedDef = null;
        if (pawn == null) return null;
        EnsureIndex();
        if (!_bySlot.TryGetValue(slot, out var list) || list.Count == 0)
            return null;
        for (int i = list.Count - 1; i >= 0; i--)
        {
            XRayOverlayDef def = list[i];
            if (!def.replaceSlotDefault) continue;
            if (!Matches(def, pawn, isMale, progress01, isEggPregnancy, out _)) continue;
            Texture2D tex = ResolveTexture(def);
            if (tex != null)
            {
                matchedDef = def;
                return tex;
            }
        }
        return null;
    }

    static bool HasAnyHediff(Pawn pawn, List<string> defNames, out float maxSeverity)
    {
        maxSeverity = 0f;
        var hediffs = pawn?.health?.hediffSet?.hediffs;
        if (hediffs == null) return false;
        bool found = false;
        for (int i = 0; i < hediffs.Count; i++)
        {
            Hediff h = hediffs[i];
            if (h?.def?.defName == null) continue;
            if (XRayOverlayMatchMath.MatchesStringList(defNames, h.def.defName))
            {
                found = true;
                if (h.Severity > maxSeverity) maxSeverity = h.Severity;
            }
        }
        return found;
    }

    static bool HasAnyGene(Pawn pawn, List<string> defNames)
    {
        if (!ModsConfig.BiotechActive || pawn?.genes == null) return false;
        var genes = pawn.genes.GenesListForReading;
        if (genes == null) return false;
        for (int i = 0; i < genes.Count; i++)
        {
            Gene g = genes[i];
            if (g?.def?.defName == null) continue;
            if (XRayOverlayMatchMath.MatchesStringList(defNames, g.def.defName))
                return true;
        }
        return false;
    }

    /// <summary>绘制槽位所有匹配的自定义图层；若任一已绘制图层设置了 replaceSlotDefault 则返回 true。</summary>
    public static bool DrawSlotOverlays(
        Rect canvasRect,
        Pawn pawn,
        XRayOverlaySlot slot,
        bool isMale,
        float progress01,
        bool isEggPregnancy,
        int multiCount = 1)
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
                if (!Matches(def, pawn, isMale, progress01, isEggPregnancy, out float effProg))
                    continue;
                Texture2D tex = ResolveTexture(def);
                if (tex == null)
                    continue;

                if (def.replaceSlotDefault)
                    replacedDefault = true;

                float scale = XRayOverlayMatchMath.ComputeProgressScale(effProg, def.scaleWithProgress, def.minScale, def.maxScale);
                float alpha = XRayOverlayMatchMath.ComputePulseAlpha(def.tint.a, def.pulseSpeed, def.pulseAmplitude, now);
                GUI.color = new Color(def.tint.r, def.tint.g, def.tint.b, alpha);

                int count = def.repeatForMultiCount ? Mathf.Clamp(multiCount, 1, 6) : 1;
                float drawW = canvasRect.width * def.uvW * scale;
                float drawH = canvasRect.height * def.uvH * scale;
                bool rotate = Mathf.Abs(def.rotationDeg) > 0.1f;

                for (int n = 0; n < count; n++)
                {
                    XRayOverlayMatchMath.ComputeMultiInstanceOffset(n, count, def.multiSpreadX, def.multiSpreadY, out float dx, out float dy);
                    float cx = canvasRect.x + canvasRect.width * (def.uvX + dx);
                    float cy = canvasRect.y + canvasRect.height * (def.uvY + dy);
                    Rect drawRect = new(cx - drawW * 0.5f, cy - drawH * 0.5f, drawW, drawH);

                    if (rotate)
                    {
                        Vector2 pivot = new(cx, cy);
                        GUI.matrix = prevMatrix
                            * Matrix4x4.Translate(new Vector3(pivot.x, pivot.y, 0f))
                            * Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, def.rotationDeg))
                            * Matrix4x4.Translate(new Vector3(-pivot.x, -pivot.y, 0f));
                        GUI.DrawTexture(drawRect, tex);
                        GUI.matrix = prevMatrix;
                    }
                    else
                    {
                        GUI.DrawTexture(drawRect, tex);
                    }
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

    public static void CollectSidebarBadges(
        Pawn pawn,
        bool isMale,
        float progress01,
        bool isEggPregnancy,
        List<(string label, Color color)> outBadges)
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
                if (!Matches(def, pawn, isMale, progress01, isEggPregnancy, out _)) continue;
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

    static bool Matches(
        XRayOverlayDef def,
        Pawn pawn,
        bool isMale,
        float progress01,
        bool isEggPregnancy,
        out float effectiveProgress)
    {
        effectiveProgress = progress01;
        if (!XRayOverlayMatchMath.MatchesSex(def.sexFilter, isMale))
            return false;
        if (def.onlyEggPregnancy && !isEggPregnancy)
            return false;
        if (def.excludeEggPregnancy && isEggPregnancy)
            return false;

        if (!XRayOverlayMatchMath.MatchesStringList(def.raceDefNames, pawn.def?.defName))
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
                if (XRayOverlayMatchMath.MatchesStringList(def.requiredHediffDefNames, h.def.defName))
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

    static Texture2D ResolveTexture(XRayOverlayDef def)
    {
        if (def == null) return null;
        if (TexCache.TryGetValue(def, out Texture2D cached)) return cached;
        if (MissingTex.Contains(def)) return null;

        Texture2D tex = null;
        if (!string.IsNullOrEmpty(def.assetRelPath))
        {
            tex = TryLoadLosslessAsset(def);
        }
        if (tex == null && !string.IsNullOrEmpty(def.texPath))
        {
            tex = ContentFinder<Texture2D>.Get(def.texPath, reportFailure: false);
        }

        if (tex != null)
            TexCache[def] = tex;
        else
            MissingTex.Add(def);
        return tex;
    }

    static Texture2D TryLoadLosslessAsset(XRayOverlayDef def)
    {
        try
        {
            string rel = def.assetRelPath.Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar);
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
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: false);
            if (!ImageConversion.LoadImage(tex, bytes, markNonReadable: true))
            {
                UnityEngine.Object.Destroy(tex);
                return null;
            }
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            return tex;
        }
        catch (Exception ex)
        {
            Log.WarningOnce($"[MilkCum] XRayOverlayDef asset load failed ({def.defName}): {ex.Message}", def.defName.GetHashCode());
            return null;
        }
    }
}
