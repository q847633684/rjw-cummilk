using System.Collections.Generic;
using System.Text;
using Cumpilation;
using Cumpilation.Cumflation;
using HarmonyLib;
using BodyFluid.Core;
using BodyFluid.RJW;
using RimWorld;
using rjw;
using UnityEngine;
using Verse;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

/// <summary>
/// 四分私处非 SexPart 状态同步与单一真相源：
/// 排精量/爱液量 100% 读取 RJW 原生 HediffComp_SexPart.FluidAmount，不另造第二套算量公式。
/// 阴茎产量由解剖节点睾丸直径在 GetFluidAmount 之后乘倍率；此处只补充活力、结扎、不应期、封口与供体清单。
/// </summary>
public static class GenitalStateSync
{
    const float SeverityEps = 0.02f;
    // 全仓统一体液 mL 基准（见 AnatomyRoutingMath）：1 单位精液(20 fluid)=10 mL，1 单位高潮液(20 fluid)=5 mL
    const float CumFluidToMlFactor = AnatomyRoutingMath.RjwFluidToCumMlFactor;
    const float GirlCumFluidToMlFactor = AnatomyRoutingMath.RjwFluidToGirlCumMlFactor;
    const float FluidPerUnit = AnatomyRoutingMath.RjwFluidPerUnit;

    static HediffDef _wetDef;
    static HediffDef WetDef => _wetDef ??= DefDatabase<HediffDef>.GetNamedSilentFail("Cumpilation_Wet");

    /// <summary>遵循 RJW 对应阴茎/阴道部位的可见性。</summary>
    public static bool IsGenitalStateVisible(Pawn pawn, bool isMalePart)
    {
        if (pawn?.health?.hediffSet == null) return false;
        BodyPartRecord genitalBpr = Genital_Helper.get_genitalsBPR(pawn);
        if (genitalBpr == null) return false;
        List<Hediff> parts = Genital_Helper.get_PartsHediffList(pawn, genitalBpr);
        if (parts == null || parts.Count == 0) return false;
        for (int i = 0; i < parts.Count; i++)
        {
            Hediff h = parts[i];
            if (isMalePart ? Genital_Helper.is_penis(h) : Genital_Helper.is_vagina(h))
                return h.Visible;
        }
        return false;
    }

