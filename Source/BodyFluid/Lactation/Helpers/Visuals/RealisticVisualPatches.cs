using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using BodyFluid.Core;
using BodyFluid.RJW;
using RimWorld;
using rjw;
using UnityEngine;
using Verse;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

/// <summary>写实画面：湿衣染色、泵按器官尺寸档挑图、垫/内裤吸饱色、喷乳 Fleck。</summary>
public static class Patch_ApparelGraphic_RealisticVisuals
{
    static readonly object WetTexCacheLock = new();
    static readonly Dictionary<string, bool> WetTexExistsCache = new();

    static bool HasWetTex(string wetPath)
    {
        lock (WetTexCacheLock)
        {
            if (WetTexExistsCache.TryGetValue(wetPath, out bool cached))
                return cached;
        }
        bool exists = ContentFinder<Texture2D>.Get(wetPath + "_south", reportFailure: false) != null;
        lock (WetTexCacheLock)
        {
            WetTexExistsCache[wetPath] = exists;
        }
        return exists;
    }

    public static void ApplyPostfix(Apparel apparel, ref ApparelGraphicRecord rec, ref bool __result)
    {
        if (!__result || apparel?.Wearer == null || rec.graphic == null) return;
        Pawn wearer = apparel.Wearer;
        if (Patch_PortablePumpTransparentShader.IsPortablePump(apparel.def))
        {
            int level = PortablePumpVisualHelper.OrganSizeTier(apparel);
            string path = PortablePumpVisualHelper.ResolvePumpGraphicPath(apparel, rec.graphic.path, level);
            if (!path.NullOrEmpty() && path != rec.graphic.path)
            {
                var g = GraphicDatabase.Get(rec.graphic.GetType(), path, rec.graphic.Shader,
                    rec.graphic.drawSize, rec.graphic.color, rec.graphic.colorTwo);
                g = Patch_PortablePumpTransparentShader.ToTransparent(g);
                rec = new ApparelGraphicRecord(g, apparel);
            }
            return;
        }

        if (apparel.def == BodyFluidDefOf.BodyFluid_NursingPad || apparel.def == BodyFluidDefOf.BodyFluid_AbsorbentUnderwear)
        {
            var absorb = apparel.TryGetComp<Comp_ApparelFluidAbsorb>();
            if (absorb != null && absorb.FillRatio > 0.05f)
            {
                float tL = Mathf.Clamp01((absorb.FillRatioLeft - 0.05f) / 0.95f);
                float tR = Mathf.Clamp01((absorb.FillRatioRight - 0.05f) / 0.95f);
                float t = Mathf.Max(tL, tR);
                float bulgeAsym = 1f + Mathf.Max(tL, tR) * 0.06f + Mathf.Abs(tL - tR) * 0.08f;
                string wetPath = rec.graphic.path.Replace("_Dry", "_Wet");
                if (wetPath != rec.graphic.path && HasWetTex(wetPath))
                {
                    var g = GraphicDatabase.Get(rec.graphic.GetType(), wetPath, rec.graphic.Shader,
                        rec.graphic.drawSize * bulgeAsym, rec.graphic.color, rec.graphic.colorTwo);
                    Color c = Color.Lerp(rec.graphic.color, new Color(0.42f, 0.4f, 0.48f), Mathf.Max(tL, tR) * 0.35f + tL * 0.15f + tR * 0.15f);
                    g = g.GetColoredVersion(g.Shader, c, g.colorTwo);
                    rec = new ApparelGraphicRecord(g, apparel);
                }
                else
                {
                    Color c = Color.Lerp(new Color(0.96f, 0.95f, 0.94f), new Color(0.42f, 0.4f, 0.48f), t);
                    if (tL > tR + 0.08f) c = Color.Lerp(c, new Color(0.34f, 0.36f, 0.46f), (tL - tR) * 0.5f);
                    else if (tR > tL + 0.08f) c = Color.Lerp(c, new Color(0.34f, 0.36f, 0.46f), (tR - tL) * 0.5f);
                    float bulge = 1f + t * 0.1f + Mathf.Abs(tL - tR) * 0.12f;
                    var g = rec.graphic.GetColoredVersion(rec.graphic.Shader, c, rec.graphic.colorTwo);
                    if (bulge > 1.02f)
                        g = GraphicDatabase.Get(g.GetType(), g.path, g.Shader, g.drawSize * bulge, g.color, g.colorTwo);
                    rec = new ApparelGraphicRecord(g, apparel);
                }
            }
            return;
        }

        if (BodyFluidNippleJewelryHelper.IsBodyFluidNippleJewelry(apparel.def))
        {
            rec = new ApparelGraphicRecord(
                Patch_PortablePumpTransparentShader.ToTransparent(rec.graphic),
                apparel);
            return;
        }

        TryTintTorsoWet(apparel, wearer, ref rec);
    }

