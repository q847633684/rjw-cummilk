using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using BodyFluid.Core;
using BodyFluid.UI;
using RimWorld;
using UnityEngine;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Compat;

/// <summary>Nice Health Tab：纸娃娃旁叠胀奶/三液/泵；无硬引用。</summary>
public static class NiceHealthTabCompat
{
    static bool _applied;
    static MethodInfo _drawHealthCard;

    static bool? _installed;

    public static bool Installed =>
        _installed ??= ModsConfig.IsActive("Andromeda.NiceHealthTab");

    public static void ApplyPatches(Harmony harmony)
    {
        if (_applied || harmony == null) return;
        _applied = true;
        try
        {
            if (Installed)
            {
                TryIgnoreBenignHediffs();
                TryInstallDefaultHumanIndexGuard(harmony);
            }
            var healthUtil = typeof(HealthCardUtility);
            _drawHealthCard = AccessTools.Method(healthUtil, "DrawPawnHealthCard",
                new[] { typeof(Rect), typeof(Pawn), typeof(bool), typeof(bool) });
            if (_drawHealthCard != null)
            {
                harmony.Patch(_drawHealthCard, postfix: new HarmonyMethod(typeof(NiceHealthTabCompat), nameof(DrawHealthCard_Postfix)));
                Log.Message("[BodyFluid] Health card overlay hook active.");
            }
        }
        catch (Exception ex)
        {
            Log.Warning($"[BodyFluid] Nice Health Tab compat skipped: {ex.Message}");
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
            AddIgnoreDef(addTarget, BodyFluidDefOf.BodyFluid_BodyFluidFacade);
            AddIgnoreDef(addTarget, BodyFluidDefOf.BodyFluid_BreastSideLeft);
            AddIgnoreDef(addTarget, BodyFluidDefOf.BodyFluid_BreastSideRight);
            AddIgnoreDef(addTarget, BodyFluidDefOf.BodyFluid_GenitalTestes);
            AddIgnoreDef(addTarget, BodyFluidDefOf.BodyFluid_GenitalPenisState);
            AddIgnoreDef(addTarget, BodyFluidDefOf.BodyFluid_GenitalVulva);
            AddIgnoreDef(addTarget, BodyFluidDefOf.BodyFluid_GenitalVagina);

            // 同化与活体乳胶（良性进度/状态节点）
            AddIgnoreDef(addTarget, BodyFluidDefOf.BodyFluid_LatexAssimilationController);
            AddIgnoreDef(addTarget, BodyFluidDefOf.BodyFluid_LatexPart_Skin);
            AddIgnoreDef(addTarget, BodyFluidDefOf.BodyFluid_LatexPart_Arm);
            AddIgnoreDef(addTarget, BodyFluidDefOf.BodyFluid_LatexPart_Leg);
            AddIgnoreDef(addTarget, BodyFluidDefOf.BodyFluid_LatexPart_Eye);
            AddIgnoreDef(addTarget, BodyFluidDefOf.BodyFluid_LatexPart_Jaw);
            AddIgnoreDef(addTarget, BodyFluidDefOf.BodyFluid_LatexPart_Extremity);
            AddIgnoreDef(addTarget, BodyFluidDefOf.BodyFluid_LatexPart_Breasts);
            AddIgnoreDef(addTarget, BodyFluidDefOf.BodyFluid_LatexPart_Genitals);
            AddIgnoreDef(addTarget, BodyFluidDefOf.BodyFluid_LatexPart_Stomach);
            AddIgnoreDef(addTarget, BodyFluidDefOf.BodyFluid_LatexPart_Lung);
            AddIgnoreDef(addTarget, BodyFluidDefOf.BodyFluid_LatexPart_Kidney);
            AddIgnoreDef(addTarget, BodyFluidDefOf.BodyFluid_LatexPart_Liver);
            AddIgnoreDef(addTarget, BodyFluidDefOf.BodyFluid_LatexPart_Heart);
            AddIgnoreDef(addTarget, BodyFluidDefOf.BodyFluid_LatexPart_Spine);
            AddIgnoreDef(addTarget, BodyFluidDefOf.BodyFluid_LatexPart_MinorBone);
            AddIgnoreDef(addTarget, BodyFluidDefOf.BodyFluid_LatexPart_Brain);
            AddIgnoreDef(addTarget, BodyFluidDefOf.BodyFluid_LivingLatexEntity);
            AddIgnoreDef(addTarget, BodyFluidDefOf.BodyFluid_LivingLatexState);
            AddIgnoreDef(addTarget, BodyFluidDefOf.BodyFluid_LivingLatexLineage_HumanMilk);
            AddIgnoreDef(addTarget, BodyFluidDefOf.BodyFluid_LivingLatexLineage_Cum);
            AddIgnoreDef(addTarget, BodyFluidDefOf.BodyFluid_LivingLatexLineage_GirlCum);
            AddIgnoreDef(addTarget, BodyFluidDefOf.BodyFluid_LatexInfusion_HumanMilk);
            AddIgnoreDef(addTarget, BodyFluidDefOf.BodyFluid_LatexInfusion_Cum);
            AddIgnoreDef(addTarget, BodyFluidDefOf.BodyFluid_LatexInfusion_GirlCum);
            AddIgnoreDef(addTarget, BodyFluidDefOf.BodyFluid_LatexGlossCoating);
            AddIgnoreDef(addTarget, BodyFluidDefOf.BodyFluid_SlipperyLatexResidue);
            AddIgnoreDef(addTarget, BodyFluidDefOf.BodyFluid_LatexBedRested);
            AddIgnoreDef(addTarget, BodyFluidDefOf.BodyFluid_LatexStageResonance);
            AddIgnoreDef(addTarget, BodyFluidDefOf.BodyFluid_LatexMutualAfterglow);
            AddIgnoreDef(addTarget, BodyFluidDefOf.BodyFluid_LatexRecPodSoothe);
            AddIgnoreDef(addTarget, BodyFluidDefOf.BodyFluid_LatexRecPodResonance);

            // 良性体液/激素/增益/活体衣/双修/兄妹契约 Hediff
            AddIgnoreDef(addTarget, BodyFluidDefOf.BodyFluid_FluidCatalystBuff);
            AddIgnoreDef(addTarget, BodyFluidDefOf.BodyFluid_BioTaiji_Tier);
            AddIgnoreDef(addTarget, BodyFluidDefOf.BodyFluid_YinYang_Equilibrium);
            AddIgnoreDef(addTarget, BodyFluidDefOf.BodyFluid_CatheterLinkQualityBuff);
            AddIgnoreDef(addTarget, BodyFluidDefOf.BodyFluid_ColostrumImmunity);
            AddIgnoreDef(addTarget, BodyFluidDefOf.BodyFluid_Lubricated);
            AddIgnoreDef(addTarget, BodyFluidDefOf.BodyFluid_LactatingGain);
            AddIgnoreDef(addTarget, BodyFluidDefOf.BodyFluid_AbsorptionDelay);
            AddIgnoreDef(addTarget, BodyFluidDefOf.BodyFluid_OxytocinLetdown);
            AddIgnoreDef(addTarget, BodyFluidDefOf.BodyFluid_RitualLetdownBoost);
            AddIgnoreDef(addTarget, BodyFluidDefOf.BodyFluid_FluidWomb);
            AddIgnoreDef(addTarget, BodyFluidDefOf.BodyFluid_MilkBladder);
            AddIgnoreDef(addTarget, BodyFluidDefOf.BodyFluid_MilkStuffed);
            AddIgnoreDef(addTarget, BodyFluidDefOf.BodyFluid_NanoSuitWrapped);
            AddIgnoreDef(addTarget, BodyFluidDefOf.BodyFluid_NanoHoodMouth);
            AddIgnoreDef(addTarget, BodyFluidDefOf.BodyFluid_NanoHoodEars);
            AddIgnoreDef(addTarget, BodyFluidDefOf.BodyFluid_NeuralKeyring);
            AddIgnoreDef(addTarget, BodyFluidDefOf.BodyFluid_Prolactin_High);
            AddIgnoreDef(addTarget, BodyFluidDefOf.BodyFluid_SiblingCoSleepEase);
            AddIgnoreDef(addTarget, BodyFluidDefOf.BodyFluid_SiblingAfterglowBed);
            AddIgnoreDef(addTarget, BodyFluidDefOf.BodyFluid_SiblingBattleBuddy);
            AddIgnoreDef(addTarget, BodyFluidDefOf.BodyFluid_SiblingRushRescue);
            AddIgnoreDef(addTarget, BodyFluidDefOf.BodyFluid_TwinContractMark);
            AddIgnoreDef(addTarget, BodyFluidDefOf.BodyFluid_TwinBondEmpathy);
            AddIgnoreDef(addTarget, BodyFluidDefOf.BodyFluid_SiblingTraitEcho);
            AddIgnoreDef(addTarget, BodyFluidDefOf.BodyFluid_SiblingIdeoBedroom);
            AddIgnoreDef(addTarget, BodyFluidDefOf.BodyFluid_SiblingCoWorkMirror);
            AddIgnoreDef(addTarget, BodyFluidDefOf.BodyFluid_SiblingRescueDrive);
            AddIgnoreDef(addTarget, BodyFluidDefOf.Cumpilation_ActiveMammaries);
            AddIgnoreDef(addTarget, BodyFluidDefOf.Cumpilation_ActiveCowpersGland);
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
    /// 补偿 Pelvis 下插入 BodyFluid_Bladder / ReproductiveOrgans 后对原版 Human.AllParts 下标造成的位移。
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
            Log.Message("[BodyFluid] Nice Health Tab default Human body index shift guard active.");
        }
        catch (Exception ex)
        {
            Log.WarningOnce($"[BodyFluid] Nice Health Tab index shift guard skipped: {ex.Message}", 0x4E485431);
        }
    }

