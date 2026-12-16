using System;
using System.Reflection;
using HarmonyLib;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Compat;

/// <summary>Nice Health Tab：纸娃娃旁叠胀奶/三液/泵；无硬引用。</summary>
public static class NiceHealthTabCompat
{
    static bool _applied;
    static MethodInfo _drawHealthCard;

    public static bool Installed =>
        ModLister.AnyFromListActive(new System.Collections.Generic.List<string> { "Andromeda.NiceHealthTab" });

    public static void ApplyPatches(Harmony harmony)
    {
        if (_applied || harmony == null) return;
        _applied = true;
        if (!Installed) return;
        try
        {
            TryIgnoreBenignHediffs();
            NiceHealthTabDollOverlay.TryInstall(harmony);
            var healthUtil = typeof(HealthCardUtility);
            _drawHealthCard = AccessTools.Method(healthUtil, "DrawPawnHealthCard",
                new[] { typeof(Rect), typeof(Pawn), typeof(bool), typeof(bool) });
            if (_drawHealthCard != null)
            {
                harmony.Patch(_drawHealthCard, postfix: new HarmonyMethod(typeof(NiceHealthTabCompat), nameof(DrawHealthCard_Postfix)));
                Log.Message("[MilkCum] Nice Health Tab overlay hook active.");
            }
        }
        catch (Exception ex)
        {
            Log.Warning($"[MilkCum] Nice Health Tab compat skipped: {ex.Message}");
        }
    }

    static void TryIgnoreBenignHediffs()
    {
        if (!Installed || MilkCumDefOf.MilkCum_BodyFluidFacade == null) return;
        try
        {
            var cache = AccessTools.TypeByName("NiceHealthTab.HediffCache");
            var ignoreField = cache != null ? AccessTools.Field(cache, "IgnoreHediffs") : null;
            if (ignoreField?.GetValue(null) is System.Collections.IList list)
            {
                if (MilkCumDefOf.MilkCum_BodyFluidFacade != null && !list.Contains(MilkCumDefOf.MilkCum_BodyFluidFacade))
                    list.Add(MilkCumDefOf.MilkCum_BodyFluidFacade);
            }
        }
        catch { /* optional */ }
    }

    public static void DrawHealthCard_Postfix(Rect rect, Pawn pawn)
    {
        if (!Installed || pawn == null || !pawn.RaceProps.Humanlike || !pawn.IsAdult()) return;
        var levels = BodyFluidVisualHelper.Read(pawn);
        if (levels.Max01 < 0.05f
            && Comp_PortableBreastPump.GetWornBreastPump(pawn) == null
            && NiceHealthTabDollOverlay.GetWornNursingPad(pawn) == null) return;

        float x = rect.xMax - 78f;
        float y = rect.y + 6f;
        var prev = GUI.color;
        try
        {
            if (levels.Milk01 > 0.05f)
            {
                GUI.color = new Color(1f, 1f, 1f, 0.45f + levels.Milk01 * 0.4f);
                Widgets.Label(new Rect(x, y, 70f, 18f), "MilkCum.NhtMilk".Translate(levels.Milk01.ToStringPercent("F0")));
                y += 18f;
            }
            if (levels.Cum01 > 0.05f)
            {
                GUI.color = new Color(0.95f, 0.92f, 0.7f, 0.45f + levels.Cum01 * 0.4f);
                Widgets.Label(new Rect(x, y, 70f, 18f), "MilkCum.NhtCum".Translate(levels.Cum01.ToStringPercent("F0")));
                y += 18f;
            }
            if (levels.GirlCum01 > 0.05f)
            {
                GUI.color = new Color(1f, 0.7f, 0.85f, 0.45f + levels.GirlCum01 * 0.4f);
                Widgets.Label(new Rect(x, y, 70f, 18f), "MilkCum.NhtGirl".Translate(levels.GirlCum01.ToStringPercent("F0")));
                y += 18f;
            }
            var milk = pawn.CompMilkCumMilkable();
            if (milk != null && pawn.IsLactating())
            {
                GUI.color = Color.white;
                Widgets.Label(new Rect(x, y, 70f, 18f),
                    "MilkCum.NhtFill".Translate(milk.GetCombinedFill01().ToStringPercent("F0")));
                y += 18f;
            }
            if (Comp_PortableBreastPump.GetWornBreastPump(pawn) != null)
            {
                GUI.color = Color.cyan;
                Widgets.Label(new Rect(x, y, 70f, 18f), "MilkCum.NhtPump".Translate());
            }
        }
        finally
        {
            GUI.color = prev;
        }
    }
}