    public static void Sync(Pawn pawn)
    {
        if (pawn?.health?.hediffSet == null) return;
        Comp_PawnAnatomy anatomy = pawn.GetAnatomyComp();
        if (!pawn.RaceProps.Humanlike || pawn.Dead)
        {
            ClearAll(pawn);
            return;
        }

        anatomy?.SyncFromRjwParts();
        RJWOrificeVisualSync.Sync(pawn);

        BodyPartRecord genitalBpr = Genital_Helper.get_genitalsBPR(pawn);
        if (genitalBpr == null)
        {
            ClearAll(pawn);
            return;
        }

        CountGenitals(pawn, genitalBpr, out int penisCount, out int vaginaCount);

        if (penisCount > 0)
        {
            Hediff_BodyFluidGenitalTestes testes = EnsureState<Hediff_BodyFluidGenitalTestes>(pawn, BodyFluidDefOf.BodyFluid_GenitalTestes, genitalBpr);
            if (testes != null)
            {
                float vitality = ComputeSpermVitality(pawn);
                float sev = vitality <= 0.001f ? 0.01f : Mathf.Clamp(vitality, 0.05f, 1f);
                SetSeveritySmooth(testes, sev);
            }

            Hediff_BodyFluidGenitalPenisState penisState = EnsureState<Hediff_BodyFluidGenitalPenisState>(pawn, BodyFluidDefOf.BodyFluid_GenitalPenisState, genitalBpr);
            if (penisState != null)
            {
                bool sealedNow = IsPenisSealed(pawn);
                float blueBalls = pawn.health.hediffSet.GetFirstHediffOfDef(DefOfs.Cumpilation_BlueBalls)?.Severity ?? 0f;
                Need_Sex sexNeed = pawn.needs?.TryGetNeed<Need_Sex>();
                float sev;
                if (sealedNow)
                    sev = 0.95f;
                else if (penisState.IsRefractoryNow)
                    sev = 0.70f;
                else if (blueBalls >= 0.30f || (sexNeed != null && sexNeed.CurLevel < 0.30f))
                    sev = 0.40f;
                else
                    sev = 0.05f;
                SetSeveritySmooth(penisState, sev);
            }
        }
        else
        {
            RemoveOfDef(pawn, BodyFluidDefOf.BodyFluid_GenitalTestes);
            RemoveOfDef(pawn, BodyFluidDefOf.BodyFluid_GenitalPenisState);
        }

        if (vaginaCount > 0)
        {
            Hediff_BodyFluidGenitalVulva vulva = EnsureState<Hediff_BodyFluidGenitalVulva>(pawn, BodyFluidDefOf.BodyFluid_GenitalVulva, genitalBpr);
            if (vulva != null)
            {
                float wet = WetDef != null ? (pawn.health.hediffSet.GetFirstHediffOfDef(WetDef)?.Severity ?? 0f) : 0f;
                SetSeveritySmooth(vulva, Mathf.Clamp(wet, 0.01f, 1f));
            }

            Hediff_BodyFluidGenitalVagina vagina = EnsureState<Hediff_BodyFluidGenitalVagina>(pawn, BodyFluidDefOf.BodyFluid_GenitalVagina, genitalBpr);
            if (vagina != null)
            {
                float cumf = CumflationUtility.TryGetCumflationHediff(pawn)?.Severity ?? 0f;
                bool sealedNow = IsVaginaSealed(pawn);
                float sev = (cumf >= 0.05f && sealedNow) ? 0.96f : Mathf.Clamp(cumf, 0.01f, 0.90f);
                SetSeveritySmooth(vagina, sev);
            }
        }
        else
        {
            RemoveOfDef(pawn, BodyFluidDefOf.BodyFluid_GenitalVulva);
            RemoveOfDef(pawn, BodyFluidDefOf.BodyFluid_GenitalVagina);
        }
    }

    public static void ClearAll(Pawn pawn)
    {
        if (pawn?.health?.hediffSet == null) return;
        RemoveOfDef(pawn, BodyFluidDefOf.BodyFluid_GenitalTestes);
        RemoveOfDef(pawn, BodyFluidDefOf.BodyFluid_GenitalPenisState);
        RemoveOfDef(pawn, BodyFluidDefOf.BodyFluid_GenitalVulva);
        RemoveOfDef(pawn, BodyFluidDefOf.BodyFluid_GenitalVagina);
        pawn.GetAnatomyComp()?.SyncFromRjwParts();
    }

    public static void OnOrgasm(Pawn pawn, bool forcedPump = false)
    {
        if (pawn?.health?.hediffSet == null || !pawn.RaceProps.Humanlike) return;
        var penisState = pawn.health.hediffSet.GetFirstHediffOfDef(BodyFluidDefOf.BodyFluid_GenitalPenisState) as Hediff_BodyFluidGenitalPenisState;
        penisState?.NotifyOrgasm(pawn, forcedPump);
        Sync(pawn);
    }

    public static bool IsInRefractoryCooldown(Pawn pawn)
    {
        var penisState = pawn?.health?.hediffSet?.GetFirstHediffOfDef(BodyFluidDefOf.BodyFluid_GenitalPenisState) as Hediff_BodyFluidGenitalPenisState;
        return penisState != null && penisState.IsRefractoryNow;
    }

    public static bool IsVasectomized(Pawn pawn)
    {
        return pawn?.GetAnatomyComp()?.IsAnyVasectomized() == true;
    }

