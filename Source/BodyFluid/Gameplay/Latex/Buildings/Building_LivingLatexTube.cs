using System;
using System.Collections.Generic;
using Cumpilation.Bukkake;
using BodyFluid.Core;
using BodyFluid.UI;
using RimWorld;
using UnityEngine;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Latex;

public enum TubeMode : byte
{
    Maintenance = 0,
    Stasis = 1,
}

public class DefModExtension_LivingLatexTube : DefModExtension
{
    public float maxCapacity = 34.0f;
    public float hpPerFluidUnit = 160f;
    public float maxHpRepairedPerPulse = 4f;
    public float humanMilkHealPerPulse = 0.002f;
    public float humanMilkAssimilatedHealPerPulse = 0.004f;
    public float humanMilkScarHealPerPulse = 0.001f;
    public float spillFilthThreshold = 2.0f;
}

/// <summary>
/// Dedicated living latex immersion pod holding a single (producer, lineage) bath of BodyFluid_LivingLatex.
/// Supports Maintenance (auto-eject when complete) and Stasis (suspended display with 0.05x hunger and paused mood),
/// strict producer matching with rejection feedback, real-time segmented durability repair (160 HP / 1.0 essence, 2x field efficiency),
/// and clean static hooks for Phase 4 organ assimilation Hediffs.
/// </summary>
[StaticConstructorOnStartup]
public class Building_LivingLatexTube : Building_LatexOccupantPod, IProducerFluidTank
{
    const int SettlementPulseTicks = 60;
    const float DaysPerPulse = SettlementPulseTicks / 60000f;
    const float FullCycleDays = 0.15f;
    const float BukkakeMinSoakDays = FullCycleDays * 0.10f;
    const float MaintenanceTricklePerPulse = 0.001f;
    const float StasisTricklePerPulse = 0.0005f;
    const float HumanMilkFreshHealEssencePerHp = 0.25f;
    const float HumanMilkScarHealEssencePerHp = 1.50f;
    const int RejectionCooldownTicks = 1200;

    DefModExtension_LivingLatexTube TubeExt => def.GetModExtension<DefModExtension_LivingLatexTube>();
    public float MaxCapacity => TubeExt?.maxCapacity ?? 34.0f;
    public float HpPerFluidUnit => TubeExt?.hpPerFluidUnit ?? 160f;
    float MaxHpRepairedPerPulse => TubeExt?.maxHpRepairedPerPulse ?? 4f;
    float HumanMilkHealPerPulse => TubeExt?.humanMilkHealPerPulse ?? 0.002f;
    float HumanMilkAssimilatedHealPerPulse => TubeExt?.humanMilkAssimilatedHealPerPulse ?? 0.004f;
    float HumanMilkScarHealPerPulse => TubeExt?.humanMilkScarHealPerPulse ?? 0.001f;
    float SpillFilthThreshold => TubeExt?.spillFilthThreshold ?? 2.0f;

    static readonly Vector2 PodDrawSize = new(3.4f, 3.4f);

    static readonly Texture2D TexEmpty = ContentFinder<Texture2D>.Get("Things/Building/LivingLatexTube/SpermTube_Empty", false);
    static readonly Texture2D TexRear = ContentFinder<Texture2D>.Get("Things/Building/LivingLatexTube/SpermTube_Rear", false);
    static readonly Texture2D TexFrontGlass = ContentFinder<Texture2D>.Get("Things/Building/LivingLatexTube/SpermTube_FrontGlass", false);
    static readonly Texture2D TexFluid25 = ContentFinder<Texture2D>.Get("Things/Building/LivingLatexTube/SpermTube_Fluid_25", false);
    static readonly Texture2D TexFluid50 = ContentFinder<Texture2D>.Get("Things/Building/LivingLatexTube/SpermTube_Fluid_50", false);
    static readonly Texture2D TexFluid75 = ContentFinder<Texture2D>.Get("Things/Building/LivingLatexTube/SpermTube_Fluid_75", false);
    static readonly Texture2D TexFluidFull = ContentFinder<Texture2D>.Get("Things/Building/LivingLatexTube/SpermTube_Fluid_Full", false);
    static readonly Texture2D IconPodEject = ContentFinder<Texture2D>.Get("UI/Commands/PodEject", false);

