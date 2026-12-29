using System;
using System.Collections.Generic;
using BodyFluid.Core;
using RimWorld;
using rjw;
using UnityEngine;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.RJW;

/// <summary>
/// 阴茎 / 阴道 / 肛门 RJW 原生参数统一查询扩展：
/// 产液资格、原生尺寸/重量、标签特性、移植磨合、动态腔室容量、隐私 revealed 同步与面板摘要。
/// </summary>
public static class RJWSexPartExtensions
{
    public static bool CanRjwPenisProduceFluid(Hediff h)
    {
        if (h?.def is not HediffDef_SexPart d) return false;
        if (d.genitalFamily != GenitalFamily.Penis) return false;
        if (!d.produceFluidOnOrgasm || d.fluidMultiplier <= 0f) return false;
        SexFluidDef fluid = (h is ISexPartHediff isp ? isp.GetPartComp()?.Fluid : null) ?? d.fluid;
        return fluid != null;
    }

    public static bool CanRjwVaginaProduceFluid(Hediff h)
    {
        if (h?.def is not HediffDef_SexPart d) return false;
        if (d.genitalFamily != GenitalFamily.Vagina) return false;
        if (!d.produceFluidOnOrgasm || d.fluidMultiplier <= 0f) return false;
        SexFluidDef fluid = (h is ISexPartHediff isp ? isp.GetPartComp()?.Fluid : null) ?? d.fluid;
        return fluid != null;
    }