    /// <summary>综合 RimWorld Fertility 属性与 RJW reproduction 生理能力。</summary>
    public static float GetPawnFertilityFactor(Pawn pawn)
    {
        if (pawn == null) return 0f;
        float statFert = StatDefOf.Fertility != null ? pawn.GetStatValue(StatDefOf.Fertility) : 1f;
        PawnCapacityDef rjwFert = DefDatabase<PawnCapacityDef>.GetNamedSilentFail("RJW_Fertility");
        float rjwRepro = rjwFert != null ? (pawn.health?.capacities?.GetLevel(rjwFert) ?? 1f) : 1f;
        float fert = StatDefOf.Fertility != null ? Mathf.Min(statFert, rjwRepro) : rjwRepro;
        if (fert <= 0.001f) return 0f;
        return Mathf.Clamp(fert, 0.05f, 1.35f);
    }

    /// <summary>实时精子活力（0..1）；结扎、无生育能力、Fertility 归零或无液假体返回 0。</summary>
    public static float ComputeSpermVitality(Pawn pawn)
    {
        if (pawn?.health?.hediffSet == null) return 0f;
        if (IsVasectomized(pawn)) return 0f;

        bool fertile = false;
        try { fertile = Genital_Helper.has_penis_fertile(pawn); }
        catch { fertile = false; }
        if (!fertile) return 0f;

        SamplePenisFluid(pawn, out float fluidAmount, out _, out int count);
        if (count <= 0 || fluidAmount <= 0.001f) return 0f;

        float fertilityFactor = GetPawnFertilityFactor(pawn);
        if (fertilityFactor <= 0.001f) return 0f;

        float health = pawn.health?.summaryHealth?.SummaryHealthPercent ?? 0.85f;
        float blueBalls = pawn.health.hediffSet.GetFirstHediffOfDef(DefOfs.Cumpilation_BlueBalls)?.Severity ?? 0f;
        float drained = pawn.health.hediffSet.GetFirstHediffOfDef(DefOfs.Cumpilation_Drained)?.Severity ?? 0f;
        int age = SexUtility.ScaleToHumanAge(pawn);
        float ageFactor = age > 55 ? Mathf.Clamp(1f - (age - 55) * 0.01f, 0.55f, 1f) : 1f;

        float raw = ((0.85f * health * ageFactor) + (0.15f * blueBalls) - (0.50f * drained)) * fertilityFactor;
        Comp_PawnAnatomy anatomy = pawn.GetAnatomyComp();
        if (anatomy != null)
        {
            float testisScale = anatomy.GetTestisVitalityScale();
            if (testisScale <= 0.001f) return 0f;
        }
        return Mathf.Clamp(raw, 0.10f, 1f);
    }

