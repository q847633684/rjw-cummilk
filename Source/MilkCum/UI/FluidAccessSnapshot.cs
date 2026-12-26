using System;
using System.Collections.Generic;
using System.Text;
using MilkCum.ACI.Core.Utilities;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Data;
using MilkCum.Milk.Helpers;
using MilkCum.Milk.Fluids;
using MilkCum.RJW;
using RimWorld;
using UnityEngine;
using Verse;
using rjw;

namespace MilkCum.UI;

/// <summary>体液权限弹窗部位焦点（卡片联动权限表）。</summary>
public enum FluidAccessPartFocus : byte
{
    All = 0,
    Wear = 1,
    Breasts = 2,
    Genitals = 3,
    Bladder = 4,
    Anus = 5,
    GenitalsSemen = 6,
    GenitalsVagina = 7,
    Head = 8,
}

/// <summary>活体衣锁/设备块部位键（避免魔法字符串）。</summary>
enum FluidAccessNanoPartKind : byte
{
    Breasts,
    Genitals,
    Anus,
    Bladder,
}

/// <summary>弹窗 30-Tick 快照：穿戴/同化与各部位展示文案。</summary>
public sealed class FluidAccessSnapshot
{
    public string WearLeft;
    public float AssimProgress; // 0..1
    public bool FullyAssimilated;
    public string MutualPartnerLabel;
    public LatexMutualTier MutualTier;
    public Pawn MutualPartner;
    public string MutualNextStepHint;
    public string ProducerLabel;
    public string KeyholderLabel;
    public string WearAssimDetail;

    public string GenitalSemenPill;
    public string GenitalSemenAssimBadge;
    public string GenitalVaginaAssimBadge;
    public Comp_NanoBodysuit Nano;

    public bool ShowBreasts = true;
    public bool ShowBladder = true;
    public bool ShowAnus = true;
    public bool ShowHead;

    // === 新一代 UI ViewModel 字段（Batch 1–5 实时联动） ===
    public readonly List<BreastSideVm> BreastSides = new();
    public bool IsPowerPumping;
    public bool HasUnhealedBreastPiercing;

    public readonly ChamberVm BladderChamber = new();
    public readonly ChamberVm WombChamber = new();
    public readonly ChamberVm RectumChamber = new();

    public readonly List<AnatomyNodeVm> GenitalSemenNodes = new();
    public readonly List<AnatomyNodeVm> GenitalVaginaNodes = new();
    public readonly List<AnatomyNodeVm> UrinaryNodes = new();
    public readonly List<AnatomyNodeVm> AnalNodes = new();
    public float ActiveUrethraFlowCoeff = 1f;
    public float TestisVitalityScale = 1f;

    public bool HeadLocked;
    public bool HeadMouthBlocked;
    public string HeadTitle;
    public string HeadBody;
    public string HeadAssimBadge;
    public string HeadHealthPermanent;
    public string HeadLockBlock;
    public string HeadDeviceBlock;

    public bool HasCatalystBuff;
    public float CatalystRemainingHours;
    public string SiblingCatchupLabel;

    // === 路线 A：生物太极 · 活体谐振 + 兄妹合流 ===
    public MilkCum.Milk.Data.DualContractKind BioContract;
    public MilkCum.Milk.Data.ResonanceTier BioTier;
    public float BioYinYang;
    public MilkCum.Milk.Data.YinYangZone BioZone = MilkCum.Milk.Data.YinYangZone.Equilibrium;
    public float BioTierXp01;
    public bool BioTransitionReady;
    public MilkCum.Milk.Data.OrificeMasteryFlags BioOrifices;
    public bool BioInSuite;
    public int BioHealedPiercings;

    public Pawn SiblingPartner;
    public MilkCum.Milk.SiblingBond.SiblingBondStage SiblingStage;
    public bool SiblingTwinContract;
    public bool SiblingDeepEmpathy;
    public readonly List<string> SiblingArchiveLines = new();

    public PartAlertLevel BreastAlertLevel;
    public string BreastAlertTag;
    public PartAlertLevel GenitalSemenAlertLevel;
    public string GenitalSemenAlertTag;
    public PartAlertLevel GenitalVaginaAlertLevel;
    public string GenitalVaginaAlertTag;
    public PartAlertLevel BladderAlertLevel;
    public string BladderAlertTag;
    public PartAlertLevel AnusAlertLevel;
    public string AnusAlertTag;
    public PartAlertLevel HeadAlertLevel;
    public string HeadAlertTag;
    public PartAlertLevel WearAlertLevel;
    public string WearAlertTag;

    public string BreastTitle;
    public string BreastBody;
    public string BreastAssimBadge;
    public string BreastHealthPermanent;
    public string BreastHealthTemp;
    public string BreastLockBlock;
    public string BreastDeviceBlock;
    public string BreastPhysicalSummary;
    public bool HasNanoBreastSupport;
    public string GenitalSemenPhysicalSummary;
    public string GenitalVaginaPhysicalSummary;
    public string AnusPhysicalSummary;
    public bool HasFertilityToggle;
    public int FertilityToggleState;
    public float NeedSexCurLevel = -1f;
    public string RjwDesignationBadge;

    public string GenitalHealthPermanent;
    public string GenitalHealthTemp;
    public string GenitalLockBlock;
    public string GenitalDeviceBlock;
    public bool HasCumProducer;
    public bool HasPenis;
    public bool ShowGenitalsSemen;
    public bool ShowGenitalsVagina;
    public string GenitalSemenTitle;
    public string GenitalVaginaTitle;

    public string BladderTitle;
    public string BladderAssimBadge;
    public string BladderHealthPermanent;
    public string BladderHealthTemp;
    public string BladderLockBlock;
    public string BladderDeviceBlock;

    public string AnusTitle;
    public string AnusAssimBadge;
    public string AnusHealthPermanent;
    public string AnusHealthTemp;
    public string AnusLockBlock;
    public string AnusDeviceBlock;

    public static FluidAccessSnapshot Build(Pawn pawn, CompMilkCumMilkable comp)
    {
        var s = new FluidAccessSnapshot
        {
            BreastTitle = "MilkCum.FluidAccessPartBreasts".Translate(),
            BladderTitle = "MilkCum.FluidAccessPartBladder".Translate(),
            AnusTitle = "MilkCum.FluidAccessPartAnus".Translate(),
        };

        bool mechLike = pawn?.RaceProps?.IsMechanoid == true
            || (ModsConfig.AnomalyActive && pawn != null && pawn.IsEntity);
        bool showMilk = false;
        bool hasCum = false;
        PawnColumnWorker_ProducerRestrictions.TryGetProducerFlags(pawn, out showMilk, out hasCum);
        s.HasCumProducer = hasCum;

        bool hasVagina = false;
        bool hasPenis = false;
        bool hasAnus = false;
        try
        {
            hasVagina = Genital_Helper.has_vagina(pawn);
            hasPenis = Genital_Helper.has_penis_fertile(pawn) || Genital_Helper.has_penis_infertile(pawn);
            hasAnus = Genital_Helper.has_anus(pawn);
        }
        catch
        {
            hasVagina = hasCum && pawn?.gender == Gender.Female;
            hasPenis = hasCum && pawn?.gender == Gender.Male;
            hasAnus = !mechLike;
        }
        s.HasPenis = hasPenis;

        // 机械体 / 无器官实体：隐藏空白部位卡
        if (mechLike)
        {
            s.ShowBreasts = showMilk || pawn.IsLactating();
            s.ShowBladder = false;
            s.ShowAnus = hasAnus;
        }
        else
        {
            bool hasBreasts = false;
            try { hasBreasts = Genital_Helper.has_breasts(pawn); }
            catch { hasBreasts = showMilk; }
            s.ShowBreasts = hasBreasts || showMilk || pawn.IsLactating();
            s.ShowAnus = hasAnus;
            bool hasCatheterEarly = MilkCum.Milk.Fluids.CatheterUtility.TryGetActiveCatheter(
                pawn, out _, out _, out _, out _);
            var bladderEarly = MilkCum.Milk.Fluids.FluidInfusionUtility.TryGet(
                pawn, MilkCum.Milk.Fluids.FluidInfusionChamber.Bladder);
            bool bladderActive = (bladderEarly?.parent?.Severity ?? 0f) > 0.001f;
            s.ShowBladder = hasCatheterEarly || bladderActive || hasPenis;
        }

        // 同化
        HediffComp_LatexAssimilation assim = null;
        if (pawn?.health?.hediffSet != null)
        {
            foreach (Hediff h in pawn.health.hediffSet.hediffs)
            {
                assim = h?.TryGetComp<HediffComp_LatexAssimilation>();
                if (assim != null) break;
            }
        }
        if (assim != null)
        {
            s.AssimProgress = Mathf.Clamp01(assim.cachedOverallProgress);
            s.FullyAssimilated = assim.cachedIsFullyAssimilated || s.AssimProgress >= 0.999f;
            var wDet = new List<string>(4);
            if (assim.cachedHasResonanceStrong)
            {
                string resLabel = "MilkCum.FluidAccessResStrong".Translate();
                wDet.Add("MilkCum.FluidAccessResLine".Translate(resLabel));
            }
            else if (assim.cachedHasResonanceMild)
            {
                string resLabel = "MilkCum.FluidAccessResMild".Translate();
                wDet.Add("MilkCum.FluidAccessResLine".Translate(resLabel));
            }
            if (assim.regrowthProgress > 0.001f && !assim.regrowthTargetLabel.NullOrEmpty())
                wDet.Add("MilkCum.FluidAccessRegrowthProgress".Translate(assim.regrowthTargetLabel, assim.regrowthProgress.ToStringPercent()));
            try
            {
                string extra = assim.CompTipStringExtra;
                if (!extra.NullOrEmpty()) wDet.Add(extra);
            }
            catch { }
            s.WearAssimDetail = wDet.Count > 0 ? string.Join("\n", wDet) : null;
        }

        Comp_NanoBodysuit nano = NanoBodysuitUtility.GetWornComp(pawn);
        s.Nano = nano;

        Apparel producerApparel = null;
        Pawn lockProducer = null;
        string keyName = null;
        if (pawn?.apparel?.WornApparel != null)
        {
            for (int i = 0; i < pawn.apparel.WornApparel.Count; i++)
            {
                Apparel ap = pawn.apparel.WornApparel[i];
                if (ap == null) continue;
                var lockComp = ap.TryGetComp<Comp_LockableApparel>();
                var showProd = ap.TryGetComp<CompShowProducer>();
                if (lockComp != null || showProd != null || ap.TryGetComp<Comp_NanoBodysuit>() != null)
                {
                    producerApparel = ap;
                    if (lockComp != null)
                    {
                        lockProducer = lockComp.LockProducer;
                        keyName = ResolveKeyholderLabel(pawn, lockComp);
                    }
                    if (showProd?.producer != null)
                        lockProducer = showProd.producer;
                    break;
                }
            }
        }

        bool showStrip = nano != null || producerApparel != null || s.AssimProgress > 0.001f || s.FullyAssimilated;
        if (showStrip)
        {
            var left = new List<string>(6);
            if (producerApparel != null)
                left.Add(producerApparel.LabelCap);
            if (lockProducer != null)
            {
                s.ProducerLabel = lockProducer.LabelShort;
                left.Add("MilkCum.FluidAccessProducer".Translate(lockProducer.LabelShort));
            }
            if (!keyName.NullOrEmpty())
            {
                s.KeyholderLabel = keyName;
                left.Add("MilkCum.FluidAccessKeyholder".Translate(keyName));
            }
            if (nano != null && nano.HoodLocked)
                left.Add("MilkCum.FluidAccessHoodSeal".Translate());
            try
            {
                var tier = LatexDualResonanceHelper.GetMutualTier(pawn, out Pawn mp, out string nextKey);
                s.MutualTier = tier;
                s.MutualPartner = mp;
                s.MutualNextStepHint = nextKey != null ? nextKey.Translate() : null;
                if (tier != LatexMutualTier.None && mp != null)
                {
                    s.MutualPartnerLabel = mp.LabelShort;
                    left.Add("MilkCum.FluidAccessMutual".Translate(mp.LabelShort));
                }
            }
            catch { /* dual helper optional */ }
            if (MilkCum.Milk.SiblingBond.SiblingBondUtility.TryGetAdultSiblingPartner(pawn, out Pawn sibPartner))
            {
                var gc = MilkCum.Milk.SiblingBond.GameComponent_SiblingBond.Instance;
                if (gc != null)
                {
                    foreach (string line in gc.ArchiveLinesFor(pawn, sibPartner, 4))
                        left.Add(line);
                }
                if (MilkCum.Compat.SiblingGenesCompat.TryGetResonanceSummaryLine(pawn, sibPartner, out string geneLine))
                    left.Add(geneLine);
            }
            if (s.FullyAssimilated)
                left.Add("MilkCum.FluidAccessFullyLatex".Translate());
            // #24 半同化需补给提醒
            if (FluidPhysiologyUtility.NeedsAssimResupply(pawn, out _))
                left.Add("MilkCum.FluidAccessSemiAssimResupply".Translate());
            // #28 活体衣血系与当前层数
            var assimCtrl = LatexAssimilationSystem.GetController(pawn);
            if (assimCtrl != null)
            {
                if (assimCtrl.lineage != LivingLatexLineage.None)
                    left.Add(assimCtrl.lineage.ToString());
                if (assimCtrl.cachedActiveLayer > 0)
                    left.Add("L" + assimCtrl.cachedActiveLayer);
            }
            // #31 互绑营养共鸣池实时状态
            if (nano?.Suit != null)
            {
                string resLine = LatexDualResonanceHelper.BuildInspectLine(pawn, nano.Suit);
                if (!resLine.NullOrEmpty())
                    left.Add(resLine);
            }
            s.WearLeft = string.Join(" · ", left);
        }

        // #29 重点：四张部位卡片改用各部位真实局部同化度，不再共用全身总进度
        s.BreastAssimBadge = PartAssimBadge(pawn, MilkCum.Milk.Data.UnifiedBodyPort.Breasts, s.FullyAssimilated);
        string genitalAssimBadge = PartAssimBadge(pawn, MilkCum.Milk.Data.UnifiedBodyPort.Genitals, s.FullyAssimilated);
        s.GenitalSemenAssimBadge = genitalAssimBadge;
        s.GenitalVaginaAssimBadge = genitalAssimBadge;
        s.BladderAssimBadge = PartAssimBadge(pawn, MilkCum.Milk.Data.UnifiedBodyPort.Urethra, s.FullyAssimilated);
        s.AnusAssimBadge = PartAssimBadge(pawn, MilkCum.Milk.Data.UnifiedBodyPort.Anus, s.FullyAssimilated);

        FillBreasts(pawn, comp, nano, showMilk, s);
        s.ShowGenitalsSemen = hasPenis;
        s.ShowGenitalsVagina = hasVagina;
        s.GenitalSemenTitle = "MilkCum.FluidAccessPartGenitalsSemen".Translate();
        s.GenitalVaginaTitle = "MilkCum.FluidAccessPartGenitalsVagina".Translate();
        FillGenitals(pawn, nano, hasVagina, hasPenis, hasCum, s);
        FillBladder(pawn, nano, s);
        FillAnus(pawn, nano, hasAnus, s);
        FillHeadAndLiveData(pawn, comp, nano, s);
        FillCombinedPills(pawn, nano, s);
        return s;
    }