    static void TryTintTorsoWet(Apparel apparel, Pawn wearer, ref ApparelGraphicRecord rec)
    {
        if (!RealisticOverflowWetHelper.IsTorsoOverflowApparel(apparel)) return;
        // 无 SAR 时躯干外衣仅一张贴图，整件 damp 会盖掉胸前按左右湿度叠的洇湿。
        if (!Patch_PortablePumpTransparentShader.HasSizedApparel) return;
        var milk = wearer.Comp_BodyFluidMilkable();
        RealisticOverflowWetHelper.GetDisplayWet(milk, out float wetL, out float wetR);
        float wet = RealisticOverflowWetHelper.TorsoUniformWet01(wetL, wetR);
        if (wet < 0.08f) return;
        Color damp = RealisticOverflowWetHelper.DampenApparelColor(apparel.DrawColor, wet);
        rec = new ApparelGraphicRecord(rec.graphic.GetColoredVersion(rec.graphic.Shader, damp, rec.graphic.colorTwo), apparel);
    }
}

public static class PortablePumpVisualHelper
{
    // 与 Sized Apparel 的 minBreastSizeIntervals / minCommonSizeIntervals 同口径，无 SAR 时尺寸档才能对上。
    static readonly float[] BreastSizeIntervals =
    {
        0.01f, 0.02f, 0.2f, 0.4f, 0.6f, 0.8f, 1.0f, 1.2f, 1.4f, 1.6f, 1.8f, 2.0f
    };

    static readonly float[] PrivatePartSizeIntervals =
    {
        0.01f, 0.2f, 0.4f, 0.6f, 0.8f, 1.01f
    };

    public static int OrganSizeTier(Apparel pump)
    {
        Pawn wearer = pump?.Wearer;
        if (wearer == null || pump.def == null) return 3;
        if (pump.def == BodyFluidDefOf.BodyFluid_PortableBreastPump)
            return BreastSizeTier(wearer);
        if (pump.def == BodyFluidDefOf.BodyFluid_PortableCumPump)
            return PrivatePartSizeTier(wearer, GenitalFamily.Penis, 5);
        if (pump.def == BodyFluidDefOf.BodyFluid_PortableVaginaPump)
            return PrivatePartSizeTier(wearer, GenitalFamily.Vagina, 5);
        return 3;
    }

    public static string ResolvePumpGraphicPath(Apparel apparel, string currentPath, int level)
    {
        if (currentPath.NullOrEmpty() || apparel?.def == null) return currentPath;
        Pawn p = apparel.Wearer;
        string body = p?.story?.bodyType?.defName ?? "Thin";
        if (body == "Hulk" || body == "Fat" || body == "Female" || body == "Male" || body == "Thin") { }
        else body = "Thin";
        string root = PumpWornRoot(apparel.def);
        if (root.NullOrEmpty()) return currentPath;
        string candidate = $"{root}_{body}_{level}";
        if (ContentFinder<Texture2D>.Get($"{candidate}_south", reportFailure: false) != null)
            return candidate;
        if (ContentFinder<Texture2D>.Get($"{root}_{body}_south", reportFailure: false) != null)
            return $"{root}_{body}";
        return currentPath;
    }

