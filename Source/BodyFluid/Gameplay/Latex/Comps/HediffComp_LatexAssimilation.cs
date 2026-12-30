using System;
using System.Collections.Generic;
using System.Text;
using BodyFluid.Core;
using BodyFluid.RJW;
using RimWorld;
using UnityEngine;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Latex;

public class HediffCompProperties_LatexAssimilation : HediffCompProperties
{
    public HediffCompProperties_LatexAssimilation()
    {
        compClass = typeof(HediffComp_LatexAssimilation);
    }
}

/// <summary>
/// Whole-body controller HediffComp tracking strict single-producer binding,
/// lineage, cached 5-layer assimilation metrics, passive wear/decay,
/// producer resonance, and 100%-assimilated remote direct control gizmos.
/// </summary>
public class HediffComp_LatexAssimilation : HediffComp
{
    const int PassiveTickInterval = 2500;
    const float PassiveDaysPerTick = PassiveTickInterval / 60000f;

    public Pawn producer;
    public PawnKindDef producerKind;
    public LivingLatexLineage lineage;
    public float cachedOverallProgress;
    public int cachedActiveLayer = 1;
    public bool cachedIsFullyAssimilated;
    public bool cachedHasResonanceMild;
    public bool cachedHasResonanceStrong;
    public float regrowthProgress;
    public string regrowthTargetLabel;
    public int lastMutualSexBurstTick = -99999;
    public int cachedStageFingerprint;
    public bool stopAtCurrentLayer;
    public int stopLayerCap = -1;
    /// <summary>Batch 4B：动态记录 6 个通用真实部位的独立同化 HP（免手写 20+ 份重复 HediffDef）。</summary>
    public Dictionary<string, float> dynamicPartHp = new();
    int passiveTickAccum;

    public override void CompExposeData()
    {
        base.CompExposeData();
        Scribe_References.Look(ref producer, "BodyFluid.LatexAssim.Producer", saveDestroyedThings: true);
        Scribe_Defs.Look(ref producerKind, "BodyFluid.LatexAssim.ProducerKind");
        Scribe_Values.Look(ref lineage, "BodyFluid.LatexAssim.Lineage", LivingLatexLineage.None);
        Scribe_Values.Look(ref cachedOverallProgress, "BodyFluid.LatexAssim.OverallProgress", 0f);
        Scribe_Values.Look(ref cachedActiveLayer, "BodyFluid.LatexAssim.ActiveLayer", 1);
        Scribe_Values.Look(ref cachedIsFullyAssimilated, "BodyFluid.LatexAssim.IsFullyAssimilated", false);
        Scribe_Values.Look(ref cachedHasResonanceMild, "BodyFluid.LatexAssim.ResonanceMild", false);
        Scribe_Values.Look(ref cachedHasResonanceStrong, "BodyFluid.LatexAssim.ResonanceStrong", false);
        Scribe_Values.Look(ref regrowthProgress, "BodyFluid.LatexAssim.RegrowthProgress", 0f);
        Scribe_Values.Look(ref regrowthTargetLabel, "BodyFluid.LatexAssim.RegrowthTargetLabel", null);
        Scribe_Values.Look(ref lastMutualSexBurstTick, "BodyFluid.LatexAssim.LastMutualSexBurstTick", -99999);
        Scribe_Values.Look(ref cachedStageFingerprint, "BodyFluid.LatexAssim.StageFingerprint", 0);
        Scribe_Values.Look(ref stopAtCurrentLayer, "BodyFluid.LatexAssim.StopAtCurrentLayer", false);
        Scribe_Values.Look(ref stopLayerCap, "BodyFluid.LatexAssim.StopLayerCap", -1);
        Scribe_Collections.Look(ref dynamicPartHp, "BodyFluid.LatexAssim.DynamicPartHp", LookMode.Value, LookMode.Value);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
            dynamicPartHp ??= new Dictionary<string, float>();
    }

    public override bool CompDisallowVisible() => cachedIsFullyAssimilated;

    public override void CompPostTickInterval(ref float severityAdjustment, int delta)
    {
        base.CompPostTickInterval(ref severityAdjustment, delta);
        Pawn p = Pawn;
        if (p == null || p.Dead || p.Destroyed) return;
        passiveTickAccum += delta;
        if (passiveTickAccum < PassiveTickInterval) return;

        float dtDays = passiveTickAccum / 60000f;
        passiveTickAccum = 0;
        LatexAssimilationSystem.HandlePassiveTick(p, this, dtDays);
    }

    public override string CompTipStringExtra
    {
        get
        {
            var sb = new StringBuilder();
            string prodLabel = producer?.LabelShort ?? "BodyFluid.LivingLatexTube.ProducerNone".Translate().ToString();
            sb.Append("BodyFluid.LatexAssim.TipProducer".Translate(prodLabel));
            sb.AppendLine();
            sb.Append("BodyFluid.LatexAssim.TipLineage".Translate(Comp_LivingLatexFluid.LineageLabel(lineage)));
            sb.AppendLine();
            sb.Append("BodyFluid.LatexAssim.TipProgress".Translate(cachedOverallProgress.ToStringPercent()));
            sb.AppendLine();
            if (cachedIsFullyAssimilated)
            {
                sb.Append("BodyFluid.LatexAssim.TipComplete".Translate());
            }
            else
            {
                sb.Append("BodyFluid.LatexAssim.TipLayer".Translate(Mathf.Clamp(cachedActiveLayer, 1, 5)));
            }

            LatexAssimilationSystem.AppendBreakdownTooltip(sb, Pawn, this, forEntitySummary: false);

            if (cachedHasResonanceStrong)
            {
                sb.AppendLine();
                sb.Append("BodyFluid.LatexAssim.TipResonanceStrong".Translate());
            }
            else if (cachedHasResonanceMild)
            {
                sb.AppendLine();
                sb.Append("BodyFluid.LatexAssim.TipResonanceMild".Translate());
            }

            if (producer != null && (producer.Dead || producer.Destroyed))
            {
                sb.AppendLine();
                sb.Append("BodyFluid.LatexAssim.TipProducerDead".Translate());
            }
            return sb.ToString();
        }
    }
}

public class HediffCompProperties_LatexEntitySummary : HediffCompProperties
{
    public HediffCompProperties_LatexEntitySummary()
    {
        compClass = typeof(HediffComp_LatexEntitySummary);
    }
}

/// <summary>
/// Consolidated whole-body summary HediffComp attached to BodyFluid_LivingLatexEntity
/// once all present target parts across all four layers reach 100% assimilation.
/// </summary>
public class HediffComp_LatexEntitySummary : HediffComp
{
    public override string CompLabelInBracketsExtra
    {
        get
        {
            HediffComp_LatexAssimilation ctrl = LatexAssimilationSystem.GetController(Pawn);
            if (ctrl == null) return null;
            return ctrl.producer?.LabelShort ?? "BodyFluid.LivingLatexTube.ProducerNone".Translate().ToString();
        }
    }

    public override string CompTipStringExtra
    {
        get
        {
            Pawn p = Pawn;
            HediffComp_LatexAssimilation ctrl = LatexAssimilationSystem.GetController(p);
            if (ctrl == null) return null;

            var sb = new StringBuilder();
            string prodLabel = ctrl.producer?.LabelShort ?? "BodyFluid.LivingLatexTube.ProducerNone".Translate().ToString();
            sb.Append("BodyFluid.LatexAssim.TipProducer".Translate(prodLabel));

            if (ctrl.cachedHasResonanceStrong)
            {
                sb.AppendLine();
                sb.Append("BodyFluid.LatexAssim.TipResonanceStrong".Translate());
            }
            else if (ctrl.cachedHasResonanceMild)
            {
                sb.AppendLine();
                sb.Append("BodyFluid.LatexAssim.TipResonanceMild".Translate());
            }

            sb.AppendLine();
            bool remoteOk = LatexAssimilationSystem.CanProducerRemoteControl(ctrl.producer, p);
            sb.Append((remoteOk
                ? "BodyFluid.LatexAssim.EntityRemoteActive"
                : "BodyFluid.LatexAssim.EntityRemoteInactive").Translate());

            sb.AppendLine();
            sb.Append("BodyFluid.LatexAssim.EntityCapabilities".Translate());

            LatexAssimilationSystem.AppendBreakdownTooltip(sb, p, ctrl, forEntitySummary: true);

            if (ctrl.producer != null && (ctrl.producer.Dead || ctrl.producer.Destroyed))
            {
                sb.AppendLine();
                sb.Append("BodyFluid.LatexAssim.TipProducerDead".Translate());
            }
            return sb.ToString();
        }
    }
}

public class HediffCompProperties_LatexPart : HediffCompProperties
{
    public int layer = 1;

    public HediffCompProperties_LatexPart()
    {
        compClass = typeof(HediffComp_LatexPart);
    }
}

/// <summary>
/// Attached to each per-part BodyFluid_LatexPart_* Hediff.
/// Appends a coating suffix when the organ has a Hediff_AddedPart (bionic, archotech, RJW implant).
/// </summary>
public class HediffComp_LatexPart : HediffComp
{
    public HediffCompProperties_LatexPart PartProps => (HediffCompProperties_LatexPart)props;

    public override bool CompDisallowVisible()
        => parent != null && parent.Severity >= LatexAssimilationSystem.FullThreshold;

    public override string CompLabelInBracketsExtra
    {
        get
        {
            if (LatexAssimilationSystem.HasAddedPartOn(Pawn, parent?.Part))
                return "BodyFluid.LatexAssim.CoatingSuffix".Translate();
            return null;
        }
    }

    public override string CompTipStringExtra
    {
        get
        {
            if (parent == null) return null;
            string line = "BodyFluid.LatexAssim.PartProgress".Translate(parent.Severity.ToStringPercent(), PartProps.layer);
            if (LatexAssimilationSystem.HasAddedPartOn(Pawn, parent.Part))
                line += "\n" + "BodyFluid.LatexAssim.CoatingTooltip".Translate();
            return line;
        }
    }
}

/// <summary>
/// Core Assimilation 2.5 sequential 5-layer x 4-stage essence-conserving assimilation engine.
/// Anchored on 1 Finger = 0.85 essence (1 game hour at 20.4 essence/day).
/// Registers hooks on Building_LivingLatexTube at startup.
/// </summary>
[StaticConstructorOnStartup]
public static partial class LatexAssimilationSystem
{
    public const float FullThreshold = 0.999f;
    public const float Stage2Threshold = 0.25f;
    public const float Stage3Threshold = 0.50f;
    public const float Stage4Threshold = 0.80f;
    public const float ResonanceMildThreshold = 0.25f;
    public const float ResonanceStrongThreshold = 0.70f;
    public const int ResonanceDistanceCells = 8;
    const int ResonanceDistanceSq = ResonanceDistanceCells * ResonanceDistanceCells;

    static LatexAssimilationCostDef _costConfig;
    static bool _costConfigLoaded;