    static void DefaultHumanRemapGet_Postfix(int index, ref int __result)
    {
        if (index < 0 || index > _maxVanillaKey || __result != index) return;
        if (_vanillaHumanShiftMap.TryGetValue(index, out int mapped))
            __result = mapped;
    }

    static LoadedLanguage _cachedBtnLang;
    static string _cachedCtrlLbl;
    static float _cachedCtrlW;
    static string _cachedXRayLbl;
    static float _cachedXRayW;
    static string _cachedWlLbl;
    static float _cachedWlW;

    static void EnsureHealthCardButtonCache()
    {
        LoadedLanguage lang = LanguageDatabase.activeLanguage;
        if (_cachedBtnLang == lang && _cachedCtrlLbl != null) return;
        _cachedBtnLang = lang;
        _cachedCtrlLbl = "BodyFluid.NhtOpenQuickCtrlBtn".Translate();
        _cachedCtrlW = Mathf.Max(54f, Text.CalcSize(_cachedCtrlLbl).x + 10f);
        _cachedXRayLbl = "BodyFluid.NhtOpenXRayBtn".Translate();
        _cachedXRayW = Mathf.Max(54f, Text.CalcSize(_cachedXRayLbl).x + 10f);
        _cachedWlLbl = "BodyFluid.NhtOpenWhitelistBtn".Translate();
        _cachedWlW = Mathf.Max(54f, Text.CalcSize(_cachedWlLbl).x + 10f);
    }

