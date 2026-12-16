using System.Reflection;
using Cumpilation.Bukkake;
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
                float t = Mathf.Clamp01((absorb.FillRatio - 0.05f) / 0.95f);
                Color c = Color.Lerp(new Color(0.96f, 0.95f, 0.94f), new Color(0.42f, 0.4f, 0.48f), t);
                float bulge = 1f + t * 0.1f;
                var g = rec.graphic.GetColoredVersion(rec.graphic.Shader, c, rec.graphic.colorTwo);
                if (bulge > 1.02f)
                    g = GraphicDatabase.Get(g.GetType(), g.path, g.Shader, g.drawSize * bulge, g.color, g.colorTwo);
                rec = new ApparelGraphicRecord(g, apparel);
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
        if (apparel.def?.apparel?.bodyPartGroups == null
            || !apparel.def.apparel.bodyPartGroups.Contains(BodyPartGroupDefOf.Torso))
            return;
        if (apparel.def.apparel.layers == null) return;
        bool outer = false;
        for (int i = 0; i < apparel.def.apparel.layers.Count; i++)
        {
            var layer = apparel.def.apparel.layers[i];
            if (layer == ApparelLayerDefOf.OnSkin || layer == ApparelLayerDefOf.Middle || layer == ApparelLayerDefOf.Shell)
                outer = true;
        }
        if (!outer) return;
        var milk = wearer.CompMilkCumMilkable();
        float wet = RealisticOverflowWetHelper.MaxWet01(milk);
        if (wet < 0.08f) return;
        Color baseC = apparel.DrawColor;
        Color damp = Color.Lerp(baseC, new Color(0.38f, 0.4f, 0.48f), wet * 0.65f);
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
        Vector3 pos = pawn.DrawPos;
        for (int i = 0; i < 2; i++)
            FleckMaker.ThrowAirPuffUp(pos + new Vector3(Rand.Range(-0.12f, 0.12f), 0f, Rand.Range(-0.08f, 0.06f)), pawn.Map);
    }
}

public static class SplashSurfaceDryHelper
{
    public static void TickPawn(Pawn pawn)
    {
        if (pawn?.health?.hediffSet == null || !pawn.IsAdult() || !pawn.IsHashIntervalTick(300)) return;
        Hediff top = null;
        float best = 0f;
        var splashes = BukkakeUtility.SplashesOnPawn(pawn);
        foreach (var h in splashes)
        {
            if (h == null || h.Severity <= best) continue;
            best = h.Severity;
            top = h;
        }
        if (top == null || top.Severity <= 0.03f) return;
        top.Severity = Mathf.Max(0f, top.Severity - 0.004f);
        if (top.Severity <= 0.01f)
            pawn.health.RemoveHediff(top);
    }
}

/// <summary>床头撇脂时画一条细线到床边站（仅正面朝向时可见）。</summary>
[HarmonyPatch]
public static class Patch_PawnRenderer_DrawBedsideHose
{
    static MethodBase _target;

    public static bool Prepare()
    {
        _target = AccessTools.Method(typeof(PawnRenderer), "RenderPawnAt");
        return _target != null;
    }

    public static MethodBase TargetMethod() => _target;

    public static void Postfix(PawnRenderer __instance, Vector3 drawLoc)
    {
        var pawnField = AccessTools.FieldRefAccess<PawnRenderer, Pawn>("pawn");
        Pawn pawn = pawnField(__instance);
        if (pawn?.Map == null || !pawn.Spawned) return;
        var pump = Comp_PortableBreastPump.GetWornBreastPump(pawn);
        if (pump == null || !pump.TryGetComp<Comp_PortableBreastPump>().AutoPump) return;
        var station = PortablePumpBedDrainHelper.GetActiveBedsideStation(pawn);
        if (station == null) return;
        if (pawn.GetRoom() != station.GetRoom()) return;
        Vector3 a = pawn.DrawPos + new Vector3(0f, 0f, 0.15f);
        Vector3 b = station.DrawPos + new Vector3(0f, 0f, 0.1f);
        GenDraw.DrawLineBetween(a, b, SimpleColor.White);
    }
}