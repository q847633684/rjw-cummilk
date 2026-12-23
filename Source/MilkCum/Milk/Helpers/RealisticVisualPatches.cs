using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using MilkCum.Milk.HarmonyPatches;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.Helpers;

/// <summary>写实画面：湿衣染色、泵瓶液位、垫/内裤吸饱色、喷乳 Fleck。</summary>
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
        if (!wearer.IsAdult()) return;

        if (PortablePumpTransparentShaderPatch.IsPortablePump(apparel.def))
        {
            int level = PortablePumpVisualHelper.BottleFillLevel(apparel);
            string path = PortablePumpVisualHelper.ResolvePumpGraphicPath(apparel, rec.graphic.path, level);
            if (!path.NullOrEmpty() && path != rec.graphic.path)
            {
                var g = GraphicDatabase.Get(rec.graphic.GetType(), path, rec.graphic.Shader,
                    rec.graphic.drawSize, rec.graphic.color, rec.graphic.colorTwo);
                g = PortablePumpTransparentShaderPatch.ToTransparent(g);
                rec = new ApparelGraphicRecord(g, apparel);
            }
            return;
        }

        if (apparel.def == MilkCumDefOf.MilkCum_NursingPad || apparel.def == MilkCumDefOf.MilkCum_AbsorbentUnderwear)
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

        if (MilkCumNippleJewelryHelper.IsMilkCumNippleJewelry(apparel.def))
        {
            rec = new ApparelGraphicRecord(
                PortablePumpTransparentShaderPatch.ToTransparent(rec.graphic),
                apparel);
            return;
        }

        TryTintTorsoWet(apparel, wearer, ref rec);
    }

    static void TryTintTorsoWet(Apparel apparel, Pawn wearer, ref ApparelGraphicRecord rec)
    {
        if (!RealisticOverflowWetHelper.IsTorsoOverflowApparel(apparel)) return;
        // 无 SAR 时躯干外衣仅一张贴图，整件 damp 会盖掉胸前按左右湿度叠的洇湿。
        if (!PortablePumpTransparentShaderPatch.HasSizedApparel) return;
        var milk = wearer.CompMilkCumMilkable();
        RealisticOverflowWetHelper.GetDisplayWet(milk, out float wetL, out float wetR);
        float wet = RealisticOverflowWetHelper.TorsoUniformWet01(wetL, wetR);
        if (wet < 0.08f) return;
        Color damp = RealisticOverflowWetHelper.DampenApparelColor(apparel.DrawColor, wet);
        rec = new ApparelGraphicRecord(rec.graphic.GetColoredVersion(rec.graphic.Shader, damp, rec.graphic.colorTwo), apparel);
    }
}

public static class PortablePumpVisualHelper
{
    public static int BottleFillLevel(Apparel pump)
    {
        var comp = pump?.TryGetComp<Comp_PortableBreastPump>();
        if (comp == null) return 0;
        float max = 0f;
        max = comp.MaxSideStoredUnits();
        return Mathf.Clamp(Mathf.FloorToInt(max * 6f + 0.01f), 0, 6);
    }

    public static string ResolvePumpGraphicPath(Apparel apparel, string currentPath, int level)
    {
        if (currentPath.NullOrEmpty()) return currentPath;
        Pawn p = apparel.Wearer;
        string body = p?.story?.bodyType?.defName ?? "Thin";
        if (body == "Hulk" || body == "Fat" || body == "Female" || body == "Male" || body == "Thin") { }
        else body = "Thin";
        string root = "Things/Pawn/Humanlike/Apparel/PortableBreastPump/PortableBreastPump";
        string candidate = $"{root}_{body}_{level}";
        if (ContentFinder<Texture2D>.Get($"{candidate}_south", reportFailure: false) != null)
            return candidate;
        if (level > 0 && ContentFinder<Texture2D>.Get($"{root}_{body}_south", reportFailure: false) != null)
            return $"{root}_{body}";
        return currentPath;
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
        if (pawn?.Map == null || !pawn.Spawned || !pawn.IsAdult()) return;
        if (pawn.Dead || !pawn.RaceProps.Humanlike) return;
        if (!PawnRenderPoseVisualHelper.ShouldDrawChestOverlay(pawn)) return;
        PawnRenderPoseVisualHelper.SyncApparelForRenderPass(pawn);

        var milk = pawn.CompMilkCumMilkable();
        if (milk != null && RealisticOverflowWetHelper.MaxWet01(milk) >= 0.08f
            && TorsoOuterApparelWetHelper.HasVisibleTorsoLayer(pawn))
        {
            float wetAlt = AltitudeLayer.Pawn.AltitudeFor() + 0.028f;
            BreastWetVisualHelper.DrawChestWetLayers(pawn, milk, wetAlt);
        }

        PortablePumpCupOverlayHelper.Draw(pawn, AltitudeLayer.Pawn.AltitudeFor() + 0.032f);

        if (MilkCumDefOf.MilkCum_BodyFluidFacade == null) return;
        var h = pawn.health?.hediffSet?.GetFirstHediffOfDef(MilkCumDefOf.MilkCum_BodyFluidFacade);
        var comp = h?.TryGetComp<HediffComp_MilkCumBodyFluid>();
        if (comp == null) return;
        var levels = comp.Levels;
        if (levels.Max01 < 0.06f) return;
        float flash = BodyFluidVisualHelper.ActivityFlash01(pawn);
        float fluidAlt = AltitudeLayer.Pawn.AltitudeFor() + 0.025f;
        MilkCumMapVisualHelper.DrawBodyFluidRemind(pawn, levels, flash, fluidAlt);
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
        if (!wearer.IsAdult()) return;
        if (PortablePumpTransparentShaderPatch.IsPortablePump(apparel.def)) return;
        if (!RealisticOverflowWetHelper.IsTorsoOverflowApparel(apparel)) return;
        var milk = wearer.CompMilkCumMilkable();
        RealisticOverflowWetHelper.GetDisplayWet(milk, out float wetL, out float wetR);
        BreastWetVisualHelper.ApplySleepSideWetBias(wearer, ref wetL, ref wetR);
        string partName = _renderPartName.GetValue(__instance) as string;
        float wet = RealisticOverflowWetHelper.Wet01ForSizedRenderPart(wetL, wetR, partName);
        if (apparel.def == MilkCumDefOf.MilkCum_NursingPad)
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
