using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace BodyFluid.KCD;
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
        public const float VchChainRestPain = 0.018f;
        public const float VchChainPullPain = 0.045f;
        public const float VchChainSexSatisfactionBonus = 0.12f;
        public const float VchChainMovePenalty = -0.04f;
        public const float VchChainMeleePenalty = -0.08f;

        // 4.7 材质共鸣（绝不改产奶/产液产量）
        public const float BioTaijiTolerancePerResonantPiercing = 3.5f;
        public const float MaxBioTaijiEquilibriumToleranceBonus = 10f;
        public const float GoldJadeSocialImpactPerPiercing = 0.025f;
        public const float MaxGoldJadeSocialImpactBonus = 0.12f;
        public const float GoldJadePawnBeautyPerPiercing = 0.15f;
        public const float MaxGoldJadePawnBeautyBonus = 0.60f;
        public const float HeavyMetalSuppressionPerPiercing = 0.03f;
        public const float MaxHeavyMetalSuppressionBonus = 0.15f;

        static readonly StatDef StatVulnerability = DefDatabase<StatDef>.GetNamedSilentFail("Vulnerability");
        static readonly StatDef StatSexSatisfaction = DefDatabase<StatDef>.GetNamedSilentFail("SexSatisfaction");
        static readonly StatDef StatSexFrequency = DefDatabase<StatDef>.GetNamedSilentFail("SexFrequency");
        static readonly StatDef StatSexAbility = DefDatabase<StatDef>.GetNamedSilentFail("SexAbility");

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
            if (PiercingSiteJewelryEffectExtension.ForHediff(def) is { } ext)
                return ext.siteKind;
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
            if (jewelry?.GetModExtension<JewelryExtension>() is not { } ext) return false;
            return ext.grantsVulnerability;
        }

        public static bool JewelryGrantsSexualStat(ThingDef jewelry)
        {
            if (jewelry?.GetModExtension<JewelryExtension>() is not { } ext) return false;
            return ext.grantsSexualStats;
        }

        public static bool SiteAllowsHealedSex(HediffDef piercingDef)
            => PiercingSiteJewelryEffectExtension.ForHediff(piercingDef)?.allowsHealedSexStats ?? false;

        public static bool JewelryHasHealedPain(ThingDef jewelry)
        {
            if (jewelry?.GetModExtension<JewelryExtension>() is not { } ext) return false;
            if (ext.healedPain) return true;
            if (ext.painFactor > 1.05f) return true;
            return ext.painFloorFraction > 0f;
        }

        public static bool IsVchChainWorn(Hediff_Piercing piercing)
        {
            if (piercing == null || !piercing.HasJewelry) return false;
            if (BodyModExtension.IsBotched(piercing.def)) return false;
            if (PiercingSiteJewelryEffectExtension.ForHediff(piercing.def)?.vchChainPullEffect != true) return false;
            return PiercingJewelryHelper.IsChainJewelry(piercing.jewelryDef);
        }

        public static bool PawnWearsVchChain(Pawn pawn)
        {
            if (pawn?.health?.hediffSet?.hediffs == null) return false;
            foreach (Hediff h in pawn.health.hediffSet.hediffs)
            {
                if (h is Hediff_Piercing p && IsVchChainWorn(p)) return true;
            }
            return false;
        }

        public static bool PawnIsWalkingOrFighting(Pawn pawn)
        {
            if (pawn == null) return false;
            if (pawn.pather?.Moving == true) return true;
            if (pawn.CurJobDef == JobDefOf.AttackMelee || pawn.CurJobDef == JobDefOf.AttackStatic) return true;
            if (pawn.stances?.FullBodyBusy == true) return true;
            return pawn.mindState?.meleeThreat != null;
        }

        public static bool VchChainPullActive(Hediff_Piercing piercing)
            => IsVchChainWorn(piercing) && PawnIsWalkingOrFighting(piercing.pawn);

        public static HediffStage ApplyStageRules(Hediff_Piercing piercing, HediffStage stage, bool scaledByJewelry)
        {
            if (stage == null) return null;

            var copy = CloneStage(stage);
            bool botched = BodyModExtension.IsBotched(piercing.def);
            bool healed = IsHealedForJewelryEffects(piercing);
            bool hasJewelry = piercing.HasJewelry;
            float holeMul = hasJewelry ? HoleEffectMultiplier(piercing) : 0f;

            ApplyPainRules(piercing, copy, botched, healed, hasJewelry, scaledByJewelry, holeMul);
            if (!botched && VchChainPullActive(piercing))
                copy.painOffset = Mathf.Max(copy.painOffset, VchChainPullPain);

            if (!hasJewelry || !healed)
            {
                copy.statOffsets = null;
                copy.capMods = null;
                return copy;
            }

            FilterStatOffsets(piercing, copy, holeMul);
            BoostVchChainSexSatisfaction(piercing, copy);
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
                else if (IsVchChainWorn(piercing))
                    stage.painOffset = VchChainPullActive(piercing) ? VchChainPullPain : VchChainRestPain;
                else if (SiteKind(piercing.def) == PiercingSiteKind.Nipple)
                    stage.painOffset = Mathf.Max(stage.painOffset, 0.003f * holeMul);
                else if (!JewelryHasHealedPain(piercing.jewelryDef))
                    stage.painOffset = Mathf.Min(stage.painOffset, 0.002f * holeMul);
            }
        }

        static void BoostVchChainSexSatisfaction(Hediff_Piercing piercing, HediffStage stage)
        {
            if (!IsVchChainWorn(piercing) || stage == null) return;

            StatDef sex = DefDatabase<StatDef>.GetNamedSilentFail("SexSatisfaction");
            if (sex == null) return;

            stage.statOffsets ??= new List<StatModifier>();
            for (int i = 0; i < stage.statOffsets.Count; i++)
            {
                StatModifier mod = stage.statOffsets[i];
                if (mod?.stat != sex) continue;
                mod.value += VchChainSexSatisfactionBonus;
                return;
            }

            stage.statOffsets.Add(new StatModifier { stat = sex, value = VchChainSexSatisfactionBonus });
        }

        static void FilterStatOffsets(Hediff_Piercing piercing, HediffStage stage, float holeMul)
        {
            if (stage.statOffsets == null || stage.statOffsets.Count == 0) return;

            PiercingSiteKind kind = SiteKind(piercing.def);
            ThingDef jewelry = piercing.jewelryDef;
            var kept = new List<StatModifier>();

            foreach (StatModifier mod in stage.statOffsets)
            {
                if (StatVulnerability != null && mod.stat == StatVulnerability && !JewelryAllowsVulnerability(jewelry))
                    continue;

                bool fromJewelry = JewelryGrantsSexualStat(jewelry)
                    && (mod.stat == StatSexSatisfaction || mod.stat == StatSexFrequency || mod.stat == StatSexAbility);
                bool fromSite = SiteAllowsHealedSex(piercing.def)
                    && (mod.stat == StatSexSatisfaction || mod.stat == StatSexFrequency || mod.stat == StatSexAbility);

                if (mod.stat == StatSexSatisfaction || mod.stat == StatSexFrequency || mod.stat == StatSexAbility)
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

        static readonly Func<HediffStage, HediffStage> ShallowCloneStage = CreateShallowCloneStage();
        static readonly List<float> NipplePenaltyScratch = new();
        static readonly Dictionary<int, int> ChainMaxEndScratch = new();

        static Func<HediffStage, HediffStage> CreateShallowCloneStage()
        {
            var method = typeof(object).GetMethod("MemberwiseClone",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            var source = System.Linq.Expressions.Expression.Parameter(typeof(HediffStage), "source");
            var body = System.Linq.Expressions.Expression.Convert(
                System.Linq.Expressions.Expression.Call(source, method), typeof(HediffStage));
            return System.Linq.Expressions.Expression.Lambda<Func<HediffStage, HediffStage>>(body, source).Compile();
        }

        public static HediffStage CloneStage(HediffStage source)
        {
            if (source == null) return null;
            HediffStage stage = ShallowCloneStage(source);
            if (source.statOffsets != null)
            {
                stage.statOffsets = new List<StatModifier>(source.statOffsets.Count);
                foreach (StatModifier m in source.statOffsets)
                    stage.statOffsets.Add(new StatModifier { stat = m.stat, value = m.value });
            }

            if (source.capMods != null)
            {
                stage.capMods = new List<PawnCapacityModifier>(source.capMods.Count);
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
            if (PawnWearsVchChain(pawn))
                total += VchChainMovePenalty;
            return Mathf.Clamp(total, MaxChainMovePenalty + VchChainMovePenalty, 0f);
        }

        public static float VchChainMeleePenaltyTotal(Pawn pawn)
            => PawnWearsVchChain(pawn) ? VchChainMeleePenalty : 0f;

        /// <summary>
        /// 4.7 生物太极阴阳均衡容差加成：已愈合且材质为 Bioferrite 或灵能/超凡材质（Eltex / 高灵能灵敏材质）的穿孔，
        /// 每件提供适度容差加成，封顶 +10f（绝不改产奶/产液产量）。
        /// </summary>
        public static float GetBioTaijiEquilibriumToleranceBonus(Pawn pawn)
        {
            if (pawn?.health?.hediffSet?.hediffs == null) return 0f;
            float bonus = 0f;
            List<Hediff> hediffs = pawn.health.hediffSet.hediffs;
            for (int i = 0; i < hediffs.Count; i++)
            {
                if (hediffs[i] is not Hediff_Piercing p || !p.HasJewelry || !IsHealedForJewelryEffects(p)) continue;
                if (BodyModExtension.IsBotched(p.def) || p.IsChainLinkSlave) continue;
                if (!IsPsychicOrBioferriteStuff(p.jewelryStuff)) continue;
                bonus += BioTaijiTolerancePerResonantPiercing;
                if (bonus >= MaxBioTaijiEquilibriumToleranceBonus)
                    return MaxBioTaijiEquilibriumToleranceBonus;
            }
            return bonus;
        }

        public static bool IsPsychicOrBioferriteStuff(ThingDef stuff)
        {
            if (stuff == null) return false;
            string dn = stuff.defName ?? "";
            if (dn == "Bioferrite" || dn == "Eltex") return true;
            if (dn.IndexOf("Bioferrite", StringComparison.OrdinalIgnoreCase) >= 0
                || dn.IndexOf("Eltex", StringComparison.OrdinalIgnoreCase) >= 0
                || dn.IndexOf("Psychic", StringComparison.OrdinalIgnoreCase) >= 0
                || dn.IndexOf("Archotech", StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
            var offsets = stuff.stuffProps?.statOffsets;
            if (offsets != null)
            {
                for (int i = 0; i < offsets.Count; i++)
                {
                    if (offsets[i]?.stat == StatDefOf.PsychicSensitivity && offsets[i].value > 0f)
                        return true;
                }
            }
            return false;
        }

        /// <summary>4.7 黄金/玉石材质穿孔带来的社交影响微增（已愈合、非失误、绝不改产量）。</summary>
        public static float GoldJadeSocialImpactBonus(Pawn pawn)
        {
            int count = CountHealedStuffPiercings(pawn, IsGoldOrJadeStuff);
            if (count <= 0) return 0f;
            return Mathf.Min(MaxGoldJadeSocialImpactBonus, count * GoldJadeSocialImpactPerPiercing);
        }

        /// <summary>4.7 黄金/玉石材质穿孔带来的个人美观度微增（已愈合、非失误、绝不改产量）。</summary>
        public static float GoldJadePawnBeautyBonus(Pawn pawn)
        {
            int count = CountHealedStuffPiercings(pawn, IsGoldOrJadeStuff);
            if (count <= 0) return 0f;
            return Mathf.Min(MaxGoldJadePawnBeautyBonus, count * GoldJadePawnBeautyPerPiercing);
        }

        /// <summary>4.7 玻璃钢/铀材质穿孔对奴隶压制稳定度的额外加成（已愈合、非失误、绝不改产量）。</summary>
        public static float HeavyMetalSuppressionBonus(Pawn pawn)
        {
            int count = CountHealedStuffPiercings(pawn, IsPlasteelOrUraniumStuff);
            if (count <= 0) return 0f;
            return Mathf.Min(MaxHeavyMetalSuppressionBonus, count * HeavyMetalSuppressionPerPiercing);
        }

        public static bool IsGoldOrJadeStuff(ThingDef stuff)
        {
            if (stuff == null) return false;
            return stuff == ThingDefOf.Gold || stuff == ThingDefOf.Jade
                || stuff.defName == "Gold" || stuff.defName == "Jade";
        }

        public static bool IsPlasteelOrUraniumStuff(ThingDef stuff)
        {
            if (stuff == null) return false;
            return stuff == ThingDefOf.Plasteel || stuff == ThingDefOf.Uranium
                || stuff.defName == "Plasteel" || stuff.defName == "Uranium";
        }

        static int CountHealedStuffPiercings(Pawn pawn, Func<ThingDef, bool> stuffMatch)
        {
            if (pawn?.health?.hediffSet?.hediffs == null || stuffMatch == null) return 0;
            int count = 0;
            List<Hediff> hediffs = pawn.health.hediffSet.hediffs;
            for (int i = 0; i < hediffs.Count; i++)
            {
                if (hediffs[i] is not Hediff_Piercing p || !p.HasJewelry || !IsHealedForJewelryEffects(p)) continue;
                if (BodyModExtension.IsBotched(p.def) || p.IsChainLinkSlave) continue;
                if (stuffMatch(p.jewelryStuff)) count++;
            }
            return count;
        }

        public static bool IsPartnerOrSpouse(Pawn a, Pawn b)
        {
            if (a == null || b == null || a == b) return false;
            return LovePartnerRelationUtility.LovePartnerRelationExists(a, b);
        }

        public static float NippleJewelryWorkPenalty(Pawn pawn)
        {
            if (pawn?.health?.hediffSet?.hediffs == null) return 0f;
            NipplePenaltyScratch.Clear();
            foreach (Hediff h in pawn.health.hediffSet.hediffs)
            {
                if (h is not Hediff_Piercing p || !p.HasJewelry || !IsHealedForJewelryEffects(p)) continue;
                if (SiteKind(p.def) != PiercingSiteKind.Nipple) continue;
                if (PiercingJewelryHelper.IsChainJewelry(p.jewelryDef)) continue;
                NipplePenaltyScratch.Add(NippleWorkPenaltyPerHole * HoleEffectMultiplier(p));
            }

            if (NipplePenaltyScratch.Count == 0) return 0f;
            NipplePenaltyScratch.Sort((a, b) => Mathf.Abs(b).CompareTo(Mathf.Abs(a)));
            float sum = 0f;
            float scale = 1f;
            for (int i = 0; i < NipplePenaltyScratch.Count; i++)
            {
                sum += NipplePenaltyScratch[i] * scale;
                scale *= DiminishPerHole;
            }

            return Mathf.Clamp(sum, MaxNippleWorkPenalty, 0f);
        }

        static void CollectChainHolePenalties(Pawn pawn, float workPerHole, float movePerHole,
            ref float workTotal, ref float moveTotal)
        {
            if (pawn?.health?.hediffSet?.hediffs == null) return;
            ChainMaxEndScratch.Clear();
            foreach (Hediff h in pawn.health.hediffSet.hediffs)
            {
                if (h is not Hediff_Piercing p || !p.HasJewelry || p.ChainGroupId == 0) continue;
                if (!PiercingJewelryHelper.IsChainJewelry(p.jewelryDef)) continue;
                int end = Mathf.Max(0, p.ChainRouteStartIndex) + EffectiveStimHoles(p);
                if (!ChainMaxEndScratch.TryGetValue(p.ChainGroupId, out int cur) || end > cur)
                    ChainMaxEndScratch[p.ChainGroupId] = end;
            }

            foreach (KeyValuePair<int, int> kv in ChainMaxEndScratch)
            {
                for (int i = 0; i < kv.Value; i++)
                {
                    float w = Mathf.Pow(DiminishPerHole, i);
                    if (workPerHole != 0f) workTotal += workPerHole * w;
                    if (movePerHole != 0f) moveTotal += movePerHole * w;
                }
            }
        }
    }