    static string PartAssimBadge(Pawn pawn, MilkCum.Milk.Data.UnifiedBodyPort part, bool fullyAll)
    {
        if (fullyAll) return "MilkCum.FluidAccessAssimDone".Translate();
        float p = MilkCum.Milk.Fluids.FluidInfusionUtility.GetPartAssimilation(pawn, part);
        if (p >= 0.999f) return "MilkCum.FluidAccessAssimDone".Translate();
        if (p > 0.001f) return "MilkCum.FluidAccessAssimDoing.WithProgress".Translate(p.ToStringPercent());
        return "MilkCum.FluidAccessAssimNone".Translate();
    }

    static string BuildBreastStatusLabel(Pawn pawn, CompMilkCumMilkable comp)
    {
        float maxF = Mathf.Max(0.01f, comp?.maxFullness ?? 1f);
        float totalMilk = comp != null ? comp.Fullness : 0f;
        bool atComfortFull = totalMilk >= maxF;
        bool flowStopped = comp?.IsPoolFullForNutrition() ?? atComfortFull;
        float reabsorbed = comp?.GetReabsorbedNutritionPerDay() ?? 0f;
        bool isShrinking = reabsorbed > 0f;
        float growthSpeed = PawnUtility.BodyResourceGrowthSpeed(pawn);
        if (growthSpeed == 0f)
            return "LactatingStoppedBecauseHungry".Translate();
        if (flowStopped)
            return isShrinking
                ? "MilkCum.LactatingStateFullShrinking".Translate()
                : "MilkCum.LactatingStateFull".Translate();
        if (atComfortFull)
            return "MilkCum.LactatingStateStretching".Translate();
        return "MilkCum.LactatingStateProducing".Translate();
    }

    static void FillBreasts(Pawn pawn, CompMilkCumMilkable comp, Comp_NanoBodysuit nano, bool showMilk, FluidAccessSnapshot s)
    {
        nano = NanoBodysuitUtility.GetWornCompForPart(pawn, NanoBodysuitQueryPart.Breasts) ?? nano;
        bool lactating = pawn != null && pawn.IsLactating();
        if (!lactating)
        {
            s.BreastBody = "MilkCum.FluidAccessNotLactating".Translate();
        }
        else
        {
            s.BreastBody = BuildBreastStatusLabel(pawn, comp);
            s.BreastHealthPermanent = BuildBreastHealthDetail(pawn, comp);
        }

        s.BreastLockBlock = BuildLockBlock(pawn, nano, FluidAccessNanoPartKind.Breasts);
        s.BreastDeviceBlock = BuildDeviceBlock(pawn, nano, FluidAccessNanoPartKind.Breasts);
        string breastWarn = KcdPiercingFluidAccessHelper.BreastCardWarning(pawn);
        if (!breastWarn.NullOrEmpty())
            s.BreastBody = breastWarn + "\n" + (s.BreastBody ?? "");
        if (s.BreastHealthPermanent != null)
        {
            var kcdLines = new List<string> { s.BreastHealthPermanent };
            KcdPiercingFluidAccessHelper.AppendBreastDetailLines(pawn, kcdLines);
            if (kcdLines.Count > 1)
                s.BreastHealthPermanent = string.Join("\n", kcdLines);
        }
        else
        {
            var kcdOnly = new List<string>(2);
            KcdPiercingFluidAccessHelper.AppendBreastDetailLines(pawn, kcdOnly);
            if (kcdOnly.Count > 0)
                s.BreastHealthPermanent = string.Join("\n", kcdOnly);
        }
        // 临时状态：左右乳实时充盈（mL）、涨奶、泵刺激兴奋（全部取自真实字段）
        var bTemp = new List<string>(3);
        if (lactating && comp != null)
        {
            bTemp.Add("MilkCum.FluidAccessHealthLeftRight".Translate(
                BreastVolumeMath.PoolUnitsToMl(comp.LeftFullness).ToString("0"),
                BreastVolumeMath.PoolUnitsToMl(comp.RightFullness).ToString("0")));
            if (comp.Fullness >= Mathf.Max(0.01f, comp.maxFullness) * 0.85f || comp.hardEngorgeDayAccum > 0.01f)
                bTemp.Add("MilkCum.FluidAccessBreastTempEngorged".Translate());
            if (comp.PortablePumpStimActive)
                bTemp.Add("MilkCum.FluidAccessHealthPumpStim".Translate());
        }
        s.BreastHealthTemp = bTemp.Count > 0 ? string.Join("\n", bTemp) : null;
    }

    static string BuildBreastHealthDetail(Pawn pawn, CompMilkCumMilkable comp)
    {
        if (comp == null || pawn == null) return null;
        var lact = pawn.LactatingHediffComp();
        var lines = new List<string>(8);
        string status = BuildBreastStatusLabel(pawn, comp);
        float pct = Mathf.Clamp01(comp.maxFullness > 0.01f ? comp.Fullness / comp.maxFullness : 0f);
        float stretchCapMl = BreastVolumeMath.PoolUnitsToMl(comp.GetStretchTotalCapacity());
        float nutrition = pawn.needs?.food?.CurLevel ?? 0f;
        lines.Add("MilkCum.FluidAccessBreastDetailStatus".Translate(
            status,
            BreastVolumeMath.PoolUnitsToMl(comp.Fullness).ToString("0"),
            BreastVolumeMath.PoolUnitsToMl(comp.maxFullness).ToString("0"),
            pct.ToStringPercent(),
            stretchCapMl.ToString("0"),
            nutrition.ToString("F2")));
        if (lact != null)
        {
            try
            {
                var fb = lact.GetFlowPerDayBreakdown();
                float flowMl = BreastVolumeMath.PoolUnitsToMl(fb.TotalFlow);
                string flowVal = flowMl >= 0f ? "+" + flowMl.ToString("0") : flowMl.ToString("0");
                float daysToFull = fb.TotalFlow > 0.001f
                    ? (comp.maxFullness - comp.Fullness) / fb.TotalFlow
                    : -1f;
                string eta = daysToFull > 0f ? daysToFull.ToString("F1") : "-";
                lines.Add("MilkCum.FluidAccessBreastDetailFlow".Translate(flowVal, eta));
                float totalNeed = comp.GetReabsorbedNutritionPerDay() + Mathf.Max(0f, fb.TotalFlow);
                lines.Add("MilkCum.FluidAccessBreastDetailNutrition".Translate(totalNeed.ToString("F2")));
                string qual = comp.lastSuckleMilkQuality >= 0f
                    ? comp.lastSuckleMilkQuality.ToStringPercent()
                    : "-";
                lines.Add("MilkCum.FluidAccessBreastDetailProduct".Translate(qual));
                var facParts = new List<string>(6);
                void AddFac(string key, float v)
                {
                    if (Mathf.Abs(v - 1f) < 0.02f) return;
                    string vs = Mathf.Approximately(v, Mathf.Floor(v)) ? ((int)v).ToString() : v.ToString("F2").TrimEnd('0').TrimEnd('.');
                    facParts.Add("MilkCum.TipModItem".Translate(key.Translate(), vs));
                }
                AddFac("MilkCum.TipModConditions", fb.Conditions);
                AddFac("MilkCum.TipModGenes", fb.Genes);
                AddFac("MilkCum.TipModEnvironment", fb.Environment);
                if (facParts.Count > 0)
                    lines.Add("MilkCum.FluidAccessBreastDetailMods".Translate(string.Join(" · ", facParts)));
                if (MilkQualityHelper.MotherHasMastiticPair(pawn))
                    lines.Add("MilkCum.FluidAccessMastitisWarn".Translate());
            }
            catch { }
        }
        return lines.Count > 0 ? string.Join("\n", lines) : null;
    }

    static string BuildGenitalSemenStatus(Pawn pawn)
    {
        Hediff cumf = Cumpilation.Cumflation.CumflationUtility.TryGetCumflationHediff(pawn);
        if (cumf != null && cumf.Severity >= 0.85f)
            return "MilkCum.FluidAccessGenitalStateCumFull".Translate();
        if (cumf != null && cumf.Severity > 0.15f)
            return "MilkCum.FluidAccessGenitalStateCumHigh".Translate();
        float fill = GenitalFluidFill01Static(pawn);
        if (fill >= 0.85f)
            return "MilkCum.FluidAccessGenitalStateCumHigh".Translate();
        return "MilkCum.FluidAccessCapsuleUnlocked".Translate();
    }

    static string BuildGenitalVaginaStatus(Pawn pawn)
    {
        var womb = FluidInfusionUtility.TryGet(pawn, FluidInfusionChamber.Womb);
        float wombSev = womb?.parent?.Severity ?? 0f;
        if (wombSev > 0.15f)
            return FluidInfusionUtility.StageLabel(wombSev);
        return "MilkCum.FluidAccessCapsuleIdle".Translate();
    }

