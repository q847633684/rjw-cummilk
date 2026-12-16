using System;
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
[HarmonyPatch(typeof(ApparelGraphicRecordGetter), nameof(ApparelGraphicRecordGetter.TryGetGraphicApparel))]
public static class Patch_ApparelGraphic_RealisticVisuals
{
    public static void Postfix(Apparel apparel, ref ApparelGraphicRecord rec, ref bool __result)
    {
        if (!__result || apparel?.Wearer == null || rec.graphic == null) return;
        Pawn wearer = apparel.Wearer;
        if (!wearer.IsAdult()) return;

        if (PortablePumpTransparentShaderPatch.IsPortablePump(apparel.def))
        {
            int level = PortablePumpVisualHelper.BottleFillLevel(apparel);
            string path = PortablePumpVisualHelper.ResolvePumpGraphicPath(apparel, rec.graphic.path, level);
            if (!path.NullOrEmpty())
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
                string wetPath = rec.graphic.path.Replace("_Dry", "_Wet");
                if (wetPath != rec.graphic.path
                    && ContentFinder<Texture2D>.Get(wetPath + "_south", reportFailure: false) != null)
                {
                    float t = Mathf.Clamp01((absorb.FillRatio - 0.05f) / 0.95f);
                    float bulge = 1f + t * 0.06f;
                    var g = GraphicDatabase.Get(rec.graphic.GetType(), wetPath, rec.graphic.Shader,
                        rec.graphic.drawSize * bulge, rec.graphic.color, rec.graphic.colorTwo);
                    rec = new ApparelGraphicRecord(g, apparel);
                }
                else
                {
                    float t = Mathf.Clamp01((absorb.FillRatio - 0.05f) / 0.95f);
                    Color c = Color.Lerp(new Color(0.96f, 0.95f, 0.94f), new Color(0.42f, 0.4f, 0.48f), t);
                    float bulge = 1f + t * 0.1f;
                    var g = rec.graphic.GetColoredVersion(rec.graphic.Shader, c, rec.graphic.colorTwo);
                    if (bulge > 1.02f)
                        g = GraphicDatabase.Get(g.GetType(), g.path, g.Shader, g.drawSize * bulge, g.color, g.colorTwo);
                    rec = new ApparelGraphicRecord(g, apparel);
                }
            }
            return;
        }

        if (apparel.def == MilkCumDefOf.MilkCum_NippleRing)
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


/// <summary>溢奶湿衣：胸前洇湿贴图叠在躯干外衣上（按左右湿度和朝向）。</summary>
[HarmonyPatch]
public static class Patch_PawnRenderer_OverflowWetStain
{
    static MethodBase _target;

    public static bool Prepare()
    {
        _target = AccessTools.Method(typeof(PawnRenderer), "RenderPawnAt");
        return _target != null;
    }

    public static MethodBase TargetMethod() => _target;

    public static void Postfix(PawnRenderer __instance)
    {
        var pawnField = AccessTools.FieldRefAccess<PawnRenderer, Pawn>("pawn");
        Pawn pawn = pawnField(__instance);
        if (pawn?.Map == null || !pawn.Spawned || !pawn.IsAdult()) return;
        if (!PawnRenderPoseVisualHelper.ShouldDrawChestOverlay(pawn)) return;
        PawnRenderPoseVisualHelper.SyncApparelForRenderPass(pawn);
        var milk = pawn.CompMilkCumMilkable();
        if (milk == null || RealisticOverflowWetHelper.MaxWet01(milk) < 0.08f) return;
        if (!TorsoOuterApparelWetHelper.HasVisibleTorsoLayer(pawn)) return;
        RealisticOverflowWetHelper.GetDisplayWet(milk, out float wetL, out float wetR);
        float altitude = AltitudeLayer.Pawn.AltitudeFor() + 0.028f;
        MilkCumMapVisualHelper.DrawWetStain(pawn, wetL, wetR, altitude);
    }
}

/// <summary>体表奶/精液/妹汁挂液；做爱/器械使用中随脉冲闪动并略甩动。</summary>
[HarmonyPatch]
public static class Patch_PawnRenderer_BodyFluidRemind
{
    static MethodBase _target;

    public static bool Prepare()
    {
        _target = AccessTools.Method(typeof(PawnRenderer), "RenderPawnAt");
        return _target != null;
    }

    public static MethodBase TargetMethod() => _target;

    public static void Postfix(PawnRenderer __instance)
    {
        var pawnField = AccessTools.FieldRefAccess<PawnRenderer, Pawn>("pawn");
        Pawn pawn = pawnField(__instance);
        if (pawn?.Map == null || !pawn.Spawned || !pawn.IsAdult()) return;
        if (!PawnRenderPoseVisualHelper.ShouldDrawChestOverlay(pawn)) return;
        PawnRenderPoseVisualHelper.SyncApparelForRenderPass(pawn);
        if (MilkCumDefOf.MilkCum_BodyFluidFacade == null) return;
        var h = pawn.health?.hediffSet?.GetFirstHediffOfDef(MilkCumDefOf.MilkCum_BodyFluidFacade);
        var comp = h?.TryGetComp<HediffComp_MilkCumBodyFluid>();
        if (comp == null) return;
        var levels = comp.Levels;
        if (levels.Max01 < 0.06f) return;
        float flash = BodyFluidVisualHelper.ActivityFlash01(pawn);
        float altitude = AltitudeLayer.Pawn.AltitudeFor() + 0.025f;
        MilkCumMapVisualHelper.DrawBodyFluidRemind(pawn, levels, flash, altitude);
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
        string partName = _renderPartName.GetValue(__instance) as string;
        float wet = RealisticOverflowWetHelper.Wet01ForSizedRenderPart(wetL, wetR, partName);
        if (wet < 0.08f) return;
        Color damp = RealisticOverflowWetHelper.DampenApparelColor(apparel.DrawColor, wet);
        var g = __result.graphic.GetColoredVersion(__result.graphic.Shader, damp, __result.graphic.colorTwo);
        __result = new ApparelGraphicRecord(g, apparel);
    }
}