    static LatexAssimilationCostDef CostConfig
    {
        get
        {
            if (!_costConfigLoaded)
            {
                _costConfigLoaded = true;
                _costConfig = BodyFluidDefOf.BodyFluid_DefaultLatexAssimilationCosts;
            }
            return _costConfig;
        }
    }

    public static float TubeEssencePerHour => CostConfig?.tubeEssencePerHour ?? 0.85f;
    public static float TubeEssencePerDay => TubeEssencePerHour * 24f;
    static float PassiveSuitEssencePerDay => CostConfig?.passiveSuitEssencePerDay ?? 0.35f;
    const float PassiveEarlyDecayPerDay = 0.04f;
    const float ActiveSuitHpThreshold = 0.80f;
    public const float FullAssimilatedDecayMult = 0.35f;
    public const int InfusionDurationTicks = 150000; // 2.5 days

    static readonly string[] BreastPartDefNames = { "Chest", "Breasts", "BodyFluid_LeftBreast", "BodyFluid_RightBreast", "BodyFluid_LeftNipple", "BodyFluid_RightNipple" };
    static readonly string[] GenitalPartDefNames = { "Genitals", "Anus", "BodyFluid_Bladder", "BodyFluid_Rectum" };

    static readonly BodyPartDef StomachDef = DefDatabase<BodyPartDef>.GetNamedSilentFail("Stomach");
    static readonly BodyPartDef KidneyDef = DefDatabase<BodyPartDef>.GetNamedSilentFail("Kidney");
    static readonly BodyPartDef LiverDef = DefDatabase<BodyPartDef>.GetNamedSilentFail("Liver");
    static readonly BodyPartDef BrainDef = DefDatabase<BodyPartDef>.GetNamedSilentFail("Brain");
    static readonly BodyPartDef JawDef = DefDatabase<BodyPartDef>.GetNamedSilentFail("Jaw");
    static readonly BodyPartDef SpineDef = DefDatabase<BodyPartDef>.GetNamedSilentFail("Spine");
    static readonly BodyPartDef FootDef = DefDatabase<BodyPartDef>.GetNamedSilentFail("Foot");
    static readonly BodyPartDef FingerDef = DefDatabase<BodyPartDef>.GetNamedSilentFail("Finger");
    static readonly BodyPartDef ToeDef = DefDatabase<BodyPartDef>.GetNamedSilentFail("Toe");
    static readonly BodyPartDef EarDef = DefDatabase<BodyPartDef>.GetNamedSilentFail("Ear");
    static readonly BodyPartDef NoseDef = DefDatabase<BodyPartDef>.GetNamedSilentFail("Nose");
    static readonly BodyPartDef TongueDef = DefDatabase<BodyPartDef>.GetNamedSilentFail("Tongue");
    static readonly BodyPartDef SkullDef = DefDatabase<BodyPartDef>.GetNamedSilentFail("Skull");
    static readonly BodyPartDef RibcageDef = DefDatabase<BodyPartDef>.GetNamedSilentFail("Ribcage");
    static readonly BodyPartDef SternumDef = DefDatabase<BodyPartDef>.GetNamedSilentFail("Sternum");
    static readonly BodyPartDef PelvisDef = DefDatabase<BodyPartDef>.GetNamedSilentFail("Pelvis");
    static readonly BodyPartDef ClavicleDef = DefDatabase<BodyPartDef>.GetNamedSilentFail("Clavicle");
    static readonly BodyPartDef HumerusDef = DefDatabase<BodyPartDef>.GetNamedSilentFail("Humerus");
    static readonly BodyPartDef RadiusDef = DefDatabase<BodyPartDef>.GetNamedSilentFail("Radius");
    static readonly BodyPartDef FemurDef = DefDatabase<BodyPartDef>.GetNamedSilentFail("Femur");
    static readonly BodyPartDef TibiaDef = DefDatabase<BodyPartDef>.GetNamedSilentFail("Tibia");
    static readonly HediffDef BadBackDef = DefDatabase<HediffDef>.GetNamedSilentFail("BadBack");

    const float SmallRegrowthDays = 1f / 24f;
    const float SmallRegrowthFluidCost = 0.85f;
    const float LargeRegrowthDays = 3f / 24f;
    const float LargeRegrowthFluidCost = 2.55f;

    static LatexAssimilationSystem()
    {
        Building_LivingLatexTube.OnAssimilationTick = HandleTubeAssimilationTick;
        Building_LivingLatexTube.OnRegrowthTick = HandleTubeRegrowthTick;
        Building_LivingLatexTube.HasPendingRegrowth = CanRegrowAnyPart;
        Building_LivingLatexTube.IsFullyAssimilated = IsPawnFullyAssimilated;
        Building_LivingLatexTube.GetAssimilationProducer = GetPawnAssimilationProducer;
    }

    public readonly struct TargetPart
    {
        public readonly BodyPartRecord Part;
        public readonly HediffDef HediffDef;
        public readonly int Layer;
        public readonly float EssenceCost;

        public TargetPart(BodyPartRecord part, HediffDef hediffDef, int layer, float essenceCost)
        {
            Part = part;
            HediffDef = hediffDef;
            Layer = layer;
            EssenceCost = essenceCost;
        }
    }

    public static HediffComp_LatexAssimilation GetController(Pawn pawn)
    {
        if (pawn?.health?.hediffSet == null) return null;
        HediffDef def = BodyFluidDefOf.BodyFluid_LatexAssimilationController;
        if (def == null) return null;
        return (pawn.health.hediffSet.GetFirstHediffOfDef(def) as HediffWithComps)?.TryGetComp<HediffComp_LatexAssimilation>();
    }

    public static HediffComp_LatexAssimilation GetOrCreateController(Pawn pawn, Pawn incomingProducer, LivingLatexLineage incomingLineage)
    {
        HediffComp_LatexAssimilation existing = GetController(pawn);
        if (existing != null)
            return existing;

        if (pawn?.health == null || incomingProducer == null || incomingProducer.Dead || incomingProducer.Destroyed)
            return null;
        HediffDef def = BodyFluidDefOf.BodyFluid_LatexAssimilationController;
        if (def == null) return null;

        HediffWithComps added = pawn.health.AddHediff(def) as HediffWithComps;
        HediffComp_LatexAssimilation comp = added?.TryGetComp<HediffComp_LatexAssimilation>();
        if (comp == null) return null;

        comp.producer = incomingProducer;
        comp.producerKind = incomingProducer.kindDef;
        comp.lineage = incomingLineage;
        comp.cachedActiveLayer = 1;
        added.Severity = 0.01f;
        return comp;
    }

    public static Pawn GetPawnAssimilationProducer(Pawn pawn) => GetController(pawn)?.producer;

    public static bool IsPawnFullyAssimilated(Pawn pawn)
    {
        HediffComp_LatexAssimilation ctrl = GetController(pawn);
        if (ctrl == null) return false;
        return ctrl.cachedIsFullyAssimilated;
    }

    public static bool HasActiveMatchingSuit(Pawn pawn, Pawn producer, float minHpRatio, out LivingLatexLineage foundLineage)
    {
        foundLineage = LivingLatexLineage.None;
        List<Apparel> worn = pawn?.apparel?.WornApparel;
        if (worn == null || producer == null) return false;

        for (int i = 0; i < worn.Count; i++)
        {
            Apparel ap = worn[i];
            Comp_LivingLatexSuit suit = ap?.TryGetComp<Comp_LivingLatexSuit>();
            if (suit == null || suit.HpRatio < minHpRatio) continue;
            Pawn suitProd = ap.TryGetComp<Comp_ShowProducer>()?.producer;
            if (suitProd != producer) continue;
            foundLineage = suit.lineage;
            return true;
        }
        return false;
    }

    public static bool TryFindActiveSuitProducer(Pawn pawn, float minHpRatio, out Pawn producer, out LivingLatexLineage lineage)
    {
        producer = null;
        lineage = LivingLatexLineage.None;
        List<Apparel> worn = pawn?.apparel?.WornApparel;
        if (worn == null) return false;

        for (int i = 0; i < worn.Count; i++)
        {
            Apparel ap = worn[i];
            Comp_LivingLatexSuit suit = ap?.TryGetComp<Comp_LivingLatexSuit>();
            if (suit == null || suit.HpRatio < minHpRatio) continue;
            Pawn suitProd = ap.TryGetComp<Comp_ShowProducer>()?.producer;
            if (suitProd == null || suitProd.Dead || suitProd.Destroyed) continue;
            producer = suitProd;
            lineage = suit.lineage;
            return true;
        }
        return false;
    }

    public static void EnsureControllerFromActiveSuit(Pawn pawn)
    {
        if (pawn == null || pawn.Dead || pawn.Destroyed) return;
        if (GetController(pawn) != null) return;
        if (TryFindActiveSuitProducer(pawn, ActiveSuitHpThreshold, out Pawn suitProd, out LivingLatexLineage suitLineage))
        {
            GetOrCreateController(pawn, suitProd, suitLineage);
        }
    }

    public static void HandleTubeAssimilationTick(
        Pawn occupant,
        Pawn storedProducer,
        LivingLatexLineage storedLineage,
        float dtDays,
        Func<float, bool> consumeFluid)
    {
        if (occupant == null || occupant.Dead || occupant.Destroyed || dtDays <= 0f) return;
        if (storedProducer == null) return;

        HediffComp_LatexAssimilation ctrl = GetController(occupant);
        if (ctrl != null)
        {
            // Strict producer lock: never rebind dead or different producer.
            if (ctrl.producer != storedProducer)
                return;
        }
        else
        {
            ctrl = GetOrCreateController(occupant, storedProducer, storedLineage);
            if (ctrl == null) return;
        }

        ApplyLineageInfusion(occupant, storedLineage);

        float efficiencyMult = occupant.health?.hediffSet != null
            && BodyFluidDefOf.BodyFluid_LatexInfusion_GirlCum != null
            && occupant.health.hediffSet.HasHediff(BodyFluidDefOf.BodyFluid_LatexInfusion_GirlCum)
            ? 1.15f
            : 1.00f;

        float essenceBudget = TubeEssencePerDay * efficiencyMult * dtDays;
        AdvanceActiveLayer(occupant, ctrl, essenceBudget, consumeFluid);
        RefreshControllerState(occupant, ctrl);
    }

    public static void ApplyLineageInfusion(Pawn pawn, LivingLatexLineage lineage)
    {
        if (pawn?.health?.hediffSet == null) return;
        HediffDef targetDef = lineage switch
        {
            LivingLatexLineage.HumanMilk => BodyFluidDefOf.BodyFluid_LatexInfusion_HumanMilk,
            LivingLatexLineage.Cum => BodyFluidDefOf.BodyFluid_LatexInfusion_Cum,
            LivingLatexLineage.GirlCum => BodyFluidDefOf.BodyFluid_LatexInfusion_GirlCum,
            _ => null,
        };
        if (targetDef == null) return;

        RemoveInfusionIfNotTarget(pawn, BodyFluidDefOf.BodyFluid_LatexInfusion_HumanMilk, targetDef);
        RemoveInfusionIfNotTarget(pawn, BodyFluidDefOf.BodyFluid_LatexInfusion_Cum, targetDef);
        RemoveInfusionIfNotTarget(pawn, BodyFluidDefOf.BodyFluid_LatexInfusion_GirlCum, targetDef);

        Hediff existing = pawn.health.hediffSet.GetFirstHediffOfDef(targetDef);
        if (existing == null)
        {
            existing = pawn.health.AddHediff(targetDef);
        }
        HediffComp_Disappears disappears = (existing as HediffWithComps)?.TryGetComp<HediffComp_Disappears>();
        if (disappears != null)
            disappears.ticksToDisappear = InfusionDurationTicks;
    }