    static float GenitalFluidFill01Static(Pawn pawn) => Cumpilation.Common.PartUtility.PenisFluidFill01(pawn);

    static void FillGenitals(Pawn pawn, Comp_NanoBodysuit nano, bool hasVagina, bool hasPenis, bool hasCum, FluidAccessSnapshot s)
    {
        nano = NanoBodysuitUtility.GetWornCompForPart(pawn, NanoBodysuitQueryPart.Genitals) ?? nano;

        string genSemHealthPerm = null;
        string genVagHealthPerm = null;
        string genVagHealthTemp = null;
        if (s.ShowGenitalsSemen)
        {
            string semPerm = null;
            if (pawn?.health?.hediffSet != null)
            {
                if (MilkCumDefOf.MilkCum_GenitalTestes != null)
                {
                    var h = pawn.health.hediffSet.GetFirstHediffOfDef(MilkCumDefOf.MilkCum_GenitalTestes) as Hediff_MilkCumGenitalTestes;
                    if (h != null) try { semPerm = JoinTips(semPerm, GenitalStateSync.BuildTestesTip(pawn, h)); } catch { }
                }
                if (MilkCumDefOf.MilkCum_GenitalPenisState != null)
                {
                    var h = pawn.health.hediffSet.GetFirstHediffOfDef(MilkCumDefOf.MilkCum_GenitalPenisState) as Hediff_MilkCumGenitalPenisState;
                    if (h != null) try { semPerm = JoinTips(semPerm, GenitalStateSync.BuildPenisStateTip(pawn, h)); } catch { }
                }
            }
            var semLines = semPerm != null ? new List<string> { semPerm } : new List<string>(4);
            KcdPiercingFluidAccessHelper.AppendGenitalSemenDetailLines(pawn, semLines);
            genSemHealthPerm = semLines.Count > 0 ? string.Join("\n", semLines) : null;
            string semWarn = KcdPiercingFluidAccessHelper.GenitalSemenCardWarning(pawn);
            if (s.ShowGenitalsSemen && s.ShowGenitalsVagina && !semWarn.NullOrEmpty())
                s.GenitalSemenAssimBadge = string.IsNullOrEmpty(s.GenitalSemenAssimBadge)
                    ? semWarn
                    : s.GenitalSemenAssimBadge + " · " + semWarn;
        }

        if (s.ShowGenitalsVagina)
        {
            string vagPerm = null;
            string vagTemp = null;
            if (pawn?.health?.hediffSet != null)
            {
                if (MilkCumDefOf.MilkCum_GenitalVagina != null)
                {
                    var h = pawn.health.hediffSet.GetFirstHediffOfDef(MilkCumDefOf.MilkCum_GenitalVagina) as Hediff_MilkCumGenitalVagina;
                    if (h != null) try { vagPerm = JoinTips(vagPerm, GenitalStateSync.BuildVaginaTip(pawn, h)); } catch { }
                }
                if (MilkCumDefOf.MilkCum_GenitalVulva != null)
                {
                    var h = pawn.health.hediffSet.GetFirstHediffOfDef(MilkCumDefOf.MilkCum_GenitalVulva) as Hediff_MilkCumGenitalVulva;
                    if (h != null) try { vagPerm = JoinTips(vagPerm, GenitalStateSync.BuildVulvaTip(pawn, h)); } catch { }
                }
            }
            var womb = FluidInfusionUtility.TryGet(pawn, FluidInfusionChamber.Womb);
            float wombSev = womb?.parent?.Severity ?? 0f;
            if (wombSev > 0.001f)
            {
                vagTemp = JoinTips(vagTemp, "MilkCum.FluidAccessHealthWombInfuse".Translate(
                    wombSev.ToStringPercent(), FluidInfusionUtility.StageLabel(wombSev)));
            }
            float fert = FluidPhysiologyUtility.GetFertilityFactor(pawn);
            if (fert < 0.99f)
                vagTemp = JoinTips(vagTemp, "MilkCum.FluidAccessFertilityFactor".Translate(fert.ToStringPercent()));
            float wombInfRisk = FluidPhysiologyUtility.EstimateInfectionChancePerDay(pawn, womb);
            if (wombInfRisk > 0.001f)
                vagTemp = JoinTips(vagTemp, "MilkCum.FluidAccessInfectionRisk".Translate(wombInfRisk.ToStringPercent()));
            if (wombSev >= FluidInfusionUtility.ExtremeMin)
                vagTemp = JoinTips(vagTemp, "MilkCum.FluidAccessLeakWarn".Translate());
            var vagLines = vagPerm != null ? new List<string> { vagPerm } : new List<string>(6);
            KcdPiercingFluidAccessHelper.AppendGenitalVaginaDetailLines(pawn, vagLines);
            genVagHealthPerm = vagLines.Count > 0 ? string.Join("\n", vagLines) : null;
            genVagHealthTemp = vagTemp;
            string vagWarn = KcdPiercingFluidAccessHelper.GenitalVaginaCardWarning(pawn);
            if (s.ShowGenitalsSemen && s.ShowGenitalsVagina && !vagWarn.NullOrEmpty())
                s.GenitalVaginaAssimBadge = string.IsNullOrEmpty(s.GenitalVaginaAssimBadge)
                    ? vagWarn
                    : s.GenitalVaginaAssimBadge + " · " + vagWarn;
        }

        s.GenitalHealthPermanent = s.ShowGenitalsSemen ? genSemHealthPerm : genVagHealthPerm;
        s.GenitalHealthTemp = s.ShowGenitalsSemen ? null : genVagHealthTemp;
        s.GenitalLockBlock = BuildLockBlock(pawn, nano, FluidAccessNanoPartKind.Genitals);
        s.GenitalDeviceBlock = BuildDeviceBlock(pawn, nano, FluidAccessNanoPartKind.Genitals);
    }

    static void FillBladder(Pawn pawn, Comp_NanoBodysuit nano, FluidAccessSnapshot s)
    {
        nano = NanoBodysuitUtility.GetWornCompForPart(pawn, NanoBodysuitQueryPart.Bladder) ?? nano;
        bool valveOpen = false, cathLocked = false;
        Thing bag = null;
        MilkCum.Milk.Fluids.BagHangPosition hang = MilkCum.Milk.Fluids.BagHangPosition.None;
        bool hasCatheter = !MilkCum.Milk.Fluids.CatheterUtility.IsBuiltInHiddenByOpenUrethra(pawn)
            && MilkCum.Milk.Fluids.CatheterUtility.TryGetActiveCatheter(
                pawn, out valveOpen, out cathLocked, out bag, out hang);
        var bladder = MilkCum.Milk.Fluids.FluidInfusionUtility.TryGet(pawn, MilkCum.Milk.Fluids.FluidInfusionChamber.Bladder);
        float sev = bladder?.parent?.Severity ?? 0f;

        bool urethraLocked = nano != null && nano.UrethraLocked;
        bool locked = urethraLocked || cathLocked;

        if (!hasCatheter && sev < 0.001f)
        {
            s.BladderHealthPermanent = "MilkCum.FluidAccessBladderHealthDefault".Translate();
            s.BladderHealthTemp = null;
            s.BladderLockBlock = BuildLockBlock(pawn, nano, FluidAccessNanoPartKind.Bladder);
            s.BladderDeviceBlock = "MilkCum.FluidAccessBladderDeviceDefault.WithRows".Translate("MilkCum.FluidAccessBladderDeviceDefault".Translate(), BuildExternalRows(pawn));
            return;
        }

        string stage = MilkCum.Milk.Fluids.FluidInfusionUtility.StageLabel(sev);

        s.BladderHealthPermanent = sev > 0.001f
            ? "MilkCum.FluidAccessBladderFill".Translate(sev.ToStringPercent(), stage)
            : "MilkCum.FluidAccessBladderHealthDefault".Translate();

        string temp = null;
        if (bladder?.entries != null && bladder.entries.Count > 0)
        {
            var tip = bladder.CompTipStringExtra;
            if (!tip.NullOrEmpty()) temp = tip;
        }
        // #25 膀胱感染风险估算
        float bladderInfRisk = FluidPhysiologyUtility.EstimateInfectionChancePerDay(pawn, bladder);
        if (bladderInfRisk > 0.001f)
            temp = JoinTips(temp, "MilkCum.FluidAccessInfectionRisk".Translate(bladderInfRisk.ToStringPercent()));
        // #27 膀胱高满度渗漏预警
        if (sev >= FluidInfusionUtility.ExtremeMin)
            temp = JoinTips(temp, "MilkCum.FluidAccessLeakWarn".Translate());
        s.BladderHealthTemp = temp;
        s.BladderLockBlock = BuildLockBlock(pawn, nano, FluidAccessNanoPartKind.Bladder);

        if (!hasCatheter)
            s.BladderDeviceBlock = "MilkCum.FluidAccessBladderDeviceDefault".Translate();
        else
            s.BladderDeviceBlock = "MilkCum.FluidAccessBladderDeviceCatheter".Translate(
                valveOpen ? "MilkCum.CatheterValveOpenLabel".Translate() : "MilkCum.CatheterValveClosedLabel".Translate());
        if (hasCatheter && hang == MilkCum.Milk.Fluids.BagHangPosition.HighInfuse)
            s.BladderDeviceBlock += "\n" + "MilkCum.FluidAccessImpactToiletHigh".Translate();
        else if (locked)
            s.BladderDeviceBlock += "\n" + "MilkCum.FluidAccessImpactToilet".Translate();
        // 外接只读行 + 按 4 态只显示当前接入的那一项明细
        s.BladderDeviceBlock += BuildExternalRows(pawn);
}

    static void FillAnus(Pawn pawn, Comp_NanoBodysuit nano, bool hasAnus, FluidAccessSnapshot s)
    {
        nano = NanoBodysuitUtility.GetWornCompForPart(pawn, NanoBodysuitQueryPart.Anus) ?? nano;
        bool blocked = false;
        try { blocked = Genital_Helper.anus_blocked(pawn); } catch { }

        bool locked = nano != null && nano.AnusLocked;
        bool open = nano != null && nano.OpenAnus;
        bool plugged = nano != null && nano.AddedPlug;

        string state;
        if (blocked || plugged)
            state = "MilkCum.FluidAccessAnusPlugged".Translate();
        else if (open)
            state = "MilkCum.FluidAccessAnusOpen".Translate();
        else
            state = "MilkCum.FluidAccessAnusClear".Translate();

        s.AnusHealthPermanent = "MilkCum.FluidAccessHealthAnusState".Translate(state);
        // 临时态：体内塞具、塞胀进度、后庭真实灌入记录（无数据则自动隐藏第二段）
        var aTemp = new List<string>(4);
        if (plugged)
            aTemp.Add("MilkCum.FluidAccessHealthAnusPlugDevice".Translate());
        if (MilkCumDefOf.MilkCum_PlugEngorged != null && pawn?.health?.hediffSet != null)
        {
            var eng = pawn.health.hediffSet.GetFirstHediffOfDef(MilkCumDefOf.MilkCum_PlugEngorged);
            if (eng != null && eng.Severity > 0.01f)
                aTemp.Add("MilkCum.FluidAccessAnusEngorge".Translate(eng.Severity.ToStringPercent()));
        }
        var anusInf = MilkCum.Milk.Fluids.FluidInfusionUtility.TryGet(pawn, MilkCum.Milk.Fluids.FluidInfusionChamber.Anus);
        float anusSev = anusInf?.parent?.Severity ?? 0f;
        if (anusSev > 0.001f)
        {
            aTemp.Add("MilkCum.FluidAccessHealthAnusInfuse".Translate(
                anusSev.ToStringPercent(), MilkCum.Milk.Fluids.FluidInfusionUtility.StageLabel(anusSev)));
            // #25 后庭感染风险估算 + #27 后庭高满度渗漏预警
            float anusInfRisk = FluidPhysiologyUtility.EstimateInfectionChancePerDay(pawn, anusInf);
            if (anusInfRisk > 0.001f)
                aTemp.Add("MilkCum.FluidAccessInfectionRisk".Translate(anusInfRisk.ToStringPercent()));
            if (anusSev >= FluidInfusionUtility.ExtremeMin)
                aTemp.Add("MilkCum.FluidAccessLeakWarn".Translate());
            try
            {
                if (!anusInf.CompTipStringExtra.NullOrEmpty())
                    aTemp.Add(anusInf.CompTipStringExtra);
            }
            catch { }
        }
        s.AnusHealthTemp = aTemp.Count > 0 ? string.Join("\n", aTemp) : null;
        s.AnusLockBlock = BuildLockBlock(pawn, nano, FluidAccessNanoPartKind.Anus);
        s.AnusDeviceBlock = BuildDeviceBlock(pawn, nano, FluidAccessNanoPartKind.Anus);
    }