    public static bool HasPartTag(Hediff h, string tag)
    {
        if (h?.def is not HediffDef_SexPart d || d.partTags == null || string.IsNullOrEmpty(tag))
            return false;
        for (int i = 0; i < d.partTags.Count; i++)
        {
            if (string.Equals(d.partTags[i], tag, StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    public static bool IsHighTechArtificial(Hediff h)
        => h?.def is HediffDef_SexPart d && d.addedPartProps is { solid: true, betterThanNatural: true };

    public static float GetPartEfficiencyMult(Hediff h)
    {
        if (h?.def is not HediffDef_SexPart d || d.addedPartProps == null)
            return 1f;
        return BreastVolumeMath.ComputePartEfficiencyFlowMult(d.addedPartProps.partEfficiency);
    }

    public static float GetEffectiveGenitalFluidAmount(Hediff h)
    {
        if (h is not ISexPartHediff isp) return 0f;
        HediffComp_SexPart comp = isp.GetPartComp();
        if (comp == null) return 0f;
        float amt = Mathf.Max(0f, comp.FluidAmount);
        if (amt <= 0f) return 0f;
        amt *= GetPartEfficiencyMult(h);
        if (comp.isTransplant)
            amt *= BreastVolumeMath.ComputeTransplantFlowMult(true, h.ageTicks);
        return amt;
    }

    /// <summary>读阴茎/阴道/肛门静息 Severity（防本模 ForceSize 正反馈）。</summary>
    public static float GetRestingOrificeSeverity(Pawn pawn, Hediff h)
    {
        if (h == null) return 0f;
        if (pawn != null && h is ISexPartHediff isp)
        {
            HediffComp_SexPart comp = isp.GetPartComp();
            if (comp != null && comp.HasForcedSize && RJWOrificeVisualSync.IsBodyFluidOwnedForce(pawn, h))
            {
                float body = Mathf.Max(0.01f, pawn.BodySize);
                return Mathf.Max(0f, comp.baseSize / body);
            }
        }
        return Mathf.Max(0f, h.Severity);
    }

    public static bool TryGetPenisMetrics(Pawn pawn, Hediff h, out float lengthCm, out float girthCm, out float weightG)
    {
        lengthCm = 0f;
        girthCm = 0f;
        weightG = 0f;
        if (pawn == null || h?.def == null) return false;
        float sev = Mathf.Max(0f, h.Severity);
        float body = Mathf.Max(0.01f, pawn.BodySize);
        bool okL = PartSizeCalculator.Internal.TryGetLength(h.def, sev, body, out lengthCm);
        bool okG = PartSizeCalculator.Internal.TryGetGirth(h.def, sev, body, out girthCm);
        if (okL && okG)
        {
            if (PartSizeCalculator.Internal.TryGetPenisWeight(h.def, lengthCm, girthCm, out float wKg) && wKg > 0f)
                weightG = wKg * 1000f;
            else
                weightG = RjwOrificeMath.ComputePenisWeightGrams(lengthCm, girthCm);
            return true;
        }
        return false;
    }

    public static bool TryGetVaginaRestingMetrics(Pawn pawn, Hediff h, out float lengthCm, out float girthCm)
    {
        lengthCm = 0f;
        girthCm = 0f;
        if (pawn == null || h?.def == null) return false;
        float sev = GetRestingOrificeSeverity(pawn, h);
        float body = Mathf.Max(0.01f, pawn.BodySize);
        bool okL = PartSizeCalculator.Internal.TryGetLength(h.def, sev, body, out lengthCm);
        bool okG = PartSizeCalculator.Internal.TryGetGirth(h.def, sev, body, out girthCm);
        return okL && okG;
    }

    public static bool TryGetAnusRestingGirth(Pawn pawn, Hediff h, out float girthCm)
    {
        girthCm = 0f;
        if (pawn == null || h?.def == null) return false;
        float sev = GetRestingOrificeSeverity(pawn, h);
        float body = Mathf.Max(0.01f, pawn.BodySize);
        return PartSizeCalculator.Internal.TryGetGirth(h.def, sev, body, out girthCm);
    }

    public static Hediff FindPrimaryPart(Pawn pawn, GenitalFamily family)
    {
        if (pawn?.health?.hediffSet == null) return null;
        IReadOnlyList<Hediff> parts;
        try { parts = pawn.GetAllSexPartsCached(); }
        catch { return null; }
        if (parts == null || parts.Count == 0) return null;

        Hediff best = null;
        float bestSev = -1f;
        for (int i = 0; i < parts.Count; i++)
        {
            Hediff h = parts[i];
            if (h?.def is not HediffDef_SexPart d || d.genitalFamily != family) continue;
            if (h.Severity > bestSev)
            {
                bestSev = h.Severity;
                best = h;
            }
        }
        return best;
    }

    public static float GetDynamicWombCapacityMl(Pawn pawn, float pregnancyProgress01)
    {
        if (pawn == null) return AnatomyRoutingMath.UterusNonPregnantMaxMl;
        Hediff vag = FindPrimaryPart(pawn, GenitalFamily.Vagina);
        float lengthCm = 0f;
        float girthCm = 0f;
        bool resizableOrDeep = false;
        if (vag != null)
        {
            TryGetVaginaRestingMetrics(pawn, vag, out lengthCm, out girthCm);
            resizableOrDeep = HasPartTag(vag, "Resizable") || HasPartTag(vag, "Deep");
        }
        return RjwOrificeMath.ComputeWombCapacityMl(lengthCm, girthCm, pawn.BodySize, pregnancyProgress01, resizableOrDeep)
            * RjwOrificeMath.ComputeSlimeChamberCapacityMult(IsSlimePawn(pawn))
            * BodyFluid.Compat.GonadzCompat.GetWombCountScale(pawn);
    }

    public static float GetDynamicRectumCapacityMl(Pawn pawn)
    {
        if (pawn == null) return AnatomyRoutingMath.RectumMaxMl;
        Hediff anus = FindPrimaryPart(pawn, GenitalFamily.Anus);
        float girthCm = 0f;
        bool resizableOrDeep = false;
        if (anus != null)
        {
            TryGetAnusRestingGirth(pawn, anus, out girthCm);
            resizableOrDeep = HasPartTag(anus, "Resizable") || HasPartTag(anus, "Deep");
        }
        return RjwOrificeMath.ComputeRectumCapacityMl(girthCm, pawn.BodySize, resizableOrDeep)
            * RjwOrificeMath.ComputeSlimeChamberCapacityMult(IsSlimePawn(pawn));
    }

    public static float GetChamberInfectionRiskMult(Pawn pawn, FluidInfusionChamber chamber)
    {
        if (pawn == null) return 1f;
        if (IsSlimePawn(pawn)) return 0f;
        Hediff part = chamber switch
        {
            FluidInfusionChamber.Womb => FindPrimaryPart(pawn, GenitalFamily.Vagina),
            FluidInfusionChamber.Anus => FindPrimaryPart(pawn, GenitalFamily.Anus),
            _ => null,
        };
        if (part == null) return 1f;
        return RjwOrificeMath.ComputeInfectionRiskMult(
            IsHighTechArtificial(part),
            HasPartTag(part, "STDImmune"));
    }

    public static float GetChamberLeakRateMult(Pawn pawn, FluidInfusionChamber chamber)
    {
        if (pawn == null) return 1f;
        Hediff part = chamber switch
        {
            FluidInfusionChamber.Womb => FindPrimaryPart(pawn, GenitalFamily.Vagina),
            FluidInfusionChamber.Anus => FindPrimaryPart(pawn, GenitalFamily.Anus),
            _ => null,
        };
        if (part == null) return 1f;
        return RjwOrificeMath.ComputeLeakRateMult(
            HasPartTag(part, "Resizable"),
            HasPartTag(part, "Deep"),
            HasPartTag(part, "Tight"),
            HasPartTag(part, "Loose"));
    }

    public static float GetChamberFlowSpeedMult(Pawn pawn, FluidInfusionChamber chamber)
    {
        if (pawn == null) return 1f;
        Hediff part = chamber switch
        {
            FluidInfusionChamber.Womb => FindPrimaryPart(pawn, GenitalFamily.Vagina),
            FluidInfusionChamber.Anus => FindPrimaryPart(pawn, GenitalFamily.Anus),
            _ => null,
        };
        return RjwOrificeMath.ComputeChamberFlowSpeedMult(part != null && HasPartTag(part, "Loose"));
    }

    public static SexFluidDef ResolveSexFluidDef(Pawn source, InfusedFluidKind kind)
    {
        if (source != null)
        {
            if (kind == InfusedFluidKind.Cum && FindPrimaryPart(source, GenitalFamily.Penis) is ISexPartHediff pIsp && pIsp.GetPartComp()?.Fluid is { } pf)
                return pf;
            if (kind == InfusedFluidKind.GirlCum && FindPrimaryPart(source, GenitalFamily.Vagina) is ISexPartHediff vIsp && vIsp.GetPartComp()?.Fluid is { } vf)
                return vf;
            if (kind == InfusedFluidKind.Milk)
            {
                var breasts = source.GetBreastsCached();
                if (breasts != null)
                {
                    for (int i = 0; i < breasts.Count; i++)
                    {
                        if (breasts[i] is ISexPartHediff bIsp && BreastPoolExtensions.CanBreastHediffLactate(breasts[i]) && bIsp.GetPartComp()?.Fluid is { } bf)
                            return bf;
                    }
                }
            }
        }
        return kind switch
        {
            InfusedFluidKind.Cum => DefDatabase<SexFluidDef>.GetNamedSilentFail("Cum"),
            InfusedFluidKind.GirlCum => DefDatabase<SexFluidDef>.GetNamedSilentFail("GirlCum"),
            InfusedFluidKind.Milk => DefDatabase<SexFluidDef>.GetNamedSilentFail("Milk"),
            _ => null,
        };
    }

    public static ThingDef ResolveLeakFilthDef(Pawn pawn, InfusedFluidKind kind, Pawn source = null)
    {
        ThingDef rjwFilth = ResolveSexFluidDef(source ?? pawn, kind)?.filth;
        if (rjwFilth != null) return rjwFilth;
        return kind switch
        {
            InfusedFluidKind.Milk => BodyFluidDefOf.BodyFluid_HumanMilkFilth ?? ThingDefOf.Filth_Dirt,
            _ => ThingDefOf.Filth_Dirt,
        };
    }

    static System.Reflection.FieldInfo _sexFluidColorField;
    static bool _sexFluidColorResolved;
    static PawnCapacityDef _metabolismDef;
    static bool _metabolismResolved;

    public static float GetMetabolismLevel(Pawn pawn)
    {
        if (pawn?.health?.capacities == null) return 1f;
        if (!_metabolismResolved)
        {
            _metabolismDef = DefDatabase<PawnCapacityDef>.GetNamedSilentFail("Metabolism");
            _metabolismResolved = true;
        }
        return _metabolismDef != null ? pawn.health.capacities.GetLevel(_metabolismDef) : 1f;
    }

    public static Color ResolveFluidColorOverride(Pawn source, InfusedFluidKind kind, Color fallback)
    {
        SexFluidDef f = ResolveSexFluidDef(source, kind);
        if (f == null) return fallback;
        try
        {
            if (!_sexFluidColorResolved)
            {
                _sexFluidColorField = typeof(SexFluidDef).GetField("color");
                _sexFluidColorResolved = true;
            }
            object val = _sexFluidColorField?.GetValue(f);
            if (val != null)
            {
                var t = val.GetType();
                float r = System.Convert.ToSingle(t.GetField("r")?.GetValue(val) ?? 1f);
                float g = System.Convert.ToSingle(t.GetField("g")?.GetValue(val) ?? 1f);
                float b = System.Convert.ToSingle(t.GetField("b")?.GetValue(val) ?? 1f);
                float a = System.Convert.ToSingle(t.GetField("a")?.GetValue(val) ?? 1f);
                if (r < 0.98f || g < 0.98f || b < 0.98f)
                    return new Color(r, g, b, a);
            }
        }
        catch { }
        return fallback;
    }

    public static bool DoesFluidQuenchThirst(Pawn source, InfusedFluidKind kind)
    {
        SexFluidDef f = ResolveSexFluidDef(source, kind);
        if (f != null) return f.quenchesThirst;
        return kind is InfusedFluidKind.Milk or InfusedFluidKind.GirlCum;
    }

    public static bool CanIngestThroughAnyOrifice(Pawn source, InfusedFluidKind kind)
        => ResolveSexFluidDef(source, kind)?.ingestThroughAnyOrifice == true;

    public static void TryTriggerSexFluidIngestionDoers(Pawn recipient, InfusedFluidKind kind, float absorbedMl, Pawn source)
    {
        if (recipient == null || absorbedMl <= 0f) return;
        SexFluidDef fluid = ResolveSexFluidDef(source, kind);
        if (fluid?.ingestionDoers == null || fluid.ingestionDoers.Count == 0) return;

        ISexPartHediff fromPart = null;
        if (source != null)
        {
            GenitalFamily fam = kind switch
            {
                InfusedFluidKind.Cum => GenitalFamily.Penis,
                InfusedFluidKind.GirlCum => GenitalFamily.Vagina,
                InfusedFluidKind.Milk => GenitalFamily.Breasts,
                _ => GenitalFamily.Undefined,
            };
            if (fam != GenitalFamily.Undefined)
                fromPart = FindPrimaryPart(source, fam) as ISexPartHediff;
        }

        float amount = absorbedMl / 10f;
        for (int i = 0; i < fluid.ingestionDoers.Count; i++)
        {
            try { fluid.ingestionDoers[i]?.Ingested(recipient, fluid, amount, fromPart, null); }
            catch (Exception ex)
            {
                Log.WarningOnce($"[BodyFluid] SexFluidDef.ingestionDoers failed for {fluid.defName}: {ex.Message}", 0x5A1D01);
            }
        }
    }

    public static bool IsDemonPawn(Pawn pawn) => pawn?.GetRJWPawnData()?.isDemon == true;

    public static bool IsSlimePawn(Pawn pawn) => pawn?.GetRJWPawnData()?.isSlime == true;

    public static float GetRaceSexDrive(Pawn pawn) => pawn?.GetRJWPawnData()?.raceSexDrive ?? 1f;

    public static float GetFeelingBrokenSeverity(Pawn pawn)
    {
        if (pawn?.health?.hediffSet == null || xxx.feelingBroken == null) return 0f;
        return pawn.health.hediffSet.GetFirstHediffOfDef(xxx.feelingBroken)?.Severity ?? 0f;
    }

    public static void TryAddFeelingBroken(Pawn pawn, float delta)
    {
        if (pawn?.health?.hediffSet == null || xxx.feelingBroken == null || delta <= 0f) return;
        Hediff existing = pawn.health.hediffSet.GetFirstHediffOfDef(xxx.feelingBroken);
        if (existing == null)
        {
            existing = HediffMaker.MakeHediff(xxx.feelingBroken, pawn);
            existing.Severity = Mathf.Clamp01(delta);
            pawn.health.AddHediff(existing);
        }
        else
        {
            existing.Severity = Mathf.Clamp01(existing.Severity + delta);
        }
    }

    public static float GetNeedSexLevel(Pawn pawn)
    {
        Need_Sex sexNeed = pawn?.needs?.TryGetNeed<Need_Sex>();
        return sexNeed != null ? sexNeed.CurLevel : -1f;
    }

    public static bool IsDesignatedComfortOrBreeding(Pawn pawn)
        => pawn != null && (pawn.IsDesignatedComfort() || pawn.IsDesignatedBreeding());

    public static string BuildRjwDesignationBadge(Pawn pawn)
    {
        if (pawn == null) return null;
        var list = new List<string>(3);
        if (pawn.IsDesignatedComfort()) list.Add("BodyFluid.UiRjwDesigComfort".Translate().ToString());
        if (pawn.IsDesignatedService()) list.Add("BodyFluid.UiRjwDesigService".Translate().ToString());
        if (pawn.IsDesignatedBreeding()) list.Add("BodyFluid.UiRjwDesigBreeding".Translate().ToString());
        return list.Count > 0 ? string.Join(" · ", list) : null;
    }

    public static bool HasAnyFertilityTogglePart(Pawn pawn)
    {
        if (pawn?.health?.hediffSet == null) return false;
        IReadOnlyList<Hediff> parts;
        try { parts = pawn.GetAllSexPartsCached(); }
        catch { return false; }
        if (parts == null) return false;
        for (int i = 0; i < parts.Count; i++)
        {
            if (HasPartTag(parts[i], "FertilityToggle"))
                return true;
        }
        return false;
    }

    /// <summary>-1 = ImpregnationBlocker(禁用), 0 = 正常, 1 = FertilityEnhancer(增强)。</summary>
    public static int GetFertilityToggleState(Pawn pawn)
    {
        if (pawn?.health?.hediffSet == null) return 0;
        HediffDef blockerDef = DefDatabase<HediffDef>.GetNamedSilentFail("ImpregnationBlocker");
        if (blockerDef != null && pawn.health.hediffSet.HasHediff(blockerDef)) return -1;
        HediffDef enhancerDef = DefDatabase<HediffDef>.GetNamedSilentFail("FertilityEnhancer");
        if (enhancerDef != null && pawn.health.hediffSet.HasHediff(enhancerDef)) return 1;
        return 0;
    }

    /// <summary>完全复用 RJW SexualityCardNG.ChangeFertility 三态切换逻辑。</summary>
    public static void CycleFertilityToggle(Pawn pawn)
    {
        if (pawn?.health?.hediffSet == null) return;
        BodyPartRecord genitalia = Genital_Helper.get_genitalsBPR(pawn);
        HediffDef blockerDef = DefDatabase<HediffDef>.GetNamedSilentFail("ImpregnationBlocker");
        HediffDef enhancerDef = DefDatabase<HediffDef>.GetNamedSilentFail("FertilityEnhancer");
        if (blockerDef == null || enhancerDef == null) return;

        Hediff blocker = pawn.health.hediffSet.GetFirstHediffOfDef(blockerDef);
        Hediff enhancer = pawn.health.hediffSet.GetFirstHediffOfDef(enhancerDef);
        if (blocker != null)
            pawn.health.RemoveHediff(blocker);
        else if (enhancer == null)
            pawn.health.AddHediff(enhancerDef, genitalia);
        else
        {
            pawn.health.RemoveHediff(enhancer);
            pawn.health.AddHediff(blockerDef, genitalia);
        }
    }

    public static bool HasMultipleOrPrehensileGenital(Pawn pawn)
    {
        if (pawn == null) return false;
        Hediff penis = FindPrimaryPart(pawn, GenitalFamily.Penis);
        if (penis != null && (HasPartTag(penis, "Multiple") || HasPartTag(penis, "Prehensile")))
            return true;
        Hediff vag = FindPrimaryPart(pawn, GenitalFamily.Vagina);
        return vag != null && (HasPartTag(vag, "Multiple") || HasPartTag(vag, "Prehensile"));
    }

    public static bool HasGlowingBreast(Pawn pawn)
    {
        var list = pawn?.GetBreastsCached();
        if (list == null) return false;
        for (int i = 0; i < list.Count; i++)
        {
            if (BreastPoolExtensions.CanBreastHediffLactate(list[i]) && HasPartTag(list[i], "Glowing"))
                return true;
        }
        return false;
    }

    public static void DiscoverParts(Pawn pawn, GenitalFamily family)
    {
        if (pawn?.health?.hediffSet == null) return;
        IReadOnlyList<Hediff> parts;
        try { parts = pawn.GetAllSexPartsCached(); }
        catch { return; }
        if (parts == null) return;
        for (int i = 0; i < parts.Count; i++)
        {
            Hediff h = parts[i];
            if (h?.def is not HediffDef_SexPart d || d.genitalFamily != family) continue;
            if (h is ISexPartHediff isp && isp.GetPartComp() is { discovered: false } comp)
                comp.discovered = true;
        }
    }

    public static void DiscoverGenitals(Pawn pawn)
    {
        DiscoverParts(pawn, GenitalFamily.Penis);
        DiscoverParts(pawn, GenitalFamily.Vagina);
    }

    public static void DiscoverAnus(Pawn pawn)
        => DiscoverParts(pawn, GenitalFamily.Anus);

    public static bool ArePartsHiddenByRjwPrivacy(Pawn pawn, GenitalFamily family)
    {
        if (pawn == null) return false;
        if (RJWSettings.ShowRjwParts == RJWSettings.ShowParts.Hide) return true;
        if (RJWSettings.ShowRjwParts != RJWSettings.ShowParts.Known) return false;
        if (pawn.IsDesignatedHero() && pawn.IsHeroOwner()) return false;
        IReadOnlyList<Hediff> parts;
        try { parts = pawn.GetAllSexPartsCached(); }
        catch { return false; }
        if (parts == null || parts.Count == 0) return false;
        bool anyPart = false;
        for (int i = 0; i < parts.Count; i++)
        {
            Hediff h = parts[i];
            if (h?.def is not HediffDef_SexPart d || d.genitalFamily != family) continue;
            if (h is not ISexPartHediff isp) continue;
            HediffComp_SexPart comp = isp.GetPartComp();
            if (comp == null) continue;
            anyPart = true;
            if (comp.discovered) return false;
        }
        return anyPart;
    }

    public static string BuildPenisPhysicalSummary(Pawn pawn)
    {
        if (pawn == null) return null;
        if (ArePartsHiddenByRjwPrivacy(pawn, GenitalFamily.Penis))
            return "BodyFluid.UiPartPrivacyHidden".Translate();
        Hediff h = FindPrimaryPart(pawn, GenitalFamily.Penis);
        if (h == null) return null;

        var parts = new List<string>(5);
        if (TryGetPenisMetrics(pawn, h, out float len, out float girth, out float wtG))
            parts.Add("BodyFluid.UiPenisMetrics".Translate(len.ToString("F1"), girth.ToString("F1"), wtG.ToString("0")).ToString());

        AppendTags(parts, h);
        AppendTalentAndTransplant(parts, h, isPenis: true, isVagina: false);
        return parts.Count > 0 ? string.Join(" · ", parts) : null;
    }

    public static string BuildVaginaPhysicalSummary(Pawn pawn)
    {
        if (pawn == null) return null;
        if (ArePartsHiddenByRjwPrivacy(pawn, GenitalFamily.Vagina))
            return "BodyFluid.UiPartPrivacyHidden".Translate();
        Hediff h = FindPrimaryPart(pawn, GenitalFamily.Vagina);
        if (h == null) return null;

        var parts = new List<string>(5);
        if (TryGetVaginaRestingMetrics(pawn, h, out float len, out float restGirth))
        {
            bool hasCur = PartSizeCalculator.Internal.TryGetGirth(h.def, Mathf.Max(0f, h.Severity), Mathf.Max(0.01f, pawn.BodySize), out float curGirth);
            if (hasCur && curGirth - restGirth > 0.25f)
                parts.Add("BodyFluid.UiVaginaMetricsStretched".Translate(len.ToString("F1"), restGirth.ToString("F1"), curGirth.ToString("F1")).ToString());
            else
                parts.Add("BodyFluid.UiVaginaMetrics".Translate(len.ToString("F1"), restGirth.ToString("F1")).ToString());
        }

        AppendTags(parts, h);
        AppendTalentAndTransplant(parts, h, isPenis: false, isVagina: true);
        return parts.Count > 0 ? string.Join(" · ", parts) : null;
    }

    public static string BuildAnusPhysicalSummary(Pawn pawn)
    {
        if (pawn == null) return null;
        if (ArePartsHiddenByRjwPrivacy(pawn, GenitalFamily.Anus))
            return "BodyFluid.UiPartPrivacyHidden".Translate();
        Hediff h = FindPrimaryPart(pawn, GenitalFamily.Anus);
        if (h == null) return null;

        var parts = new List<string>(4);
        if (TryGetAnusRestingGirth(pawn, h, out float restGirth))
        {
            bool hasCur = PartSizeCalculator.Internal.TryGetGirth(h.def, Mathf.Max(0f, h.Severity), Mathf.Max(0.01f, pawn.BodySize), out float curGirth);
            if (hasCur && curGirth - restGirth > 0.25f)
                parts.Add("BodyFluid.UiAnusMetricsStretched".Translate(restGirth.ToString("F1"), curGirth.ToString("F1")).ToString());
            else
                parts.Add("BodyFluid.UiAnusMetrics".Translate(restGirth.ToString("F1")).ToString());
        }

        AppendTags(parts, h);
        AppendTalentAndTransplant(parts, h, isPenis: false, isVagina: false);
        return parts.Count > 0 ? string.Join(" · ", parts) : null;
    }

    static void AppendTags(List<string> parts, Hediff h)
    {
        var tags = new List<string>(4);
        if (HasPartTag(h, "Knotted")) tags.Add("BodyFluid.UiPartTagKnotted".Translate().ToString());
        if (HasPartTag(h, "Barbed")) tags.Add("BodyFluid.UiPartTagBarbed".Translate().ToString());
        if (HasPartTag(h, "Resizable")) tags.Add("BodyFluid.UiPartTagResizable".Translate().ToString());
        if (HasPartTag(h, "Deep")) tags.Add("BodyFluid.UiPartTagDeep".Translate().ToString());
        if (HasPartTag(h, "Tight")) tags.Add("BodyFluid.UiPartTagTight".Translate().ToString());
        if (HasPartTag(h, "Loose")) tags.Add("BodyFluid.UiPartTagLoose".Translate().ToString());
        if (HasPartTag(h, "Multiple")) tags.Add("BodyFluid.UiPartTagMultiple".Translate().ToString());
        if (HasPartTag(h, "Prehensile")) tags.Add("BodyFluid.UiPartTagPrehensile".Translate().ToString());
        if (HasPartTag(h, "Glowing")) tags.Add("BodyFluid.UiPartTagGlowing".Translate().ToString());
        if (HasPartTag(h, "STDImmune")) tags.Add("BodyFluid.UiPartTagStdImmune".Translate().ToString());
        if (tags.Count > 0)
            parts.Add(string.Join("/", tags));
    }

    static void AppendTalentAndTransplant(List<string> parts, Hediff h, bool isPenis, bool isVagina)
    {
        if (h is not ISexPartHediff isp || isp.GetPartComp() is not { } sc) return;
        if ((isPenis || isVagina) && sc.partFluidMultiplier >= 0f)
        {
            int tier = BreastVolumeMath.ClassifyFluidTalentTier(sc.partFluidMultiplier);
            string key = isPenis
                ? (tier < 0 ? "BodyFluid.UiSemenTalentWeak" : (tier > 0 ? "BodyFluid.UiSemenTalentHigh" : "BodyFluid.UiSemenTalentNormal"))
                : (tier < 0 ? "BodyFluid.UiVaginaTalentWeak" : (tier > 0 ? "BodyFluid.UiVaginaTalentHigh" : "BodyFluid.UiVaginaTalentNormal"));
            parts.Add(key.Translate(sc.partFluidMultiplier.ToString("F2")).ToString());
        }
        if (sc.isTransplant)
        {
            string raceLab = !string.IsNullOrEmpty(sc.originalOwnerRace)
                ? (DefDatabase<ThingDef>.GetNamedSilentFail(sc.originalOwnerRace)?.LabelCap.ToString() ?? sc.originalOwnerRace)
                : "BodyFluid.FluidAccessUnknownKeyholder".Translate().ToString();
            string origin = !string.IsNullOrEmpty(sc.previousOwner)
                ? "BodyFluid.UiBreastTransplantFrom".Translate(raceLab, sc.previousOwner).ToString()
                : "BodyFluid.UiBreastTransplantRaceOnly".Translate(raceLab).ToString();
            float prog = BreastVolumeMath.ComputeTransplantProgress01(true, h.ageTicks);
            if (prog < 0.999f)
                origin += " " + "BodyFluid.UiBreastTransplantAdapting".Translate(prog.ToStringPercent()).ToString();
            parts.Add(origin);
        }
    }
}