    static void RemoveInfusionIfNotTarget(Pawn pawn, HediffDef candidate, HediffDef target)
    {
        if (candidate == null || candidate == target) return;
        Hediff h = pawn.health.hediffSet.GetFirstHediffOfDef(candidate);
        if (h != null)
            pawn.health.RemoveHediff(h);
    }

    public static void HandlePassiveTick(Pawn pawn, HediffComp_LatexAssimilation ctrl, float dtDays)
    {
        if (pawn == null || ctrl == null || dtDays <= 0f) return;

        bool insideTube = pawn.ParentHolder is Building_LivingLatexTube;
        bool hasActiveMatching = ctrl.producer != null
            && HasActiveMatchingSuit(pawn, ctrl.producer, ActiveSuitHpThreshold, out _);

        LatexResonanceStatus res = LatexDualResonanceHelper.GetResonanceStatus(pawn);
        float accelMult = BodyFluid.Bond.BioTaijiResonanceSystem.GetAssimilationRateMult(pawn);
        if (res.IsMutual && res.InRange && BodyFluid.Fluids.CatheterLinkUtility.BothHangingPartnerLatexBags(pawn))
            accelMult = Mathf.Max(accelMult, LatexDualResonanceHelper.MutualBagResonanceMult);

        if (BodyFluidDefOf.BodyFluid_LatexStageResonance != null
            && pawn.health?.hediffSet?.HasHediff(BodyFluidDefOf.BodyFluid_LatexStageResonance) == true)
            accelMult *= LatexDualResonanceHelper.StageResonanceAccelMult;
        if (BodyFluidDefOf.BodyFluid_FluidCatalystBuff != null
            && pawn.health?.hediffSet?.HasHediff(BodyFluidDefOf.BodyFluid_FluidCatalystBuff) == true)
            accelMult *= 1f + BodyFluid.Data.AnatomyRoutingMath.CatalystRateBonus;
        accelMult *= BodyFluid.Data.RjwOrificeMath.ComputeFeelingBrokenAssimMult(
            BodyFluid.RJW.RJWSexPartExtensions.GetFeelingBrokenSeverity(pawn));

        if (!insideTube)
        {
            if (res.IsMutual && res.SameBed)
            {
                // 同床叠加穿戴活性衣被动速率（避免同床反比异床慢）+ 双修共享精华池
                float budget = hasActiveMatching ? (PassiveSuitEssencePerDay * accelMult * dtDays) : 0f;
                budget += GameComponent_LatexResonancePool.Current?.TakeHalfShare(pawn, res.Partner, 0.25f) ?? 0f;
                if (budget > 0f)
                    AdvanceActiveLayer(pawn, ctrl, budget, consumeFluid: null);
                if (ctrl.cachedIsFullyAssimilated)
                    LatexCommonUtil.ApplyTimedHediff(pawn, BodyFluidDefOf.BodyFluid_LatexMutualAfterglow, 15000);
            }
            else if (hasActiveMatching)
            {
                float budget = PassiveSuitEssencePerDay * accelMult * dtDays;
                if (res.IsMutual && res.InRange)
                    budget += GameComponent_LatexResonancePool.Current?.TakeHalfShare(pawn, res.Partner, 0.10f) ?? 0f;
                AdvanceActiveLayer(pawn, ctrl, budget, consumeFluid: null);
            }
            else
            {
                DecayUnfinalizedEarlyParts(pawn, PassiveEarlyDecayPerDay * dtDays);
            }
        }

        RefreshControllerState(pawn, ctrl);

        // If all part hediffs were decayed away and none exist, remove the controller cleanly.
        if (!HasAnyPartHediff(pawn) && !hasActiveMatching && !insideTube && !(res.IsMutual && res.SameBed) && ctrl.parent != null)
        {
            RemoveEntityAndResonanceBuff(pawn);
            pawn.health?.RemoveHediff(ctrl.parent);
        }
    }

    public static void HandlePoolSkinAssimilationTick(
        Pawn occupant,
        Pawn storedProducer,
        LivingLatexLineage storedLineage,
        float dtDays,
        float essencePerDay,
        Func<float, bool> consumeFluid)
    {
        if (occupant == null || occupant.Dead || occupant.Destroyed || dtDays <= 0f || essencePerDay <= 0f) return;
        if (storedProducer == null || BodyFluidDefOf.BodyFluid_LatexPart_Skin == null) return;

        HediffComp_LatexAssimilation ctrl = GetController(occupant);
        if (ctrl != null)
        {
            if (ctrl.producer != storedProducer) return;
        }
        else
        {
            ctrl = GetOrCreateController(occupant, storedProducer, storedLineage);
            if (ctrl == null) return;
        }

        BodyPartRecord torso = occupant.RaceProps?.body?.corePart;
        if (torso == null) return;

        Hediff existing = FindPartHediff(occupant, torso, BodyFluidDefOf.BodyFluid_LatexPart_Skin);
        float sev = existing != null ? Mathf.Clamp01(existing.Severity) : 0f;
        if (sev >= FullThreshold) return;

        float cost = GetPartEssenceCost(occupant, torso, BodyFluidDefOf.BodyFluid_LatexPart_Skin);
        if (cost <= 0.001f) return;

        float need = cost * (1f - sev);
        float consume = Mathf.Min(essencePerDay * dtDays, need);
        if (consume <= 0.00001f) return;
        if (consumeFluid != null && !consumeFluid(consume)) return;

        float deltaSev = consume / cost;
        float next = Mathf.Clamp01(sev + deltaSev);
        float finalSev = next >= FullThreshold ? 1.0f : Mathf.Max(0.01f, next);
        if (existing == null)
        {
            existing = occupant.health.AddHediff(BodyFluidDefOf.BodyFluid_LatexPart_Skin, torso);
        }
        if (existing != null)
            existing.Severity = finalSev;

        RefreshControllerState(occupant, ctrl);
    }

    public static void AdvanceActiveLayer(Pawn pawn, HediffComp_LatexAssimilation ctrl, float essenceBudget, Func<float, bool> consumeFluid)
    {
        if (pawn?.health?.hediffSet == null || ctrl == null || essenceBudget <= 0f) return;

        var targets = new List<TargetPart>(64);
        CollectTargetParts(pawn, targets);
        if (targets.Count == 0) return;

        // Strictly pick earliest layer (1..5) containing any < 100% part.
        int activeLayer = 0;
        for (int layer = 1; layer <= 5; layer++)
        {
            bool layerIncomplete = false;
            for (int i = 0; i < targets.Count; i++)
            {
                if (targets[i].Layer != layer) continue;
                float sev = GetPartSeverity(pawn, targets[i].Part, targets[i].HediffDef);
                if (sev < FullThreshold)
                {
                    layerIncomplete = true;
                    break;
                }
            }
            if (layerIncomplete)
            {
                activeLayer = layer;
                break;
            }
        }

        if (activeLayer == 0) return;
        // 提案 F：同化停层契约
        if (ctrl.stopAtCurrentLayer && ctrl.stopLayerCap > 0 && activeLayer > ctrl.stopLayerCap)
            return;

        float sumRemaining = 0f;
        for (int i = 0; i < targets.Count; i++)
        {
            TargetPart tp = targets[i];
            if (tp.Layer != activeLayer) continue;
            float sev = Mathf.Clamp01(GetPartSeverity(pawn, tp.Part, tp.HediffDef));
            if (sev >= FullThreshold) continue;
            sumRemaining += tp.EssenceCost * (1f - sev);
        }

        if (sumRemaining <= 0.00001f) return;

        float actualConsumed = Mathf.Min(essenceBudget, sumRemaining);
        if (consumeFluid != null && !consumeFluid(actualConsumed))
            return;

        float fraction = Mathf.Clamp01(actualConsumed / sumRemaining);
        for (int i = 0; i < targets.Count; i++)
        {
            TargetPart tp = targets[i];
            if (tp.Layer != activeLayer) continue;

            Hediff existing = FindPartHediff(pawn, tp.Part, tp.HediffDef);
            float sev = existing != null ? Mathf.Clamp01(existing.Severity) : 0f;
            if (sev >= FullThreshold)
                continue;

            float next = Mathf.Clamp01(sev + fraction * (1f - sev));
            float finalSev = next >= FullThreshold ? 1.0f : Mathf.Max(0.01f, next);

            if (existing == null)
            {
                if (tp.HediffDef == null) continue;
                Hediff created = pawn.health.AddHediff(tp.HediffDef, tp.Part);
                if (created != null)
                    created.Severity = finalSev;
            }
            else
            {
                existing.Severity = finalSev;
            }
        }
    }

    static void DecayUnfinalizedEarlyParts(Pawn pawn, float decayAmount)
    {
        if (pawn?.health?.hediffSet == null || decayAmount <= 0f) return;

        var toRemove = new List<Hediff>();
        List<Hediff> hediffs = pawn.health.hediffSet.hediffs;
        for (int i = 0; i < hediffs.Count; i++)
        {
            if (hediffs[i] is not HediffWithComps hwc) continue;
            if (hwc.TryGetComp<HediffComp_LatexPart>() == null) continue;
            if (hwc.Severity >= Stage2Threshold) continue;

            float next = hwc.Severity - decayAmount;
            if (next < 0.01f)
                toRemove.Add(hwc);
            else
                hwc.Severity = next;
        }

        for (int i = 0; i < toRemove.Count; i++)
            pawn.health.RemoveHediff(toRemove[i]);
    }