    public static string BuildTestesTip(Pawn pawn, Hediff_BodyFluidGenitalTestes testes)
    {
        if (pawn == null || testes == null) return null;
        var sb = new StringBuilder();
        SamplePenisFluid(pawn, out float fluidAmount, out SexFluidDef fluid, out int penisCount);
        float vitality = ComputeSpermVitality(pawn);
        float ml = fluidAmount * CumFluidToMlFactor;
        float units = fluidAmount / FluidPerUnit;
        string fluidLabel = fluid?.label ?? "BodyFluid.GenitalFluidUnknown".Translate().ToString();

        bool vas = IsVasectomized(pawn);
        sb.AppendLine("BodyFluid.GenitalTestes.Vitality".Translate(vitality.ToStringPercent()));
        if (vas)
            sb.AppendLine("BodyFluid.GenitalTestes.StatusVasectomized".Translate());
        else if (vitality <= 0.001f)
            sb.AppendLine("BodyFluid.GenitalTestes.StatusInfertile".Translate());
        else
            sb.AppendLine("BodyFluid.GenitalTestes.StatusNormal".Translate());

        if (!vas)
            sb.AppendLine("BodyFluid.GenitalTestes.Fertility".Translate(GetPawnFertilityFactor(pawn).ToStringPercent()));

        sb.AppendLine("BodyFluid.GenitalTestes.ExpectedOutput".Translate(fluidLabel, ml.ToString("F1"), units.ToString("F2")));
        if (penisCount > 1)
            sb.AppendLine("BodyFluid.GenitalTestes.PenisCount".Translate(penisCount));

        float blueBalls = pawn.health?.hediffSet?.GetFirstHediffOfDef(DefOfs.Cumpilation_BlueBalls)?.Severity ?? 0f;
        float drained = pawn.health?.hediffSet?.GetFirstHediffOfDef(DefOfs.Cumpilation_Drained)?.Severity ?? 0f;
        float latexMult = LatexAssimilationSystem.GetGenitalYieldMultiplier(pawn);
        if (blueBalls > 0.01f)
            sb.AppendLine("BodyFluid.GenitalTestes.BlueBalls".Translate(blueBalls.ToStringPercent()));
        if (drained > 0.01f)
            sb.AppendLine("BodyFluid.GenitalTestes.Drained".Translate(drained.ToStringPercent()));
        if (latexMult > 1.001f)
            sb.AppendLine("BodyFluid.GenitalTestes.LatexMult".Translate(latexMult.ToString("F2")));

        AppendGonadMeasureTips(pawn, sb, male: true);
        return sb.ToString().TrimEnd();
    }

    public static string BuildPenisStateTip(Pawn pawn, Hediff_BodyFluidGenitalPenisState state)
    {
        if (pawn == null || state == null) return null;
        var sb = new StringBuilder();
        if (state.IsRefractoryNow)
        {
            float mins = state.RemainingRefractoryTicks / (float)GenDate.TicksPerHour * 60f;
            sb.AppendLine("BodyFluid.GenitalPenis.Refractory".Translate(Mathf.CeilToInt(mins)));
        }
        else
        {
            sb.AppendLine("BodyFluid.GenitalPenis.Ready".Translate());
        }

        if (state.streakCount > 0)
            sb.AppendLine("BodyFluid.GenitalPenis.Streak".Translate(state.streakCount));

        sb.AppendLine("BodyFluid.GenitalPenis.Device".Translate(DescribePenisDevice(pawn)));
        return sb.ToString().TrimEnd();
    }

    public static string BuildVulvaTip(Pawn pawn, Hediff_BodyFluidGenitalVulva vulva)
    {
        if (pawn == null || vulva == null) return null;
        var sb = new StringBuilder();
        float wet = WetDef != null ? (pawn.health?.hediffSet?.GetFirstHediffOfDef(WetDef)?.Severity ?? 0f) : 0f;
        sb.AppendLine("BodyFluid.GenitalVulva.Wetness".Translate(wet.ToStringPercent()));

        SampleVaginaFluid(pawn, out float fluidAmount, out SexFluidDef fluid);
        float ml = fluidAmount * GirlCumFluidToMlFactor;
        float units = fluidAmount / FluidPerUnit;
        string fluidLabel = fluid?.label ?? "BodyFluid.GenitalFluidUnknown".Translate().ToString();
        sb.AppendLine("BodyFluid.GenitalVulva.ExpectedOutput".Translate(fluidLabel, ml.ToString("F1"), units.ToString("F2")));
        sb.AppendLine("BodyFluid.GenitalVulva.Seal".Translate(DescribeVaginaDevice(pawn)));
        return sb.ToString().TrimEnd();
    }

