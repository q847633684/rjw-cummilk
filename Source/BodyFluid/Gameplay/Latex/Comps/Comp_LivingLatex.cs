using System;
using System.Collections.Generic;
using BodyFluid.Core;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Latex;

public enum LivingLatexLineage : byte
{
    None = 0,
    HumanMilk = 1,
    Cum = 2,
    GirlCum = 3,
}

public class CompProperties_LivingLatexFluid : CompProperties
{
    public CompProperties_LivingLatexFluid()
    {
        compClass = typeof(Comp_LivingLatexFluid);
    }
}

/// <summary>
/// Living latex resource vial component storing fluid lineage (human milk / cum / girl cum).
/// Stacks only when both producer and lineage match.
/// </summary>
public class Comp_LivingLatexFluid : ThingComp
{
    public LivingLatexLineage lineage;

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref lineage, "BodyFluid.LivingLatex.Lineage", LivingLatexLineage.None);
    }

    public override void PostSplitOff(Thing piece)
    {
        base.PostSplitOff(piece);
        Comp_LivingLatexFluid other = piece?.TryGetComp<Comp_LivingLatexFluid>();
        if (other != null)
            other.lineage = lineage;
    }

    public override bool AllowStackWith(Thing other)
    {
        if (other == null) return false;
        Comp_LivingLatexFluid otherFluid = other.TryGetComp<Comp_LivingLatexFluid>();
        if (otherFluid == null || otherFluid.lineage != lineage)
            return false;
        Pawn myProducer = parent?.TryGetComp<Comp_ShowProducer>()?.producer;
        Pawn otherProducer = other.TryGetComp<Comp_ShowProducer>()?.producer;
        return myProducer == otherProducer;
    }

    public override string TransformLabel(string label)
    {
        label = base.TransformLabel(label);
        if (lineage == LivingLatexLineage.None)
            return label;
        return "BodyFluid.LivingLatex.WithLineageLabel".Translate(label, LineageLabel(lineage));
    }

    public override string CompInspectStringExtra()
    {
        return "BodyFluid.LivingLatex.InspectLineage".Translate(LineageLabel(lineage));
    }

    public static Color LineageColor(LivingLatexLineage value) => value switch
    {
        LivingLatexLineage.HumanMilk => new Color32(248, 244, 230, 255),
        LivingLatexLineage.Cum => new Color32(234, 240, 250, 255),
        LivingLatexLineage.GirlCum => new Color32(248, 218, 232, 255),
        _ => new Color32(235, 238, 245, 255),
    };

    public static float EssencePerUnit(LivingLatexLineage value) => value switch
    {
        LivingLatexLineage.HumanMilk => 0.85f,
        LivingLatexLineage.Cum => 0.86f,
        LivingLatexLineage.GirlCum => 0.86f,
        _ => 0.85f,
    };

    public static string LineageLabel(LivingLatexLineage value) => value switch
    {
        LivingLatexLineage.HumanMilk => "BodyFluid.LivingLatex.Lineage.HumanMilk".Translate(),
        LivingLatexLineage.Cum => "BodyFluid.LivingLatex.Lineage.Cum".Translate(),
        LivingLatexLineage.GirlCum => "BodyFluid.LivingLatex.Lineage.GirlCum".Translate(),
        _ => "BodyFluid.LivingLatex.Lineage.None".Translate(),
    };
}

public class CompProperties_LivingLatexSuit : CompProperties
{
    public LatexVisualMode visualMode = LatexVisualMode.None;
    public float dailyDecayRatio = 0.07f;
    public float hemostasisMinHpRatio = 0.30f;
    public int hemostasisHpCost = 6;
    public int hpRestoredPerFluidUnit = 80;
    public float autoMaintainHpRatio = 0.45f;

    public CompProperties_LivingLatexSuit()
    {
        compClass = typeof(Comp_LivingLatexSuit);
    }
}