    public static void RefreshControllerState(Pawn pawn, HediffComp_LatexAssimilation ctrl)
    {
        if (pawn?.health?.hediffSet == null || ctrl == null) return;

        var targets = new List<TargetPart>(64);
        CollectTargetParts(pawn, targets);

        if (targets.Count == 0)
        {
            ctrl.cachedOverallProgress = 0f;
            ctrl.cachedActiveLayer = 1;
            ctrl.cachedIsFullyAssimilated = false;
        }
        else
        {
            float essenceDone = 0f;
            float essenceTotal = 0f;
            int activeLayer = 6;
            bool allFull = true;
            for (int i = 0; i < targets.Count; i++)
            {
                TargetPart tp = targets[i];
                float sev = Mathf.Clamp01(GetPartSeverity(pawn, tp.Part, tp.HediffDef));
                essenceDone += tp.EssenceCost * sev;
                essenceTotal += tp.EssenceCost;
                if (sev < FullThreshold)
                {
                    allFull = false;
                    if (tp.Layer < activeLayer)
                        activeLayer = tp.Layer;
                }
            }
            ctrl.cachedOverallProgress = essenceTotal > 0f ? Mathf.Clamp01(essenceDone / essenceTotal) : 0f;
            ctrl.cachedActiveLayer = allFull ? 6 : activeLayer;
            ctrl.cachedIsFullyAssimilated = allFull;
        }

        if (ctrl.parent != null)
            ctrl.parent.Severity = ctrl.cachedIsFullyAssimilated ? 1.0f : Mathf.Clamp(ctrl.cachedOverallProgress, 0.01f, 0.99f);

        if (BadBackDef != null && GetMaxSeverityOfDef(pawn, BodyFluidDefOf.BodyFluid_LatexPart_Spine) >= Stage4Threshold)
        {
            Hediff badBack = pawn.health.hediffSet.GetFirstHediffOfDef(BadBackDef);
            if (badBack != null)
                pawn.health.RemoveHediff(badBack);
        }

        if (!string.IsNullOrEmpty(ctrl.regrowthTargetLabel))
        {
            BodyPartRecord nextRegrow = FindNextRegrowablePart(pawn, ctrl, out _, out _);
            if (nextRegrow == null || !string.Equals(nextRegrow.Label, ctrl.regrowthTargetLabel, StringComparison.Ordinal))
            {
                ctrl.regrowthProgress = 0f;
                ctrl.regrowthTargetLabel = null;
            }
        }

        bool resonant = IsResonantWithProducer(pawn, ctrl.producer);
        ctrl.cachedHasResonanceMild = resonant && ctrl.cachedOverallProgress >= ResonanceMildThreshold;
        ctrl.cachedHasResonanceStrong = resonant && ctrl.cachedOverallProgress >= ResonanceStrongThreshold;

        bool entityChanged = SyncMarkerHediff(pawn, BodyFluidDefOf.BodyFluid_LivingLatexEntity, ctrl.cachedIsFullyAssimilated);
        if (entityChanged)
            pawn.Drawer?.renderer?.SetAllGraphicsDirty();

        int progBucket = ctrl.cachedIsFullyAssimilated ? 100
            : ctrl.cachedOverallProgress >= 0.80f ? 80
            : ctrl.cachedOverallProgress >= 0.50f ? 50
            : ctrl.cachedOverallProgress >= 0.25f ? 25 : 0;
        int fingerprint = ctrl.cachedActiveLayer * 1000 + progBucket;
        if (ctrl.cachedStageFingerprint > 0 && fingerprint > ctrl.cachedStageFingerprint)
            LatexDualResonanceHelper.OnPartnerStageTransition(pawn);
        ctrl.cachedStageFingerprint = fingerprint;
    }

    public static bool IsResonantWithProducer(Pawn pawn, Pawn producer)
    {
        if (pawn == null || producer == null || pawn == producer) return false;
        if (producer.Dead || producer.Destroyed || pawn.Dead || pawn.Destroyed) return false;
        if (!pawn.Spawned || !producer.Spawned || pawn.Map != producer.Map) return false;

        if (pawn.Position.DistanceToSquared(producer.Position) <= ResonanceDistanceSq)
            return true;

        Room pawnRoom = pawn.GetRoom();
        if (pawnRoom != null && !pawnRoom.PsychologicallyOutdoors && pawnRoom == producer.GetRoom())
            return true;

        return false;
    }

    public static float GetSuitDecayMultiplier(Pawn wearer, Thing suit)
    {
        if (wearer == null || suit == null) return 1f;
        if (wearer.ParentHolder is Building_LatexDisplayPod) return 0f;
        if (wearer.CurrentBed() is Building_LatexBed) return 0f;
        HediffComp_LatexAssimilation ctrl = GetController(wearer);
        if (ctrl == null || ctrl.producer == null) return 1f;
        Pawn suitProd = suit.TryGetComp<Comp_ShowProducer>()?.producer;
        if (suitProd != ctrl.producer) return 1f;
        if (ctrl.cachedHasResonanceStrong) return 0f;
        if (ctrl.cachedIsFullyAssimilated) return FullAssimilatedDecayMult;
        return 1f;
    }

    public static void CollectTargetParts(Pawn pawn, List<TargetPart> outParts)
    {
        outParts.Clear();
        if (pawn?.health?.hediffSet == null || pawn.RaceProps?.body == null) return;

        var notMissing = new HashSet<BodyPartRecord>();
        foreach (BodyPartRecord bpr in pawn.health.hediffSet.GetNotMissingParts())
        {
            if (bpr != null)
                notMissing.Add(bpr);
        }

        HediffSet hediffSet = pawn.health.hediffSet;
        List<BodyPartRecord> allParts = pawn.RaceProps.body.AllParts;
        for (int i = 0; i < allParts.Count; i++)
        {
            BodyPartRecord p = allParts[i];
            if (p?.def == null || !notMissing.Contains(p)) continue;
            if (hediffSet.AncestorHasDirectlyAddedParts(p)) continue;

            // Layer 1: Skin (Torso)
            if (p.def == BodyPartDefOf.Torso)
            {
                AddIfDef(pawn, outParts, p, BodyFluidDefOf.BodyFluid_LatexPart_Skin, 1);
                continue;
            }

            // Layer 2: Arms (handle Bionic/Archotech shoulder replacements cleanly)
            if (p.def == BodyPartDefOf.Shoulder)
            {
                if (HasAddedPartOn(pawn, p))
                {
                    AddIfDef(pawn, outParts, p, BodyFluidDefOf.BodyFluid_LatexPart_Arm, 2);
                }
                else
                {
                    bool hasArmDefChild = false;
                    if (p.parts != null)
                    {
                        for (int c = 0; c < p.parts.Count; c++)
                        {
                            BodyPartRecord child = p.parts[c];
                            if (child?.def == BodyPartDefOf.Arm)
                            {
                                hasArmDefChild = true;
                                if (notMissing.Contains(child))
                                    AddIfDef(pawn, outParts, child, BodyFluidDefOf.BodyFluid_LatexPart_Arm, 2);
                            }
                        }
                    }
                    if (!hasArmDefChild)
                        AddIfDef(pawn, outParts, p, BodyFluidDefOf.BodyFluid_LatexPart_Arm, 2);
                }
                continue;
            }

            // Layer 2: Legs
            if (p.def == BodyPartDefOf.Leg)
            {
                AddIfDef(pawn, outParts, p, BodyFluidDefOf.BodyFluid_LatexPart_Leg, 2);
                continue;
            }

            // Layer 2: Eyes & Jaw
            if (p.def == BodyPartDefOf.Eye)
            {
                AddIfDef(pawn, outParts, p, BodyFluidDefOf.BodyFluid_LatexPart_Eye, 2);
                continue;
            }
            if (JawDef != null && p.def == JawDef)
            {
                AddIfDef(pawn, outParts, p, BodyFluidDefOf.BodyFluid_LatexPart_Jaw, 2);
                continue;
            }

            // Layer 2: Extremities (lightweight sub-parts)
            if (IsExtremityDef(p.def))
            {
                AddIfDef(pawn, outParts, p, BodyFluidDefOf.BodyFluid_LatexPart_Extremity, 2);
                continue;
            }

            // Layer 2: Breasts (RJW Chest / Breasts)
            if (MatchesAnyDefName(p.def.defName, BreastPartDefNames))
            {
                AddIfDef(pawn, outParts, p, BodyFluidDefOf.BodyFluid_LatexPart_Breasts, 2);
                continue;
            }

            // Layer 2: Genitals / Anus (RJW)
            if (MatchesAnyDefName(p.def.defName, GenitalPartDefNames))
            {
                AddIfDef(pawn, outParts, p, BodyFluidDefOf.BodyFluid_LatexPart_Genitals, 2);
                continue;
            }

            // Layer 3: Internal viscera
            if (StomachDef != null && p.def == StomachDef)
            {
                AddIfDef(pawn, outParts, p, BodyFluidDefOf.BodyFluid_LatexPart_Stomach, 3);
                continue;
            }
            if (p.def == BodyPartDefOf.Lung)
            {
                AddIfDef(pawn, outParts, p, BodyFluidDefOf.BodyFluid_LatexPart_Lung, 3);
                continue;
            }
            if (KidneyDef != null && p.def == KidneyDef)
            {
                AddIfDef(pawn, outParts, p, BodyFluidDefOf.BodyFluid_LatexPart_Kidney, 3);
                continue;
            }
            if (LiverDef != null && p.def == LiverDef)
            {
                AddIfDef(pawn, outParts, p, BodyFluidDefOf.BodyFluid_LatexPart_Liver, 3);
                continue;
            }
            if (p.def == BodyPartDefOf.Heart)
            {
                AddIfDef(pawn, outParts, p, BodyFluidDefOf.BodyFluid_LatexPart_Heart, 3);
                continue;
            }

            // Layer 4: Spine & minor bones
            if (SpineDef != null && p.def == SpineDef)
            {
                AddIfDef(pawn, outParts, p, BodyFluidDefOf.BodyFluid_LatexPart_Spine, 4);
                continue;
            }
            if (IsMinorBoneDef(p.def))
            {
                AddIfDef(pawn, outParts, p, BodyFluidDefOf.BodyFluid_LatexPart_MinorBone, 4);
                continue;
            }

            // Layer 5: Brain / CNS
            if (BrainDef != null && p.def == BrainDef)
            {
                AddIfDef(pawn, outParts, p, BodyFluidDefOf.BodyFluid_LatexPart_Brain, 5);
            }
        }
    }

    static bool IsExtremityDef(BodyPartDef def)
    {
        if (def == null) return false;
        return def == BodyPartDefOf.Hand
            || def == BodyPartDefOf.Neck
            || (FingerDef != null && def == FingerDef)
            || (FootDef != null && def == FootDef)
            || (ToeDef != null && def == ToeDef)
            || (EarDef != null && def == EarDef)
            || (NoseDef != null && def == NoseDef)
            || (TongueDef != null && def == TongueDef);
    }

    static bool IsMinorBoneDef(BodyPartDef def)
    {
        if (def == null) return false;
        return (SkullDef != null && def == SkullDef)
            || (RibcageDef != null && def == RibcageDef)
            || (SternumDef != null && def == SternumDef)
            || (PelvisDef != null && def == PelvisDef)
            || (ClavicleDef != null && def == ClavicleDef)
            || (HumerusDef != null && def == HumerusDef)
            || (RadiusDef != null && def == RadiusDef)
            || (FemurDef != null && def == FemurDef)
            || (TibiaDef != null && def == TibiaDef);
    }

    static bool IsLayerFinalized(Pawn pawn, List<TargetPart> targets, int layer)
    {
        int count = 0;
        for (int i = 0; i < targets.Count; i++)
        {
            if (targets[i].Layer != layer) continue;
            count++;
            if (GetPartSeverity(pawn, targets[i].Part, targets[i].HediffDef) < FullThreshold)
                return false;
        }
        return count > 0;
    }

