using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace KCDsPiercings
{
    public enum PiercingSiteKind
    {
        EarNose,
        Oral,
        Corset,
        Nipple,
        Genital,
        Navel,
        Other,
    }

    /// <summary>穿孔疼痛/刺激/饰品过滤；链按孔递减。</summary>
    public static class PiercingEffectRules
    {
        public const float DiminishPerHole = 0.75f;
        public const float HealedSeverityThreshold = 0.80f;
        public const float NippleWorkPenaltyPerHole = -0.02f;
        public const float ChainWorkPenaltyPerHole = -0.018f;
        public const float ChainMovePenaltyPerHole = -0.022f;
        public const float MaxChainWorkPenalty = -0.10f;
        public const float MaxChainMovePenalty = -0.12f;
        public const float MaxNippleWorkPenalty = -0.06f;

        static readonly HashSet<string> EarNose = new(StringComparer.Ordinal)
        {
            "KCD_Piercing_Lobe", "KCD_Piercing_Helix", "KCD_Piercing_Conch", "KCD_Piercing_Tragus",
            "KCD_Piercing_Daith", "KCD_Piercing_Rook", "KCD_Piercing_Nostril", "KCD_Piercing_Septum",
        };

        static readonly HashSet<string> Oral = new(StringComparer.Ordinal)
        {
            "KCD_Piercing_Labret", "KCD_Piercing_Philtrum", "KCD_Piercing_SnakeBites", "KCD_Piercing_Tongue",
        };

        static readonly HashSet<string> Genital = new(StringComparer.Ordinal)
        {
            "KCD_Piercing_PA", "KCD_Piercing_VCH", "KCD_Piercing_Albertina", "KCD_Piercing_Frenum",
            "KCD_Piercing_Guiche", "KCD_Piercing_ClitGlans", "KCD_Piercing_Prostate",
        };

        public static PiercingSiteKind SiteKind(HediffDef def)
        {
            if (def?.defName == null) return PiercingSiteKind.Other;
            string n = def.defName;
            if (n.EndsWith("_Botched", StringComparison.Ordinal))
                n = n[..^"_Botched".Length];
            if (n == "KCD_Piercing_Nipple") return PiercingSiteKind.Nipple;
            if (n == "KCD_Piercing_Corset") return PiercingSiteKind.Corset;
            if (n == "KCD_Piercing_Navel") return PiercingSiteKind.Navel;
            if (EarNose.Contains(n)) return PiercingSiteKind.EarNose;
            if (Oral.Contains(n)) return PiercingSiteKind.Oral;
            if (Genital.Contains(n)) return PiercingSiteKind.Genital;
            return PiercingSiteKind.Other;
        }

        public static bool IsHealedForJewelryEffects(Hediff_Piercing p)
            => p != null && p.Severity + 1e-4f >= HealedSeverityThreshold;

        public static float DiminishWeightSum(int startIndex, int holeCount)
        {
            if (holeCount <= 0) return 0f;
            float sum = 0f;
            for (int i = 0; i < holeCount; i++)
                sum += Mathf.Pow(DiminishPerHole, startIndex + i);
            return sum;
        }

        public static int EffectiveStimHoles(Hediff_Piercing p)
        {
            if (p == null || !p.HasJewelry) return 0;
            if (p.StimHolesAtSite > 0) return p.StimHolesAtSite;
            return Mathf.Max(1, p.jewelryCount);
        }

        public static float HoleEffectMultiplier(Hediff_Piercing p)
        {
            if (p == null || !p.HasJewelry) return 0f;
            int holes = EffectiveStimHoles(p);
            int start = p.ChainGroupId != 0 ? Mathf.Max(0, p.ChainRouteStartIndex) : 0;
            return DiminishWeightSum(start, holes);
        }

        public static bool JewelryAllowsVulnerability(ThingDef jewelry)
        {
            if (jewelry == null) return false;
            return jewelry.defName is "KCD_Jewelry_Bell" or "KCD_Jewelry_Weighted" or "KCD_Jewelry_Leash"
                or "KCD_Jewelry_Plug";
        }

        public static bool JewelryGrantsSexualStat(ThingDef jewelry)
        {
            if (jewelry == null) return false;
            return jewelry.defName is "KCD_Jewelry_Chain" or "KCD_Jewelry_Dangle" or "KCD_Jewelry_Bell"
                or "KCD_Jewelry_Wand" or "KCD_Jewelry_Plug";
        }

        public static bool SiteAllowsHealedSex(HediffDef piercingDef)
        {
            PiercingSiteKind k = SiteKind(piercingDef);
            return k is PiercingSiteKind.Nipple or PiercingSiteKind.Genital;
        }

        public static bool JewelryHasHealedPain(ThingDef jewelry)
        {
            if (jewelry?.GetModExtension<JewelryExtension>() is not { } ext) return false;
            if (ext.painFactor > 1.05f) return true;
            if (ext.painFloorFraction > 0f) return true;
            return jewelry.defName is "KCD_Jewelry_Dangle" or "KCD_Jewelry_Weighted";
        }

        public static HediffStage ApplyStageRules(Hediff_Piercing piercing, HediffStage stage, bool scaledByJewelry)
        {
            if (stage == null) return null;

            var copy = CloneStage(stage);
            bool botched = BodyModExtension.IsBotched(piercing.def);
            bool healed = IsHealedForJewelryEffects(piercing);
            bool hasJewelry = piercing.HasJewelry;
            float holeMul = hasJewelry ? HoleEffectMultiplier(piercing) : 0f;

            ApplyPainRules(piercing, copy, botched, healed, hasJewelry, scaledByJewelry, holeMul);

            if (!hasJewelry || !healed)
            {
                copy.statOffsets = null;
                copy.capMods = null;
                return copy;
            }

            FilterStatOffsets(piercing, copy, holeMul);
            FilterCapMods(piercing, copy, holeMul);
            return copy;
        }

        static void ApplyPainRules(Hediff_Piercing piercing, HediffStage stage, bool botched, bool healed,
            bool hasJewelry, bool scaledByJewelry, float holeMul)
        {
            if (healed && !botched && hasJewelry && scaledByJewelry && holeMul > 0f)
                stage.painOffset *= holeMul;

            if (healed && !botched && (!hasJewelry || !JewelryHasHealedPain(piercing.jewelryDef)))
            {
                if (!hasJewelry || piercing.jewelryDef == null)
                    stage.painOffset = 0f;
                else if (SiteKind(piercing.def) == PiercingSiteKind.Nipple)
                    stage.painOffset = Mathf.Max(stage.painOffset, 0.003f * holeMul);
                else if (!JewelryHasHealedPain(piercing.jewelryDef))
                    stage.painOffset = Mathf.Min(stage.painOffset, 0.002f * holeMul);
            }
        }

        static void FilterStatOffsets(Hediff_Piercing piercing, HediffStage stage, float holeMul)
        {
            if (stage.statOffsets == null || stage.statOffsets.Count == 0) return;

            PiercingSiteKind kind = SiteKind(piercing.def);
            ThingDef jewelry = piercing.jewelryDef;
            var kept = new List<StatModifier>();

            foreach (StatModifier mod in stage.statOffsets)
            {
                if (mod.stat.defName == "Vulnerability" && !JewelryAllowsVulnerability(jewelry))
                    continue;

                bool fromJewelry = JewelryGrantsSexualStat(jewelry)
                    && (mod.stat.defName is "SexSatisfaction" or "SexFrequency"
                        || mod.stat.defName == "SexAbility");
                bool fromSite = SiteAllowsHealedSex(piercing.def)
                    && (mod.stat.defName is "SexSatisfaction" or "SexFrequency"
                        || mod.stat.defName == "SexAbility");

                if (mod.stat.defName is "SexSatisfaction" or "SexFrequency" or "SexAbility")
                {
                    if (kind is PiercingSiteKind.EarNose or PiercingSiteKind.Corset) continue;
                    if (kind == PiercingSiteKind.Oral) continue;
                    if (!fromSite && !fromJewelry) continue;
                    if (fromJewelry && !JewelryGrantsSexualStat(jewelry) && !fromSite) continue;
                }

                if (kind == PiercingSiteKind.EarNose && mod.stat != StatDefOf.SocialImpact) continue;
                if (kind == PiercingSiteKind.Oral) continue;
                if (kind == PiercingSiteKind.Corset) continue;
                if (kind == PiercingSiteKind.Nipple && mod.stat == StatDefOf.SocialImpact) continue;
                if (kind == PiercingSiteKind.Genital)
                {
                    if (mod.stat.defName is "SexSatisfaction" or "SexFrequency") { /* ok */ }
                    else if (mod.stat.defName != "SexAbility") continue;
                }

                kept.Add(new StatModifier { stat = mod.stat, value = mod.value * holeMul });
            }

            stage.statOffsets = kept.Count > 0 ? kept : null;
        }

        static void FilterCapMods(Hediff_Piercing piercing, HediffStage stage, float holeMul)
        {
            if (stage.capMods == null || stage.capMods.Count == 0) return;

            PiercingSiteKind kind = SiteKind(piercing.def);
            if (!piercing.HasJewelry) { stage.capMods = null; return; }

            var kept = new List<PawnCapacityModifier>();
            foreach (PawnCapacityModifier mod in stage.capMods)
            {
                if (kind == PiercingSiteKind.Oral && mod.capacity != PawnCapacityDefOf.Talking) continue;
                if (kind == PiercingSiteKind.Corset && mod.capacity != PawnCapacityDefOf.Moving) continue;
                if (kind is PiercingSiteKind.EarNose or PiercingSiteKind.Genital or PiercingSiteKind.Nipple
                    or PiercingSiteKind.Navel) continue;

                kept.Add(new PawnCapacityModifier
                {
                    capacity = mod.capacity,
                    offset = mod.offset * holeMul,
                    setMax = mod.setMax,
                });
            }

            stage.capMods = kept.Count > 0 ? kept : null;
        }

        public static HediffStage CloneStage(HediffStage source)
        {
            var stage = new HediffStage();
            foreach (var field in typeof(HediffStage).GetFields(System.Reflection.BindingFlags.Public
                         | System.Reflection.BindingFlags.Instance))
                field.SetValue(stage, field.GetValue(source));
            if (source.statOffsets != null)
            {
                stage.statOffsets = new List<StatModifier>();
                foreach (StatModifier m in source.statOffsets)
                    stage.statOffsets.Add(new StatModifier { stat = m.stat, value = m.value });
            }

            if (source.capMods != null)
            {
                stage.capMods = new List<PawnCapacityModifier>();
                foreach (PawnCapacityModifier m in source.capMods)
                    stage.capMods.Add(new PawnCapacityModifier
                        { capacity = m.capacity, offset = m.offset, setMax = m.setMax });
            }

            return stage;
        }

        public static float ChainWorkPenaltyTotal(Pawn pawn)
        {
            float total = 0f;
            float unused = 0f;
            CollectChainHolePenalties(pawn, ChainWorkPenaltyPerHole, 0f, ref total, ref unused);
            return Mathf.Clamp(total, MaxChainWorkPenalty, 0f);
        }

        public static float ChainMovePenaltyTotal(Pawn pawn)
        {
            float unused = 0f;
            float total = 0f;
            CollectChainHolePenalties(pawn, 0f, ChainMovePenaltyPerHole, ref unused, ref total);
            return Mathf.Clamp(total, MaxChainMovePenalty, 0f);
        }

        public static float NippleJewelryWorkPenalty(Pawn pawn)
        {
            if (pawn?.health?.hediffSet?.hediffs == null) return 0f;
            var stim = new List<float>();
            foreach (Hediff h in pawn.health.hediffSet.hediffs)
            {
                if (h is not Hediff_Piercing p || !p.HasJewelry || !IsHealedForJewelryEffects(p)) continue;
                if (SiteKind(p.def) != PiercingSiteKind.Nipple) continue;
                if (PiercingJewelryHelper.IsChainJewelry(p.jewelryDef)) continue;
                stim.Add(NippleWorkPenaltyPerHole * HoleEffectMultiplier(p));
            }

            if (stim.Count == 0) return 0f;
            stim.Sort((a, b) => Mathf.Abs(b).CompareTo(Mathf.Abs(a)));
            float sum = 0f;
            float scale = 1f;
            for (int i = 0; i < stim.Count; i++)
            {
                sum += stim[i] * scale;
                scale *= DiminishPerHole;
            }

            return Mathf.Clamp(sum, MaxNippleWorkPenalty, 0f);
        }

        static void CollectChainHolePenalties(Pawn pawn, float workPerHole, float movePerHole,
            ref float workTotal, ref float moveTotal)
        {
            if (pawn?.health?.hediffSet?.hediffs == null) return;
            var seen = new HashSet<int>();
            foreach (Hediff h in pawn.health.hediffSet.hediffs)
            {
                if (h is not Hediff_Piercing p || !p.HasJewelry || p.ChainGroupId == 0) continue;
                if (!PiercingJewelryHelper.IsChainJewelry(p.jewelryDef)) continue;
                if (!seen.Add(p.ChainGroupId)) continue;

                int maxEnd = 0;
                foreach (Hediff h2 in pawn.health.hediffSet.hediffs)
                {
                    if (h2 is not Hediff_Piercing p2 || p2.ChainGroupId != p.ChainGroupId) continue;
                    int end = Mathf.Max(0, p2.ChainRouteStartIndex) + EffectiveStimHoles(p2);
                    if (end > maxEnd) maxEnd = end;
                }

                for (int i = 0; i < maxEnd; i++)
                {
                    float w = Mathf.Pow(DiminishPerHole, i);
                    if (workPerHole != 0f) workTotal += workPerHole * w;
                    if (movePerHole != 0f) moveTotal += movePerHole * w;
                }
            }
        }
    }
}