    static string BuildLockBlock(Pawn pawn, Comp_NanoBodysuit nano, FluidAccessNanoPartKind part)
    {
        var sb = new StringBuilder();
        Pawn producer = null;
        string key = null;
        Apparel cover = null;
        if (pawn?.apparel?.WornApparel != null)
        {
            for (int i = 0; i < pawn.apparel.WornApparel.Count; i++)
            {
                Apparel ap = pawn.apparel.WornApparel[i];
                var lc = ap?.TryGetComp<Comp_LockableApparel>();
                if (lc != null && lc.IsLocked)
                {
                    cover = ap;
                    producer = lc.LockProducer;
                    key = ResolveKeyholderLabel(pawn, lc);
                    break;
                }
            }
        }
        sb.AppendLine("MilkCum.FluidAccessLockKeyProducer".Translate(
            key.NullOrEmpty() ? "-" : key,
            producer?.LabelShort ?? "-"));
        sb.AppendLine("MilkCum.FluidAccessLockCover".Translate(cover?.LabelCap ?? "-"));

        string func = "-", opening = "-", locked = "-";
        if (part == FluidAccessNanoPartKind.Bladder)
        {
            // 与膀胱卡同一判断：尿道锁或导尿管锁
            bool hasCath = MilkCum.Milk.Fluids.CatheterUtility.TryGetActiveCatheter(pawn, out _, out bool cathLocked, out _, out _);
            func = hasCath
                ? "MilkCum.FluidAccessBuiltinCatheter".Translate()
                : "MilkCum.FluidAccessFuncBladder".Translate();
            opening = nano != null
                ? (nano.OpenUrethra
                    ? "MilkCum.FluidAccessOpenYes".Translate()
                    : (hasCath ? "MilkCum.FluidAccessOpenIndependent".Translate() : "MilkCum.FluidAccessOpenNo".Translate()))
                : "-"; // 独立导尿管没有纳米衣开口，保持「-」
            bool bladderLocked = (nano != null && nano.UrethraLocked) || cathLocked;
            locked = bladderLocked ? "MilkCum.FluidAccessLockYes".Translate() : "MilkCum.FluidAccessLockNo".Translate();
        }
        else if (nano != null)
        {
            switch (part)
            {
                case FluidAccessNanoPartKind.Breasts:
                    func = nano.BreastPumpMode != NanoPumpMode.Off
                        ? "MilkCum.FluidAccessBuiltinBreastPump".Translate()
                        : "MilkCum.FluidAccessFuncBreasts".Translate();
                    opening = nano.OpenBreasts ? "MilkCum.FluidAccessOpenYes".Translate() : "MilkCum.FluidAccessOpenNo".Translate();
                    locked = nano.BreastsLocked ? "MilkCum.FluidAccessLockYes".Translate() : "MilkCum.FluidAccessLockNo".Translate();
                    break;
                case FluidAccessNanoPartKind.Genitals:
                    func = nano.GenitalPumpMode != NanoPumpMode.Off
                        ? "MilkCum.FluidAccessBuiltinGenitalPump".Translate()
                        : "MilkCum.FluidAccessFuncGenitals".Translate();
                    opening = nano.OpenGenitals ? "MilkCum.FluidAccessOpenYes".Translate() : "MilkCum.FluidAccessOpenNo".Translate();
                    locked = nano.GenitalsLocked ? "MilkCum.FluidAccessLockYes".Translate() : "MilkCum.FluidAccessLockNo".Translate();
                    break;
                case FluidAccessNanoPartKind.Anus:
                    func = nano.AddedPlug
                        ? "MilkCum.FluidAccessBuiltinAnalPlug".Translate()
                        : "MilkCum.FluidAccessFuncAnus".Translate();
                    opening = nano.OpenAnus ? "MilkCum.FluidAccessOpenYes".Translate() : "MilkCum.FluidAccessOpenNo".Translate();
                    locked = nano.AnusLocked ? "MilkCum.FluidAccessLockYes".Translate() : "MilkCum.FluidAccessLockNo".Translate();
                    break;
            }
        }
        sb.AppendLine("MilkCum.FluidAccessLockFunc".Translate(func));
        sb.AppendLine("MilkCum.FluidAccessLockOpening".Translate(opening));
        sb.Append("MilkCum.FluidAccessLockLocked".Translate(locked));
        // #23 优先显示该部位对应独立上锁装备的锁名，无独立装备时再回退到活体衣总锁名
        Apparel partGear = part switch
        {
            FluidAccessNanoPartKind.Breasts => Comp_PortableBreastPump.GetWornBreastPump(pawn),
            FluidAccessNanoPartKind.Genitals => StandaloneGenitalPumpOf(pawn),
            FluidAccessNanoPartKind.Bladder => CatheterUtility.GetWornCatheterComp(pawn)?.Apparel,
            _ => null,
        };
        Apparel lockNameSrc = (partGear != null && Comp_LockableApparel.IsLockedApparel(partGear))
            ? partGear
            : (cover ?? nano?.Suit);
        string lockName = lockNameSrc != null ? Comp_LockableApparel.GetName(lockNameSrc) : null;
        if (!lockName.NullOrEmpty())
            sb.Append("\n").Append("MilkCum.FluidAccessLockName".Translate(lockName));
        return sb.ToString();
    }


    static string ResolveKeyholderLabel(Pawn pawn, Comp_LockableApparel lc)
    {
        if (lc == null) return null;
        if (!string.IsNullOrEmpty(lc.LockKey) && pawn?.MapHeld != null)
        {
            Pawn holder = NeuralKeyringUtility.FindLiveKeyHolderOnMap(pawn.MapHeld, lc.LockKey)
                ?? FindPhysicalKeyHolderOnMap(pawn.MapHeld, lc.LockKey);
            if (holder != null && !holder.LabelShort.NullOrEmpty())
            {
                if (ChineseKinshipHelper.TryGetSiblingPartnerKeyholderSuffix(pawn, holder, out string kin)
                    && !kin.NullOrEmpty())
                    return "MilkCum.FluidAccessKeyholderKin".Translate(holder.LabelShort, kin);
                return holder.LabelShort;
            }
        }
        return null;
    }

    static Pawn FindPhysicalKeyHolderOnMap(Map map, string key)
    {
        if (map?.mapPawns == null || string.IsNullOrEmpty(key)) return null;
        if (ScanPhysicalKey(map.mapPawns.FreeColonistsSpawned, key, out Pawn found)) return found;
        if (ScanPhysicalKey(map.mapPawns.PrisonersOfColonySpawned, key, out found)) return found;
        if (ScanPhysicalKey(map.mapPawns.SlavesOfColonySpawned, key, out found)) return found;
        return null;
    }

    static bool ScanPhysicalKey(System.Collections.Generic.IReadOnlyList<Pawn> pawns, string key, out Pawn found)
    {
        found = null;
        if (pawns == null) return false;
        for (int i = 0; i < pawns.Count; i++)
        {
            Pawn p = pawns[i];
            if (p == null || p.Dead || p.Destroyed) continue;
            if (RjwBondageHelper.FindMatchingPhysicalHolokey(p, key) == null) continue;
            found = p;
            return true;
        }
        return false;
    }