    public static bool IsPartProtectedByElasticLatex(Pawn pawn, BodyPartRecord hitPart)
    {
        if (pawn?.health?.hediffSet == null || hitPart == null) return false;

        List<Hediff> hediffs = pawn.health.hediffSet.hediffs;
        for (int i = 0; i < hediffs.Count; i++)
        {
            if (hediffs[i] is not HediffWithComps hwc) continue;
            if (hwc.Part != hitPart) continue;
            if (hwc.TryGetComp<HediffComp_LatexPart>() != null && hwc.Severity >= Stage4Threshold)
                return true;
        }

        for (BodyPartRecord anc = hitPart.parent; anc != null; anc = anc.parent)
        {
            if (anc.def == BodyPartDefOf.Arm
                || anc.def == BodyPartDefOf.Shoulder
                || anc.def == BodyPartDefOf.Leg
                || (SpineDef != null && anc.def == SpineDef))
            {
                for (int i = 0; i < hediffs.Count; i++)
                {
                    if (hediffs[i] is not HediffWithComps hwc) continue;
                    if (hwc.Part != anc) continue;
                    if (hwc.TryGetComp<HediffComp_LatexPart>() != null && hwc.Severity >= Stage4Threshold)
                        return true;
                }
            }
            else if (anc.def == BodyPartDefOf.Torso && hitPart.parent == anc)
            {
                if (GetPartSeverity(pawn, anc, BodyFluidDefOf.BodyFluid_LatexPart_Skin) >= Stage4Threshold)
                    return true;
            }
        }

        return false;
    }

    public static bool CanRegrowAnyPart(Pawn pawn, float availableFluid)
    {
        HediffComp_LatexAssimilation ctrl = GetController(pawn);
        if (ctrl == null) return false;
        BodyPartRecord part = FindNextRegrowablePart(pawn, ctrl, out _, out float fluidCost);
        return part != null && availableFluid >= fluidCost;
    }

    /// <summary>
    /// Batch 4B：统一同化 HP 推进口（替代绕路直接修改 cachedOverallProgress）。
    /// 自动校验产主绑定、应用活性催化剂 +15%、兄妹互绑追赶式同步同化（13.5），并写入真实部位/AnatomyNodeDef 独立进度。
    /// </summary>
    public static void AddAssimilationHp(Pawn pawn, float hp, string targetPartKey = null, Pawn source = null)
    {
        if (pawn?.health?.hediffSet == null || hp <= 0f) return;
        HediffComp_LatexAssimilation ctrl = GetController(pawn);
        if (ctrl == null) return;
        // 严格单产主绑定校验：若传入了明确体液产主且与同化产主不匹配，则不推进同化
        if (source != null && ctrl.producer != null && source != ctrl.producer)
            return;

        if (BodyFluidDefOf.BodyFluid_FluidCatalystBuff != null
            && pawn.health.hediffSet.HasHediff(BodyFluidDefOf.BodyFluid_FluidCatalystBuff))
            hp *= 1f + BodyFluid.Data.AnatomyRoutingMath.CatalystRateBonus;

        // 13.5：成年同胞互绑追赶式同步同化（落后方优先吸收增量，需同样满足产主绑定）
        if (BodyFluid.Bond.SiblingBondUtility.TryGetAdultSiblingPartner(pawn, out Pawn sibPartner)
            && sibPartner != null && !sibPartner.Dead
            && LatexDualResonanceHelper.TryGetMutualPartner(pawn, out Pawn mutual, out _, out _)
            && mutual == sibPartner)
        {
            HediffComp_LatexAssimilation partnerCtrl = GetController(sibPartner);
            if (partnerCtrl != null
                && (source == null || partnerCtrl.producer == null || source == partnerCtrl.producer)
                && partnerCtrl.cachedOverallProgress < ctrl.cachedOverallProgress - 0.005f)
            {
                ApplyAssimilationHpDirect(sibPartner, partnerCtrl, hp, targetPartKey);
                return;
            }
        }

        ApplyAssimilationHpDirect(pawn, ctrl, hp, targetPartKey);
    }

    static void ApplyAssimilationHpDirect(Pawn pawn, HediffComp_LatexAssimilation ctrl, float hp, string targetPartKey)
    {
        ctrl.dynamicPartHp ??= new Dictionary<string, float>();
        if (!string.IsNullOrEmpty(targetPartKey))
        {
            float maxHp = ResolveTargetMaxHp(pawn, targetPartKey);
            float cur = ctrl.dynamicPartHp.TryGetValue(targetPartKey, out float v) ? v : 0f;
            ctrl.dynamicPartHp[targetPartKey] = Mathf.Clamp(cur + hp, 0f, maxHp);
        }
        AdvanceActiveLayer(pawn, ctrl, hp, consumeFluid: null);
        RefreshControllerState(pawn, ctrl);
    }

    static float ResolveTargetMaxHp(Pawn pawn, string partKey)
    {
        if (pawn?.RaceProps?.body?.AllParts != null && !string.IsNullOrEmpty(partKey))
        {
            var parts = pawn.RaceProps.body.AllParts;
            for (int i = 0; i < parts.Count; i++)
            {
                if (parts[i]?.def?.defName == partKey)
                    return Mathf.Max(1f, parts[i].def.GetMaxHealth(pawn));
            }
        }
        var nodeDef = DefDatabase<BodyFluid.Lactation.AnatomyNodeDef>.GetNamedSilentFail(partKey);
        if (nodeDef != null)
            return Mathf.Max(1f, nodeDef.maxHp);
        return 15f;
    }

    /// <summary>13.8 #4：按统一端口查询自身真实部位/节点同化进度（单一真相源：汇流 dynamicPartHp 与部位 Hediff Severity；严禁 Urethra/Bladder/Anus 回退全身总进度）。</summary>
    public static float GetPortAssimilationProgress(Pawn pawn, BodyFluid.Data.UnifiedBodyPort port)
    {
        if (pawn?.health?.hediffSet == null) return 0f;
        HediffComp_LatexAssimilation ctrl = GetController(pawn);
        if (port == BodyFluid.Data.UnifiedBodyPort.LeftBreast)
        {
            if (pawn.HasRealBreastLeafParts())
            {
                float lDyn = GetDynamicAverage(pawn, ctrl, "BodyFluid_LeftBreast");
                float lSev = GetPartSeverityOfDef(pawn, BodyFluidDefOf.BodyFluid_LatexPart_Breasts, BodyFluidDefOf.BodyFluid_LeftBreast);
                return Mathf.Max(lDyn >= 0f ? lDyn : 0f, lSev);
            }
            return GetMaxSeverityOfDef(pawn, BodyFluidDefOf.BodyFluid_LatexPart_Breasts);
        }
        if (port == BodyFluid.Data.UnifiedBodyPort.RightBreast)
        {
            if (pawn.HasRealBreastLeafParts())
            {
                float rDyn = GetDynamicAverage(pawn, ctrl, "BodyFluid_RightBreast");
                float rSev = GetPartSeverityOfDef(pawn, BodyFluidDefOf.BodyFluid_LatexPart_Breasts, BodyFluidDefOf.BodyFluid_RightBreast);
                return Mathf.Max(rDyn >= 0f ? rDyn : 0f, rSev);
            }
            return GetMaxSeverityOfDef(pawn, BodyFluidDefOf.BodyFluid_LatexPart_Breasts);
        }
        if ((port & BodyFluid.Data.UnifiedBodyPort.Breasts) != 0)
        {
            if (pawn.HasRealBreastLeafParts())
            {
                float sum = 0f;
                int count = 0;
                if (!pawn.IsBreastSideMissing(isLeft: true))
                {
                    sum += GetPortAssimilationProgress(pawn, BodyFluid.Data.UnifiedBodyPort.LeftBreast);
                    count++;
                }
                if (!pawn.IsBreastSideMissing(isLeft: false))
                {
                    sum += GetPortAssimilationProgress(pawn, BodyFluid.Data.UnifiedBodyPort.RightBreast);
                    count++;
                }
                return count > 0 ? sum / count : 0f;
            }
            return GetMaxSeverityOfDef(pawn, BodyFluidDefOf.BodyFluid_LatexPart_Breasts);
        }
        if ((port & BodyFluid.Data.UnifiedBodyPort.Genitals) != 0)
            return GetMaxSeverityOfDef(pawn, BodyFluidDefOf.BodyFluid_LatexPart_Genitals);
        if ((port & BodyFluid.Data.UnifiedBodyPort.Anus) != 0)
        {
            BodyPartRecord anusPart = BodyFluid.Fluids.FluidInfusionUtility.FindPart(pawn, BodyFluid.Fluids.FluidInfusionChamber.Anus);
            float aDyn = GetDynamicAverage(pawn, ctrl, "BodyFluid_Rectum");
            if (aDyn < 0f && anusPart?.def?.defName != null)
                aDyn = GetDynamicAverage(pawn, ctrl, anusPart.def.defName);
            BodyPartDef anusDef = anusPart?.def ?? BodyFluid.Fluids.RjwBodyPartLookup.Rectum ?? BodyFluid.Fluids.RjwBodyPartLookup.Anus;
            float aSev = GetPartSeverityOfDef(pawn, BodyFluidDefOf.BodyFluid_LatexPart_Genitals, anusDef);
            return Mathf.Max(aDyn >= 0f ? aDyn : 0f, aSev);
        }
        if ((port & BodyFluid.Data.UnifiedBodyPort.Urethra) != 0)
        {
            BodyPartRecord bladderPart = BodyFluid.Fluids.FluidInfusionUtility.FindPart(pawn, BodyFluid.Fluids.FluidInfusionChamber.Bladder);
            float uDyn = GetDynamicAverage(pawn, ctrl, "BodyFluid_Bladder");
            if (uDyn < 0f && bladderPart?.def?.defName != null)
                uDyn = GetDynamicAverage(pawn, ctrl, bladderPart.def.defName);
            BodyPartDef bladderDef = bladderPart?.def ?? BodyFluid.Fluids.RjwBodyPartLookup.Bladder;
            float uSev = GetPartSeverityOfDef(pawn, BodyFluidDefOf.BodyFluid_LatexPart_Genitals, bladderDef);
            return Mathf.Max(uDyn >= 0f ? uDyn : 0f, uSev);
        }
        if ((port & BodyFluid.Data.UnifiedBodyPort.Head) != 0)
        {
            float hDyn = GetDynamicAverage(pawn, ctrl, "Head");
            float jawSev = GetPartSeverityOfDef(pawn, BodyFluidDefOf.BodyFluid_LatexPart_Jaw, JawDef);
            float brainSev = GetPartSeverityOfDef(pawn, BodyFluidDefOf.BodyFluid_LatexPart_Brain, BrainDef);
            return Mathf.Max(hDyn >= 0f ? hDyn : 0f, Mathf.Max(jawSev, brainSev));
        }
        return ctrl != null ? Mathf.Clamp01(ctrl.cachedOverallProgress) : 0f;
    }