    public static string BuildVaginaTip(Pawn pawn, Hediff_BodyFluidGenitalVagina vagina)
    {
        if (pawn == null || vagina == null) return null;
        var sb = new StringBuilder();
        Hediff cumf = CumflationUtility.TryGetCumflationHediff(pawn);
        float sev = cumf?.Severity ?? 0f;
        sb.AppendLine("BodyFluid.GenitalVagina.Fill".Translate(sev.ToStringPercent()));
        sb.AppendLine("BodyFluid.GenitalVagina.Seal".Translate(DescribeVaginaDevice(pawn)));

        List<FluidSource> sources = cumf?.TryGetComp<HediffComp_SourceStorage>()?.sources;
        if (sources != null && sources.Count > 0)
        {
            sb.AppendLine("BodyFluid.GenitalVagina.DonorsHeader".Translate());
            for (int i = 0; i < sources.Count; i++)
            {
                FluidSource src = sources[i];
                if (src == null || src.amount <= 0.01f) continue;
                string who = src.pawn != null ? src.pawn.LabelShort : "BodyFluid.GenitalFluidUnknown".Translate().ToString();
                string fl = src.fluid?.label ?? "BodyFluid.GenitalFluidUnknown".Translate().ToString();
                float ml = src.amount * CumFluidToMlFactor;
                sb.AppendLine("BodyFluid.GenitalVagina.DonorLine".Translate(who, fl, ml.ToString("F1")));
            }
        }

        if (pawn.health?.hediffSet?.HasHediff(HediffDefOf.PregnantHuman) == true)
            sb.AppendLine("BodyFluid.GenitalVagina.Pregnant".Translate());
        else
            sb.AppendLine("BodyFluid.GenitalVagina.InseminationReady".Translate());

        AppendGonadMeasureTips(pawn, sb, male: false);
        return sb.ToString().TrimEnd();
    }

    static void AppendGonadMeasureTips(Pawn pawn, StringBuilder sb, bool male)
    {
        Comp_PawnAnatomy anatomy = pawn?.GetAnatomyComp();
        if (anatomy == null || sb == null) return;
        if (!anatomy.HasActiveNodes)
            anatomy.SyncFromRjwParts();

        if (male)
        {
            if (!anatomy.TryGetPairedGonads(Comp_PawnAnatomy.NodeLeftTestis, Comp_PawnAnatomy.NodeRightTestis,
                    out bool leftIntact, out float leftDiam, out bool rightIntact, out float rightDiam, out bool hasAny)
                || !hasAny)
                return;
            sb.AppendLine("BodyFluid.GenitalTestes.Diameter".Translate(
                FormatSideMeasure(leftIntact, leftDiam),
                FormatSideMeasure(rightIntact, rightDiam)));
            sb.AppendLine("BodyFluid.GenitalTestes.YieldMult".Translate(anatomy.GetTestisYieldMultiplier().ToString("F2")));
            AnatomyNodeInstance scrotum = anatomy.GetNode(Comp_PawnAnatomy.NodeScrotum);
            if (scrotum != null)
            {
                sb.AppendLine("BodyFluid.GenitalTestes.Scrotum".Translate(
                    scrotum.ResolvedSlack.ToString("F2"),
                    anatomy.GetScrotumVolumeMl().ToString("F0")));
            }
            return;
        }

        if (!anatomy.TryGetPairedGonads(Comp_PawnAnatomy.NodeLeftOvary, Comp_PawnAnatomy.NodeRightOvary,
                out bool ovaryLeftIntact, out float ovaryLeftDiam, out bool ovaryRightIntact, out float ovaryRightDiam, out bool hasOvary)
            || !hasOvary)
            return;
        sb.AppendLine("BodyFluid.GenitalVagina.OvaryDiameter".Translate(
            FormatSideMeasure(ovaryLeftIntact, ovaryLeftDiam),
            FormatSideMeasure(ovaryRightIntact, ovaryRightDiam)));
        sb.AppendLine("BodyFluid.GenitalVagina.OvaryFertility".Translate(anatomy.GetOvaryFertilityScale().ToStringPercent()));
    }

    static string FormatSideMeasure(bool intact, float diameterCm)
    {
        if (!intact) return "BodyFluid.GenitalGonad.Missing".Translate();
        return diameterCm.ToString("F1") + " cm";
    }