    static string BuildDeviceBlock(Pawn pawn, Comp_NanoBodysuit nano, FluidAccessNanoPartKind part)
    {
        var sb = new StringBuilder();
        string coverLab = null;
        if (pawn?.apparel?.WornApparel != null)
        {
            for (int i = 0; i < pawn.apparel.WornApparel.Count; i++)
            {
                Apparel ap = pawn.apparel.WornApparel[i];
                if (ap == null) continue;
                if (ap.TryGetComp<Comp_LockableApparel>() != null
                    || ap.TryGetComp<CompShowProducer>() != null
                    || ap.TryGetComp<Comp_NanoBodysuit>() != null)
                {
                    coverLab = ap.LabelCap;
                    break;
                }
            }
        }

        string device = null;
        string status = null;
        string mode = null;
        bool contactBlocked = false;

        if (part == FluidAccessNanoPartKind.Breasts)
        {
            bool nanoPumpOn = nano != null && nano.BreastPumpMode != NanoPumpMode.Off && !nano.OpenBreasts;
            Apparel portable = Comp_PortableBreastPump.GetWornBreastPump(pawn);
            var pc = !nanoPumpOn && portable != null ? portable.TryGetComp<Comp_PortableBreastPump>() : null;
            bool portableOn = pc != null && pc.AutoPump;
            Apparel vibrator = FindWornNippleVibrator(pawn);
            bool pumpOn = nanoPumpOn || portableOn;
            if (nanoPumpOn || portable != null || vibrator != null)
            {
                var parts = new List<string>(3);
                if (!coverLab.NullOrEmpty()) parts.Add(coverLab);
                if (nanoPumpOn) parts.Add("MilkCum.FluidAccessBuiltinBreastPump".Translate());
                else if (portable != null) parts.Add(portable.LabelCap);
                if (vibrator != null) parts.Add(vibrator.LabelCap);
                device = string.Join(" · ", parts);
                status = pumpOn || vibrator != null
                    ? "MilkCum.FluidAccessDevActive".Translate()
                    : "MilkCum.FluidAccessDevInactive".Translate();
                if (nanoPumpOn)
                    mode = Comp_NanoBodysuit.PumpModeLabel(nano.BreastPumpMode);
                else if (portableOn)
                    mode = pc.ForcedMode
                        ? "MilkCum.FluidAccessPumpForced".Translate()
                        : "MilkCum.FluidAccessPumpBasic".Translate();
            }
            contactBlocked = MilkCum.Milk.Permissions.BodyPortResolver.IsPortBlocked(pawn, MilkCum.Milk.Data.UnifiedBodyPort.Breasts);
        }
        else if (part == FluidAccessNanoPartKind.Genitals)
        {
            bool pumpOn = nano != null && nano.GenitalPumpMode != NanoPumpMode.Off && !nano.OpenGenitals;
            Apparel standaloneGenital = nano != null && pumpOn ? null : StandaloneGenitalPumpOf(pawn);
            Apparel genitalVibe = FindWornGenitalVibrator(pawn);
            if (standaloneGenital != null)
            {
                var parts = new List<string>(3);
                parts.Add(standaloneGenital.LabelCap);
                if (genitalVibe != null) parts.Add(genitalVibe.LabelCap);
                device = string.Join(" · ", parts);
                Comp_PortableGenitalPumpBase gpc = standaloneGenital.TryGetComp<Comp_PortableGenitalPumpBase>();
                bool gOn = gpc?.AutoPump == true;
                status = gOn || genitalVibe != null
                    ? "MilkCum.FluidAccessDevActive".Translate()
                    : "MilkCum.FluidAccessDevInactive".Translate();
                if (gOn)
                    mode = gpc.ForcedMode
                        ? "MilkCum.FluidAccessPumpForced".Translate()
                        : "MilkCum.FluidAccessPumpBasic".Translate();
            }
            else if (pumpOn || genitalVibe != null)
            {
                var parts = new List<string>(3);
                if (!coverLab.NullOrEmpty()) parts.Add(coverLab);
                if (pumpOn) parts.Add("MilkCum.FluidAccessBuiltinGenitalPump".Translate());
                if (genitalVibe != null) parts.Add(genitalVibe.LabelCap);
                device = string.Join(" · ", parts);
                status = pumpOn || genitalVibe != null
                    ? "MilkCum.FluidAccessDevActive".Translate()
                    : "MilkCum.FluidAccessDevInactive".Translate();
                if (pumpOn)
                    mode = Comp_NanoBodysuit.PumpModeLabel(nano.GenitalPumpMode);
            }
            contactBlocked = MilkCum.Milk.Permissions.BodyPortResolver.IsPortBlocked(pawn, MilkCum.Milk.Data.UnifiedBodyPort.Genitals);
        }
        else if (part == FluidAccessNanoPartKind.Anus)
        {
            bool plugged = nano != null && nano.AddedPlug;
            bool blocked = false;
            try { blocked = Genital_Helper.anus_blocked(pawn); } catch { }
            Apparel analVibe = FindWornAnalVibrator(pawn);
            if (plugged || blocked || analVibe != null)
            {
                var parts = new List<string>(3);
                if (!coverLab.NullOrEmpty()) parts.Add(coverLab);
                if (plugged)
                    parts.Add("MilkCum.FluidAccessBuiltinAnalPlug".Translate());
                else if (blocked)
                    parts.Add("MilkCum.FluidAccessExternalAnalPlug".Translate());
                if (analVibe != null) parts.Add(analVibe.LabelCap);
                device = string.Join(" · ", parts);
                status = plugged || blocked || analVibe != null
                    ? "MilkCum.FluidAccessDevActive".Translate()
                    : "MilkCum.FluidAccessDevInactive".Translate();
            }
            contactBlocked = MilkCum.Milk.Permissions.BodyPortResolver.IsPortBlocked(pawn, MilkCum.Milk.Data.UnifiedBodyPort.Anus);
        }

        if (device.NullOrEmpty())
        {
            // 乳房/私处/肛门即使没有设备，也与膀胱对称显示只读外接行 (#6)
            if (part is FluidAccessNanoPartKind.Breasts or FluidAccessNanoPartKind.Genitals or FluidAccessNanoPartKind.Anus)
                return "MilkCum.FluidAccessDeviceNone.WithRows".Translate("MilkCum.FluidAccessDeviceNone".Translate(), BuildExternalRows(pawn))
                    + (part == FluidAccessNanoPartKind.Breasts ? ElectricMilkingNote(pawn) : "");
            return "MilkCum.FluidAccessDeviceNone".Translate();
        }

        sb.AppendLine("MilkCum.FluidAccessDevLabel".Translate(device));
        if (!status.NullOrEmpty())
            sb.AppendLine("MilkCum.FluidAccessDevStatus".Translate(status));
        if (!mode.NullOrEmpty())
            sb.AppendLine("MilkCum.FluidAccessDevMode".Translate(mode));
        // #32 显示泵的真实运行参数 + UI-INFO-7 暂停原因细分
        if (part == FluidAccessNanoPartKind.Breasts)
        {
            Apparel bp = Comp_PortableBreastPump.GetWornBreastPump(pawn);
            var bpc = bp?.TryGetComp<Comp_PortableBreastPump>();
            if (bpc != null && bpc.AutoPump)
            {
                sb.AppendLine("MilkCum.FluidAccessBreastPumpStats".Translate(bpc.EffectiveUnitsPerHour.ToString("F2"), bpc.EffectiveLetdownMult.ToString("F2")));
                string pause = BuildPumpPauseSummary(pawn, bpc, out string warn);
                if (!pause.NullOrEmpty())
                    sb.AppendLine("MilkCum.FluidAccessPumpPauseReason".Translate(pause));
                if (!warn.NullOrEmpty())
                    sb.AppendLine("MilkCum.FluidAccessPumpWarnReason".Translate(warn));
            }
        }
        else if (part == FluidAccessNanoPartKind.Genitals)
        {
            Apparel gp = Comp_PortableGenitalPumpBase.GetWornGenitalPump(pawn, lockedOnly: false);
            var gpc = gp != null ? Comp_PortableGenitalPumpBase.GetCompOn(gp, pawn) : null;
            if (gpc != null && gpc.AutoPump)
            {
                sb.AppendLine("MilkCum.FluidAccessGenitalPumpStats".Translate(gpc.EffectiveFluidPerHour.ToString("F1"), gpc.EffectiveOrgasmIntervalHours.ToString("F1")));
                string pause = BuildPumpPauseSummary(pawn, null, out string warn);
                if (!pause.NullOrEmpty())
                    sb.AppendLine("MilkCum.FluidAccessPumpPauseReason".Translate(pause));
                if (!warn.NullOrEmpty())
                    sb.AppendLine("MilkCum.FluidAccessPumpWarnReason".Translate(warn));
            }
        }
        sb.Append("MilkCum.FluidAccessDevContact".Translate(
            contactBlocked
                ? "MilkCum.FluidAccessContactBlocked".Translate()
                : "MilkCum.FluidAccessContactOpen".Translate()));
        if (part == FluidAccessNanoPartKind.Genitals && contactBlocked)
            sb.Append("\n").Append("MilkCum.FluidAccessImpactInfuse".Translate());
        if (part == FluidAccessNanoPartKind.Anus && contactBlocked)
        {
            sb.Append("\n").Append("MilkCum.FluidAccessImpactInfuse".Translate());
            sb.Append("\n").Append("MilkCum.FluidAccessImpactToilet".Translate());
        }
        if (part is FluidAccessNanoPartKind.Breasts or FluidAccessNanoPartKind.Genitals)
            sb.Append(BuildExternalRows(pawn));
        if (part == FluidAccessNanoPartKind.Breasts)
            sb.Append(ElectricMilkingNote(pawn));
        return sb.ToString();
    }

    static Apparel StandaloneGenitalPumpOf(Pawn pawn)
    {
        Apparel pump = Comp_PortableGenitalPumpBase.GetWornGenitalPump(pawn, lockedOnly: false);
        if (pump == null || NanoBodysuitUtility.IsNanoSuit(pump)) return null;
        return pump;
    }

    static Apparel FindWornNippleVibrator(Pawn pawn)
    {
        var worn = pawn?.apparel?.WornApparel;
        if (worn == null) return null;
        for (int i = 0; i < worn.Count; i++)
        {
            Apparel a = worn[i];
            if (a == null) continue;
            if (a.TryGetComp<Comp_ApparelNippleVibrator>() != null)
                return a;
        }
        return FindFirstWornByDefNames(pawn, S16NippleVibratorDefs);
    }

    static Apparel FindWornGenitalVibrator(Pawn pawn)
        => FindFirstWornByDefNames(pawn, S16GenitalVibratorDefs);

    static Apparel FindWornAnalVibrator(Pawn pawn)
        => FindFirstWornByDefNames(pawn, S16AnalVibratorDefs);

    static readonly ThingDef[] S16NippleVibratorDefs =
        DefUtility.GetThingDefs("S16_WiredNippleVibrators");

    static readonly ThingDef[] S16GenitalVibratorDefs =
        DefUtility.GetThingDefs("S16_Vibrator", "S16_WiredVibrator", "S16_VibratorDouble", "S16_DoubleWiredVibrator");

    static readonly ThingDef[] S16AnalVibratorDefs =
        DefUtility.GetThingDefs("S16_WiredAnalVibrator", "S16_DoubleWiredVibrator");

    static Apparel FindFirstWornByDefNames(Pawn pawn, ThingDef[] defs)
    {
        var worn = pawn?.apparel?.WornApparel;
        if (worn == null || defs == null || defs.Length == 0) return null;
        for (int i = 0; i < worn.Count; i++)
        {
            Apparel a = worn[i];
            if (a?.def == null) continue;
            for (int j = 0; j < defs.Length; j++)
                if (a.def == defs[j]) return a;
        }
        return null;
    }

    /// <summary>
    /// 只读「外接：…」行，加上按 4 态显示的一项明细：
    /// 互联-导管 → 只显对连对象；床边站 → 只显床边站状态；集液袋 → 只显集液袋；未接入 → 不显明细。
    /// </summary>
    static string BuildExternalRows(Pawn pawn)
    {
        PumpExternalConnection ext = PumpExternalConnectionUtility.Resolve(pawn, out Thing bagOrStation, out Pawn partner);
        var sb = new StringBuilder();
        sb.Append("\n").Append("MilkCum.FluidAccessDevExt".Translate(PumpExternalConnectionUtility.Label(ext)));
        switch (ext)
        {
            case PumpExternalConnection.Interconnect:
                if (partner != null)
                {
                    float days = CatheterLinkUtility.GetLinkDays(pawn);
                    float mult = MilkCum.Milk.Cultivation.BioTaijiResonanceSystem.GetAssimilationRateMult(pawn);
                    sb.Append("\n").Append("MilkCum.FluidAccessExtLinkPartner".Translate(partner.LabelShort));
                    if (days > 0.01f)
                        sb.Append($" · {days:F1}d (×{mult:F2})");
                }
                break;
            case PumpExternalConnection.BedsideStation:
                if (bagOrStation != null)
                {
                    var st = bagOrStation.TryGetComp<Comp_BedsideStationStorage>();
                    bool isPowered = st != null
                        ? st.IsPowered
                        : (bagOrStation.TryGetComp<CompPowerTrader>()?.PowerOn ?? true);
                    string pwrStr = isPowered
                        ? "MilkCum.FluidAccessExtPowerOn".Translate()
                        : "MilkCum.FluidAccessExtPowerOff".Translate();
                    string capStr = st != null ? $" ({st.StackCount}/{st.Props.maxStacks})" : "";
                    sb.Append("\n").Append("MilkCum.FluidAccessExtBedside".Translate(bagOrStation.LabelCap)).Append(" · ").Append(pwrStr).Append(capStr);
                    if (st != null)
                    {
                        var conflicts = new List<string>(3);
                        InfusedFluidKind[] kinds = { InfusedFluidKind.Milk, InfusedFluidKind.Cum, InfusedFluidKind.Urine };
                        for (int ki = 0; ki < kinds.Length; ki++)
                        {
                            InfusedFluidKind fk = kinds[ki];
                            if (st.GetFluidRemainder(fk) <= 0.00001f) continue;
                            Pawn rs = st.GetFluidRemainderSource(fk);
                            if (rs != null && rs != pawn)
                                conflicts.Add($"{FluidInfusionUtility.KindLabel(fk)}:{rs.LabelShort}");
                        }
                        if (conflicts.Count > 0)
                            sb.Append("\n").Append("MilkCum.FluidAccessExtBedsideConflict".Translate(string.Join(" / ", conflicts)));
                    }
                }
                break;
            case PumpExternalConnection.SterileBag:
                if (bagOrStation != null)
                {
                    Comp_SterileBag bc = bagOrStation.TryGetComp<Comp_SterileBag>();
                    string fill = bc != null ? bc.Fill01.ToStringPercent() : "";
                    string detail = "";
                    if (bc != null && !bc.IsEmpty)
                    {
                        var mix = new List<string>(bc.EntriesForProducerPurge.Count);
                        for (int i = 0; i < bc.EntriesForProducerPurge.Count; i++)
                        {
                            var e = bc.EntriesForProducerPurge[i];
                            if (e == null || e.amount <= 0.0001f) continue;
                            mix.Add($"{FluidInfusionUtility.KindLabel(e.kind)} {(e.amount / bc.Capacity).ToStringPercent()}");
                        }
                        if (mix.Count > 0) detail += " · " + string.Join("/", mix);
                        // #1/#3 标出产主与关系短标签（本人/伴侣/他源）
                        if (bc.SourceProducer != null)
                        {
                            string tag = bc.SourceProducer == pawn
                                ? "MilkCum.FluidAccessSrcSelf".Translate()
                                : (LatexDualResonanceHelper.TryGetMutualPartner(pawn, out Pawn mp, out _, out _) && mp == bc.SourceProducer)
                                    ? "MilkCum.FluidAccessSrcPartner".Translate()
                                    : "MilkCum.FluidAccessSrcOther".Translate();
                            detail += $" · {bc.SourceProducer.LabelShort}({tag})";
                        }
                    }
                    sb.Append("\n").Append("MilkCum.FluidAccessExtBag".Translate(bagOrStation.LabelCap, fill)).Append(detail);
                    // #2 高低挂三部位流向短状态
                    if (CatheterUtility.IsFlowPathActive(pawn, out var curHang))
                    {
                        string flowKey = curHang == BagHangPosition.HighInfuse
                            ? "MilkCum.FluidAccessFlowHigh"
                            : "MilkCum.FluidAccessFlowLow";
                        sb.Append("\n").Append(flowKey.Translate());
                    }
                }
                break;
        }
        string chamberSummary = BuildChamberRoomSummary(pawn);
        if (!chamberSummary.NullOrEmpty())
            sb.Append("\n").Append(chamberSummary);
        return sb.ToString();
    }