    public static void DrawHealthCard_Postfix(Rect rect, Pawn pawn)
    {
        // 仅当 Nice Health Tab 与独立模组 TianTian.AnatomyXRay 同时加载时让位给纸娃娃；单装 NHT 时保留健康卡快捷按钮
        if ((Installed && AnatomyXRayCompat.IsActive) || pawn == null || !pawn.RaceProps.Humanlike || !pawn.IsAdult()) return;

        var prevFont = Text.Font;
        var prev = GUI.color;
        try
        {
            Text.Font = GameFont.Tiny;
            EnsureHealthCardButtonCache();
            const float btnH = 20f;
            const float gap = 4f;
            float y = rect.yMax - btnH - 6f;
            float curX = rect.xMax - 6f;

            curX -= _cachedCtrlW;
            if (Widgets.ButtonText(new Rect(curX, y, _cachedCtrlW, btnH), _cachedCtrlLbl))
                NiceHealthTabQuickMenu.OpenOverview(pawn);

            if (AnatomyXRayCompat.IsActive)
            {
                curX -= gap + _cachedXRayW;
                if (Widgets.ButtonText(new Rect(curX, y, _cachedXRayW, btnH), _cachedXRayLbl))
                {
                    AnatomyXRayCompat.TryOpenWindow(pawn, pawn.IsLactating() ? "Mammary" : "Pelvic");
                }
            }

            curX -= gap + _cachedWlW;
            if (Widgets.ButtonText(new Rect(curX, y, _cachedWlW, btnH), _cachedWlLbl))
            {
                FluidAccessPartFocus focus = pawn.IsLactating()
                    ? FluidAccessPartFocus.Breasts
                    : FluidAccessPartFocus.All;
                Window_ProducerRestrictions.OpenFocused(pawn, focus);
            }
        }
        finally
        {
            Text.Font = prevFont;
            GUI.color = prev;
        }
    }
}