    /// <summary>Assimilation 2.5 hook: (occupant, storedProducer, storedLineage, dtDays, consumeFluid).</summary>
    public static Action<Pawn, Pawn, LivingLatexLineage, float, Func<float, bool>> OnAssimilationTick;
    /// <summary>Assimilation 2.5 hook: (occupant, storedProducer, storedLineage, dtDays, consumeFluid).</summary>
    public static Action<Pawn, Pawn, LivingLatexLineage, float, Func<float, bool>> OnRegrowthTick;
    /// <summary>Assimilation 2.0 hook: returns true when occupant has an eligible missing part and tube has enough fluid to complete regrowth.</summary>
    public static Func<Pawn, float, bool> HasPendingRegrowth;
    /// <summary>Phase 4 hook: returns true when occupant is fully assimilated (enables faster/scar healing and Maintenance completion).</summary>
    public static Func<Pawn, bool> IsFullyAssimilated;
    /// <summary>Phase 4 hook: returns occupant's current assimilation producer for strict mismatch rejection.</summary>
    public static Func<Pawn, Pawn> GetAssimilationProducer;

    public float storedAmount;
    public Pawn storedProducer;
    public PawnKindDef storedProducerKind;
    public LivingLatexLineage storedLineage;
    public Pawn targetProducer;
    public bool allowAutoRefuel = true;
    public bool AllowAutoRefuel { get => allowAutoRefuel; set => allowAutoRefuel = value; }
    public TubeMode tubeMode = TubeMode.Maintenance;

    float cycleSoakDays;
    LivingLatexLineage lastSoakLineage;
    Pawn lastSoakProducer;
    float stasisMoodSnapshot = -1f;
    int lastRejectionTick = -99999;

    public float FillRatio => Mathf.Clamp01(storedAmount / MaxCapacity);
    public float SpaceRemaining => Mathf.Max(0f, MaxCapacity - storedAmount);
    public int SpaceRemainingInt
    {
        get
        {
            float perUnit = storedAmount > 0.01f
                ? Comp_LivingLatexFluid.EssencePerUnit(storedLineage)
                : 0.85f;
            return Math.Max(0, Mathf.FloorToInt((MaxCapacity - storedAmount + 0.001f) / perUnit));
        }
    }