    static bool IsPenisSealed(Pawn pawn)
    {
        if (RjwBondageHelper.IsOtherGenitalChastityBlocking(pawn)) return true;
        Apparel pump = Comp_PortableGenitalPumpBase.GetWornGenitalPump(pawn, lockedOnly: true);
        if (pump != null && pump.TryGetComp<Comp_PortableCumPump>() is { AutoPump: false })
            return true;
        return false;
    }

    static bool IsVaginaSealed(Pawn pawn)
    {
        if (RjwBondageHelper.IsOtherGenitalChastityBlocking(pawn)) return true;
        Apparel pump = Comp_PortableGenitalPumpBase.GetWornGenitalPump(pawn, lockedOnly: true);
        if (pump != null && pump.TryGetComp<Comp_PortableVaginaPump>() is { AutoPump: false })
            return true;
        return false;
    }

    static string DescribePenisDevice(Pawn pawn)
    {
        if (RjwBondageHelper.IsOtherGenitalChastityBlocking(pawn))
            return "BodyFluid.GenitalDevice.Chastity".Translate();
        Apparel pump = FindGenitalPumpForDisplay(pawn);
        Comp_PortableCumPump cum = pump?.TryGetComp<Comp_PortableCumPump>();
        if (cum != null)
        {
            bool builtIn = NanoBodysuitUtility.IsNanoSuit(pump);
            if (cum.IsLockedPump && !cum.AutoPump)
                return (builtIn ? "BodyFluid.GenitalDevice.BuiltinSealedPump" : "BodyFluid.GenitalDevice.SealedPump").Translate();
            if (cum.AutoPump && cum.ForcedMode)
                return (builtIn ? "BodyFluid.GenitalDevice.BuiltinForcedPump" : "BodyFluid.GenitalDevice.ForcedPump").Translate();
            if (cum.AutoPump)
                return (builtIn ? "BodyFluid.GenitalDevice.BuiltinNormalPump" : "BodyFluid.GenitalDevice.NormalPump").Translate();
            return (builtIn ? "BodyFluid.GenitalDevice.BuiltinPumpOff" : "BodyFluid.GenitalDevice.PumpOff").Translate();
        }
        return "BodyFluid.GenitalDevice.Free".Translate();
    }

    static string DescribeVaginaDevice(Pawn pawn)
    {
        if (RjwBondageHelper.IsOtherGenitalChastityBlocking(pawn))
            return "BodyFluid.GenitalDevice.Chastity".Translate();
        Apparel pump = FindGenitalPumpForDisplay(pawn);
        Comp_PortableVaginaPump vag = pump?.TryGetComp<Comp_PortableVaginaPump>();
        if (vag != null)
        {
            bool builtIn = NanoBodysuitUtility.IsNanoSuit(pump);
            if (vag.IsLockedPump && !vag.AutoPump)
                return (builtIn ? "BodyFluid.GenitalDevice.BuiltinSealedPump" : "BodyFluid.GenitalDevice.SealedPump").Translate();
            if (vag.AutoPump && vag.ForcedMode)
                return (builtIn ? "BodyFluid.GenitalDevice.BuiltinForcedPump" : "BodyFluid.GenitalDevice.ForcedPump").Translate();
            if (vag.AutoPump)
                return (builtIn ? "BodyFluid.GenitalDevice.BuiltinNormalPump" : "BodyFluid.GenitalDevice.NormalPump").Translate();
            return (builtIn ? "BodyFluid.GenitalDevice.BuiltinPumpOff" : "BodyFluid.GenitalDevice.PumpOff").Translate();
        }
        return "BodyFluid.GenitalDevice.Free".Translate();
    }