    static float GetPartSeverityOfDef(Pawn pawn, HediffDef def, BodyPartDef partDef)
    {
        if (pawn?.health?.hediffSet?.hediffs == null || def == null || partDef == null) return 0f;
        var list = pawn.health.hediffSet.hediffs;
        float max = 0f;
        for (int i = 0; i < list.Count; i++)
        {
            Hediff h = list[i];
            if (h != null && h.def == def && h.Part?.def == partDef)
                max = Mathf.Max(max, Mathf.Clamp01(h.Severity));
        }
        return max;
    }

    static float GetDynamicAverage(Pawn pawn, HediffComp_LatexAssimilation ctrl, params string[] keys)
    {
        if (ctrl?.dynamicPartHp == null || keys == null || keys.Length == 0) return -1f;
        float sum = 0f;
        int count = 0;
        for (int i = 0; i < keys.Length; i++)
        {
            string k = keys[i];
            if (string.IsNullOrEmpty(k) || !ctrl.dynamicPartHp.TryGetValue(k, out float hp)) continue;
            sum += Mathf.Clamp01(hp / ResolveTargetMaxHp(pawn, k));
            count++;
        }
        return count > 0 ? sum / count : -1f;
    }

    /// <summary>供不可再生部位/节点检查（先读 BodyPartDef 的 DefModExtension_AnatomyPartMeta，再查 AnatomyNodeDef）。</summary>
    public static bool CanAnatomyNodeRegrow(string nodeDefName)
    {
        if (string.IsNullOrEmpty(nodeDefName)) return true;
        var bodyPartDef = DefDatabase<BodyPartDef>.GetNamedSilentFail(nodeDefName);
        var partMeta = bodyPartDef?.GetModExtension<BodyFluid.Lactation.DefModExtension_AnatomyPartMeta>();
        if (partMeta != null) return partMeta.canRegrow;
        var def = DefDatabase<BodyFluid.Lactation.AnatomyNodeDef>.GetNamedSilentFail(nodeDefName);
        return def == null || def.canRegrow;
    }

    public static void HandleTubeRegrowthTick(
        Pawn occupant,
        Pawn storedProducer,
        LivingLatexLineage storedLineage,
        float dtDays,
        Func<float, bool> consumeFluid)
    {
        if (occupant == null || occupant.Dead || occupant.Destroyed || dtDays <= 0f) return;
        if (storedProducer == null || consumeFluid == null) return;

        HediffComp_LatexAssimilation ctrl = GetController(occupant);
        if (ctrl == null || ctrl.producer != storedProducer) return;

        BodyPartRecord target = FindNextRegrowablePart(occupant, ctrl, out float neededDays, out float fluidCost);
        if (target != null && !CanAnatomyNodeRegrow(target.def?.defName))
            target = null;
        if (target == null)
        {
            ctrl.regrowthProgress = 0f;
            ctrl.regrowthTargetLabel = null;
            return;
        }

        if (!string.Equals(ctrl.regrowthTargetLabel, target.Label, StringComparison.Ordinal))
        {
            ctrl.regrowthProgress = 0f;
            ctrl.regrowthTargetLabel = target.Label;
        }

        float nextProgress = ctrl.regrowthProgress + dtDays;
        if (nextProgress >= neededDays)
        {
            if (consumeFluid(fluidCost))
            {
                string regrownLabel = target.Label;
                occupant.health.RestorePart(target);
                if (target.def != null
                    && (target.def.defName == "BodyFluid_LeftNipple"
                        || target.def.defName == "BodyFluid_RightNipple"
                        || target.def.defName == "BodyFluid_LeftBreast"
                        || target.def.defName == "BodyFluid_RightBreast")
                    && BodyFluidDefOf.BodyFluid_NippleRegrownRelief != null)
                {
                    occupant.needs?.mood?.thoughts?.memories?.TryGainMemory(BodyFluidDefOf.BodyFluid_NippleRegrownRelief);
                }
                ctrl.regrowthProgress = 0f;
                ctrl.regrowthTargetLabel = null;
                Messages.Message(
                    "BodyFluid.LatexAssim.PartRegrown".Translate(occupant.LabelShort, regrownLabel),
                    occupant,
                    MessageTypeDefOf.PositiveEvent,
                    false);
                RefreshControllerState(occupant, ctrl);
            }
            else
            {
                ctrl.regrowthProgress = neededDays;
            }
        }
        else
        {
            ctrl.regrowthProgress = nextProgress;
        }
    }

    static BodyPartRecord FindNextRegrowablePart(Pawn pawn, HediffComp_LatexAssimilation ctrl, out float neededDays, out float fluidCost)
    {
        neededDays = 0f;
        fluidCost = 0f;
        if (pawn?.health?.hediffSet == null || ctrl == null) return null;

        var targets = new List<TargetPart>(64);
        CollectTargetParts(pawn, targets);

        bool layer2Done = ctrl.cachedIsFullyAssimilated || IsLayerFinalized(pawn, targets, 2);
        bool layer3Done = ctrl.cachedIsFullyAssimilated || IsLayerFinalized(pawn, targets, 3);
        bool layer4Done = ctrl.cachedIsFullyAssimilated || IsLayerFinalized(pawn, targets, 4);
        if (!layer2Done && !layer3Done && !layer4Done) return null;

        HediffSet hediffSet = pawn.health.hediffSet;
        List<Hediff_MissingPart> missing = hediffSet.GetMissingPartsCommonAncestors();
        if (missing == null || missing.Count == 0) return null;

        BodyPartRecord best = null;
        bool lactating = pawn.IsLactating();
        bool bestPriorityNipple = false;
        int bestDepth = int.MaxValue;
        float bestDays = 0f;
        float bestCost = float.MaxValue;

        for (int i = 0; i < missing.Count; i++)
        {
            BodyPartRecord bpr = missing[i]?.Part;
            if (bpr?.def == null) continue;
            if (bpr.def == BrainDef || bpr.def == BodyPartDefOf.Head || bpr.def == BodyPartDefOf.Torso) continue;
            if (!CanAnatomyNodeRegrow(bpr.def.defName)) continue;
            if (bpr.parent != null && hediffSet.PartIsMissing(bpr.parent)) continue;
            if (hediffSet.PartOrAnyAncestorHasDirectlyAddedParts(bpr)) continue;

            if (!TryGetRegrowthSpec(bpr.def, layer2Done, layer3Done, layer4Done, out float days, out float cost))
                continue;

            bool priorityNipple = lactating
                && ((BodyFluidDefOf.BodyFluid_LeftNipple != null && bpr.def == BodyFluidDefOf.BodyFluid_LeftNipple)
                    || (BodyFluidDefOf.BodyFluid_RightNipple != null && bpr.def == BodyFluidDefOf.BodyFluid_RightNipple));
            int depth = PartDepthFromCore(bpr);
            bool isBetter = best == null
                || (priorityNipple && !bestPriorityNipple)
                || (priorityNipple == bestPriorityNipple
                    && (depth < bestDepth
                        || (depth == bestDepth && cost < bestCost)
                        || (depth == bestDepth && Mathf.Approximately(cost, bestCost)
                            && string.Compare(bpr.def.defName, best.def.defName, StringComparison.Ordinal) < 0)));
            if (isBetter)
            {
                best = bpr;
                bestPriorityNipple = priorityNipple;
                bestDepth = depth;
                bestDays = days;
                bestCost = cost;
            }
        }

        if (best == null) return null;
        neededDays = bestDays;
        fluidCost = bestCost;
        return best;
    }

    static bool TryGetRegrowthSpec(BodyPartDef def, bool layer2Done, bool layer3Done, bool layer4Done, out float days, out float cost)
    {
        days = 0f;
        cost = 0f;
        if (def == null) return false;

        if (layer2Done)
        {
            if ((FingerDef != null && def == FingerDef)
                || (ToeDef != null && def == ToeDef)
                || (EarDef != null && def == EarDef)
                || (NoseDef != null && def == NoseDef)
                || (TongueDef != null && def == TongueDef)
                || (BodyFluidDefOf.BodyFluid_LeftNipple != null && def == BodyFluidDefOf.BodyFluid_LeftNipple)
                || (BodyFluidDefOf.BodyFluid_RightNipple != null && def == BodyFluidDefOf.BodyFluid_RightNipple))
            {
                days = SmallRegrowthDays;
                cost = SmallRegrowthFluidCost;
                return true;
            }
            if (def == BodyPartDefOf.Hand
                || (FootDef != null && def == FootDef)
                || def == BodyPartDefOf.Eye
                || (JawDef != null && def == JawDef)
                || def == BodyPartDefOf.Arm
                || def == BodyPartDefOf.Leg
                || MatchesAnyDefName(def.defName, BreastPartDefNames)
                || MatchesAnyDefName(def.defName, GenitalPartDefNames))
            {
                days = LargeRegrowthDays;
                cost = LargeRegrowthFluidCost;
                return true;
            }
        }

        if (layer3Done)
        {
            if ((StomachDef != null && def == StomachDef)
                || def == BodyPartDefOf.Lung
                || (KidneyDef != null && def == KidneyDef)
                || (LiverDef != null && def == LiverDef)
                || def == BodyPartDefOf.Heart)
            {
                days = LargeRegrowthDays;
                cost = LargeRegrowthFluidCost;
                return true;
            }
        }

        if (layer4Done)
        {
            if (IsMinorBoneDef(def))
            {
                days = SmallRegrowthDays;
                cost = SmallRegrowthFluidCost;
                return true;
            }
            if (SpineDef != null && def == SpineDef)
            {
                days = LargeRegrowthDays;
                cost = LargeRegrowthFluidCost;
                return true;
            }
        }

        return false;
    }

    static int PartDepthFromCore(BodyPartRecord part)
    {
        int depth = 0;
        for (BodyPartRecord cur = part; cur?.parent != null; cur = cur.parent)
            depth++;
        return depth;
    }