/// <summary>
/// Living latex garment component: natural HP decay (1 HP floor while worn),
/// emergency hemostasis, 4-tier activity/lineage Hediff synchronization, and
/// field emergency smear repair (2× cost, durability only).
/// </summary>
public class Comp_LivingLatexSuit : ThingComp
{
    const float RareTicksPerDay = 240f;
    const float HemostasisBleedThreshold = 0.1f;
    const int HemostasisCooldownTicks = 2500;
    const int AutoMaintainCooldownTicks = 2500;

    public CompProperties_LivingLatexSuit SuitProps => (CompProperties_LivingLatexSuit)props;

    public LivingLatexLineage lineage;
    public float decayRemainder;
    public int lastHemostasisTick = -1;
    int lastAutoMaintainTick = -99999;

    public float HpRatio
        => parent?.def?.useHitPoints == true && parent.MaxHitPoints > 0
            ? Mathf.Clamp01((float)parent.HitPoints / parent.MaxHitPoints)
            : 1f;

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref lineage, "BodyFluid.LivingLatex.Lineage", LivingLatexLineage.None);
        Scribe_Values.Look(ref decayRemainder, "BodyFluid.LivingLatex.DecayRemainder", 0f);
        Scribe_Values.Look(ref lastHemostasisTick, "BodyFluid.LivingLatex.LastHemostasisTick", -1);
    }

    public override string TransformLabel(string label)
    {
        label = base.TransformLabel(label);
        if (lineage == LivingLatexLineage.None)
            return label;
        return "BodyFluid.LivingLatex.WithLineageLabel".Translate(label, Comp_LivingLatexFluid.LineageLabel(lineage));
    }

    public override string CompInspectStringExtra()
    {
        string lineageLine = "BodyFluid.LivingLatex.InspectLineage".Translate(Comp_LivingLatexFluid.LineageLabel(lineage));
        string activityLine = "BodyFluid.LivingLatex.InspectActivity".Translate(HpRatio.ToStringPercent(), TierLabel(HpRatio));
        return lineageLine + "\n" + activityLine;
    }

    public override void Notify_Equipped(Pawn pawn)
    {
        base.Notify_Equipped(pawn);
        if (pawn != null) SyncPawnLivingLatexHediffs(pawn);
    }

    public override void Notify_Unequipped(Pawn pawn)
    {
        if (pawn != null) SyncPawnLivingLatexHediffs(pawn);
        base.Notify_Unequipped(pawn);
    }

    public override void PostDestroy(DestroyMode mode, Map previousMap)
    {
        Pawn wearer = (parent as Apparel)?.Wearer;
        base.PostDestroy(mode, previousMap);
        if (wearer != null && !wearer.Destroyed)
            SyncPawnLivingLatexHediffs(wearer);
    }

    public override void PostPreApplyDamage(ref DamageInfo dinfo, out bool absorbed)
    {
        base.PostPreApplyDamage(ref dinfo, out absorbed);
        if (absorbed || parent?.def?.useHitPoints != true) return;
        if (parent is not Apparel ap) return;
        Pawn wearer = ap.Wearer;
        if (wearer == null || wearer.Dead || wearer.Destroyed) return;
        if (parent.HitPoints <= 1)
        {
            absorbed = true;
            return;
        }
        float maxAllowed = parent.HitPoints - 1;
        if (dinfo.Amount > maxAllowed)
            dinfo.SetAmount(maxAllowed);
    }

    public override void CompTickRare()
    {
        base.CompTickRare();
        if (parent is not Apparel ap) return;
        Pawn wearer = ap.Wearer;
        if (wearer == null || wearer.Dead || wearer.Destroyed) return;

        ApplyNaturalDecay(wearer);
        TryCooperativeWarmingAndSeed(wearer);
        TryEmergencyHemostasis(wearer);
        SyncPawnLivingLatexHediffs(wearer);
        if (HpRatio >= 0.80f)
            LatexAssimilationSystem.EnsureControllerFromActiveSuit(wearer);
        TryAutoMaintainInTube(wearer);
    }

    int coopWarmTickCount;

    void TryCooperativeWarmingAndSeed(Pawn wearer)
    {
        LatexResonanceStatus res = LatexDualResonanceHelper.GetResonanceStatus(wearer);
        if (!res.IsMutual || !res.InRange || res.Partner == null) return;

        if (res.SameBed && LatexAssimilationSystem.GetController(wearer) == null)
            LatexAssimilationSystem.GetOrCreateController(wearer, res.Partner, lineage);

        if (wearer.Drafted || res.Partner.Drafted) return;
        coopWarmTickCount++;
        if (coopWarmTickCount % 2 != 0) return;
        if (parent?.def?.useHitPoints == true && parent.HitPoints < parent.MaxHitPoints)
            parent.HitPoints = Math.Min(parent.MaxHitPoints, parent.HitPoints + 1);
    }

    void TryAutoMaintainInTube(Pawn wearer)
    {
        if (HpRatio >= SuitProps.autoMaintainHpRatio) return;
        if (wearer == null || !wearer.Spawned || !wearer.IsColonist) return;
        if (wearer.Drafted || wearer.Downed || wearer.InMentalState || !wearer.Awake()) return;
        if (wearer.CurJobDef == JobDefOf.LayDown
            || wearer.CurJobDef == JobDefOf.TendPatient
            || wearer.CurJobDef == JobDefOf.AttackMelee
            || wearer.CurJobDef == JobDefOf.AttackStatic
            || wearer.CurJobDef == BodyFluidDefOf.BodyFluid_EnterLivingLatexTube)
            return;
        if (wearer.mindState?.enemyTarget != null) return;
        if (BodyFluidDefOf.BodyFluid_EnterLivingLatexTube == null || Find.TickManager == null) return;

        int now = Find.TickManager.TicksGame;
        if (now - lastAutoMaintainTick < AutoMaintainCooldownTicks) return;

        Building_LivingLatexTube tube = Building_LivingLatexTube.FindBestTubeForPawn(wearer, requireMatchAndFluid: true);
        if (tube == null) return;

        lastAutoMaintainTick = now;
        Job job = JobMaker.MakeJob(BodyFluidDefOf.BodyFluid_EnterLivingLatexTube, tube);
        wearer.jobs?.TryTakeOrderedJob(job, JobTag.Misc);
    }

    void ApplyNaturalDecay(Pawn wearer)
    {
        if (parent?.def?.useHitPoints != true || parent.MaxHitPoints <= 0) return;
        if (parent.HitPoints <= 1)
        {
            decayRemainder = 0f;
            return;
        }

        float decayMult = LatexAssimilationSystem.GetSuitDecayMultiplier(wearer, parent);
        if (decayMult <= 0f)
            return;

        decayRemainder += parent.MaxHitPoints * (SuitProps.dailyDecayRatio / RareTicksPerDay) * decayMult;
        int loss = Mathf.FloorToInt(decayRemainder);
        if (loss <= 0) return;
        decayRemainder -= loss;
        parent.HitPoints = Math.Max(1, parent.HitPoints - loss);
    }

    void TryEmergencyHemostasis(Pawn wearer)
    {
        if (wearer?.health?.hediffSet == null || Find.TickManager == null) return;
        if (wearer.health.hediffSet.BleedRateTotal <= HemostasisBleedThreshold) return;
        if (parent.MaxHitPoints <= 0 || (float)parent.HitPoints / parent.MaxHitPoints <= SuitProps.hemostasisMinHpRatio) return;

        int now = Find.TickManager.TicksGame;
        if (lastHemostasisTick >= 0 && now - lastHemostasisTick < HemostasisCooldownTicks) return;

        Hediff_Injury best = null;
        float bestRate = 0f;
        List<Hediff> hediffs = wearer.health.hediffSet.hediffs;
        for (int i = 0; i < hediffs.Count; i++)
        {
            if (hediffs[i] is Hediff_Injury inj && inj.Bleeding && inj.TendableNow())
            {
                float rate = inj.BleedRate;
                if (rate > bestRate)
                {
                    bestRate = rate;
                    best = inj;
                }
            }
        }
        if (best == null) return;

        float tendQuality = lineage == LivingLatexLineage.HumanMilk ? 0.65f : 0.50f;
        best.Tended(tendQuality, tendQuality, 0);
        parent.HitPoints = Math.Max(1, parent.HitPoints - SuitProps.hemostasisHpCost);
        lastHemostasisTick = now;

        Messages.Message(
            "BodyFluid.LivingLatex.Hemostasis".Translate(wearer.LabelShort, parent.LabelCap, best.LabelCap),
            wearer,
            MessageTypeDefOf.SilentInput,
            historical: false);

        if (wearer.Spawned && wearer.Map != null)
        {
            MoteMaker.ThrowText(
                wearer.DrawPos,
                wearer.Map,
                "BodyFluid.LivingLatex.HemostasisMote".Translate(),
                Comp_LivingLatexFluid.LineageColor(lineage));
        }
    }

    public static void SyncPawnLivingLatexHediffs(Pawn pawn)
    {
        if (pawn?.health?.hediffSet == null || pawn.Destroyed) return;
        if (pawn.Dead || pawn.apparel?.WornApparel == null)
        {
            RemoveAllLivingLatexHediffs(pawn);
            return;
        }

        List<Apparel> worn = pawn.apparel.WornApparel;
        bool anySuit = false;
        float minHpRatio = 1f;
        LivingLatexLineage primaryLineage = LivingLatexLineage.None;
        int bestCoverage = -1;
        bool bestIsOnSkin = false;

        for (int i = 0; i < worn.Count; i++)
        {
            Apparel ap = worn[i];
            Comp_LivingLatexSuit suit = ap?.TryGetComp<Comp_LivingLatexSuit>();
            if (suit == null) continue;

            anySuit = true;
            float ratio = suit.HpRatio;
            if (ratio < minHpRatio)
                minHpRatio = ratio;

            if (suit.lineage != LivingLatexLineage.None && ratio >= 0.20f)
            {
                int coverage = ap.def?.apparel?.bodyPartGroups?.Count ?? 0;
                bool isOnSkin = ap.def?.apparel?.layers != null
                    && ap.def.apparel.layers.Contains(ApparelLayerDefOf.OnSkin);
                if (coverage > bestCoverage || (coverage == bestCoverage && isOnSkin && !bestIsOnSkin))
                {
                    bestCoverage = coverage;
                    bestIsOnSkin = isOnSkin;
                    primaryLineage = suit.lineage;
                }
            }
        }

        if (!anySuit)
        {
            RemoveAllLivingLatexHediffs(pawn);
            return;
        }

        HediffDef stateDef = BodyFluidDefOf.BodyFluid_LivingLatexState;
        if (stateDef != null)
        {
            Hediff state = pawn.health.hediffSet.GetFirstHediffOfDef(stateDef);
            if (state == null)
                state = pawn.health.AddHediff(stateDef);
            if (state != null)
                state.Severity = Mathf.Clamp(minHpRatio, 0.01f, 1.0f);
        }

        HediffDef targetLineageDef = minHpRatio >= 0.20f ? LineageHediffDef(primaryLineage) : null;
        SyncSingleLineageHediff(pawn, BodyFluidDefOf.BodyFluid_LivingLatexLineage_HumanMilk, targetLineageDef);
        SyncSingleLineageHediff(pawn, BodyFluidDefOf.BodyFluid_LivingLatexLineage_Cum, targetLineageDef);
        SyncSingleLineageHediff(pawn, BodyFluidDefOf.BodyFluid_LivingLatexLineage_GirlCum, targetLineageDef);
    }

    static void SyncSingleLineageHediff(Pawn pawn, HediffDef def, HediffDef target)
    {
        if (def == null) return;
        Hediff existing = pawn.health.hediffSet.GetFirstHediffOfDef(def);
        if (def == target)
        {
            if (existing == null)
                pawn.health.AddHediff(def);
        }
        else if (existing != null)
        {
            pawn.health.RemoveHediff(existing);
        }
    }

    static void RemoveAllLivingLatexHediffs(Pawn pawn)
    {
        if (pawn?.health?.hediffSet == null) return;
        RemoveHediffIfPresent(pawn, BodyFluidDefOf.BodyFluid_LivingLatexState);
        RemoveHediffIfPresent(pawn, BodyFluidDefOf.BodyFluid_LivingLatexLineage_HumanMilk);
        RemoveHediffIfPresent(pawn, BodyFluidDefOf.BodyFluid_LivingLatexLineage_Cum);
        RemoveHediffIfPresent(pawn, BodyFluidDefOf.BodyFluid_LivingLatexLineage_GirlCum);
    }

    static void RemoveHediffIfPresent(Pawn pawn, HediffDef def)
    {
        if (def == null) return;
        Hediff h = pawn.health.hediffSet.GetFirstHediffOfDef(def);
        if (h != null)
            pawn.health.RemoveHediff(h);
    }

    public static HediffDef LineageHediffDef(LivingLatexLineage value) => value switch
    {
        LivingLatexLineage.HumanMilk => BodyFluidDefOf.BodyFluid_LivingLatexLineage_HumanMilk,
        LivingLatexLineage.Cum => BodyFluidDefOf.BodyFluid_LivingLatexLineage_Cum,
        LivingLatexLineage.GirlCum => BodyFluidDefOf.BodyFluid_LivingLatexLineage_GirlCum,
        _ => null,
    };

    public static int RepairCostFor(int missingHp, int hpPerUnit = 80)
        => missingHp <= 0 ? 0 : Mathf.CeilToInt(missingHp / (float)Math.Max(1, hpPerUnit));

    public static bool ProducerMatches(Thing fluidStack, Thing suit)
    {
        if (fluidStack == null || suit == null) return false;
        Pawn fluidProducer = fluidStack.TryGetComp<Comp_ShowProducer>()?.producer;
        Pawn suitProducer = suit.TryGetComp<Comp_ShowProducer>()?.producer;
        return fluidProducer == suitProducer;
    }

    public static bool TryFieldRepair(Pawn actor, Thing fluidStack, Apparel targetSuit)
    {
        if (fluidStack == null || fluidStack.Destroyed || fluidStack.stackCount <= 0) return false;
        if (fluidStack.TryGetComp<Comp_LivingLatexFluid>() == null) return false;
        if (targetSuit == null || targetSuit.Destroyed || targetSuit.def?.useHitPoints != true) return false;
        Comp_LivingLatexSuit suitComp = targetSuit.TryGetComp<Comp_LivingLatexSuit>();
        if (suitComp == null) return false;

        int missingHp = targetSuit.MaxHitPoints - targetSuit.HitPoints;
        if (missingHp <= 0) return false;
        if (!ProducerMatches(fluidStack, targetSuit)) return false;

        int hpPerUnit = Math.Max(1, suitComp.SuitProps.hpRestoredPerFluidUnit);
        int needed = RepairCostFor(missingHp, hpPerUnit);
        int used = Math.Min(needed, fluidStack.stackCount);
        if (used <= 0) return false;
        int repaired = used >= needed ? missingHp : Math.Min(missingHp, used * hpPerUnit);
        if (repaired <= 0) return false;

        if (used < fluidStack.stackCount)
        {
            fluidStack.SplitOff(used).Destroy(DestroyMode.Vanish);
        }
        else
        {
            fluidStack.holdingOwner?.Remove(fluidStack);
            fluidStack.Destroy(DestroyMode.Vanish);
        }

        targetSuit.HitPoints = Math.Min(targetSuit.MaxHitPoints, targetSuit.HitPoints + repaired);
        if (targetSuit.HitPoints >= targetSuit.MaxHitPoints)
            suitComp.decayRemainder = 0f;

        if (targetSuit.Wearer != null)
            SyncPawnLivingLatexHediffs(targetSuit.Wearer);

        Messages.Message(
            "BodyFluid.LivingLatex.FieldRepaired".Translate(
                targetSuit.LabelCap,
                used,
                repaired,
                targetSuit.HitPoints,
                targetSuit.MaxHitPoints),
            actor ?? (Thing)targetSuit,
            MessageTypeDefOf.SilentInput,
            historical: false);
        return true;
    }

    public static Thing FindMatchingFluidOnPawn(Pawn pawn, Apparel targetSuit)
    {
        if (pawn == null || targetSuit == null) return null;
        ThingDef fluidDef = BodyFluidDefOf.BodyFluid_LivingLatex;
        if (fluidDef == null) return null;

        Thing carried = pawn.carryTracker?.CarriedThing;
        if (IsUsableFluidForSuit(carried, fluidDef, targetSuit))
            return carried;

        ThingOwner inv = pawn.inventory?.innerContainer;
        if (inv != null)
        {
            for (int i = 0; i < inv.Count; i++)
            {
                if (IsUsableFluidForSuit(inv[i], fluidDef, targetSuit))
                    return inv[i];
            }
        }
        return null;
    }

    static bool IsUsableFluidForSuit(Thing thing, ThingDef fluidDef, Apparel targetSuit)
        => thing != null
            && !thing.Destroyed
            && thing.stackCount > 0
            && thing.def == fluidDef
            && thing.TryGetComp<Comp_LivingLatexFluid>() != null
            && ProducerMatches(thing, targetSuit);

    static string TierLabel(float ratio)
    {
        if (ratio < 0.20f) return "BodyFluid.LivingLatex.Tier.Depleted".Translate();
        if (ratio < 0.50f) return "BodyFluid.LivingLatex.Tier.Decaying".Translate();
        if (ratio < 0.80f) return "BodyFluid.LivingLatex.Tier.Stable".Translate();
        return "BodyFluid.LivingLatex.Tier.Brimming".Translate();
    }

    public override IEnumerable<Gizmo> CompGetWornGizmosExtra()
    {
        foreach (Gizmo g in base.CompGetWornGizmosExtra())
            yield return g;

        if (parent is not Apparel ap) yield break;
        Pawn wearer = ap.Wearer;
        if (wearer == null || !wearer.IsColonistPlayerControlled) yield break;
        if (ap.def?.useHitPoints != true || ap.HitPoints >= ap.MaxHitPoints) yield break;

        Thing fluid = FindMatchingFluidOnPawn(wearer, ap);
        if (fluid == null) yield break;

        int missingHp = ap.MaxHitPoints - ap.HitPoints;
        int needed = RepairCostFor(missingHp);
        int planned = Math.Min(needed, fluid.stackCount);

        yield return new Command_Action
        {
            defaultLabel = "BodyFluid.LivingLatex.FieldRepairGizmo".Translate(planned),
            defaultDesc = "BodyFluid.LivingLatex.FieldRepairGizmoDesc".Translate(ap.LabelCap, needed, fluid.stackCount),
            icon = BodyFluidDefOf.BodyFluid_LivingLatex?.uiIcon ?? BaseContent.BadTex,
            action = () =>
            {
                Thing currentFluid = FindMatchingFluidOnPawn(wearer, ap);
                if (currentFluid == null || ap.HitPoints >= ap.MaxHitPoints) return;
                TryFieldRepair(wearer, currentFluid, ap);
            }
        };
    }
}