    static string PumpWornRoot(ThingDef def)
    {
        if (def == BodyFluidDefOf.BodyFluid_PortableBreastPump)
            return "Things/Pawn/Humanlike/Apparel/PortableBreastPump/PortableBreastPump";
        if (def == BodyFluidDefOf.BodyFluid_PortableCumPump)
            return "Things/Pawn/Humanlike/Apparel/PortableCumPump/PortableCumPump";
        if (def == BodyFluidDefOf.BodyFluid_PortableVaginaPump)
            return "Things/Pawn/Humanlike/Apparel/PortableVaginaPump/PortableVaginaPump";
        return null;
    }

    static int BreastSizeTier(Pawn wearer)
    {
        if (wearer == null || !wearer.HasAnyIntactBreast()) return 0;
        // 穿戴图跟 SAR 一样读当前 Severity，涨乳 ForceSize 时罩子才会跟着变档。
        float sev = -1f;
        try
        {
            var breasts = wearer.GetBreastsCached();
            if (breasts != null)
            {
                for (int i = 0; i < breasts.Count; i++)
                {
                    Hediff h = breasts[i];
                    if (h == null) continue;
                    float current = Mathf.Max(0f, h.Severity);
                    if (current > sev) sev = current;
                }
            }
        }
        catch
        {
            // RJW 乳房列表不可用时退回平均档。
        }
        if (sev < 0f) sev = 0.4f;
        return Mathf.Clamp(ConvertSeverityToIndex(BreastSizeIntervals, sev), 0, 6);
    }

    static int PrivatePartSizeTier(Pawn wearer, GenitalFamily family, int maxTier)
    {
        Hediff part = RJWSexPartExtensions.FindPrimaryPart(wearer, family);
        float sev = part != null ? Mathf.Max(0f, part.Severity) : 0.6f;
        return Mathf.Clamp(ConvertSeverityToIndex(PrivatePartSizeIntervals, sev), 0, maxTier);
    }

    static int ConvertSeverityToIndex(float[] intervals, float severity)
    {
        if (severity < 0f) return 0;
        for (int index = 0; index < intervals.Length; index++)
        {
            if (severity < intervals[index])
                return Mathf.Max(index - 1, 0);
        }
        return intervals.Length - 1;
    }
}

public static class MilkingSprayVisualHelper
{
    public static void Burst(Pawn pawn, float drained)
    {
        if (pawn?.Map == null || drained <= 0f) return;
        BodyFluidVisualHelper.PulseActivity(pawn, milk: Mathf.Clamp(drained * 0.2f, 0.15f, 0.4f));
    }
}


/// <summary>溢奶湿衣叠层 + 体表挂液（同一 RenderPawnAt 后缀）。</summary>
[HarmonyPatch]
public static class Patch_PawnRenderer_RealisticOverlays
{
    static MethodBase _target;
    static AccessTools.FieldRef<PawnRenderer, Pawn> _pawnField;

    public static bool Prepare()
    {
        _target = AccessTools.Method(typeof(PawnRenderer), "RenderPawnAt");
        if (_target == null) return false;
        _pawnField = AccessTools.FieldRefAccess<PawnRenderer, Pawn>("pawn");
        return true;
    }

    public static MethodBase TargetMethod() => _target;

    public static void Postfix(PawnRenderer __instance)
    {
        Pawn pawn = _pawnField(__instance);
        if (pawn?.Map == null || !pawn.Spawned) return;
        if (pawn.Dead || !pawn.RaceProps.Humanlike) return;
        if (!PawnRenderPoseVisualHelper.ShouldDrawChestOverlay(pawn)) return;
        PawnRenderPoseVisualHelper.SyncApparelForRenderPass(pawn);

        var milk = pawn.Comp_BodyFluidMilkable();
        if (milk != null && RealisticOverflowWetHelper.MaxWet01(milk) >= 0.08f
            && TorsoOuterApparelWetHelper.HasVisibleTorsoLayer(pawn))
        {
            float wetAlt = AltitudeLayer.Pawn.AltitudeFor() + 0.028f;
            BreastWetVisualHelper.DrawChestWetLayers(pawn, milk, wetAlt);
        }

        PortablePumpCupOverlayHelper.Draw(pawn, AltitudeLayer.Pawn.AltitudeFor() + 0.032f);

        if (BodyFluidDefOf.BodyFluid_BodyFluidFacade == null) return;
        var h = pawn.health?.hediffSet?.GetFirstHediffOfDef(BodyFluidDefOf.BodyFluid_BodyFluidFacade);
        var comp = h?.TryGetComp<HediffComp_BodyFluidFacade>();
        if (comp == null) return;
        var levels = comp.Levels;
        if (levels.Max01 < 0.06f) return;
        float flash = BodyFluidVisualHelper.ActivityFlash01(pawn);
        float fluidAlt = AltitudeLayer.Pawn.AltitudeFor() + 0.025f;
        BodyFluidMapVisualHelper.DrawBodyFluidRemind(pawn, levels, flash, fluidAlt);
    }
}