    /// <summary>UI-INFO-7：区分真实阻塞/暂停原因与仅持续消耗的饥饿/疲劳提醒。</summary>
    static string BuildPumpPauseSummary(Pawn pawn, Comp_PortableBreastPump breastPump, out string warn)
    {
        warn = null;
        if (pawn == null) return null;
        var blockers = new List<string>(3);
        var warns = new List<string>(2);
        if (pawn.needs?.food != null && pawn.needs.food.CurCategory >= HungerCategory.UrgentlyHungry)
            warns.Add("MilkCum.FluidAccessPauseLowFood".Translate());
        if (pawn.needs?.rest != null && pawn.needs.rest.CurLevelPercentage <= 0.10f)
            warns.Add("MilkCum.FluidAccessPauseFatigue".Translate());
        if (breastPump != null)
        {
            var eq = pawn.CompMilkCumMilkable();
            float minFull = (breastPump.props as CompProperties_PortableBreastPump)?.minFullness ?? 0.05f;
            if (eq != null && eq.TotalPoolEquivalent() < minFull)
                blockers.Add("MilkCum.FluidAccessPauseLowPool".Translate());
        }
        PumpExternalConnection ext = PumpExternalConnectionUtility.Resolve(pawn, out Thing target, out _);
        if (ext == PumpExternalConnection.BedsideStation && target != null)
        {
            var st = target.TryGetComp<Comp_BedsideStationStorage>();
            if (st != null)
            {
                if (!st.IsPowered)
                    blockers.Add("MilkCum.FluidAccessPauseStationUnpowered".Translate());
                else if (st.StackCount >= st.Props.maxStacks)
                    blockers.Add("MilkCum.FluidAccessPauseStationFull".Translate());
            }
        }
        if (warns.Count > 0)
            warn = string.Join(" / ", warns);
        return blockers.Count > 0 ? string.Join(" / ", blockers) : null;
    }

    /// <summary>UI-INFO-8：三腔室剩余空间与密封状态单行摘要。</summary>
    static string BuildChamberRoomSummary(Pawn pawn)
    {
        if (pawn == null) return null;
        var items = new List<string>(3);
        void Add(FluidInfusionChamber ch, InfusedFluidKind kind, string labelKey)
        {
            if (FluidInfusionUtility.TryGet(pawn, ch) == null) return;
            float room = FluidInfusionUtility.GetChamberRoom(pawn, ch, kind);
            bool sealedCh = FluidInfusionUtility.IsChamberSealed(pawn, ch);
            string state = sealedCh
                ? "MilkCum.FluidAccessChamberSealed".Translate()
                : "MilkCum.FluidAccessChamberLeak".Translate();
            items.Add($"{labelKey.Translate()} {room.ToStringPercent()}({state})");
        }
        Add(FluidInfusionChamber.Womb, InfusedFluidKind.Milk, "MilkCum.FluidAccessChamberWomb");
        Add(FluidInfusionChamber.Bladder, InfusedFluidKind.Urine, "MilkCum.FluidAccessChamberBladder");
        Add(FluidInfusionChamber.Anus, InfusedFluidKind.Cum, "MilkCum.FluidAccessChamberAnusCum");
        return items.Count > 0
            ? "MilkCum.FluidAccessChambersRow".Translate(string.Join(" · ", items))
            : null;
    }

    /// <summary>仅当本人正在通电的电动挤奶泵（MilkCum_MilkingElectric）上被挤奶时，乳房卡设备栏追加临时状态。</summary>
    static string ElectricMilkingNote(Pawn pawn)
    {
        string note = "\n" + "MilkCum.FluidAccessElectricMilkingJob".Translate();
        if (pawn?.MapHeld?.mapPawns == null) return "";
        if (IsElectricMilkingJobOn(pawn, pawn)) return note;
        var pawns = pawn.MapHeld.mapPawns.AllPawnsSpawned;
        for (int i = 0; i < pawns.Count; i++)
        {
            Pawn p = pawns[i];
            if (p == null || p == pawn) continue;
            if (IsElectricMilkingJobOn(p, pawn)) return note;
        }
        return "";
    }

    static bool IsElectricMilkingJobOn(Pawn worker, Pawn target)
    {
        if (worker?.jobs?.curDriver is not MilkCum.Milk.Jobs.JobDriver_MilkCumMilk driver) return false;
        if (driver.Target != target) return false;
        Building_Milking b = driver.MilkBuilding;
        if (b == null || b.def != MilkCumDefOf.MilkCum_MilkingElectric) return false;
        CompPowerTrader power = b.TryGetComp<CompPowerTrader>();
        return power != null && power.PowerOn;
    }

    static void FillCombinedPills(Pawn pawn, Comp_NanoBodysuit nano, FluidAccessSnapshot s)
    {
        string lockedTxt = "MilkCum.FluidAccessCtrlLocked".Translate();
        string unlockedTxt = "MilkCum.FluidAccessCtrlUnlocked".Translate();
        string openOn = "MilkCum.FluidAccessOpenShortOn".Translate();
        string openOff = "MilkCum.FluidAccessOpenShortOff".Translate();

        // Genitals
        {
            bool gLocked = nano != null && nano.GenitalsLocked;
            bool gOpen = nano != null && nano.OpenGenitals;
            bool gPumpOn = false;
            string gPumpMode = null;
            if (nano != null && nano.GenitalPumpMode != NanoPumpMode.Off)
            {
                gPumpOn = true;
                gPumpMode = nano.GenitalPumpMode == NanoPumpMode.Forced
                    ? "MilkCum.FluidAccessPumpForced".Translate()
                    : "MilkCum.FluidAccessPumpBasic".Translate();
            }
            else
            {
                Apparel gp = StandaloneGenitalPumpOf(pawn);
                var gpc = gp?.TryGetComp<Comp_PortableGenitalPumpBase>();
                if (gpc != null && gpc.AutoPump)
                {
                    gPumpOn = true;
                    gPumpMode = gpc.ForcedMode
                        ? "MilkCum.FluidAccessPumpForced".Translate()
                        : "MilkCum.FluidAccessPumpBasic".Translate();
                }
            }
            string pShort = gPumpOn
                ? "MilkCum.FluidAccessPumpOnModeShort".Translate(gPumpMode ?? "")
                : "MilkCum.FluidAccessPumpOffShort".Translate();
            string lockOpen = nano != null
                ? $"{(gLocked ? lockedTxt : unlockedTxt)} · {(gOpen ? openOn : openOff)}"
                : (gLocked ? lockedTxt : unlockedTxt);
            string semStatus = BuildGenitalSemenStatus(pawn);
            s.GenitalSemenPill = $"{lockOpen} · {pShort} · {semStatus}";
        }
    }

    static string JoinTips(string a, string b)
    {
        if (b.NullOrEmpty()) return a;
        if (a.NullOrEmpty()) return b;
        return a + "\n" + b;
    }