    public static void AppendBreakdownTooltip(StringBuilder sb, Pawn pawn, HediffComp_LatexAssimilation ctrl, bool forEntitySummary)
    {
        if (sb == null || pawn == null || ctrl == null) return;

        var targets = new List<TargetPart>(64);
        CollectTargetParts(pawn, targets);
        if (targets.Count == 0) return;

        float[] layerEssenceDone = new float[6];
        float[] layerEssenceTotal = new float[6];
        int[] layerTotal = new int[6];
        int[] layerFull = new int[6];
        int minorTotal = 0;
        int minorFull = 0;
        int allFull = 0;
        var coated = new List<string>();

        for (int i = 0; i < targets.Count; i++)
        {
            TargetPart tp = targets[i];
            float sev = Mathf.Clamp01(GetPartSeverity(pawn, tp.Part, tp.HediffDef));
            bool isFull = sev >= FullThreshold;

            layerTotal[tp.Layer]++;
            layerEssenceDone[tp.Layer] += tp.EssenceCost * sev;
            layerEssenceTotal[tp.Layer] += tp.EssenceCost;
            if (isFull)
            {
                layerFull[tp.Layer]++;
                allFull++;
            }

            if (tp.HediffDef == BodyFluidDefOf.BodyFluid_LatexPart_Extremity
                || tp.HediffDef == BodyFluidDefOf.BodyFluid_LatexPart_MinorBone)
            {
                minorTotal++;
                if (isFull) minorFull++;
            }

            if (HasAddedPartOn(pawn, tp.Part))
                coated.Add(tp.Part.LabelCap);
        }

        if (forEntitySummary)
        {
            sb.AppendLine();
            sb.Append("BodyFluid.LatexAssim.EntityTitle".Translate(allFull));
            sb.AppendLine();
            sb.Append("BodyFluid.LatexAssim.EntityLayerCounts".Translate(
                $"{layerFull[1]}/{layerTotal[1]}",
                $"{layerFull[2]}/{layerTotal[2]}",
                $"{layerFull[3]}/{layerTotal[3]}",
                $"{layerFull[4]}/{layerTotal[4]}",
                $"{layerFull[5]}/{layerTotal[5]}"));
        }
        else
        {
            string l1 = layerEssenceTotal[1] > 0f ? (layerEssenceDone[1] / layerEssenceTotal[1]).ToStringPercent() : "-";
            string l2 = layerEssenceTotal[2] > 0f ? (layerEssenceDone[2] / layerEssenceTotal[2]).ToStringPercent() : "-";
            string l3 = layerEssenceTotal[3] > 0f ? (layerEssenceDone[3] / layerEssenceTotal[3]).ToStringPercent() : "-";
            string l4 = layerEssenceTotal[4] > 0f ? (layerEssenceDone[4] / layerEssenceTotal[4]).ToStringPercent() : "-";
            string l5 = layerEssenceTotal[5] > 0f ? (layerEssenceDone[5] / layerEssenceTotal[5]).ToStringPercent() : "-";
            sb.AppendLine();
            sb.Append("BodyFluid.LatexAssim.TipLayerBreakdown".Translate(l1, l2, l3, l4, l5));
        }

        if (minorTotal > 0)
        {
            sb.AppendLine();
            sb.Append("BodyFluid.LatexAssim.TipBoneExtremityCount".Translate(minorFull, minorTotal));
        }

        if (coated.Count > 0)
        {
            sb.AppendLine();
            sb.Append("BodyFluid.LatexAssim.TipCoatedOrgans".Translate(string.Join(", ", coated)));
        }

        if (ctrl.regrowthProgress > 0f && !string.IsNullOrEmpty(ctrl.regrowthTargetLabel))
        {
            BodyPartRecord next = FindNextRegrowablePart(pawn, ctrl, out float neededDays, out _);
            float pct = next != null && neededDays > 0f ? Mathf.Clamp01(ctrl.regrowthProgress / neededDays) : 0f;
            sb.AppendLine();
            sb.Append("BodyFluid.LatexAssim.TipRegrowth".Translate(ctrl.regrowthTargetLabel, pct.ToStringPercent()));
        }
    }

    public static float GetPartEssenceCost(Pawn pawn, BodyPartRecord part, HediffDef def)
    {
        float baseCost = GetBasePartEssenceCost(part, def);
        return baseCost * GetOrganTierMultiplier(pawn, part) * GetBreastSizeMultiplier(pawn, part);
    }

    static float GetBasePartEssenceCost(BodyPartRecord part, HediffDef def)
    {
        LatexAssimilationCostDef cfg = CostConfig;
        if (part?.def == null) return cfg?.defaultPartCost ?? 0.85f;
        if (cfg != null && cfg.TryGetPartCost(part.def.defName, out float cfgCost))
            return cfgCost;
        BodyPartDef bd = part.def;
        string dn = bd.defName;

        // Layer 1
        if (bd == BodyPartDefOf.Torso) return 8.50f;

        // Layer 2
        if ((FingerDef != null && bd == FingerDef)
            || (ToeDef != null && bd == ToeDef)
            || (EarDef != null && bd == EarDef)
            || (NoseDef != null && bd == NoseDef)
            || (TongueDef != null && bd == TongueDef)
            || bd == BodyPartDefOf.Neck)
            return 0.85f;
        if (bd == BodyPartDefOf.Hand
            || (FootDef != null && bd == FootDef)
            || bd == BodyPartDefOf.Eye
            || string.Equals(dn, "Anus", StringComparison.Ordinal))
            return 1.70f;
        if ((BodyFluidDefOf.BodyFluid_LeftNipple != null && bd == BodyFluidDefOf.BodyFluid_LeftNipple)
            || (BodyFluidDefOf.BodyFluid_RightNipple != null && bd == BodyFluidDefOf.BodyFluid_RightNipple))
            return 0.85f;
        if ((BodyFluidDefOf.BodyFluid_LeftBreast != null && bd == BodyFluidDefOf.BodyFluid_LeftBreast)
            || (BodyFluidDefOf.BodyFluid_RightBreast != null && bd == BodyFluidDefOf.BodyFluid_RightBreast)
            || (BodyFluidDefOf.BodyFluid_Bladder != null && bd == BodyFluidDefOf.BodyFluid_Bladder)
            || (BodyFluidDefOf.BodyFluid_Rectum != null && bd == BodyFluidDefOf.BodyFluid_Rectum))
            return 1.70f;
        if ((JawDef != null && bd == JawDef)
            || MatchesAnyDefName(dn, BreastPartDefNames)
            || string.Equals(dn, "Genitals", StringComparison.Ordinal))
            return 2.55f;
        if (bd == BodyPartDefOf.Arm || bd == BodyPartDefOf.Shoulder || bd == BodyPartDefOf.Leg)
            return 3.40f;

        // Layer 3
        if (KidneyDef != null && bd == KidneyDef) return 1.70f;
        if (bd == BodyPartDefOf.Lung) return 2.55f;
        if ((StomachDef != null && bd == StomachDef) || (LiverDef != null && bd == LiverDef))
            return 3.40f;
        if (bd == BodyPartDefOf.Heart) return 4.25f;

        // Layer 4
        if ((SternumDef != null && bd == SternumDef)
            || (ClavicleDef != null && bd == ClavicleDef)
            || (HumerusDef != null && bd == HumerusDef)
            || (RadiusDef != null && bd == RadiusDef)
            || (FemurDef != null && bd == FemurDef)
            || (TibiaDef != null && bd == TibiaDef))
            return 1.70f;
        if ((SkullDef != null && bd == SkullDef)
            || (RibcageDef != null && bd == RibcageDef)
            || (PelvisDef != null && bd == PelvisDef))
            return 3.40f;
        if (SpineDef != null && bd == SpineDef) return 5.10f;

        // Layer 5
        if (BrainDef != null && bd == BrainDef) return 17.00f;

        return def == BodyFluidDefOf.BodyFluid_LatexPart_MinorBone
            ? (cfg?.defaultMinorBoneCost ?? 1.70f)
            : (cfg?.defaultPartCost ?? 0.85f);
    }

    public static float GetOrganTierMultiplier(Pawn pawn, BodyPartRecord part)
    {
        LatexAssimilationCostDef cfg = CostConfig;
        float naturalMult = cfg?.naturalMultiplier ?? 1.00f;
        float mechMult = cfg?.mechanicalMultiplier ?? 1.25f;
        float bionicMult = cfg?.bionicMultiplier ?? 1.50f;
        float archoMult = cfg?.archotechMultiplier ?? 2.00f;
        if (pawn?.health?.hediffSet == null || part == null) return naturalMult;
        float best = naturalMult;
        List<Hediff> hediffs = pawn.health.hediffSet.hediffs;
        for (int i = 0; i < hediffs.Count; i++)
        {
            Hediff h = hediffs[i];
            if (h.Part != part) continue;
            string typeName = h.GetType().Name;
            string dn = h.def?.defName ?? "";
            if (string.Equals(typeName, "Hediff_NaturalSexPart", StringComparison.Ordinal)
                && !ContainsIgnoreCase(dn, "Legendary")
                && !ContainsIgnoreCase(dn, "Archotech"))
                continue;
            if (h is not Hediff_AddedPart
                && !string.Equals(typeName, "Hediff_ArtificialSexPart", StringComparison.Ordinal)
                && !ContainsIgnoreCase(dn, "Legendary")
                && !ContainsIgnoreCase(dn, "Archotech"))
                continue;

            TechLevel tl = h.def?.spawnThingOnRemoved?.techLevel ?? TechLevel.Undefined;
            float mult;
            if (ContainsIgnoreCase(dn, "Archotech") || ContainsIgnoreCase(dn, "Legendary") || tl >= TechLevel.Ultra)
                mult = archoMult;
            else if (ContainsIgnoreCase(dn, "Bionic") || ContainsIgnoreCase(dn, "Cyber") || tl == TechLevel.Spacer)
                mult = bionicMult;
            else if (ContainsIgnoreCase(dn, "Peg")
                || ContainsIgnoreCase(dn, "Wooden")
                || ContainsIgnoreCase(dn, "Prosthetic")
                || ContainsIgnoreCase(dn, "Hydraulic")
                || ContainsIgnoreCase(dn, "Mechanical")
                || ContainsIgnoreCase(dn, "Denture")
                || ContainsIgnoreCase(dn, "Hook")
                || (tl != TechLevel.Undefined && tl <= TechLevel.Industrial))
                mult = mechMult;
            else
                mult = mechMult;

            if (mult > best)
                best = mult;
        }
        return best;
    }

    public static float GetBreastSizeMultiplier(Pawn pawn, BodyPartRecord part)
    {
        if (pawn?.health?.hediffSet == null || part?.def == null) return 1.00f;
        if (!MatchesAnyDefName(part.def.defName, BreastPartDefNames)) return 1.00f;

        bool found = false;
        float maxSev = 0f;
        List<Hediff> hediffs = pawn.health.hediffSet.hediffs;
        for (int i = 0; i < hediffs.Count; i++)
        {
            Hediff h = hediffs[i];
            if (h.Part != part) continue;
            string dn = h.def?.defName ?? "";
            if (dn.StartsWith("BodyFluid_", StringComparison.OrdinalIgnoreCase)) continue;
            if (string.Equals(dn, "FeaturelessChest", StringComparison.OrdinalIgnoreCase)) continue;

            string typeName = h.GetType().Name;
            bool isRjwBreast = ContainsIgnoreCase(dn, "Breast")
                || ContainsIgnoreCase(dn, "Udder")
                || string.Equals(typeName, "Hediff_NaturalSexPart", StringComparison.Ordinal)
                || string.Equals(typeName, "Hediff_ArtificialSexPart", StringComparison.Ordinal);
            if (!isRjwBreast) continue;

            if (!found || h.Severity > maxSev)
            {
                found = true;
                maxSev = h.Severity;
            }
        }

        if (!found) return 1.00f;
        if (maxSev <= 0.05f) return 0.70f;
        if (maxSev <= 0.50f) return Mathf.Lerp(0.70f, 1.00f, (maxSev - 0.05f) / 0.45f);
        if (maxSev <= 0.85f) return Mathf.Lerp(1.00f, 1.50f, (maxSev - 0.50f) / 0.35f);
        return Mathf.Clamp(Mathf.Lerp(1.50f, 2.00f, (maxSev - 0.85f) / 0.35f), 0.70f, 2.00f);
    }

