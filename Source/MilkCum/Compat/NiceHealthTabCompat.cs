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
                NiceHealthTabDollOverlay.TryInstall(harmony);
            }
            var healthUtil = typeof(HealthCardUtility);
            _drawHealthCard = AccessTools.Method(healthUtil, "DrawPawnHealthCard",
                new[] { typeof(Rect), typeof(Pawn), typeof(bool), typeof(bool) });
            if (_drawHealthCard != null)
            {
                harmony.Patch(_drawHealthCard, postfix: new HarmonyMethod(typeof(NiceHealthTabCompat), nameof(DrawHealthCard_Postfix)));
                Log.Message("[MilkCum] Health card overlay hook active.");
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

            // 同化与活体乳胶（良性进度/状态节点）
            AddIgnoreDef(addTarget, MilkCumDefOf.MilkCum_LatexAssimilationController);
            AddIgnoreDef(addTarget, MilkCumDefOf.MilkCum_LatexPart_Skin);
            AddIgnoreDef(addTarget, MilkCumDefOf.MilkCum_LatexPart_Arm);
            AddIgnoreDef(addTarget, MilkCumDefOf.MilkCum_LatexPart_Leg);
            AddIgnoreDef(addTarget, MilkCumDefOf.MilkCum_LatexPart_Eye);
            AddIgnoreDef(addTarget, MilkCumDefOf.MilkCum_LatexPart_Jaw);
            AddIgnoreDef(addTarget, MilkCumDefOf.MilkCum_LatexPart_Extremity);
            AddIgnoreDef(addTarget, MilkCumDefOf.MilkCum_LatexPart_Breasts);
            AddIgnoreDef(addTarget, MilkCumDefOf.MilkCum_LatexPart_Genitals);
            AddIgnoreDef(addTarget, MilkCumDefOf.MilkCum_LatexPart_Stomach);
            AddIgnoreDef(addTarget, MilkCumDefOf.MilkCum_LatexPart_Lung);
            AddIgnoreDef(addTarget, MilkCumDefOf.MilkCum_LatexPart_Kidney);
            AddIgnoreDef(addTarget, MilkCumDefOf.MilkCum_LatexPart_Liver);
            AddIgnoreDef(addTarget, MilkCumDefOf.MilkCum_LatexPart_Heart);
            AddIgnoreDef(addTarget, MilkCumDefOf.MilkCum_LatexPart_Spine);
            AddIgnoreDef(addTarget, MilkCumDefOf.MilkCum_LatexPart_MinorBone);
            AddIgnoreDef(addTarget, MilkCumDefOf.MilkCum_LatexPart_Brain);
            AddIgnoreDef(addTarget, MilkCumDefOf.MilkCum_LivingLatexEntity);
            AddIgnoreDef(addTarget, MilkCumDefOf.MilkCum_LivingLatexState);
            AddIgnoreDef(addTarget, MilkCumDefOf.MilkCum_LivingLatexLineage_HumanMilk);
            AddIgnoreDef(addTarget, MilkCumDefOf.MilkCum_LivingLatexLineage_Cum);
            AddIgnoreDef(addTarget, MilkCumDefOf.MilkCum_LivingLatexLineage_GirlCum);
            AddIgnoreDef(addTarget, MilkCumDefOf.MilkCum_LatexInfusion_HumanMilk);
            AddIgnoreDef(addTarget, MilkCumDefOf.MilkCum_LatexInfusion_Cum);
            AddIgnoreDef(addTarget, MilkCumDefOf.MilkCum_LatexInfusion_GirlCum);
            AddIgnoreDef(addTarget, MilkCumDefOf.MilkCum_LatexGlossCoating);
            AddIgnoreDef(addTarget, MilkCumDefOf.MilkCum_SlipperyLatexResidue);
            AddIgnoreDef(addTarget, MilkCumDefOf.MilkCum_LatexBedRested);
            AddIgnoreDef(addTarget, MilkCumDefOf.MilkCum_LatexStageResonance);
            AddIgnoreDef(addTarget, MilkCumDefOf.MilkCum_LatexMutualAfterglow);
            AddIgnoreDef(addTarget, MilkCumDefOf.MilkCum_LatexRecPodSoothe);
            AddIgnoreDef(addTarget, MilkCumDefOf.MilkCum_LatexRecPodResonance);

            // 良性体液/激素/增益/活体衣/双修/兄妹契约 Hediff
            AddIgnoreDef(addTarget, MilkCumDefOf.MilkCum_FluidCatalystBuff);
            AddIgnoreDef(addTarget, MilkCumDefOf.MilkCum_BioTaiji_Tier);
            AddIgnoreDef(addTarget, MilkCumDefOf.MilkCum_YinYang_Equilibrium);
            AddIgnoreDef(addTarget, MilkCumDefOf.MilkCum_CatheterLinkQualityBuff);
            AddIgnoreDef(addTarget, MilkCumDefOf.MilkCum_ColostrumImmunity);
            AddIgnoreDef(addTarget, MilkCumDefOf.MilkCum_Lubricated);
            AddIgnoreDef(addTarget, MilkCumDefOf.MilkCum_LactatingGain);
            AddIgnoreDef(addTarget, MilkCumDefOf.MilkCum_AbsorptionDelay);
            AddIgnoreDef(addTarget, MilkCumDefOf.MilkCum_OxytocinLetdown);
            AddIgnoreDef(addTarget, MilkCumDefOf.MilkCum_RitualLetdownBoost);
            AddIgnoreDef(addTarget, MilkCumDefOf.MilkCum_FluidWomb);
            AddIgnoreDef(addTarget, MilkCumDefOf.MilkCum_MilkBladder);
            AddIgnoreDef(addTarget, MilkCumDefOf.MilkCum_MilkStuffed);
            AddIgnoreDef(addTarget, MilkCumDefOf.MilkCum_NanoSuitWrapped);
            AddIgnoreDef(addTarget, MilkCumDefOf.MilkCum_NanoHoodMouth);
            AddIgnoreDef(addTarget, MilkCumDefOf.MilkCum_NanoHoodEars);
            AddIgnoreDef(addTarget, MilkCumDefOf.MilkCum_NeuralKeyring);
            AddIgnoreDef(addTarget, MilkCumDefOf.MilkCum_Prolactin_High);
            AddIgnoreDef(addTarget, MilkCumDefOf.MilkCum_SiblingCoSleepEase);
            AddIgnoreDef(addTarget, MilkCumDefOf.MilkCum_SiblingAfterglowBed);
            AddIgnoreDef(addTarget, MilkCumDefOf.MilkCum_SiblingBattleBuddy);
            AddIgnoreDef(addTarget, MilkCumDefOf.MilkCum_SiblingRushRescue);
            AddIgnoreDef(addTarget, MilkCumDefOf.MilkCum_TwinContractMark);
            AddIgnoreDef(addTarget, MilkCumDefOf.MilkCum_TwinBondEmpathy);
            AddIgnoreDef(addTarget, MilkCumDefOf.MilkCum_SiblingTraitEcho);
            AddIgnoreDef(addTarget, MilkCumDefOf.MilkCum_SiblingIdeoBedroom);
            AddIgnoreDef(addTarget, MilkCumDefOf.MilkCum_SiblingCoWorkMirror);
            AddIgnoreDef(addTarget, MilkCumDefOf.MilkCum_SiblingRescueDrive);
            AddIgnoreDef(addTarget, MilkCumDefOf.Cumpilation_ActiveMammaries);
            AddIgnoreDef(addTarget, MilkCumDefOf.Cumpilation_ActiveCowpersGland);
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
        // 安装 Nice Health Tab 时，全部入口/太极微章/原地解剖图均已收口在纸娃娃 dollRect 内（零遮挡右侧 Hediff 列表）
        if (Installed || pawn == null || !pawn.RaceProps.Humanlike || !pawn.IsAdult()) return;

        var prevFont = Text.Font;
        var prev = GUI.color;
        try
        {
            Text.Font = GameFont.Tiny;
            const float btnH = 20f;
            const float gap = 4f;
            float y = rect.yMax - btnH - 6f;
            float curX = rect.xMax - 6f;

            string ctrlLbl = "MilkCum.NhtOpenQuickCtrlBtn".Translate();
            float ctrlW = Mathf.Max(54f, Text.CalcSize(ctrlLbl).x + 10f);
            curX -= ctrlW;
            if (Widgets.ButtonText(new Rect(curX, y, ctrlW, btnH), ctrlLbl))
                NiceHealthTabQuickMenu.OpenOverview(pawn);

            curX -= gap;
            string xrayLbl = "MilkCum.NhtOpenXRayBtn".Translate();
            float xrayW = Mathf.Max(54f, Text.CalcSize(xrayLbl).x + 10f);
            curX -= xrayW;
            if (Widgets.ButtonText(new Rect(curX, y, xrayW, btnH), xrayLbl))
            {
                AnatomyXRayTab tab = pawn.IsLactating()
                    ? AnatomyXRayTab.Mammary
                    : AnatomyXRayTab.Pelvic;
                Window_AnatomyXRay.Open(pawn, tab);
            }

            curX -= gap;
            string wlLbl = "MilkCum.NhtOpenWhitelistBtn".Translate();
            float wlW = Mathf.Max(54f, Text.CalcSize(wlLbl).x + 10f);
            curX -= wlW;
            if (Widgets.ButtonText(new Rect(curX, y, wlW, btnH), wlLbl))
            {
                FluidAccessPartFocus focus = pawn.IsLactating()
                    ? FluidAccessPartFocus.Breasts
                    : FluidAccessPartFocus.All;
                Window_ProducerRestrictions.OpenFocused(pawn, focus);
            }

            NiceHealthTabDollOverlay.DrawTaijiMedallionIfRelevant(new Rect(curX - 30f, y - 3f, 26f, 26f), pawn);
        }
        finally
        {
            Text.Font = prevFont;
            GUI.color = prev;
        }
    }
}