    static void FillHeadAndLiveData(Pawn pawn, CompMilkCumMilkable comp, Comp_NanoBodysuit nano, FluidAccessSnapshot s)
    {
        if (pawn == null) return;

        // 1. Batch 5 路线 A：左右独立乳池 + 深层储备 + 追奶 + 未愈合穿孔 + 全方位乳池指标
        s.BreastSides.Clear();
        if (comp != null)
        {
            var entries = comp.OpBreastPoolEntries();
            var lactComp = pawn.LactatingHediffComp();
            var breastList = pawn.GetBreastsCached();
            Hediff primaryBreast = null;
            int primaryIdx = 0;
            if (breastList != null)
            {
                for (int b = 0; b < breastList.Count; b++)
                {
                    if (breastList[b]?.def != null && BreastPoolExtensions.CanBreastHediffLactate(breastList[b]))
                    {
                        primaryBreast = breastList[b];
                        primaryIdx = b;
                        break;
                    }
                }
                if (primaryBreast == null && breastList.Count > 0) primaryBreast = breastList[0];
            }
            float adaptAvg = comp.GetAdaptationCapacityMultiplier();
            bool hasMastitisAny = false;
            bool anyLowForced = false;
            bool breastForced = (nano != null && nano.BreastPumpMode == NanoPumpMode.Forced && !nano.OpenBreasts)
                || (Comp_PortableBreastPump.GetWornBreastPump(pawn)?.TryGetComp<Comp_PortableBreastPump>() is { AutoPump: true, ForcedMode: true });
            if (entries != null)
            {
                for (int i = 0; i < entries.Count; i++)
                {
                    var e = entries[i];
                    if (string.IsNullOrEmpty(e.Key)) continue;
                    float adaptSide = comp.GetSideAdaptationMultiplier(e.Key, e.Capacity, adaptAvg);
                    float sideCap = Mathf.Max(0.01f, e.Capacity * adaptSide);
                    float full = comp.GetFullnessForKey(e.Key);
                    bool inf = comp.MastitisInflamedSides != null && comp.MastitisInflamedSides.Contains(e.Key);
                    if (inf) hasMastitisAny = true;
                    float comfortRatio = full / sideCap;
                    if (breastForced && comfortRatio < 0.15f) anyLowForced = true;
                    float stretchCap = Mathf.Max(sideCap, sideCap * e.StretchCapFactor);
                    float fullMl = BreastVolumeMath.PoolUnitsToMl(full);
                    float weanRatio = comp.GetSideWeaningFlowRatio(e.Key);
                    float letdownMult = (MilkCumSettings.enableLetdownReflex && lactComp != null)
                        ? lactComp.GetLetdownReflexFlowMultiplier(e.Key)
                        : 1f;
                    float leak = comp.lastTickOverflowLeakBySide != null && comp.lastTickOverflowLeakBySide.TryGetValue(e.Key, out float lv) ? lv : 0f;
                    float hindRatio = DualMilkStoreMath.ComputeHindmilkRatio(comfortRatio, comfortRatio);
                    string curCup = null;
                    float curWeightG = 0f;
                    float singleTissueMl = 0f;
                    if (primaryBreast != null && BreastPoolExtensions.TryGetSingleBreastCurrentMetrics(
                            pawn, primaryBreast, primaryIdx, fullMl,
                            out singleTissueMl, out _, out curWeightG, out _, out var curBs))
                    {
                        curCup = curBs.ToString();
                    }
                    ThingDef sideMilkDef = comp.ResolveMilkDefForSide(e.Key);
                    s.BreastSides.Add(new BreastSideVm
                    {
                        Key = e.Key,
                        Label = e.IsLeft ? "MilkCum.PoolLeftBreast".Translate() : "MilkCum.PoolRightBreast".Translate(),
                        MilkLabel = sideMilkDef?.LabelCap ?? "",
                        MilkDefName = sideMilkDef?.defName,
                        MilkTint = sideMilkDef?.graphicData?.color ?? Color.white,
                        IsLeft = e.IsLeft,
                        HasMastitis = inf,
                        Fullness = full,
                        BaseCap = sideCap,
                        StretchCap = stretchCap,
                        FullnessMl = fullMl,
                        BaseCapMl = BreastVolumeMath.PoolUnitsToMl(sideCap),
                        StretchCapMl = BreastVolumeMath.PoolUnitsToMl(stretchCap),
                        CurrentCup = curCup,
                        CurrentWeightGrams = curWeightG,
                        SingleTissueMl = singleTissueMl,
                        AdaptationMult = adaptSide,
                        WeaningFlowRatio = weanRatio,
                        LetdownMult = letdownMult,
                        OverflowLeak = leak,
                        HindmilkRatio = hindRatio,
                    });
                }
            }
            s.IsPowerPumping = anyLowForced;
            s.HasUnhealedBreastPiercing = KcdPiercingFluidAccessHelper.HasUnhealedBreastPiercing(pawn);
            s.HasNanoBreastSupport = BreastPoolExtensions.HasNanoBreastSupport(pawn);
            s.BreastPhysicalSummary = BuildBreastPhysicalSummary(pawn, comp);

            if (hasMastitisAny) { s.BreastAlertLevel = PartAlertLevel.Critical; s.BreastAlertTag = "MilkCum.UiAlertMastitis".Translate(); }
            else if (s.HasUnhealedBreastPiercing && breastForced) { s.BreastAlertLevel = PartAlertLevel.Warn; s.BreastAlertTag = "MilkCum.UiAlertPiercingPause".Translate(); }
            else if (comp.maxFullness > 0.01f && comp.Fullness >= comp.maxFullness * 0.95f) { s.BreastAlertLevel = PartAlertLevel.Warn; s.BreastAlertTag = "MilkCum.UiAlertEngorged".Translate(); }
        }
        else
        {
            s.HasNanoBreastSupport = BreastPoolExtensions.HasNanoBreastSupport(pawn);
            s.BreastPhysicalSummary = BuildBreastPhysicalSummary(pawn, null);
        }

        // 2. Batch 4A：三腔室 mL 容量与多液种分段液位 + 阴茎/阴道/肛门 RJW 物理摘要 + RJW 生育开关/性欲/指定
        s.HasFertilityToggle = RJWSexPartExtensions.HasAnyFertilityTogglePart(pawn);
        s.FertilityToggleState = s.HasFertilityToggle ? RJWSexPartExtensions.GetFertilityToggleState(pawn) : 0;
        s.NeedSexCurLevel = RJWSexPartExtensions.GetNeedSexLevel(pawn);
        s.RjwDesignationBadge = RJWSexPartExtensions.BuildRjwDesignationBadge(pawn);
        string sexNote = s.NeedSexCurLevel >= 0f
            ? (s.NeedSexCurLevel < 0.25f
                ? "MilkCum.UiNeedSexHorny".Translate(s.NeedSexCurLevel.ToStringPercent()).ToString()
                : "MilkCum.UiNeedSexLabel".Translate(s.NeedSexCurLevel.ToStringPercent()).ToString())
            : null;
        s.GenitalSemenPhysicalSummary = JoinSummary(RJWSexPartExtensions.BuildPenisPhysicalSummary(pawn), sexNote);
        s.GenitalVaginaPhysicalSummary = JoinSummary(RJWSexPartExtensions.BuildVaginaPhysicalSummary(pawn), sexNote);
        s.AnusPhysicalSummary = RJWSexPartExtensions.BuildAnusPhysicalSummary(pawn);
        FillChamberVm(pawn, FluidInfusionChamber.Bladder, s.BladderChamber);
        FillChamberVm(pawn, FluidInfusionChamber.Womb, s.WombChamber);
        FillChamberVm(pawn, FluidInfusionChamber.Anus, s.RectumChamber);
        if (s.BladderChamber.CapacityMl > 0.01f && s.BladderChamber.OccupiedMl / s.BladderChamber.CapacityMl >= 0.85f)
        {
            s.BladderAlertLevel = PartAlertLevel.Critical;
            s.BladderAlertTag = "MilkCum.UiAlertFull".Translate();
        }
        else if (CatheterUtility.TryGetActiveCatheter(pawn, out _, out _, out Thing cathBag, out _)
                 && cathBag?.TryGetComp<Comp_SterileBag>() is { IsFull: true })
        {
            s.BladderAlertLevel = PartAlertLevel.Warn;
            s.BladderAlertTag = "MilkCum.UiAlertBagFull".Translate();
        }

        // 3. Batch 1：Comp_PawnAnatomy 精细解剖树
        s.GenitalSemenNodes.Clear();
        s.GenitalVaginaNodes.Clear();
        s.UrinaryNodes.Clear();
        s.AnalNodes.Clear();
        var anat = pawn.GetAnatomyComp();
        if (anat != null)
        {
            anat.SyncFromRjwParts();
            s.ActiveUrethraFlowCoeff = anat.GetActiveUrethraFlowCoeff();
            s.TestisVitalityScale = anat.GetTestisVitalityScale();
            var list = anat.Nodes;
            for (int i = 0; i < list.Count; i++)
            {
                var inst = list[i];
                var def = inst?.Def;
                if (def == null) continue;
                MilkCum.Milk.Data.UnifiedBodyPort nodePort = def.defName.Contains("Urethra")
                    ? MilkCum.Milk.Data.UnifiedBodyPort.Urethra
                    : (def.defName.Contains("Sphincter") || def.requiredSexPart == MilkCum.Milk.Defs.AnatomySexPartKind.Anus
                        ? MilkCum.Milk.Data.UnifiedBodyPort.Anus
                        : (def.requiredSexPart == MilkCum.Milk.Defs.AnatomySexPartKind.Penis
                            ? MilkCum.Milk.Data.UnifiedBodyPort.Penis
                            : (def.requiredSexPart == MilkCum.Milk.Defs.AnatomySexPartKind.Vagina
                                ? MilkCum.Milk.Data.UnifiedBodyPort.Vagina
                                : MilkCum.Milk.Data.UnifiedBodyPort.Genitals)));
                var vm = new AnatomyNodeVm
                {
                    DefName = def.defName,
                    Label = def.LabelCap,
                    Intact = inst.intact,
                    Vasectomized = inst.vasectomized,
                    CanRegrow = def.canRegrow,
                    Sensitivity = def.sensitivity,
                    AssimProgress01 = LatexAssimilationSystem.GetPortAssimilationProgress(pawn, nodePort),
                };
                if (def.defName.Contains("Urethra"))
                    s.UrinaryNodes.Add(vm);
                else if (def.defName.Contains("Sphincter"))
                    s.AnalNodes.Add(vm);
                else if (def.requiredSexPart == MilkCum.Milk.Defs.AnatomySexPartKind.Penis)
                    s.GenitalSemenNodes.Add(vm);
                else if (def.requiredSexPart == MilkCum.Milk.Defs.AnatomySexPartKind.Vagina)
                    s.GenitalVaginaNodes.Add(vm);
            }
        }

        // 4. Batch 4A：活性催化剂 Buff & 兄妹追赶同步标识
        if (MilkCumDefOf.MilkCum_FluidCatalystBuff != null && pawn.health?.hediffSet != null)
        {
            Hediff cat = pawn.health.hediffSet.GetFirstHediffOfDef(MilkCumDefOf.MilkCum_FluidCatalystBuff);
            if (cat != null)
            {
                s.HasCatalystBuff = true;
                var dis = cat.TryGetComp<HediffComp_Disappears>();
                s.CatalystRemainingHours = dis != null ? dis.ticksToDisappear / 2500f : 0f;
            }
        }
        if (MilkCum.Milk.SiblingBond.SiblingBondUtility.TryGetAdultSiblingPartner(pawn, out Pawn sib)
            && sib != null && !sib.Dead
            && LatexDualResonanceHelper.TryGetMutualPartner(pawn, out Pawn mutual, out _, out _)
            && mutual == sib)
        {
            s.SiblingCatchupLabel = "MilkCum.UiSiblingCatchup".Translate(sib.LabelShort);
        }

        // 5. Head / 口部与头套端口
        Comp_NanoBodysuit headNano = NanoBodysuitUtility.GetWornCompForPart(pawn, NanoBodysuitQueryPart.Default) ?? nano;
        bool mouthBlocked = MilkCum.Milk.Permissions.BodyPortResolver.IsMouthBlocked(pawn, out _);
        s.ShowHead = headNano != null || mouthBlocked;
        s.HeadLocked = headNano != null && headNano.HoodLocked;
        bool headMouthOpen = headNano != null && headNano.OpenMouth;
        s.HeadMouthBlocked = mouthBlocked;
        s.HeadTitle = "MilkCum.UiPartHead".Translate();
        s.HeadBody = mouthBlocked
            ? "MilkCum.UiHeadBlocked".Translate()
            : (headMouthOpen ? "MilkCum.UiHeadOpen".Translate() : "MilkCum.UiHeadFree".Translate());
        s.HeadAssimBadge = PartAssimBadge(pawn, MilkCum.Milk.Data.UnifiedBodyPort.Head, s.FullyAssimilated);
        s.HeadHealthPermanent = s.HeadBody;
        s.HeadLockBlock = s.HeadLocked ? "MilkCum.FluidAccessCtrlLocked".Translate() : "MilkCum.FluidAccessCtrlUnlocked".Translate();
        s.HeadDeviceBlock = headNano != null ? Comp_NanoBodysuit.HoodLabel(headNano.HoodForm) : "-";
        if (mouthBlocked && pawn.needs?.food != null && pawn.needs.food.CurLevelPercentage < 0.35f)
        {
            s.HeadAlertLevel = PartAlertLevel.Critical;
            s.HeadAlertTag = "MilkCum.UiAlertMouthLocked".Translate();
        }
        else if (s.HeadLocked && mouthBlocked)
        {
            s.HeadAlertLevel = PartAlertLevel.Warn;
            s.HeadAlertTag = "MilkCum.FluidAccessLockedShort".Translate();
        }

        // 6. 路线 A：生物太极 · 活体谐振
        s.BioContract = MilkCum.Milk.Cultivation.BioTaijiResonanceSystem.ResolveContract(pawn, out _);
        if (MilkCum.Milk.Cultivation.BioTaijiResonanceSystem.TryGetRecord(pawn, out var bioRec) && bioRec != null)
        {
            s.BioTier = bioRec.tier;
            s.BioYinYang = bioRec.yinYang;
            s.BioZone = MilkCum.Milk.Data.DualCultivationMath.ClassifyZone(bioRec.yinYang);
            float req = MilkCum.Milk.Data.DualCultivationMath.NextTierXpRequired(bioRec.tier);
            s.BioTierXp01 = req > 0f ? Mathf.Clamp01(bioRec.tierXp / req) : 1f;
            s.BioTransitionReady = bioRec.transitionReady;
        }
        else
        {
            s.BioTier = MilkCum.Milk.Data.ResonanceTier.InitialLink;
            s.BioYinYang = 0f;
            s.BioZone = MilkCum.Milk.Data.YinYangZone.Equilibrium;
            s.BioTierXp01 = 0f;
            s.BioTransitionReady = false;
        }
        s.BioOrifices = MilkCum.Milk.Cultivation.BioTaijiResonanceSystem.GetOrificeMastery(pawn);
        s.BioInSuite = MilkCum.Milk.Cultivation.BioTaijiResonanceSystem.IsInNursingSuite(pawn);
        s.BioHealedPiercings = MilkCum.Milk.Cultivation.BioTaijiResonanceSystem.CountPiercings(pawn, out _);

        // 7. 兄妹合流 #2：把已有 SiblingBond 契约/共鸣/档案馆直接亮在 UI
        s.SiblingArchiveLines.Clear();
        if (MilkCum.Milk.SiblingBond.SiblingBondUtility.TryGetAdultSiblingPartner(pawn, out Pawn sibP) && sibP != null)
        {
            s.SiblingPartner = sibP;
            s.SiblingStage = MilkCum.Milk.SiblingBond.SiblingBondState.GetStage(pawn, sibP);
            var sgc = MilkCum.Milk.SiblingBond.GameComponent_SiblingBond.Instance;
            if (sgc != null && sgc.TryGet(pawn, sibP, out var sRec) && sRec != null)
            {
                s.SiblingTwinContract = sRec.twinContract;
                s.SiblingDeepEmpathy = sRec.deepEmpathy;
            }
            if (sgc != null)
            {
                int added = 0;
                foreach (string line in sgc.ArchiveLinesFor(pawn, sibP, 2))
                {
                    if (!line.NullOrEmpty())
                    {
                        s.SiblingArchiveLines.Add(line);
                        if (++added >= 2) break;
                    }
                }
            }
        }
        else
        {
            s.SiblingPartner = null;
        }
    }