    static bool ContainsIgnoreCase(string haystack, string needle)
        => !string.IsNullOrEmpty(haystack) && haystack.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0;

    static void AddIfDef(Pawn pawn, List<TargetPart> list, BodyPartRecord part, HediffDef def, int layer)
    {
        if (part != null && def != null)
            list.Add(new TargetPart(part, def, layer, GetPartEssenceCost(pawn, part, def)));
    }

    static bool MatchesAnyDefName(string defName, string[] candidates)
    {
        if (defName == null) return false;
        for (int i = 0; i < candidates.Length; i++)
        {
            if (string.Equals(defName, candidates[i], StringComparison.Ordinal))
                return true;
        }
        return false;
    }

    public static bool HasAddedPartOn(Pawn pawn, BodyPartRecord part)
    {
        if (pawn?.health?.hediffSet == null || part == null) return false;
        List<Hediff> hediffs = pawn.health.hediffSet.hediffs;
        for (int i = 0; i < hediffs.Count; i++)
        {
            Hediff h = hediffs[i];
            if (h.Part != part) continue;
            if (string.Equals(h.GetType().Name, "Hediff_NaturalSexPart", StringComparison.Ordinal))
                continue;
            if (h is Hediff_AddedPart)
                return true;
        }
        return false;
    }

    public static Hediff FindPartHediff(Pawn pawn, BodyPartRecord part, HediffDef def)
    {
        if (pawn?.health?.hediffSet == null || part == null || def == null) return null;
        List<Hediff> hediffs = pawn.health.hediffSet.hediffs;
        for (int i = 0; i < hediffs.Count; i++)
        {
            Hediff h = hediffs[i];
            if (h.def == def && h.Part == part)
                return h;
        }
        return null;
    }

    public static float GetPartSeverity(Pawn pawn, BodyPartRecord part, HediffDef def)
        => FindPartHediff(pawn, part, def)?.Severity ?? 0f;

    public static bool HasAnyPartHediff(Pawn pawn)
    {
        if (pawn?.health?.hediffSet == null) return false;
        List<Hediff> hediffs = pawn.health.hediffSet.hediffs;
        for (int i = 0; i < hediffs.Count; i++)
        {
            if (hediffs[i] is HediffWithComps hwc && hwc.TryGetComp<HediffComp_LatexPart>() != null)
                return true;
        }
        return false;
    }

    public static float GetWorstLayerRejectionSeverity(Pawn pawn, int layer)
    {
        if (pawn?.health?.hediffSet == null) return -1f;
        bool hasStage1 = false;
        bool hasStage0 = false;
        bool hasStage2 = false;
        float worst = -1f;

        List<Hediff> hediffs = pawn.health.hediffSet.hediffs;
        for (int i = 0; i < hediffs.Count; i++)
        {
            if (hediffs[i] is not HediffWithComps hwc) continue;
            HediffComp_LatexPart comp = hwc.TryGetComp<HediffComp_LatexPart>();
            if (comp == null || comp.PartProps.layer != layer) continue;

            float sev = hwc.Severity;
            if (sev >= Stage4Threshold) continue;
            if (sev >= Stage2Threshold && sev < Stage3Threshold)
            {
                hasStage1 = true;
                worst = Mathf.Max(worst, sev);
            }
            else if (sev < Stage2Threshold)
            {
                hasStage0 = true;
                if (!hasStage1) worst = sev;
            }
            else
            {
                hasStage2 = true;
                if (!hasStage1 && !hasStage0) worst = sev;
            }
        }

        if (hasStage1) return 0.35f;
        if (hasStage0) return 0.10f;
        if (hasStage2) return 0.65f;
        return -1f;
    }

    public static int CleanseUnfinalizedParts(Pawn pawn)
    {
        if (pawn?.health?.hediffSet == null) return 0;

        var toRemove = new List<Hediff>();
        bool anyFinalizedLeft = false;
        List<Hediff> hediffs = pawn.health.hediffSet.hediffs;
        for (int i = 0; i < hediffs.Count; i++)
        {
            if (hediffs[i] is not HediffWithComps hwc) continue;
            if (hwc.TryGetComp<HediffComp_LatexPart>() == null) continue;
            if (hwc.Severity < FullThreshold)
                toRemove.Add(hwc);
            else
                anyFinalizedLeft = true;
        }

        for (int i = 0; i < toRemove.Count; i++)
            pawn.health.RemoveHediff(toRemove[i]);

        HediffComp_LatexAssimilation ctrl = GetController(pawn);
        if (ctrl != null)
        {
            if (!anyFinalizedLeft && ctrl.parent != null)
            {
                RemoveEntityAndResonanceBuff(pawn);
                pawn.health.RemoveHediff(ctrl.parent);
            }
            else
            {
                RefreshControllerState(pawn, ctrl);
            }
        }

        return toRemove.Count;
    }

    public static bool HasAnyCleansablePart(Pawn pawn)
    {
        if (pawn?.health?.hediffSet == null) return false;
        List<Hediff> hediffs = pawn.health.hediffSet.hediffs;
        for (int i = 0; i < hediffs.Count; i++)
        {
            if (hediffs[i] is not HediffWithComps hwc) continue;
            if (hwc.TryGetComp<HediffComp_LatexPart>() != null && hwc.Severity < FullThreshold)
                return true;
        }
        return false;
    }

    static bool SyncMarkerHediff(Pawn pawn, HediffDef def, bool active)
    {
        if (pawn?.health?.hediffSet == null || def == null) return false;
        Hediff existing = pawn.health.hediffSet.GetFirstHediffOfDef(def);
        if (active)
        {
            if (existing == null)
            {
                pawn.health.AddHediff(def);
                return true;
            }
        }
        else if (existing != null)
        {
            pawn.health.RemoveHediff(existing);
            return true;
        }
        return false;
    }

    static void RemoveEntityAndResonanceBuff(Pawn pawn)
    {
        SyncMarkerHediff(pawn, BodyFluidDefOf.BodyFluid_LivingLatexEntity, false);
    }

    /// <summary>已装仿生/超凡器官的部位覆膜增益减半（避免与仿生/超凡本体加成双倍叠爆）。</summary>
    static float GetEffectiveBonusScale(Pawn pawn, HediffDef def)
    {
        if (pawn?.health?.hediffSet?.hediffs == null || def == null) return 1f;
        List<Hediff> hediffs = pawn.health.hediffSet.hediffs;
        Hediff best = null;
        for (int i = 0; i < hediffs.Count; i++)
        {
            Hediff h = hediffs[i];
            if (h != null && h.def == def && (best == null || h.Severity > best.Severity))
                best = h;
        }
        return best != null && HasAddedPartOn(pawn, best.Part) ? 0.5f : 1f;
    }

    // Active query helpers wired into lactation, mastitis, portable pumps, and fluid feeder.
    static float GetSharedLatexFluidBonus(Pawn pawn)
    {
        if (pawn?.health?.hediffSet == null) return 0f;
        float bonus = 0f;

        float liverSev = GetMaxSeverityOfDef(pawn, BodyFluidDefOf.BodyFluid_LatexPart_Liver);
        float liverScale = GetEffectiveBonusScale(pawn, BodyFluidDefOf.BodyFluid_LatexPart_Liver);
        if (liverSev >= Stage4Threshold) bonus += 0.20f * liverScale;
        else if (liverSev >= Stage3Threshold) bonus += 0.10f * liverScale;

        if (GetMaxSeverityOfDef(pawn, BodyFluidDefOf.BodyFluid_LivingLatexState) >= 0.80f)
            bonus += 0.10f;

        if ((BodyFluidDefOf.BodyFluid_LivingLatexLineage_GirlCum != null
                && pawn.health.hediffSet.HasHediff(BodyFluidDefOf.BodyFluid_LivingLatexLineage_GirlCum))
            || (BodyFluidDefOf.BodyFluid_LatexInfusion_GirlCum != null
                && pawn.health.hediffSet.HasHediff(BodyFluidDefOf.BodyFluid_LatexInfusion_GirlCum)))
            bonus += 0.10f;

        return bonus;
    }

    public static float GetBreastCapacityMultiplier(Pawn pawn)
    {
        float sev = GetMaxSeverityOfDef(pawn, BodyFluidDefOf.BodyFluid_LatexPart_Breasts);
        float scale = GetEffectiveBonusScale(pawn, BodyFluidDefOf.BodyFluid_LatexPart_Breasts);
        if (sev >= Stage4Threshold) return 1.00f + 0.40f * scale;
        if (sev >= Stage3Threshold) return 1.00f + 0.20f * scale;
        return 1.00f;
    }

    public static float GetBreastYieldMultiplier(Pawn pawn)
        => Mathf.Clamp(GetBreastCapacityMultiplier(pawn) + GetSharedLatexFluidBonus(pawn), 1.00f, 1.80f);

    public static float GetBreastMastitisRiskMultiplier(Pawn pawn)
    {
        float sev = GetMaxSeverityOfDef(pawn, BodyFluidDefOf.BodyFluid_LatexPart_Breasts);
        float scale = GetEffectiveBonusScale(pawn, BodyFluidDefOf.BodyFluid_LatexPart_Breasts);
        if (sev >= Stage4Threshold) return Mathf.Lerp(1.00f, 0.15f, scale);
        if (sev >= Stage3Threshold) return Mathf.Lerp(1.00f, 0.50f, scale);
        return 1.00f;
    }

    public static float GetGenitalYieldMultiplier(Pawn pawn)
    {
        float sev = GetMaxSeverityOfDef(pawn, BodyFluidDefOf.BodyFluid_LatexPart_Genitals);
        float scale = GetEffectiveBonusScale(pawn, BodyFluidDefOf.BodyFluid_LatexPart_Genitals);
        float baseBonus = sev >= Stage4Threshold ? 0.40f : (sev >= Stage3Threshold ? 0.20f : 0f);
        return Mathf.Clamp(1.00f + baseBonus * scale + GetSharedLatexFluidBonus(pawn), 1.00f, 1.80f);
    }

    public static float GetFluidNutritionBonusMultiplier(Pawn pawn)
    {
        float sev = GetMaxSeverityOfDef(pawn, BodyFluidDefOf.BodyFluid_LatexPart_Stomach);
        float scale = GetEffectiveBonusScale(pawn, BodyFluidDefOf.BodyFluid_LatexPart_Stomach);
        if (sev >= Stage4Threshold) return 1.00f + 0.35f * scale;
        if (sev >= Stage3Threshold) return 1.00f + 0.20f * scale;
        return 1.00f;
    }

    static float GetMaxSeverityOfDef(Pawn pawn, HediffDef def)
    {
        if (pawn?.health?.hediffSet == null || def == null) return 0f;
        float max = 0f;
        List<Hediff> hediffs = pawn.health.hediffSet.hediffs;
        for (int i = 0; i < hediffs.Count; i++)
        {
            if (hediffs[i].def == def && hediffs[i].Severity > max)
                max = hediffs[i].Severity;
        }
        return max;
    }
}
