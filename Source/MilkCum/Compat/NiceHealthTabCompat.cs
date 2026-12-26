using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;
using MilkCum.UI;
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
            TryInstallDefaultHumanIndexGuard(harmony);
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

    static readonly Dictionary<int, int> _vanillaHumanShiftMap = new();
    static int _maxVanillaKey = -1;

    static void TryIgnoreBenignHediffs()
    {
        if (!Installed) return;
        try
        {
            var cache = AccessTools.TypeByName("NiceHealthTab.HediffCache");
            var ignoreField = cache != null ? AccessTools.Field(cache, "IgnoreHediffs") : null;
            if (ignoreField?.GetValue(null) is not ICollection addTarget) return;
            AddIgnoreDef(addTarget, MilkCumDefOf.MilkCum_BodyFluidFacade);
            AddIgnoreDef(addTarget, MilkCumDefOf.MilkCum_BreastSideLeft);
            AddIgnoreDef(addTarget, MilkCumDefOf.MilkCum_BreastSideRight);
            AddIgnoreDef(addTarget, MilkCumDefOf.MilkCum_GenitalTestes);
            AddIgnoreDef(addTarget, MilkCumDefOf.MilkCum_GenitalPenisState);
            AddIgnoreDef(addTarget, MilkCumDefOf.MilkCum_GenitalVulva);
            AddIgnoreDef(addTarget, MilkCumDefOf.MilkCum_GenitalVagina);
        }
        catch { /* optional */ }
    }

    static void AddIgnoreDef(ICollection target, HediffDef def)
    {
        if (target == null || def == null) return;
        if (target is HashSet<HediffDef> set)
        {
            set.Add(def);
            return;
        }
        if (target is IList list && !list.Contains(def))
            list.Add(def);
    }

    /// <summary>
    /// 补偿 Pelvis 下插入 MilkCum_Bladder / ReproductiveOrgans 后对原版 Human.AllParts 下标造成的位移。
    /// 仅修正 index ∈ [0, _maxVanillaKey] 且未被 Auto assign 覆写的默认映射，不干涉 NHT-RJW-Genitalia (64+)。
    /// </summary>
    static void TryInstallDefaultHumanIndexGuard(Harmony harmony)
    {
        try
        {
            Type settingsType = AccessTools.TypeByName("NiceHealthTab.NiceHediffTabSettings");
            FieldInfo rowsField = settingsType != null ? AccessTools.Field(settingsType, "BodyPartsOriginal") : null;
            if (rowsField?.GetValue(null) is not IEnumerable rows) return;
            List<BodyPartRecord> humanParts = BodyDefOf.Human?.AllParts;
            if (humanParts == null || humanParts.Count == 0) return;

            var parsed = new List<(string defName, string customLabel, int key)>(64);
            int maxKey = -1;
            foreach (object row in rows)
            {
                if (row == null) continue;
                Type rt = row.GetType();
                FieldInfo f1 = rt.GetField("Item1");
                FieldInfo f2 = rt.GetField("Item2");
                FieldInfo f3 = rt.GetField("Item3");
                if (f1 == null || f2 == null || f3 == null) return;
                string s1 = f1.GetValue(row) as string;
                string s2 = f2.GetValue(row) as string;
                if (f3.GetValue(row) is not int key || key < 0) continue;

                string defName;
                string customLabel;
                if (!string.IsNullOrEmpty(s1) && DefDatabase<BodyPartDef>.GetNamedSilentFail(s1) != null)
                {
                    defName = s1;
                    customLabel = s2;
                }
                else if (!string.IsNullOrEmpty(s2) && DefDatabase<BodyPartDef>.GetNamedSilentFail(s2) != null)
                {
                    defName = s2;
                    customLabel = s1;
                }
                else
                {
                    continue;
                }

                parsed.Add((defName, customLabel, key));
                if (key > maxKey) maxKey = key;
            }

            if (parsed.Count == 0 || maxKey < 0) return;

            _vanillaHumanShiftMap.Clear();
            _maxVanillaKey = maxKey;
            var used = new bool[humanParts.Count];
            bool anyShift = false;

            for (int r = 0; r < parsed.Count; r++)
            {
                var (defName, customLabel, key) = parsed[r];
                int found = -1;
                if (!string.IsNullOrEmpty(customLabel))
                {
                    for (int i = 0; i < humanParts.Count; i++)
                    {
                        if (used[i]) continue;
                        BodyPartRecord bpr = humanParts[i];
                        if (bpr?.def?.defName == defName && string.Equals(bpr.customLabel, customLabel, StringComparison.OrdinalIgnoreCase))
                        {
                            found = i;
                            break;
                        }
                    }
                }
                if (found < 0)
                {
                    for (int i = 0; i < humanParts.Count; i++)
                    {
                        if (used[i]) continue;
                        if (humanParts[i]?.def?.defName == defName)
                        {
                            found = i;
                            break;
                        }
                    }
                }
                if (found < 0) continue;
                used[found] = true;
                _vanillaHumanShiftMap[key] = found;
                if (found != key) anyShift = true;
            }

            if (!anyShift) return;

            Type defaultRemapType = AccessTools.TypeByName("NiceHealthTab.BodyPartIndexesRemapDefaultHuman");
            MethodInfo getMethod = defaultRemapType != null
                ? defaultRemapType.GetMethod("Get", BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly, null, new[] { typeof(int) }, null)
                : null;
            if (getMethod == null) return;

            harmony.Patch(getMethod, postfix: new HarmonyMethod(typeof(NiceHealthTabCompat), nameof(DefaultHumanRemapGet_Postfix)));
            Log.Message("[MilkCum] Nice Health Tab default Human body index shift guard active.");
        }
        catch (Exception ex)
        {
            Log.WarningOnce($"[MilkCum] Nice Health Tab index shift guard skipped: {ex.Message}", 0x4E485431);
        }
    }

    static void DefaultHumanRemapGet_Postfix(int index, ref int __result)
    {
        if (index < 0 || index > _maxVanillaKey || __result != index) return;
        if (_vanillaHumanShiftMap.TryGetValue(index, out int mapped))
            __result = mapped;
    }

    public static void DrawHealthCard_Postfix(Rect rect, Pawn pawn)
    {
        if (!Installed || pawn == null || !pawn.RaceProps.Humanlike) return;

        float x = rect.xMax - 78f;
        float y = rect.y + 6f;
        var prevFont = Text.Font;
        var prev = GUI.color;
        try
        {
            Text.Font = GameFont.Tiny;
            if (Widgets.ButtonText(new Rect(x, y, 70f, 18f), "MilkCum.NhtOpenControlBtn".Translate()))
            {
                FluidAccessPartFocus focus = pawn.IsLactating()
                    ? FluidAccessPartFocus.Breasts
                    : FluidAccessPartFocus.Wear;
                Window_ProducerRestrictions.OpenFocused(pawn, focus);
            }
            y += 20f;
            if (Widgets.ButtonText(new Rect(x, y, 70f, 18f), "MilkCum.NhtOpenXRayBtn".Translate()))
            {
                AnatomyXRayTab tab = pawn.IsLactating()
                    ? AnatomyXRayTab.Mammary
                    : AnatomyXRayTab.Pelvic;
                Window_AnatomyXRay.Open(pawn, tab);
            }
            y += 20f;

            var levels = BodyFluidVisualHelper.Read(pawn);
            if (levels.Max01 < 0.05f
                && Comp_PortableBreastPump.GetWornBreastPump(pawn) == null
                && NiceHealthTabDollOverlay.GetWornNursingPad(pawn) == null) return;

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
            Text.Font = prevFont;
            GUI.color = prev;
        }
    }
}