internal static class TorsoOuterApparelWetHelper
{
    public static bool HasVisibleTorsoLayer(Pawn pawn)
    {
        var worn = pawn?.apparel?.WornApparel;
        if (worn == null) return false;
        for (int i = 0; i < worn.Count; i++)
        {
            var apparel = worn[i];
            var groups = apparel.def?.apparel?.bodyPartGroups;
            if (groups == null || !groups.Contains(BodyPartGroupDefOf.Torso)) continue;
            var layers = apparel.def.apparel.layers;
            if (layers == null) continue;
            for (int j = 0; j < layers.Count; j++)
            {
                var layer = layers[j];
                if (layer == ApparelLayerDefOf.OnSkin || layer == ApparelLayerDefOf.Middle || layer == ApparelLayerDefOf.Shell)
                    return true;
            }
        }
        return false;
    }
}

/// <summary>软桥：SAR 分部位躯干/胸衣贴图按双池左右湿度分别染色。</summary>
[HarmonyPatch]
public static class Patch_SizedApparel_TorsoOverflowWet
{
    static MethodBase _target;
    static FieldInfo _renderPartName;

    public static bool Prepare()
    {
        Type nodeType = AccessTools.TypeByName("SizedApparel.SizedApparelApparelRenderNode");
        _target = nodeType != null ? AccessTools.Method(nodeType, "TryGetGraphicApparel") : null;
        _renderPartName = nodeType != null ? AccessTools.Field(nodeType, "renderPartName") : null;
        return _target != null && _renderPartName != null;
    }

    public static MethodBase TargetMethod() => _target;

    public static void Postfix(object __instance, ref ApparelGraphicRecord __result)
    {
        Apparel apparel = __result.sourceApparel;
        if (apparel?.Wearer == null || __result.graphic == null) return;
        Pawn wearer = apparel.Wearer;
        if (Patch_PortablePumpTransparentShader.IsPortablePump(apparel.def)) return;
        if (!RealisticOverflowWetHelper.IsTorsoOverflowApparel(apparel)) return;
        var milk = wearer.Comp_BodyFluidMilkable();
        RealisticOverflowWetHelper.GetDisplayWet(milk, out float wetL, out float wetR);
        BreastWetVisualHelper.ApplySleepSideWetBias(wearer, ref wetL, ref wetR);
        string partName = _renderPartName.GetValue(__instance) as string;
        float wet = RealisticOverflowWetHelper.Wet01ForSizedRenderPart(wetL, wetR, partName);
        if (apparel.def == BodyFluidDefOf.BodyFluid_NursingPad)
        {
            var absorb = apparel.TryGetComp<Comp_ApparelFluidAbsorb>();
            if (absorb != null)
            {
                if (RealisticOverflowWetHelper.IsLeftBreastRenderPart(partName))
                    wet = Mathf.Max(wet, absorb.FillRatioLeft);
                else if (RealisticOverflowWetHelper.IsRightBreastRenderPart(partName))
                    wet = Mathf.Max(wet, absorb.FillRatioRight);
            }
        }
        if (wet < 0.08f) return;
        Color damp = RealisticOverflowWetHelper.DampenApparelColor(apparel.DrawColor, wet);
        var g = __result.graphic.GetColoredVersion(__result.graphic.Shader, damp, __result.graphic.colorTwo);
        __result = new ApparelGraphicRecord(g, apparel);
    }
}