    static void FillChamberVm(Pawn pawn, FluidInfusionChamber chamber, ChamberVm vm)
    {
        vm.Segments.Clear();
        vm.CapacityMl = FluidInfusionUtility.GetChamberCapacityMl(pawn, chamber);
        vm.IsPregnant = chamber == FluidInfusionChamber.Womb && vm.CapacityMl > MilkCum.Milk.Data.AnatomyRoutingMath.UterusNonPregnantMaxMl + 1f;
        var comp = FluidInfusionUtility.TryGet(pawn, chamber);
        float totalFrac = 0f;
        // 膀胱：同步 Dubs Bad Hygiene 自然尿意（1 - CurLevelPercentage：0=排空，1=憋满）
        if (chamber == FluidInfusionChamber.Bladder)
        {
            float dbhUrine01 = MilkCum.Compat.DubsBadHygieneCompat.GetBladderNeed01(pawn);
            if (dbhUrine01 > 0.005f)
            {
                totalFrac += dbhUrine01;
                vm.Segments.Add(new FluidSegmentVm
                {
                    Fraction = Mathf.Clamp01(dbhUrine01),
                    Color = UiFlowLayout.FluidUrineColor,
                    Kind = InfusedFluidKind.Urine,
                    IsSelf = true,
                    SourceId = pawn.thingIDNumber,
                    SourceLabel = pawn.LabelShort,
                    DensityGPerMl = FluidStratificationMath.GetDensityGPerMl(FluidStratumKind.Urine),
                });
            }
        }
        if (comp?.entries != null)
        {
            for (int i = 0; i < comp.entries.Count; i++)
            {
                var e = comp.entries[i];
                if (e == null || e.amount <= 0.0001f) continue;
                bool isSelf = e.sourceProducer == null || e.sourceProducer == pawn;
                int srcId = e.sourceProducer != null ? e.sourceProducer.thingIDNumber : pawn.thingIDNumber;
                Color segCol = FluidColor(e.kind, e.sourceProducer);
                if (!isSelf)
                    segCol = ApplyDonorColorShift(segCol, srcId);
                totalFrac += e.amount;
                vm.Segments.Add(new FluidSegmentVm
                {
                    Fraction = Mathf.Clamp01(e.amount),
                    Color = segCol,
                    Kind = e.kind,
                    IsSelf = isSelf,
                    SourceId = srcId,
                    SourceLabel = e.sourceProducer?.LabelShort,
                    DensityGPerMl = FluidStratificationMath.GetDensityGPerMl(ToStratumKind(e.kind, isBlood: false)),
                });
            }
        }
        // 子宫/直肠同步叠加 Cumpilation 占用与月经系统真实经血/精液
        if (chamber == FluidInfusionChamber.Womb)
        {
            float cumflationFrac = 0f;
            if (Cumpilation.DefOfs.Cumpilation_Cumflation != null)
            {
                float sev = pawn.health?.hediffSet?.GetFirstHediffOfDef(Cumpilation.DefOfs.Cumpilation_Cumflation)?.Severity ?? 0f;
                cumflationFrac = Mathf.Clamp01(sev / 1.05f);
                if (cumflationFrac > 0.001f)
                {
                    totalFrac += cumflationFrac;
                    vm.Segments.Add(new FluidSegmentVm
                    {
                        Fraction = cumflationFrac,
                        Color = UiFlowLayout.FluidCumColor,
                        Kind = InfusedFluidKind.Cum,
                        IsSelf = false,
                        SourceId = -1,
                        DensityGPerMl = FluidStratificationMath.GetDensityGPerMl(FluidStratumKind.Cum),
                    });
                }
            }
            var mSnap = MilkCum.Compat.MenstruationCompat.ReadVisualSnapshot(pawn);
            if (mSnap.Available)
            {
                if (mSnap.IsBleeding)
                {
                    const float bloodFrac = 0.14f;
                    totalFrac += bloodFrac;
                    vm.Segments.Add(new FluidSegmentVm
                    {
                        Fraction = bloodFrac,
                        Color = new Color(0.76f, 0.14f, 0.20f, 0.92f),
                        Kind = InfusedFluidKind.None,
                        IsBlood = true,
                        IsSelf = true,
                        SourceId = pawn.thingIDNumber,
                        SourceLabel = pawn.LabelShort,
                        DensityGPerMl = FluidStratificationMath.GetDensityGPerMl(FluidStratumKind.Blood),
                    });
                }
                float extraCum = Mathf.Max(0f, mSnap.TotalCumPercent - cumflationFrac);
                if (extraCum > 0.005f)
                {
                    totalFrac += extraCum;
                    vm.Segments.Add(new FluidSegmentVm
                    {
                        Fraction = Mathf.Clamp01(extraCum),
                        Color = Color.Lerp(UiFlowLayout.FluidCumColor, mSnap.MixtureColor, 0.35f),
                        Kind = InfusedFluidKind.Cum,
                        IsSelf = false,
                        SourceId = -2,
                        DensityGPerMl = FluidStratificationMath.GetDensityGPerMl(FluidStratumKind.Cum),
                    });
                }
            }
        }
        else if (chamber == FluidInfusionChamber.Anus)
        {
            HediffDef stuffDef = DefDatabase<HediffDef>.GetNamedSilentFail("Cumpilation_Cumstuffed");
            float sev = stuffDef != null ? (pawn.health?.hediffSet?.GetFirstHediffOfDef(stuffDef)?.Severity ?? 0f) : 0f;
            if (sev > 0.001f)
            {
                totalFrac += sev;
                vm.Segments.Add(new FluidSegmentVm
                {
                    Fraction = Mathf.Clamp01(sev),
                    Color = UiFlowLayout.FluidCumColor,
                    Kind = InfusedFluidKind.Cum,
                    IsSelf = false,
                    SourceId = -1,
                    DensityGPerMl = FluidStratificationMath.GetDensityGPerMl(FluidStratumKind.Cum),
                });
            }
        }

        // 按物理密度（重→轻）与来源（自身→他人→SourceId）自底向上排序
        if (vm.Segments.Count > 1)
        {
            vm.Segments.Sort((a, b) => FluidStratificationMath.CompareBottomToTop(
                a.DensityGPerMl, a.IsSelf, a.SourceId,
                b.DensityGPerMl, b.IsSelf, b.SourceId));
        }

        vm.OccupiedMl = Mathf.Clamp01(totalFrac) * vm.CapacityMl;
    }

    internal static FluidStratumKind ToStratumKind(InfusedFluidKind kind, bool isBlood)
    {
        if (isBlood) return FluidStratumKind.Blood;
        return kind switch
        {
            InfusedFluidKind.LivingLatex => FluidStratumKind.LivingLatex,
            InfusedFluidKind.Cum => FluidStratumKind.Cum,
            InfusedFluidKind.Milk => FluidStratumKind.Milk,
            InfusedFluidKind.Urine => FluidStratumKind.Urine,
            InfusedFluidKind.GirlCum => FluidStratumKind.GirlCum,
            _ => FluidStratumKind.Milk,
        };
    }

    /// <summary>为他人来源的同种液体施加微幅稳定色差，便于区分「自己尿液 vs 他人尿液」等分层。</summary>
    internal static Color ApplyDonorColorShift(Color baseCol, int sourceId)
    {
        float hash = ((sourceId * 2654435761u) & 0xFFFFu) / 65535f;
        float lumShift = Mathf.Lerp(-0.16f, 0.14f, hash);
        float warmShift = Mathf.Lerp(-0.06f, 0.08f, Mathf.Repeat(hash * 2.7f, 1f));
        return new Color(
            Mathf.Clamp01(baseCol.r + lumShift + warmShift),
            Mathf.Clamp01(baseCol.g + lumShift),
            Mathf.Clamp01(baseCol.b + lumShift - warmShift * 0.5f),
            baseCol.a);
    }

    static string BuildBreastPhysicalSummary(Pawn pawn, CompMilkCumMilkable comp)
    {
        if (pawn == null || !pawn.HasAnyIntactBreast()) return null;
        if (BreastPoolExtensions.AreBreastsHiddenByRjwPrivacy(pawn))
            return "MilkCum.UiBreastPrivacyHidden".Translate();

        var list = pawn.GetBreastsCached();
        if (list == null || list.Count == 0) return null;

        Hediff primary = null;
        int primaryIdx = -1;
        for (int i = 0; i < list.Count; i++)
        {
            var h = list[i];
            if (h?.def == null) continue;
            if (BreastPoolExtensions.CanBreastHediffLactate(h))
            {
                primary = h;
                primaryIdx = i;
                break;
            }
        }
        primary ??= list[0];
        if (primaryIdx < 0) primaryIdx = 0;

        float avgSideMilkMl = comp != null ? BreastVolumeMath.PoolUnitsToMl(comp.Fullness) * 0.5f : 0f;
        var parts = new List<string>(4);
        if (BreastPoolExtensions.TryGetSingleBreastCurrentMetrics(
                pawn, primary, primaryIdx, avgSideMilkMl,
                out _, out float restG, out float curG, out var restBs, out var curBs))
        {
            string rCup = restBs.ToString();
            string cCup = curBs.ToString();
            parts.Add(rCup == cCup
                ? "MilkCum.UiBreastCupSingle".Translate(rCup).ToString()
                : "MilkCum.UiBreastCupRange".Translate(rCup, cCup).ToString());
            string rWt = FormatGramsOrKg(restG * 2f);
            string cWt = FormatGramsOrKg(curG * 2f);
            parts.Add(Mathf.Abs(curG - restG) < 5f
                ? "MilkCum.UiBreastWeightSingle".Translate(rWt).ToString()
                : "MilkCum.UiBreastWeightRange".Translate(rWt, cWt).ToString());
        }

        if (primary is ISexPartHediff isp && isp.GetPartComp() is { } sc)
        {
            if (sc.partFluidMultiplier >= 0f)
            {
                int tier = BreastVolumeMath.ClassifyFluidTalentTier(sc.partFluidMultiplier);
                string key = tier < 0 ? "MilkCum.UiBreastTalentWeak"
                    : (tier > 0 ? "MilkCum.UiBreastTalentHigh" : "MilkCum.UiBreastTalentNormal");
                parts.Add(key.Translate(sc.partFluidMultiplier.ToString("F2")).ToString());
            }
            if (sc.isTransplant)
            {
                string raceLab = !string.IsNullOrEmpty(sc.originalOwnerRace)
                    ? (DefDatabase<ThingDef>.GetNamedSilentFail(sc.originalOwnerRace)?.LabelCap.ToString() ?? sc.originalOwnerRace)
                    : "MilkCum.FluidAccessUnknownKeyholder".Translate().ToString();
                string origin = !string.IsNullOrEmpty(sc.previousOwner)
                    ? "MilkCum.UiBreastTransplantFrom".Translate(raceLab, sc.previousOwner).ToString()
                    : "MilkCum.UiBreastTransplantRaceOnly".Translate(raceLab).ToString();
                float prog = BreastVolumeMath.ComputeTransplantProgress01(true, primary.ageTicks);
                if (prog < 0.999f)
                    origin += " " + "MilkCum.UiBreastTransplantAdapting".Translate(prog.ToStringPercent()).ToString();
                parts.Add(origin);
            }
        }
        return parts.Count > 0 ? string.Join(" · ", parts) : null;
    }

    static string FormatGramsOrKg(float grams)
        => grams >= 1000f ? $"{grams / 1000f:F2} kg" : $"{grams:0} g";

    static string JoinSummary(string a, string b)
    {
        if (b.NullOrEmpty()) return a;
        if (a.NullOrEmpty()) return b;
        return a + " · " + b;
    }

    internal static Color FluidColor(InfusedFluidKind kind, Pawn source = null)
    {
        Color fallback = kind switch
        {
            InfusedFluidKind.Milk => UiFlowLayout.FluidMilkColor,
            InfusedFluidKind.Cum => UiFlowLayout.FluidCumColor,
            InfusedFluidKind.GirlCum => UiFlowLayout.FluidGirlCumColor,
            InfusedFluidKind.Urine => UiFlowLayout.FluidUrineColor,
            InfusedFluidKind.LivingLatex => UiFlowLayout.FluidLatexColor,
            _ => UiFlowLayout.DetailBlue
        };
        return RJWSexPartExtensions.ResolveFluidColorOverride(source, kind, fallback);
    }
}