    static Apparel FindGenitalPumpForDisplay(Pawn pawn)
    {
        Apparel pump = Comp_PortableGenitalPumpBase.GetWornGenitalPump(pawn);
        if (pump != null) return pump;
        Comp_NanoBodysuit nano = NanoBodysuitUtility.GetWornComp(pawn);
        return nano?.Suit;
    }

    static void CountGenitals(Pawn pawn, BodyPartRecord genitalBpr, out int penisCount, out int vaginaCount)
    {
        penisCount = 0;
        vaginaCount = 0;
        List<Hediff> parts = Genital_Helper.get_PartsHediffList(pawn, genitalBpr);
        if (parts == null) return;
        for (int i = 0; i < parts.Count; i++)
        {
            Hediff h = parts[i];
            if (Genital_Helper.is_penis(h)) penisCount++;
            else if (Genital_Helper.is_vagina(h)) vaginaCount++;
        }
    }

    static void SamplePenisFluid(Pawn pawn, out float totalAmount, out SexFluidDef primaryFluid, out int penisCount)
    {
        totalAmount = 0f;
        primaryFluid = null;
        penisCount = 0;
        BodyPartRecord genitalBpr = Genital_Helper.get_genitalsBPR(pawn);
        if (genitalBpr == null) return;
        List<Hediff> parts = Genital_Helper.get_PartsHediffList(pawn, genitalBpr);
        if (parts == null) return;
        float best = -1f;
        for (int i = 0; i < parts.Count; i++)
        {
            Hediff h = parts[i];
            if (!Genital_Helper.is_penis(h)) continue;
            penisCount++;
            if (!RJWSexPartExtensions.CanRjwPenisProduceFluid(h)) continue;
            if (h is not ISexPartHediff isp) continue;
            HediffComp_SexPart comp = isp.GetPartComp();
            float amt = RJWSexPartExtensions.GetEffectiveGenitalFluidAmount(h);
            totalAmount += amt;
            if (amt > best && comp?.Fluid != null)
            {
                best = amt;
                primaryFluid = comp.Fluid;
            }
        }
    }

    static void SampleVaginaFluid(Pawn pawn, out float totalAmount, out SexFluidDef primaryFluid)
    {
        totalAmount = 0f;
        primaryFluid = null;
        BodyPartRecord genitalBpr = Genital_Helper.get_genitalsBPR(pawn);
        if (genitalBpr == null) return;
        List<Hediff> parts = Genital_Helper.get_PartsHediffList(pawn, genitalBpr);
        if (parts == null) return;
        float best = -1f;
        for (int i = 0; i < parts.Count; i++)
        {
            Hediff h = parts[i];
            if (h is not ISexPartHediff isp || !Genital_Helper.is_vagina(h)) continue;
            if (!RJWSexPartExtensions.CanRjwVaginaProduceFluid(h)) continue;
            HediffComp_SexPart comp = isp.GetPartComp();
            float amt = RJWSexPartExtensions.GetEffectiveGenitalFluidAmount(h);
            totalAmount += amt;
            if (amt > best && comp?.Fluid != null)
            {
                best = amt;
                primaryFluid = comp.Fluid;
            }
        }
    }

    static T EnsureState<T>(Pawn pawn, HediffDef def, BodyPartRecord part) where T : Hediff
    {
        if (def == null) return null;
        if (pawn.health.hediffSet.GetFirstHediffOfDef(def) is T existing)
            return existing;
        var created = (T)HediffMaker.MakeHediff(def, pawn, part);
        pawn.health.AddHediff(created, part);
        return created;
    }

    static void RemoveOfDef(Pawn pawn, HediffDef def)
    {
        if (def == null) return;
        Hediff h = pawn.health.hediffSet.GetFirstHediffOfDef(def);
        if (h != null)
            pawn.health.RemoveHediff(h);
    }

    static void SetSeveritySmooth(Hediff h, float target)
    {
        if (Mathf.Abs(h.Severity - target) >= SeverityEps)
            h.Severity = target;
    }
}
