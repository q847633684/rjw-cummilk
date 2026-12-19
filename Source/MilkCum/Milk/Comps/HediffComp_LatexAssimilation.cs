using System;
using System.Collections.Generic;
using System.Text;
using MilkCum.Core;
using MilkCum.Milk.Buildings;
using MilkCum.Milk.Helpers;
using MilkCum.RJW;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.Comps;

public class HediffCompProperties_LatexAssimilation : HediffCompProperties
{
    public HediffCompProperties_LatexAssimilation()
    {
        compClass = typeof(HediffComp_LatexAssimilation);
    }
}

/// <summary>
/// Whole-body controller HediffComp tracking strict single-producer binding,
/// lineage, cached 4-layer assimilation metrics, passive wear/decay,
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

    public override void CompExposeData()
    {
        base.CompExposeData();
        Scribe_References.Look(ref producer, "MilkCum.LatexAssim.Producer", saveDestroyedThings: true);
        Scribe_Defs.Look(ref producerKind, "MilkCum.LatexAssim.ProducerKind");
        Scribe_Values.Look(ref lineage, "MilkCum.LatexAssim.Lineage", LivingLatexLineage.None);
        Scribe_Values.Look(ref cachedOverallProgress, "MilkCum.LatexAssim.OverallProgress", 0f);
        Scribe_Values.Look(ref cachedActiveLayer, "MilkCum.LatexAssim.ActiveLayer", 1);
        Scribe_Values.Look(ref cachedIsFullyAssimilated, "MilkCum.LatexAssim.IsFullyAssimilated", false);
        Scribe_Values.Look(ref cachedHasResonanceMild, "MilkCum.LatexAssim.ResonanceMild", false);
        Scribe_Values.Look(ref cachedHasResonanceStrong, "MilkCum.LatexAssim.ResonanceStrong", false);
    }

    public override void CompPostTick(ref float severityAdjustment)
    {
        base.CompPostTick(ref severityAdjustment);
        Pawn p = Pawn;
        if (p == null || p.Dead || p.Destroyed) return;
        if (!p.IsHashIntervalTick(PassiveTickInterval)) return;

        LatexAssimilationSystem.HandlePassiveTick(p, this, PassiveDaysPerTick);
    }

    public override string CompTipStringExtra
    {
        get
        {
            var sb = new StringBuilder();
            string prodLabel = producer?.LabelShort ?? "MilkCum.LivingLatexTube.ProducerNone".Translate().ToString();
            sb.Append("MilkCum.LatexAssim.TipProducer".Translate(prodLabel));
            sb.AppendLine();
            sb.Append("MilkCum.LatexAssim.TipLineage".Translate(Comp_LivingLatexFluid.LineageLabel(lineage)));
            sb.AppendLine();
            sb.Append("MilkCum.LatexAssim.TipProgress".Translate(cachedOverallProgress.ToStringPercent()));
            sb.AppendLine();
            if (cachedIsFullyAssimilated)
            {
                sb.Append("MilkCum.LatexAssim.TipComplete".Translate());
            }
            else
            {
                sb.Append("MilkCum.LatexAssim.TipLayer".Translate(Mathf.Clamp(cachedActiveLayer, 1, 4)));
            }

            if (cachedHasResonanceStrong)
            {
                sb.AppendLine();
                sb.Append("MilkCum.LatexAssim.TipResonanceStrong".Translate());
            }
            else if (cachedHasResonanceMild)
            {
                sb.AppendLine();
                sb.Append("MilkCum.LatexAssim.TipResonanceMild".Translate());
            }

            if (producer != null && (producer.Dead || producer.Destroyed))
            {
                sb.AppendLine();
                sb.Append("MilkCum.LatexAssim.TipProducerDead".Translate());
            }
            return sb.ToString();
        }
    }

    public override IEnumerable<Gizmo> CompGetGizmos()
    {
        foreach (Gizmo g in base.CompGetGizmos())
            yield return g;

        Pawn target = Pawn;
        if (target == null || target.Dead || !cachedIsFullyAssimilated) yield break;
        if (!LatexAssimilationSystem.CanProducerRemoteControl(producer, target)) yield break;

        foreach (Gizmo g in LatexAssimilationSystem.BuildRemoteControlGizmos(producer, target, includeTargetPrefix: false))
            yield return g;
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
/// Attached to each per-part MilkCum_LatexPart_* Hediff.
/// Appends a coating suffix when the organ has a Hediff_AddedPart (bionic, archotech, RJW implant).
/// </summary>
public class HediffComp_LatexPart : HediffComp
{
    public HediffCompProperties_LatexPart PartProps => (HediffCompProperties_LatexPart)props;

    public override string CompLabelInBracketsExtra
    {
        get
        {
            if (LatexAssimilationSystem.HasAddedPartOn(Pawn, parent?.Part))
                return "MilkCum.LatexAssim.CoatingSuffix".Translate();
            return null;
        }
    }

    public override string CompTipStringExtra
    {
        get
        {
            if (parent == null) return null;
            string line = "MilkCum.LatexAssim.PartProgress".Translate(parent.Severity.ToStringPercent(), PartProps.layer);
            if (LatexAssimilationSystem.HasAddedPartOn(Pawn, parent.Part))
                line += "\n" + "MilkCum.LatexAssim.CoatingTooltip".Translate();
            return line;
        }
    }
}

/// <summary>
/// Core Phase 4 sequential 4-layer x 4-stage organ assimilation engine.
/// Registers hooks on Building_LivingLatexTube at startup.
/// </summary>
[StaticConstructorOnStartup]
public static class LatexAssimilationSystem
{
    public const float FullThreshold = 0.999f;
    public const float Stage2Threshold = 0.25f;
    public const float Stage3Threshold = 0.50f;
    public const float Stage4Threshold = 0.80f;
    public const float ResonanceMildThreshold = 0.25f;
    public const float ResonanceStrongThreshold = 0.70f;
    public const int ResonanceDistanceCells = 8;
    const int ResonanceDistanceSq = ResonanceDistanceCells * ResonanceDistanceCells;

    const float TubeRatePerDay = 2.80f;
    const float PassiveSuitAdvancePerDay = 0.035f;
    const float PassiveEarlyDecayPerDay = 0.04f;
    const float ActiveSuitHpThreshold = 0.80f;
    public const float FullAssimilatedDecayMult = 0.35f;

    static readonly string[] BreastPartDefNames = { "Chest", "Breasts" };
    static readonly string[] GenitalPartDefNames = { "Genitals", "Anus" };

    static readonly BodyPartDef StomachDef = DefDatabase<BodyPartDef>.GetNamedSilentFail("Stomach");
    static readonly BodyPartDef KidneyDef = DefDatabase<BodyPartDef>.GetNamedSilentFail("Kidney");
    static readonly BodyPartDef LiverDef = DefDatabase<BodyPartDef>.GetNamedSilentFail("Liver");
    static readonly BodyPartDef BrainDef = DefDatabase<BodyPartDef>.GetNamedSilentFail("Brain");

    static LatexAssimilationSystem()
    {
        Building_LivingLatexTube.OnAssimilationTick = HandleTubeAssimilationTick;
        Building_LivingLatexTube.IsFullyAssimilated = IsPawnFullyAssimilated;
        Building_LivingLatexTube.GetAssimilationProducer = GetPawnAssimilationProducer;
    }

    public readonly struct TargetPart
    {
        public readonly BodyPartRecord Part;
        public readonly HediffDef HediffDef;
        public readonly int Layer;

        public TargetPart(BodyPartRecord part, HediffDef hediffDef, int layer)
        {
            Part = part;
            HediffDef = hediffDef;
            Layer = layer;
        }
    }

    public static HediffComp_LatexAssimilation GetController(Pawn pawn)
    {
        if (pawn?.health?.hediffSet == null) return null;
        HediffDef def = MilkCumDefOf.MilkCum_LatexAssimilationController;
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
        HediffDef def = MilkCumDefOf.MilkCum_LatexAssimilationController;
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
            Pawn suitProd = ap.TryGetComp<CompShowProducer>()?.producer;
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
            Pawn suitProd = ap.TryGetComp<CompShowProducer>()?.producer;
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

    public static void HandleTubeAssimilationTick(Pawn occupant, Pawn storedProducer, LivingLatexLineage storedLineage, float dtDays)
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

        float lineageMult = storedLineage switch
        {
            LivingLatexLineage.GirlCum => 1.15f,
            LivingLatexLineage.HumanMilk => 1.05f,
            _ => 1.00f,
        };

        AdvanceActiveLayer(occupant, ctrl, TubeRatePerDay * lineageMult * dtDays);
        RefreshControllerState(occupant, ctrl);
    }

    public static void HandlePassiveTick(Pawn pawn, HediffComp_LatexAssimilation ctrl, float dtDays)
    {
        if (pawn == null || ctrl == null || dtDays <= 0f) return;

        bool insideTube = pawn.ParentHolder is Building_LivingLatexTube;
        bool hasActiveMatching = ctrl.producer != null
            && HasActiveMatchingSuit(pawn, ctrl.producer, ActiveSuitHpThreshold, out _);

        if (!insideTube)
        {
            if (hasActiveMatching)
            {
                AdvanceActiveLayer(pawn, ctrl, PassiveSuitAdvancePerDay * dtDays);
            }
            else
            {
                DecayUnfinalizedEarlyParts(pawn, PassiveEarlyDecayPerDay * dtDays);
            }
        }

        RefreshControllerState(pawn, ctrl);

        // If all part hediffs were decayed away and none exist, remove the controller cleanly.
        if (!HasAnyPartHediff(pawn) && !hasActiveMatching && !insideTube && ctrl.parent != null)
        {
            RemoveEntityAndResonanceBuff(pawn);
            pawn.health?.RemoveHediff(ctrl.parent);
        }
    }

    public static void AdvanceActiveLayer(Pawn pawn, HediffComp_LatexAssimilation ctrl, float amount)
    {
        if (pawn?.health?.hediffSet == null || ctrl == null || amount <= 0f) return;

        var targets = new List<TargetPart>(16);
        CollectTargetParts(pawn, targets);
        if (targets.Count == 0) return;

        // Strictly pick earliest layer containing any missing or < 100% part.
        // This naturally handles sequential progression AND prioritizes newly replaced organs.
        int activeLayer = 0;
        for (int layer = 1; layer <= 4; layer++)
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

        int incompleteCount = 0;
        for (int i = 0; i < targets.Count; i++)
        {
            if (targets[i].Layer == activeLayer && GetPartSeverity(pawn, targets[i].Part, targets[i].HediffDef) < FullThreshold)
                incompleteCount++;
        }

        // Slight recoat acceleration when only a single organ needs filling.
        float effectiveDelta = incompleteCount == 1 ? amount * 1.5f : amount;

        for (int i = 0; i < targets.Count; i++)
        {
            TargetPart tp = targets[i];
            if (tp.Layer != activeLayer) continue;

            Hediff existing = FindPartHediff(pawn, tp.Part, tp.HediffDef);
            if (existing != null && existing.Severity >= FullThreshold)
                continue;

            if (existing == null)
            {
                if (tp.HediffDef == null) continue;
                Hediff created = pawn.health.AddHediff(tp.HediffDef, tp.Part);
                if (created != null)
                    created.Severity = Mathf.Clamp(effectiveDelta, 0.01f, 1.0f);
            }
            else
            {
                float next = Mathf.Clamp(existing.Severity + effectiveDelta, 0.01f, 1.0f);
                existing.Severity = next >= FullThreshold ? 1.0f : next;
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

        var targets = new List<TargetPart>(16);
        CollectTargetParts(pawn, targets);

        if (targets.Count == 0)
        {
            ctrl.cachedOverallProgress = 0f;
            ctrl.cachedActiveLayer = 1;
            ctrl.cachedIsFullyAssimilated = false;
        }
        else
        {
            float sum = 0f;
            int activeLayer = 5;
            bool allFull = true;
            for (int i = 0; i < targets.Count; i++)
            {
                float sev = GetPartSeverity(pawn, targets[i].Part, targets[i].HediffDef);
                sum += Mathf.Clamp01(sev);
                if (sev < FullThreshold)
                {
                    allFull = false;
                    if (targets[i].Layer < activeLayer)
                        activeLayer = targets[i].Layer;
                }
            }
            ctrl.cachedOverallProgress = Mathf.Clamp01(sum / targets.Count);
            ctrl.cachedActiveLayer = allFull ? 5 : activeLayer;
            ctrl.cachedIsFullyAssimilated = allFull;
        }

        if (ctrl.parent != null)
            ctrl.parent.Severity = Mathf.Clamp(ctrl.cachedOverallProgress, 0.01f, 1.0f);

        bool resonant = IsResonantWithProducer(pawn, ctrl.producer);
        ctrl.cachedHasResonanceMild = resonant && ctrl.cachedOverallProgress >= ResonanceMildThreshold;
        ctrl.cachedHasResonanceStrong = resonant && ctrl.cachedOverallProgress >= ResonanceStrongThreshold;

        SyncMarkerHediff(pawn, MilkCumDefOf.MilkCum_LivingLatexEntity, ctrl.cachedIsFullyAssimilated);
        SyncMarkerHediff(pawn, MilkCumDefOf.MilkCum_LatexResonanceWorkBuff, ctrl.cachedHasResonanceStrong);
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

    public static bool ShouldPauseSuitDecay(Pawn wearer, Thing suit)
    {
        if (wearer == null || suit == null) return false;
        HediffComp_LatexAssimilation ctrl = GetController(wearer);
        if (ctrl == null || !ctrl.cachedHasResonanceStrong || ctrl.producer == null) return false;
        Pawn suitProd = suit.TryGetComp<CompShowProducer>()?.producer;
        return suitProd == ctrl.producer;
    }

    public static float GetSuitDecayMultiplier(Pawn wearer, Thing suit)
    {
        if (wearer == null || suit == null) return 1f;
        HediffComp_LatexAssimilation ctrl = GetController(wearer);
        if (ctrl == null || ctrl.producer == null) return 1f;
        Pawn suitProd = suit.TryGetComp<CompShowProducer>()?.producer;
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

        List<BodyPartRecord> allParts = pawn.RaceProps.body.AllParts;
        for (int i = 0; i < allParts.Count; i++)
        {
            BodyPartRecord p = allParts[i];
            if (p?.def == null || !notMissing.Contains(p)) continue;

            // Layer 1: Skin (Torso)
            if (p.def == BodyPartDefOf.Torso)
            {
                AddIfDef(outParts, p, MilkCumDefOf.MilkCum_LatexPart_Skin, 1);
                continue;
            }

            // Layer 2: Arms (handle Bionic/Archotech shoulder replacements cleanly)
            if (p.def == BodyPartDefOf.Shoulder)
            {
                if (HasAddedPartOn(pawn, p))
                {
                    AddIfDef(outParts, p, MilkCumDefOf.MilkCum_LatexPart_Arm, 2);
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
                                    AddIfDef(outParts, child, MilkCumDefOf.MilkCum_LatexPart_Arm, 2);
                            }
                        }
                    }
                    if (!hasArmDefChild)
                        AddIfDef(outParts, p, MilkCumDefOf.MilkCum_LatexPart_Arm, 2);
                }
                continue;
            }

            // Layer 2: Legs
            if (p.def == BodyPartDefOf.Leg)
            {
                AddIfDef(outParts, p, MilkCumDefOf.MilkCum_LatexPart_Leg, 2);
                continue;
            }

            // Layer 2: Breasts (RJW Chest / Breasts)
            if (MatchesAnyDefName(p.def.defName, BreastPartDefNames))
            {
                AddIfDef(outParts, p, MilkCumDefOf.MilkCum_LatexPart_Breasts, 2);
                continue;
            }

            // Layer 2: Genitals / Anus (RJW)
            if (MatchesAnyDefName(p.def.defName, GenitalPartDefNames))
            {
                AddIfDef(outParts, p, MilkCumDefOf.MilkCum_LatexPart_Genitals, 2);
                continue;
            }

            // Layer 3: Internal organs
            if (StomachDef != null && p.def == StomachDef)
            {
                AddIfDef(outParts, p, MilkCumDefOf.MilkCum_LatexPart_Stomach, 3);
                continue;
            }
            if (p.def == BodyPartDefOf.Lung)
            {
                AddIfDef(outParts, p, MilkCumDefOf.MilkCum_LatexPart_Lung, 3);
                continue;
            }
            if (KidneyDef != null && p.def == KidneyDef)
            {
                AddIfDef(outParts, p, MilkCumDefOf.MilkCum_LatexPart_Kidney, 3);
                continue;
            }
            if (LiverDef != null && p.def == LiverDef)
            {
                AddIfDef(outParts, p, MilkCumDefOf.MilkCum_LatexPart_Liver, 3);
                continue;
            }
            if (p.def == BodyPartDefOf.Heart)
            {
                AddIfDef(outParts, p, MilkCumDefOf.MilkCum_LatexPart_Heart, 3);
                continue;
            }

            // Layer 4: Brain
            if (BrainDef != null && p.def == BrainDef)
            {
                AddIfDef(outParts, p, MilkCumDefOf.MilkCum_LatexPart_Brain, 4);
            }
        }
    }

    static void AddIfDef(List<TargetPart> list, BodyPartRecord part, HediffDef def, int layer)
    {
        if (part != null && def != null)
            list.Add(new TargetPart(part, def, layer));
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
            if (hediffs[i] is Hediff_AddedPart && hediffs[i].Part == part)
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

    static void SyncMarkerHediff(Pawn pawn, HediffDef def, bool active)
    {
        if (pawn?.health?.hediffSet == null || def == null) return;
        Hediff existing = pawn.health.hediffSet.GetFirstHediffOfDef(def);
        if (active)
        {
            if (existing == null)
                pawn.health.AddHediff(def);
        }
        else if (existing != null)
        {
            pawn.health.RemoveHediff(existing);
        }
    }

    static void RemoveEntityAndResonanceBuff(Pawn pawn)
    {
        SyncMarkerHediff(pawn, MilkCumDefOf.MilkCum_LivingLatexEntity, false);
        SyncMarkerHediff(pawn, MilkCumDefOf.MilkCum_LatexResonanceWorkBuff, false);
        SyncMarkerHediff(pawn, MilkCumDefOf.MilkCum_RemoteLatexStandby, false);
    }

    // Query helpers for optional integration with lactation/RJW/digestion/cardiac systems.
    public static float GetBreastYieldMultiplier(Pawn pawn)
    {
        float sev = GetMaxSeverityOfDef(pawn, MilkCumDefOf.MilkCum_LatexPart_Breasts);
        if (sev >= Stage4Threshold) return 1.40f;
        if (sev >= Stage3Threshold) return 1.20f;
        return 1.00f;
    }

    public static float GetGenitalYieldMultiplier(Pawn pawn)
    {
        float sev = GetMaxSeverityOfDef(pawn, MilkCumDefOf.MilkCum_LatexPart_Genitals);
        if (sev >= Stage4Threshold) return 1.40f;
        if (sev >= Stage3Threshold) return 1.20f;
        return 1.00f;
    }

    public static bool IsImmuneToHeartDisease(Pawn pawn)
        => GetMaxSeverityOfDef(pawn, MilkCumDefOf.MilkCum_LatexPart_Heart) >= Stage4Threshold;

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

    // Remote direct control for 100%-assimilated pawns when producer holds matching neural key.
    public static bool CanProducerRemoteControl(Pawn producer, Pawn target)
    {
        if (producer == null || target == null || producer == target) return false;
        if (producer.Dead || producer.Destroyed || target.Dead || target.Destroyed) return false;
        if (!producer.Spawned || !target.Spawned || producer.Map != target.Map) return false;
        if (!producer.IsColonistPlayerControlled && producer.Faction != Faction.OfPlayer) return false;

        HediffComp_LatexAssimilation ctrl = GetController(target);
        if (ctrl == null || !ctrl.cachedIsFullyAssimilated || ctrl.producer != producer) return false;

        HediffComp_NeuralKeyring keyring = NeuralKeyringUtility.GetKeyring(producer);
        if (keyring == null) return false;

        List<Apparel> worn = target.apparel?.WornApparel;
        if (worn == null) return false;
        for (int i = 0; i < worn.Count; i++)
        {
            string key = Comp_LockableApparel.GetKey(worn[i]);
            if (!string.IsNullOrEmpty(key) && keyring.HasKey(key))
                return true;
        }
        return false;
    }

    public static IEnumerable<Gizmo> BuildRemoteControlGizmos(Pawn producer, Pawn target, bool includeTargetPrefix)
    {
        string prefix = includeTargetPrefix ? target.LabelShort + ": " : "";

        // 1. Remote portable pump toggle (if any portable pump worn)
        List<Apparel> worn = target.apparel?.WornApparel;
        bool hasAnyPump = false;
        bool anyPumpOn = false;
        if (worn != null)
        {
            for (int i = 0; i < worn.Count; i++)
            {
                Apparel ap = worn[i];
                Comp_PortableBreastPump bp = ap.TryGetComp<Comp_PortableBreastPump>();
                Comp_PortableCumPump cp = ap.TryGetComp<Comp_PortableCumPump>();
                Comp_PortableVaginaPump vp = ap.TryGetComp<Comp_PortableVaginaPump>();
                if (bp != null) { hasAnyPump = true; if (bp.AutoPump) anyPumpOn = true; }
                if (cp != null) { hasAnyPump = true; if (cp.AutoPump) anyPumpOn = true; }
                if (vp != null) { hasAnyPump = true; if (vp.AutoPump) anyPumpOn = true; }
            }
        }

        if (hasAnyPump)
        {
            yield return new Command_Toggle
            {
                defaultLabel = prefix + "MilkCum.LatexAssim.RemotePump".Translate(),
                defaultDesc = "MilkCum.LatexAssim.RemotePumpDesc".Translate(target.LabelShort),
                icon = ContentFinder<Texture2D>.Get("Things/Item/Apparel/PortableBreastPump", reportFailure: false) ?? BaseContent.BadTex,
                isActive = () => anyPumpOn,
                toggleAction = () => ToggleAllPortablePumps(target, !anyPumpOn),
            };
        }

        // 2. Remote MilkCum_NanoBodysuit form selector
        Comp_NanoBodysuit nano = NanoBodysuitUtility.GetWornComp(target);
        if (nano != null)
        {
            yield return new Command_Action
            {
                defaultLabel = prefix + "MilkCum.LatexAssim.RemoteNanoForm".Translate(),
                defaultDesc = "MilkCum.LatexAssim.RemoteNanoFormDesc".Translate(target.LabelShort),
                icon = ContentFinder<Texture2D>.Get("Things/Item/Apparel/MilkCum_NanoBodysuit", reportFailure: false) ?? BaseContent.BadTex,
                action = () => OpenRemoteNanoMenu(target, nano),
            };
        }

        // 3. Remote standby / hibernation toggle
        HediffDef standbyDef = MilkCumDefOf.MilkCum_RemoteLatexStandby;
        if (standbyDef != null)
        {
            bool isStandby = target.health?.hediffSet?.HasHediff(standbyDef) == true;
            yield return new Command_Toggle
            {
                defaultLabel = prefix + "MilkCum.LatexAssim.RemoteStandby".Translate(),
                defaultDesc = "MilkCum.LatexAssim.RemoteStandbyDesc".Translate(target.LabelShort),
                icon = TexCommand.DesirePower,
                isActive = () => target.health?.hediffSet?.HasHediff(standbyDef) == true,
                toggleAction = () =>
                {
                    SyncMarkerHediff(target, standbyDef, !isStandby);
                    target.Drawer?.renderer?.SetAllGraphicsDirty();
                }
            };
        }
    }

    static void ToggleAllPortablePumps(Pawn target, bool on)
    {
        List<Apparel> worn = target?.apparel?.WornApparel;
        if (worn == null) return;
        for (int i = 0; i < worn.Count; i++)
        {
            worn[i].TryGetComp<Comp_PortableBreastPump>()?.SetAutoPump(on);
            worn[i].TryGetComp<Comp_PortableCumPump>()?.SetAutoPump(on);
            worn[i].TryGetComp<Comp_PortableVaginaPump>()?.SetAutoPump(on);
        }
    }

    static void OpenRemoteNanoMenu(Pawn target, Comp_NanoBodysuit nano)
    {
        var opts = new List<FloatMenuOption>
        {
            new FloatMenuOption("MilkCum.NanoBodyForm".Translate(Comp_NanoBodysuit.BodyLabel(NanoBodyForm.None)),
                () => nano.SetBodyFormByKeyholder(NanoBodyForm.None)),
            new FloatMenuOption("MilkCum.NanoBodyForm".Translate(Comp_NanoBodysuit.BodyLabel(NanoBodyForm.Suit)),
                () => nano.SetBodyFormByKeyholder(NanoBodyForm.Suit)),
            new FloatMenuOption("MilkCum.NanoBodyForm".Translate(Comp_NanoBodysuit.BodyLabel(NanoBodyForm.Robe)),
                () => nano.SetBodyFormByKeyholder(NanoBodyForm.Robe)),
            new FloatMenuOption("MilkCum.NanoBodyForm".Translate(Comp_NanoBodysuit.BodyLabel(NanoBodyForm.Harness)),
                () => nano.SetBodyFormByKeyholder(NanoBodyForm.Harness)),
            new FloatMenuOption("MilkCum.NanoHoodForm".Translate(Comp_NanoBodysuit.HoodLabel(NanoHoodForm.None)),
                () => nano.SetHoodFormByKeyholder(NanoHoodForm.None)),
            new FloatMenuOption("MilkCum.NanoHoodForm".Translate(Comp_NanoBodysuit.HoodLabel(NanoHoodForm.Hood)),
                () => nano.SetHoodFormByKeyholder(NanoHoodForm.Hood)),
            new FloatMenuOption("MilkCum.NanoHoodForm".Translate(Comp_NanoBodysuit.HoodLabel(NanoHoodForm.Cat)),
                () => nano.SetHoodFormByKeyholder(NanoHoodForm.Cat)),
            new FloatMenuOption("MilkCum.NanoHoodForm".Translate(Comp_NanoBodysuit.HoodLabel(NanoHoodForm.Glory)),
                () => nano.SetHoodFormByKeyholder(NanoHoodForm.Glory)),
        };
        Find.WindowStack?.Add(new FloatMenu(opts));
    }

    public static IEnumerable<Gizmo> BuildProducerKeyringRemoteGizmos(Pawn producer)
    {
        if (producer == null || producer.Dead || !producer.Spawned || producer.Map?.mapPawns == null)
            yield break;
        if (HediffComp_NeuralKeyring_SelectedCheck(producer) == false)
            yield break;

        var pawns = producer.Map.mapPawns.AllPawnsSpawned;
        for (int i = 0; i < pawns.Count; i++)
        {
            Pawn candidate = pawns[i];
            if (candidate == null || candidate == producer || candidate.Dead) continue;
            // Avoid duplicating gizmos when both producer and assimilated pawn are selected.
            if (Find.Selector?.SelectedPawns != null && Find.Selector.SelectedPawns.Contains(candidate))
                continue;
            if (!CanProducerRemoteControl(producer, candidate)) continue;

            foreach (Gizmo g in BuildRemoteControlGizmos(producer, candidate, includeTargetPrefix: true))
                yield return g;
        }
    }

    static bool HediffComp_NeuralKeyring_SelectedCheck(Pawn producer)
        => producer.IsColonistPlayerControlled;
}