    public int SpaceRemainingFor(Thing thing)
    {
        Comp_LivingLatexFluid fluid = thing?.TryGetComp<Comp_LivingLatexFluid>();
        if (fluid == null) return 0;
        float perUnit = Comp_LivingLatexFluid.EssencePerUnit(fluid.lineage);
        return Math.Max(0, Mathf.FloorToInt((MaxCapacity - storedAmount + 0.001f) / perUnit));
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref storedAmount, "storedAmount", 0f);
        ProducerFluidTankUi.ExposeProducer(ref storedProducer, ref storedProducerKind, "storedProducer", "storedProducerKind");
        Scribe_Values.Look(ref storedLineage, "storedLineage", LivingLatexLineage.None);
        Scribe_References.Look(ref targetProducer, "targetProducer", saveDestroyedThings: true);
        ProducerFluidTankUi.ExposeAutoRefuel(ref allowAutoRefuel);
        Scribe_Values.Look(ref tubeMode, "tubeMode", TubeMode.Maintenance);
        Scribe_Values.Look(ref cycleSoakDays, "cycleSoakDays", 0f);
        Scribe_Values.Look(ref lastSoakLineage, "lastSoakLineage", LivingLatexLineage.None);
        Scribe_References.Look(ref lastSoakProducer, "lastSoakProducer", saveDestroyedThings: true);
        Scribe_Values.Look(ref stasisMoodSnapshot, "stasisMoodSnapshot", -1f);
        Scribe_Values.Look(ref lastRejectionTick, "lastRejectionTick", -99999);
    }

    public bool AcceptsFluidThing(Thing thing)
    {
        if (thing == null || thing.Destroyed || thing.stackCount <= 0) return false;
        if (BodyFluidDefOf.BodyFluid_LivingLatex == null || thing.def != BodyFluidDefOf.BodyFluid_LivingLatex) return false;
        Comp_LivingLatexFluid fluid = thing.TryGetComp<Comp_LivingLatexFluid>();
        if (fluid == null) return false;
        if (SpaceRemainingFor(thing) <= 0) return false;

        Pawn producer = thing.TryGetComp<Comp_ShowProducer>()?.producer;
        if (producer == null)
            return false;
        if (storedAmount > 0.01f)
            return producer == storedProducer && fluid.lineage == storedLineage;
        if (targetProducer != null && producer != targetProducer)
            return false;
        return true;
    }

    public int AddFluidFromThing(Thing thing)
    {
        if (!AcceptsFluidThing(thing)) return 0;
        Comp_LivingLatexFluid fluid = thing.TryGetComp<Comp_LivingLatexFluid>();
        Comp_ShowProducer show = thing.TryGetComp<Comp_ShowProducer>();
        int take = Math.Min(thing.stackCount, SpaceRemainingFor(thing));
        if (take <= 0) return 0;

        float essenceAdded = take * Comp_LivingLatexFluid.EssencePerUnit(fluid.lineage);
        if (storedAmount <= 0.01f)
        {
            storedProducer = show?.producer;
            storedProducerKind = show?.producerKind ?? storedProducer?.kindDef;
            storedLineage = fluid.lineage;
        }

        storedAmount = Mathf.Min(MaxCapacity, storedAmount + essenceAdded);
        LatexCommonUtil.ConsumeThingStack(thing, take);
        return take;
    }

    public bool MatchesPawnSuits(Pawn pawn, out Pawn mismatchedSuitProducer)
    {
        mismatchedSuitProducer = null;
        if (pawn == null) return false;
        if (storedAmount <= 0.01f || storedProducer == null) return true;

        if (LatexCommonUtil.TryFindMismatchedActiveSuitProducer(pawn, storedProducer, out mismatchedSuitProducer))
            return false;

        Pawn assimProd = GetAssimilationProducer?.Invoke(pawn);
        if (assimProd != null && assimProd != storedProducer)
        {
            mismatchedSuitProducer = assimProd;
            return false;
        }
        return true;
    }

    protected override void OnPawnAccepted(Pawn pawn)
    {
        cycleSoakDays = 0f;
        lastSoakLineage = LivingLatexLineage.None;
        lastSoakProducer = null;
        lastRejectionTick = -99999;

        if (tubeMode == TubeMode.Stasis)
            ApplyStasisHediff(pawn);
        else
            RemoveStasisHediff(pawn);

        if (pawn.IsLactating()
            && pawn.HasRealBreastLeafParts()
            && (pawn.IsNippleSideMissing(true) || pawn.IsNippleSideMissing(false)))
        {
            Messages.Message(
                "BodyFluid.LivingLatexTube.NipplePriorityHint".Translate(pawn.LabelShort),
                this,
                MessageTypeDefOf.NeutralEvent,
                false);
        }
    }

    public void EjectContents(bool interrupted = false)
    {
        Pawn occ = Occupant;
        LivingLatexLineage soakLineage = lastSoakLineage;
        Pawn soakProducer = lastSoakProducer;
        float soakDays = cycleSoakDays;

        if (occ != null)
        {
            RemoveStasisHediff(occ);
            ApplyResidueHediff(occ);
        }

        cycleSoakDays = 0f;
        lastSoakLineage = LivingLatexLineage.None;
        lastSoakProducer = null;
        stasisMoodSnapshot = -1f;

        DropInnerContents();

        if (occ != null && soakLineage is LivingLatexLineage.Cum or LivingLatexLineage.GirlCum && soakDays >= BukkakeMinSoakDays)
        {
            TryApplyPostSoakBukkake(occ, soakLineage, soakProducer);
        }

        if (interrupted && occ != null && occ.Spawned && occ.Faction == Faction.OfPlayer)
        {
            Messages.Message("BodyFluid.LivingLatexTube.EjectedEarly".Translate(occ.LabelShort, LabelCap), occ, MessageTypeDefOf.SilentInput, false);
        }
    }

    public void DrainAndReclaim()
    {
        float perUnit = Comp_LivingLatexFluid.EssencePerUnit(storedLineage);
        int units = Mathf.FloorToInt((storedAmount + 0.001f) / perUnit);
        if (units > 0 && Map != null && BodyFluidDefOf.BodyFluid_LivingLatex != null)
        {
            LatexCommonUtil.SpawnStampedStacks(BodyFluidDefOf.BodyFluid_LivingLatex, units, Position, Map, storedProducer, storedProducerKind, storedLineage);
        }
        ResetFluidPool();
    }

    void ResetFluidPool()
    {
        storedAmount = 0f;
        storedProducer = null;
        storedProducerKind = null;
        storedLineage = LivingLatexLineage.None;
    }

    bool TryConsumeFluid(float amount)
    {
        if (amount <= 0f) return true;
        if (storedAmount < amount - 0.0001f) return false;
        storedAmount = Mathf.Max(0f, storedAmount - amount);
        if (storedAmount <= 0.01f)
            ResetFluidPool();
        return true;
    }

    protected override void Tick()
    {
        base.Tick();
        Pawn occ = Occupant;
        if (occ == null) return;

        if (!IsPowered)
        {
            if (Spawned)
                Messages.Message("BodyFluid.LivingLatexTube.PowerLossEject".Translate(occ.LabelShort, LabelCap), this, MessageTypeDefOf.NegativeEvent, false);
            EjectContents(interrupted: false);
            return;
        }

        if (occ.Dead || occ.Destroyed)
        {
            EjectContents(interrupted: false);
            return;
        }

        innerContainer.DoTick();

        if (tubeMode == TubeMode.Stasis)
        {
            MaintainStasisMood(occ);
            EnsureStasisHediff(occ);
        }

        if (Find.TickManager != null && (Find.TickManager.TicksGame + thingIDNumber) % SettlementPulseTicks == 0)
        {
            RunSettlementPulse(occ);
        }
    }

    void RunSettlementPulse(Pawn occ)
    {
        if (storedAmount <= 0.001f)
        {
            if (tubeMode == TubeMode.Maintenance)
                EjectContents(interrupted: false);
            return;
        }

        if (!MatchesPawnSuits(occ, out Pawn badProd))
        {
            HandleRejection(occ, badProd);
            return;
        }

        LivingLatexLineage activeLineage = storedLineage;
        Pawn activeProducer = storedProducer;
        bool anyRepaired = RepairMatchingSuits(occ, out bool allMatchingSuitsFull);

        lastSoakLineage = activeLineage;
        lastSoakProducer = activeProducer;
        cycleSoakDays += DaysPerPulse;

        float beforeAssimFluid = storedAmount;
        OnAssimilationTick?.Invoke(occ, activeProducer, activeLineage, DaysPerPulse, TryConsumeFluid);
        OnRegrowthTick?.Invoke(occ, activeProducer, activeLineage, DaysPerPulse, TryConsumeFluid);
        bool absorbedAny = storedAmount < beforeAssimFluid - 0.00001f;

        var assimCtrl = LatexAssimilationSystem.GetController(occ);
        bool stoppedAtCap = assimCtrl != null
            && assimCtrl.stopAtCurrentLayer
            && assimCtrl.stopLayerCap > 0
            && assimCtrl.cachedActiveLayer > assimCtrl.stopLayerCap;

        if (!anyRepaired && !absorbedAny && storedAmount > 0f)
        {
            if (tubeMode == TubeMode.Stasis)
                storedAmount = Mathf.Max(0f, storedAmount - StasisTricklePerPulse);
            else if (storedAmount < 0.03f && !(IsFullyAssimilated?.Invoke(occ) ?? true) && !stoppedAtCap)
                storedAmount = 0f;
            else if (!allMatchingSuitsFull)
                storedAmount = Mathf.Max(0f, storedAmount - MaintenanceTricklePerPulse);
        }

        if (activeLineage == LivingLatexLineage.HumanMilk && storedAmount > 0.0001f)
        {
            ApplyHumanMilkHealing(occ);
        }

        if (storedAmount <= 0.01f)
            ResetFluidPool();

        if (tubeMode == TubeMode.Maintenance)
        {
            bool assimilationDone = OnAssimilationTick == null
                || (IsFullyAssimilated?.Invoke(occ) ?? true)
                || stoppedAtCap;
            bool regrowthDone = HasPendingRegrowth == null || !HasPendingRegrowth(occ, storedAmount);
            bool noFluid = storedAmount <= 0.01f;
            if ((allMatchingSuitsFull && assimilationDone && regrowthDone) || noFluid)
            {
                EjectContents(interrupted: false);
            }
        }
    }

    void HandleRejection(Pawn occ, Pawn suitProducer)
    {
        int now = Find.TickManager?.TicksGame ?? 0;
        if (now - lastRejectionTick >= RejectionCooldownTicks)
        {
            lastRejectionTick = now;
            if (BodyFluidDefOf.BodyFluid_LivingLatexRejectionThought != null)
                occ.needs?.mood?.thoughts?.memories?.TryGainMemory(BodyFluidDefOf.BodyFluid_LivingLatexRejectionThought);
            if (BodyFluidDefOf.BodyFluid_LivingLatexRejection != null && occ.health != null)
            {
                Hediff rej = occ.health.hediffSet.GetFirstHediffOfDef(BodyFluidDefOf.BodyFluid_LivingLatexRejection)
                    ?? occ.health.AddHediff(BodyFluidDefOf.BodyFluid_LivingLatexRejection);
                if (rej != null) rej.Severity = 1.0f;
            }
            Messages.Message(
                "BodyFluid.LivingLatexTube.Rejection".Translate(
                    occ.LabelShort,
                    suitProducer?.LabelShort ?? "?",
                    storedProducer?.LabelShort ?? "?"),
                this,
                MessageTypeDefOf.NegativeEvent,
                false);
        }

        if (tubeMode == TubeMode.Maintenance)
            EjectContents(interrupted: true);
    }

    bool RepairMatchingSuits(Pawn occ, out bool allMatchingFull)
    {
        allMatchingFull = true;
        List<Apparel> worn = occ.apparel?.WornApparel;
        if (worn == null) return false;

        float hpBudget = Mathf.Min(MaxHpRepairedPerPulse, storedAmount * HpPerFluidUnit);
        bool anyRepaired = false;

        Apparel mostDamaged = null;
        float lowestRatio = 1f;
        for (int i = 0; i < worn.Count; i++)
        {
            Apparel ap = worn[i];
            if (ap?.def?.useHitPoints != true) continue;
            Comp_LivingLatexSuit suit = ap.TryGetComp<Comp_LivingLatexSuit>();
            if (suit == null) continue;
            Pawn suitProd = ap.TryGetComp<Comp_ShowProducer>()?.producer;
            if (suitProd != null && storedProducer != null && suitProd != storedProducer) continue;

            if (ap.HitPoints < ap.MaxHitPoints)
            {
                allMatchingFull = false;
                float ratio = (float)ap.HitPoints / Math.Max(1, ap.MaxHitPoints);
                if (mostDamaged == null || ratio < lowestRatio)
                {
                    mostDamaged = ap;
                    lowestRatio = ratio;
                }
            }
        }

        if (mostDamaged != null && hpBudget >= 1f)
        {
            int missing = mostDamaged.MaxHitPoints - mostDamaged.HitPoints;
            int repairHp = Math.Min(missing, Mathf.FloorToInt(hpBudget));
            if (repairHp > 0)
            {
                float fluidCost = repairHp / HpPerFluidUnit;
                storedAmount = Mathf.Max(0f, storedAmount - fluidCost);
                mostDamaged.HitPoints = Math.Min(mostDamaged.MaxHitPoints, mostDamaged.HitPoints + repairHp);
                Comp_LivingLatexSuit suitComp = mostDamaged.TryGetComp<Comp_LivingLatexSuit>();
                if (mostDamaged.HitPoints >= mostDamaged.MaxHitPoints && suitComp != null)
                    suitComp.decayRemainder = 0f;
                anyRepaired = true;
                Comp_LivingLatexSuit.SyncPawnLivingLatexHediffs(occ);

                if (mostDamaged.HitPoints >= mostDamaged.MaxHitPoints)
                {
                    allMatchingFull = true;
                    for (int i = 0; i < worn.Count; i++)
                    {
                        Apparel ap = worn[i];
                        if (ap?.def?.useHitPoints != true || ap.TryGetComp<Comp_LivingLatexSuit>() == null) continue;
                        Pawn suitProd = ap.TryGetComp<Comp_ShowProducer>()?.producer;
                        if (suitProd != null && storedProducer != null && suitProd != storedProducer) continue;
                        if (ap.HitPoints < ap.MaxHitPoints) { allMatchingFull = false; break; }
                    }
                }
            }
        }
        return anyRepaired;
    }

    void ApplyHumanMilkHealing(Pawn occ)
    {
        if (storedAmount <= 0.0001f) return;
        List<Hediff> hediffs = occ?.health?.hediffSet?.hediffs;
        if (hediffs == null) return;
        bool assimilated = IsFullyAssimilated?.Invoke(occ) ?? false;
        float healAmt = assimilated ? HumanMilkAssimilatedHealPerPulse : HumanMilkHealPerPulse;

        Hediff_Injury bestFresh = null;
        Hediff_Injury bestScar = null;
        for (int i = 0; i < hediffs.Count; i++)
        {
            if (hediffs[i] is not Hediff_Injury inj || inj.Severity <= 0f) continue;
            if (inj.IsPermanent())
            {
                if (assimilated && (bestScar == null || inj.Severity > bestScar.Severity))
                    bestScar = inj;
            }
            else if (bestFresh == null || inj.Severity > bestFresh.Severity)
            {
                bestFresh = inj;
            }
        }

        if (bestFresh != null)
        {
            float targetHeal = Mathf.Min(healAmt, bestFresh.Severity);
            float maxAffordableHeal = storedAmount / HumanMilkFreshHealEssencePerHp;
            float actualHeal = Mathf.Min(targetHeal, maxAffordableHeal);
            if (actualHeal > 0.00001f && TryConsumeFluid(actualHeal * HumanMilkFreshHealEssencePerHp))
                bestFresh.Heal(actualHeal);
        }
        else if (bestScar != null)
        {
            float targetHeal = Mathf.Min(HumanMilkScarHealPerPulse, bestScar.Severity);
            float maxAffordableHeal = storedAmount / HumanMilkScarHealEssencePerHp;
            float actualHeal = Mathf.Min(targetHeal, maxAffordableHeal);
            if (actualHeal > 0.00001f && TryConsumeFluid(actualHeal * HumanMilkScarHealEssencePerHp))
                bestScar.Heal(actualHeal);
        }
    }

    void ApplyStasisHediff(Pawn pawn)
    {
        LatexCommonUtil.SetHediff(pawn, BodyFluidDefOf.BodyFluid_TubeStasis, true);
        if (pawn?.needs?.mood != null)
            stasisMoodSnapshot = pawn.needs.mood.CurLevel;
    }

    void EnsureStasisHediff(Pawn pawn)
        => LatexCommonUtil.SetHediff(pawn, BodyFluidDefOf.BodyFluid_TubeStasis, true);

    void MaintainStasisMood(Pawn pawn)
    {
        Need_Mood mood = pawn?.needs?.mood;
        if (mood == null) return;
        if (stasisMoodSnapshot < 0f)
            stasisMoodSnapshot = mood.CurLevel;
        else
            mood.CurLevel = stasisMoodSnapshot;
    }

    static void RemoveStasisHediff(Pawn pawn)
        => LatexCommonUtil.SetHediff(pawn, BodyFluidDefOf.BodyFluid_TubeStasis, false);

    static void ApplyResidueHediff(Pawn pawn)
    {
        if (pawn?.health == null || BodyFluidDefOf.BodyFluid_SlipperyLatexResidue == null) return;
        Hediff h = pawn.health.hediffSet.GetFirstHediffOfDef(BodyFluidDefOf.BodyFluid_SlipperyLatexResidue)
            ?? pawn.health.AddHediff(BodyFluidDefOf.BodyFluid_SlipperyLatexResidue);
        if (h != null)
            h.Severity = 1.0f;
    }

    static void TryApplyPostSoakBukkake(Pawn pawn, LivingLatexLineage lineage, Pawn giver)
    {
        try
        {
            if (!Cumpilation.Settings.EnableBukkake) return;
            if (!BukkakeUtility.CanBeCovered(pawn)) return;
            string splashDefName = lineage == LivingLatexLineage.GirlCum
                ? "Cumpilation_Hediff_SquirtFluids"
                : "Cumpilation_Hediff_Cum";
            HediffDef splashDef = DefDatabase<HediffDef>.GetNamedSilentFail(splashDefName);
            if (splashDef == null) return;

            List<BodyPartRecord> available = new();
            foreach (BodyPartRecord bpr in BukkakeUtility.GetAvailableBodyParts(pawn))
            {
                if (bpr != null) available.Add(bpr);
            }
            if (available.Count == 0) return;

            int count = Math.Min(3, available.Count);
            available.Shuffle();
            for (int i = 0; i < count; i++)
            {
                BukkakeUtility.CumOn(pawn, splashDef, available[i], 0.30f, giver);
            }
            BukkakeUtility.AddAndCalculateControllers(splashDef, pawn);
        }
        catch (Exception ex)
        {
            Log.Warning($"[BodyFluid] Post-soak bukkake skipped: {ex.Message}");
        }
    }

    public override void Destroy(DestroyMode mode = DestroyMode.Vanish)
    {
        Map map = Map;
        IntVec3 pos = Position;
        float savedAmount = storedAmount;
        LivingLatexLineage savedLineage = storedLineage;
        Pawn savedProducer = storedProducer;
        PawnKindDef savedKind = storedProducerKind;

        if (HasOccupant)
            EjectContents(interrupted: true);

        if (map != null && savedAmount >= SpillFilthThreshold)
        {
            ThingDef filth = LineageFilthDef(savedLineage);
            if (filth != null)
                FilthMaker.TryMakeFilth(pos, map, filth, 1);
        }

        if (mode == DestroyMode.Deconstruct && map != null && savedAmount >= 0.1f)
        {
            float perUnit = Comp_LivingLatexFluid.EssencePerUnit(savedLineage);
            int refund = Mathf.RoundToInt((savedAmount * 0.5f) / perUnit);
            if (refund > 0)
                LatexCommonUtil.SpawnStampedStacks(BodyFluidDefOf.BodyFluid_LivingLatex, refund, pos, map, savedProducer, savedKind, savedLineage);
        }

        ResetFluidPool();
        base.Destroy(mode);
    }

    static ThingDef LineageFilthDef(LivingLatexLineage lineage)
    {
        return lineage switch
        {
            LivingLatexLineage.HumanMilk => BodyFluidDefOf.BodyFluid_HumanMilkFilth
                ?? ThingDefOf.Filth_Vomit,
            LivingLatexLineage.GirlCum => DefDatabase<ThingDef>.GetNamedSilentFail("FilthGirlCum")
                ?? DefDatabase<ThingDef>.GetNamedSilentFail("Filth_GirlCum")
                ?? BodyFluidDefOf.BodyFluid_HumanMilkFilth
                ?? ThingDefOf.Filth_Vomit,
            _ => DefDatabase<ThingDef>.GetNamedSilentFail("FilthCum")
                ?? DefDatabase<ThingDef>.GetNamedSilentFail("Filth_Cum")
                ?? ThingDefOf.Filth_Vomit,
        };
    }

    protected override void DrawAt(Vector3 drawLoc, bool flip = false)
    {
        float baseY = AltitudeLayer.Building.AltitudeFor();
        Pawn occ = Occupant;

        if (occ == null && storedAmount <= 0.01f)
        {
            DrawLayer(TexEmpty, drawLoc, baseY, Color.white);
            Comps_PostDraw();
            return;
        }

        DrawLayer(TexRear, drawLoc, baseY, Color.white);

        if (occ != null)
        {
            Vector3 pawnPos = drawLoc;
            pawnPos.y = baseY + 0.04f;
            occ.Drawer.renderer.RenderPawnAt(pawnPos, Rot4.South, neverAimWeapon: true);

            if (storedAmount > 0.01f)
            {
                var ctrl = LatexAssimilationSystem.GetController(occ);
                if (ctrl != null && ctrl.regrowthProgress > 0.001f)
                {
                    float pulse = 0.22f + 0.16f * Mathf.Sin(Time.realtimeSinceStartup * 3.2f);
                    Color rgCol = new(0.45f, 0.96f, 0.78f, pulse);
                    BodyFluidMapVisualHelper.DrawBillboardPublic(
                        BaseContent.WhiteTex,
                        drawLoc + new Vector3(0f, 0f, 0.06f),
                        new Vector2(1.4f, 1.4f),
                        0f,
                        rgCol,
                        baseY + 0.16f);
                }
            }
        }

        if (storedAmount > 0.01f)
        {
            Texture2D fluidTex = FluidTextureFor(FillRatio);
            Color tint = Comp_LivingLatexFluid.LineageColor(storedLineage);
            tint.a = occ != null ? 0.90f : 1.0f;
            DrawLayer(fluidTex, drawLoc, baseY + 0.14f, tint);
        }

        DrawLayer(TexFrontGlass, drawLoc, baseY + 0.18f, Color.white);
        Comps_PostDraw();
    }

    static Texture2D FluidTextureFor(float ratio)
    {
        if (ratio >= 0.875f) return TexFluidFull;
        if (ratio >= 0.625f) return TexFluid75;
        if (ratio >= 0.375f) return TexFluid50;
        return TexFluid25;
    }

    static void DrawLayer(Texture2D tex, Vector3 pos, float y, Color color)
        => LatexCommonUtil.DrawLayer(tex, pos, y, PodDrawSize, color);

    public override string GetInspectString()
    {
        string baseStr = base.GetInspectString();
        var parts = new List<string>();
        if (!baseStr.NullOrEmpty()) parts.Add(baseStr);

        parts.Add("BodyFluid.LivingLatexTube.InspectFluid".Translate(
            storedAmount.ToString("F2"),
            MaxCapacity.ToString("F1"),
            Comp_LivingLatexFluid.LineageLabel(storedLineage)));
        parts.Add("BodyFluid.LivingLatexTube.InspectProducer".Translate(
            storedProducer?.LabelShort ?? "BodyFluid.LivingLatexTube.ProducerNone".Translate()));
        if (targetProducer != null)
            parts.Add("BodyFluid.LivingLatexTube.InspectPreferred".Translate(targetProducer.LabelShort));
        parts.Add("BodyFluid.LivingLatexTube.InspectMode".Translate(ModeLabel(tubeMode)));
        if (Occupant != null)
            parts.Add("BodyFluid.LivingLatexTube.InspectOccupant".Translate(Occupant.LabelShort));

        return string.Join("\n", parts);
    }

    static string ModeLabel(TubeMode mode) => mode == TubeMode.Stasis
        ? "BodyFluid.LivingLatexTube.ModeStasis".Translate()
        : "BodyFluid.LivingLatexTube.ModeMaintenance".Translate();

    public override IEnumerable<Gizmo> GetGizmos()
    {
        foreach (Gizmo g in base.GetGizmos())
            yield return g;

        yield return ProducerFluidTankUi.AutoRefuelToggle(this, "BodyFluid.LivingLatexTube.AutoRefuel", "BodyFluid.LivingLatexTube.AutoRefuelDesc", BodyFluidDefOf.BodyFluid_LivingLatex?.uiIcon ?? TexCommand.ForbidOff);

        yield return new Command_Action
        {
            defaultLabel = ModeLabel(tubeMode),
            defaultDesc = "BodyFluid.LivingLatexTube.ModeDesc".Translate(),
            icon = TexCommand.DesirePower,
            action = () =>
            {
                tubeMode = tubeMode == TubeMode.Maintenance ? TubeMode.Stasis : TubeMode.Maintenance;
                if (Occupant != null)
                {
                    if (tubeMode == TubeMode.Stasis) ApplyStasisHediff(Occupant);
                    else RemoveStasisHediff(Occupant);
                }
            }
        };

        yield return new Command_Action
        {
            defaultLabel = "BodyFluid.LivingLatexTube.SetProducer".Translate(
                targetProducer?.LabelShort ?? "BodyFluid.LivingLatexTube.ProducerAuto".Translate()),
            defaultDesc = "BodyFluid.LivingLatexTube.SetProducerDesc".Translate(),
            icon = TexCommand.ClearPrioritizedWork,
            action = OpenPreferredProducerMenu,
        };

        if (HasOccupant)
        {
            if (BodyFluidDefOf.BodyFluid_Concept_LatexAssimilation != null)
                LessonAutoActivator.TeachOpportunity(BodyFluidDefOf.BodyFluid_Concept_LatexAssimilation, OpportunityType.GoodToKnow);

            var assimCtrl = LatexAssimilationSystem.GetController(Occupant);
            if (assimCtrl != null)
            {
                yield return new Command_Toggle
                {
                    defaultLabel = "BodyFluid.Tube.StopAtLayer".Translate(assimCtrl.stopLayerCap > 0 ? assimCtrl.stopLayerCap : assimCtrl.cachedActiveLayer),
                    defaultDesc = "BodyFluid.Tube.StopAtLayerDesc".Translate(),
                    icon = TexCommand.DesirePower,
                    isActive = () => assimCtrl.stopAtCurrentLayer,
                    toggleAction = () =>
                    {
                        assimCtrl.stopAtCurrentLayer = !assimCtrl.stopAtCurrentLayer;
                        if (assimCtrl.stopAtCurrentLayer)
                            assimCtrl.stopLayerCap = assimCtrl.cachedActiveLayer > 0 ? assimCtrl.cachedActiveLayer : 1;
                    }
                };
            }

            yield return new Command_Action
            {
                defaultLabel = "BodyFluid.LivingLatexTube.WakeEject".Translate(),
                defaultDesc = "BodyFluid.LivingLatexTube.WakeEjectDesc".Translate(Occupant.LabelShort),
                icon = IconPodEject ?? TexCommand.ForbidOn,
                action = () => EjectContents(interrupted: tubeMode == TubeMode.Maintenance),
            };
        }

        if (storedAmount >= 0.01f)
        {
            float perUnit = Comp_LivingLatexFluid.EssencePerUnit(storedLineage);
            int reclaimable = Mathf.FloorToInt((storedAmount + 0.001f) / perUnit);
            yield return new Command_Action
            {
                defaultLabel = "BodyFluid.LivingLatexTube.DrainReclaim".Translate(reclaimable),
                defaultDesc = "BodyFluid.LivingLatexTube.DrainReclaimDesc".Translate(reclaimable),
                icon = IconPodEject ?? TexCommand.RemoveRoutePlannerWaypoint,
                action = DrainAndReclaim,
            };
        }
    }

    void OpenPreferredProducerMenu()
    {
        LatexCommonUtil.OpenColonistProducerMenu(
            Map,
            "BodyFluid.LivingLatexTube.ProducerAuto".Translate(),
            p => targetProducer = p,
            includePrisoners: true,
            conflictLabel: p => storedAmount > 0.01f && storedProducer != null && storedProducer != p
                ? "BodyFluid.LivingLatexTube.ProducerConflict".Translate(p.LabelShort).ToString()
                : null);
    }

    public static Building_LivingLatexTube FindBestTubeForPawn(Pawn pawn, bool requireMatchAndFluid = true)
    {
        Map map = pawn?.MapHeld;
        if (map?.listerBuildings == null || BodyFluidDefOf.BodyFluid_LivingLatexTube == null) return null;

        Building_LivingLatexTube best = null;
        float bestDist = float.MaxValue;
        foreach (Building b in map.listerBuildings.AllBuildingsColonistOfDef(BodyFluidDefOf.BodyFluid_LivingLatexTube))
        {
            if (b is not Building_LivingLatexTube tube || tube.Destroyed || !tube.Spawned) continue;
            if (!tube.IsPowered || tube.HasOccupant) continue;
            if (requireMatchAndFluid)
            {
                if (tube.storedAmount < 0.1f) continue;
                if (!tube.MatchesPawnSuits(pawn, out _)) continue;
            }
            if (!pawn.CanReach(tube.InteractionCell, Verse.AI.PathEndMode.OnCell, Danger.Some)) continue;
            if (map.reservationManager.IsReserved(tube)) continue;

            float d = tube.Position.DistanceToSquared(pawn.PositionHeld);
            if (d < bestDist)
            {
                bestDist = d;
                best = tube;
            }
        }
        return best;
    }
}
