using System;
using System.Collections.Generic;
using Cumpilation.Bukkake;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.Buildings;

public enum TubeMode : byte
{
    Maintenance = 0,
    Stasis = 1,
}

/// <summary>
/// Dedicated living latex immersion pod holding a single (producer, lineage) bath of MilkCum_LivingLatex.
/// Supports Maintenance (auto-eject when complete) and Stasis (suspended display with 0.05x hunger and paused mood),
/// strict producer matching with rejection feedback, real-time segmented durability repair (16 HP / unit, 2x field efficiency),
/// and clean static hooks for Phase 4 organ assimilation Hediffs.
/// </summary>
[StaticConstructorOnStartup]
public class Building_LivingLatexTube : Building, IThingHolder
{
    public const float MaxCapacity = 34.0f;
    public const float HpPerFluidUnit = 160f;
    const float MaxHpRepairedPerPulse = 4f;
    const int SettlementPulseTicks = 60;
    const float DaysPerPulse = SettlementPulseTicks / 60000f;
    const float FullCycleDays = 0.15f;
    const float BukkakeMinSoakDays = FullCycleDays * 0.10f;
    const float MaintenanceTricklePerPulse = 0.001f;
    const float StasisTricklePerPulse = 0.0005f;
    const float HumanMilkHealPerPulse = 0.002f;
    const float HumanMilkAssimilatedHealPerPulse = 0.004f;
    const float HumanMilkScarHealPerPulse = 0.001f;
    const int RejectionCooldownTicks = 1200;
    const float SpillFilthThreshold = 2.0f;

    static readonly Vector2 PodDrawSize = new(3.4f, 3.4f);

    static readonly Texture2D TexEmpty = ContentFinder<Texture2D>.Get("Things/Building/LivingLatexTube/SpermTube_Empty", false);
    static readonly Texture2D TexRear = ContentFinder<Texture2D>.Get("Things/Building/LivingLatexTube/SpermTube_Rear", false);
    static readonly Texture2D TexFrontGlass = ContentFinder<Texture2D>.Get("Things/Building/LivingLatexTube/SpermTube_FrontGlass", false);
    static readonly Texture2D TexFluid25 = ContentFinder<Texture2D>.Get("Things/Building/LivingLatexTube/SpermTube_Fluid_25", false);
    static readonly Texture2D TexFluid50 = ContentFinder<Texture2D>.Get("Things/Building/LivingLatexTube/SpermTube_Fluid_50", false);
    static readonly Texture2D TexFluid75 = ContentFinder<Texture2D>.Get("Things/Building/LivingLatexTube/SpermTube_Fluid_75", false);
    static readonly Texture2D TexFluidFull = ContentFinder<Texture2D>.Get("Things/Building/LivingLatexTube/SpermTube_Fluid_Full", false);

    static readonly Dictionary<Texture2D, Material> LayerMats = new();
    static MaterialPropertyBlock _mpb;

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

    ThingOwner<Thing> innerContainer;
    CompPowerTrader powerComp;
    CompBreakdownable breakdownComp;

    public float storedAmount;
    public Pawn storedProducer;
    public PawnKindDef storedProducerKind;
    public LivingLatexLineage storedLineage;
    public Pawn targetProducer;
    public bool allowAutoRefuel = true;
    public TubeMode tubeMode = TubeMode.Maintenance;

    float cycleSoakDays;
    LivingLatexLineage lastSoakLineage;
    Pawn lastSoakProducer;
    float stasisMoodSnapshot = -1f;
    int lastRejectionTick = -99999;

    public Building_LivingLatexTube()
    {
        innerContainer = new ThingOwner<Thing>(this, oneStackOnly: false, LookMode.Deep);
    }

    public Pawn Occupant => innerContainer != null && innerContainer.Count > 0 ? innerContainer[0] as Pawn : null;
    public bool HasOccupant => Occupant != null;
    public bool IsPowered => (powerComp == null || powerComp.PowerOn) && (breakdownComp == null || !breakdownComp.BrokenDown);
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

    public override void SpawnSetup(Map map, bool respawningAfterLoad)
    {
        base.SpawnSetup(map, respawningAfterLoad);
        powerComp = GetComp<CompPowerTrader>();
        breakdownComp = GetComp<CompBreakdownable>();
    }

    public ThingOwner GetDirectlyHeldThings() => innerContainer;

    public void GetChildHolders(List<IThingHolder> outChildren)
    {
        ThingOwnerUtility.AppendThingHoldersFromThings(outChildren, GetDirectlyHeldThings());
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Deep.Look(ref innerContainer, "innerContainer", this);
        Scribe_Values.Look(ref storedAmount, "storedAmount", 0f);
        Scribe_References.Look(ref storedProducer, "storedProducer", saveDestroyedThings: true);
        Scribe_Defs.Look(ref storedProducerKind, "storedProducerKind");
        Scribe_Values.Look(ref storedLineage, "storedLineage", LivingLatexLineage.None);
        Scribe_References.Look(ref targetProducer, "targetProducer", saveDestroyedThings: true);
        Scribe_Values.Look(ref allowAutoRefuel, "allowAutoRefuel", true);
        Scribe_Values.Look(ref tubeMode, "tubeMode", TubeMode.Maintenance);
        Scribe_Values.Look(ref cycleSoakDays, "cycleSoakDays", 0f);
        Scribe_Values.Look(ref lastSoakLineage, "lastSoakLineage", LivingLatexLineage.None);
        Scribe_References.Look(ref lastSoakProducer, "lastSoakProducer", saveDestroyedThings: true);
        Scribe_Values.Look(ref stasisMoodSnapshot, "stasisMoodSnapshot", -1f);
        Scribe_Values.Look(ref lastRejectionTick, "lastRejectionTick", -99999);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
            innerContainer ??= new ThingOwner<Thing>(this, oneStackOnly: false, LookMode.Deep);
    }

    public bool AcceptsFluidThing(Thing thing)
    {
        if (thing == null || thing.Destroyed || thing.stackCount <= 0) return false;
        if (MilkCumDefOf.MilkCum_LivingLatex == null || thing.def != MilkCumDefOf.MilkCum_LivingLatex) return false;
        Comp_LivingLatexFluid fluid = thing.TryGetComp<Comp_LivingLatexFluid>();
        if (fluid == null) return false;
        if (SpaceRemainingFor(thing) <= 0) return false;

        Pawn producer = thing.TryGetComp<CompShowProducer>()?.producer;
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
        CompShowProducer show = thing.TryGetComp<CompShowProducer>();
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
        if (take < thing.stackCount)
        {
            thing.SplitOff(take).Destroy(DestroyMode.Vanish);
        }
        else
        {
            thing.holdingOwner?.Remove(thing);
            thing.Destroy(DestroyMode.Vanish);
        }
        return take;
    }

    public bool MatchesProducer(Pawn producer)
    {
        if (storedAmount <= 0.01f) return true;
        if (storedProducer == null || producer == null) return true;
        return storedProducer == producer;
    }

    public bool MatchesPawnSuits(Pawn pawn, out Pawn mismatchedSuitProducer)
    {
        mismatchedSuitProducer = null;
        if (pawn == null) return false;
        if (storedAmount <= 0.01f || storedProducer == null) return true;

        List<Apparel> worn = pawn.apparel?.WornApparel;
        if (worn != null)
        {
            for (int i = 0; i < worn.Count; i++)
            {
                Apparel ap = worn[i];
                if (ap?.TryGetComp<Comp_LivingLatexSuit>() == null) continue;
                Pawn suitProd = ap.TryGetComp<CompShowProducer>()?.producer;
                if (suitProd != null && suitProd != storedProducer)
                {
                    mismatchedSuitProducer = suitProd;
                    return false;
                }
            }
        }

        Pawn assimProd = GetAssimilationProducer?.Invoke(pawn);
        if (assimProd != null && assimProd != storedProducer)
        {
            mismatchedSuitProducer = assimProd;
            return false;
        }
        return true;
    }

    public bool TryAcceptPawn(Pawn pawn)
    {
        if (pawn == null || pawn.Destroyed || pawn.Dead) return false;
        if (HasOccupant) return false;

        if (pawn.Spawned)
            pawn.DeSpawn(DestroyMode.WillReplace);
        pawn.holdingOwner?.Remove(pawn);

        bool added = innerContainer.TryAdd(pawn, canMergeWithExistingStacks: false);
        if (!added)
        {
            if (Map != null)
                GenSpawn.Spawn(pawn, InteractionCell.IsValid ? InteractionCell : Position, Map);
            return false;
        }

        cycleSoakDays = 0f;
        lastSoakLineage = LivingLatexLineage.None;
        lastSoakProducer = null;
        lastRejectionTick = -99999;

        if (tubeMode == TubeMode.Stasis)
            ApplyStasisHediff(pawn);
        else
            RemoveStasisHediff(pawn);

        return true;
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

        if (innerContainer != null && innerContainer.Count > 0 && Map != null)
        {
            IntVec3 dropCell = def.hasInteractionCell && InteractionCell.Walkable(Map) ? InteractionCell : Position;
            innerContainer.TryDropAll(dropCell, Map, ThingPlaceMode.Near);
        }

        if (occ != null && soakLineage is LivingLatexLineage.Cum or LivingLatexLineage.GirlCum && soakDays >= BukkakeMinSoakDays)
        {
            TryApplyPostSoakBukkake(occ, soakLineage, soakProducer);
        }

        if (interrupted && occ != null && occ.Spawned && occ.Faction == Faction.OfPlayer)
        {
            Messages.Message("MilkCum.LivingLatexTube.EjectedEarly".Translate(occ.LabelShort, LabelCap), occ, MessageTypeDefOf.SilentInput, false);
        }
    }

    public void DrainAndReclaim()
    {
        float perUnit = Comp_LivingLatexFluid.EssencePerUnit(storedLineage);
        int units = Mathf.FloorToInt((storedAmount + 0.001f) / perUnit);
        if (units > 0 && Map != null && MilkCumDefOf.MilkCum_LivingLatex != null)
        {
            SpawnStampedLatexStacks(units, Position, Map, storedProducer, storedProducerKind, storedLineage);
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

    static void SpawnStampedLatexStacks(int totalUnits, IntVec3 pos, Map map, Pawn producer, PawnKindDef kind, LivingLatexLineage lineage)
    {
        ThingDef def = MilkCumDefOf.MilkCum_LivingLatex;
        if (def == null || map == null || totalUnits <= 0) return;

        int remaining = totalUnits;
        int limit = Math.Max(1, def.stackLimit);
        while (remaining > 0)
        {
            int count = Math.Min(remaining, limit);
            remaining -= count;
            Thing stack = ThingMaker.MakeThing(def);
            stack.stackCount = count;

            CompShowProducer show = stack.TryGetComp<CompShowProducer>();
            if (show != null)
            {
                show.producer = producer;
                show.producerKind = kind ?? producer?.kindDef;
                show.milkQuality = -1f;
                show.isColostrum = false;
                show.flavorOrigin = MilkFlavorOrigin.None;
                show.mixedProducer = false;
            }
            Comp_LivingLatexFluid fluid = stack.TryGetComp<Comp_LivingLatexFluid>();
            if (fluid != null)
                fluid.lineage = lineage;

            GenPlace.TryPlaceThing(stack, pos, map, ThingPlaceMode.Near);
        }
    }

    protected override void Tick()
    {
        base.Tick();
        Pawn occ = Occupant;
        if (occ == null) return;

        if (!IsPowered)
        {
            if (Spawned)
                Messages.Message("MilkCum.LivingLatexTube.PowerLossEject".Translate(occ.LabelShort, LabelCap), this, MessageTypeDefOf.NegativeEvent, false);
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

        if (!anyRepaired && !absorbedAny && storedAmount > 0f)
        {
            if (tubeMode == TubeMode.Stasis)
                storedAmount = Mathf.Max(0f, storedAmount - StasisTricklePerPulse);
            else if (storedAmount < 0.03f && !(IsFullyAssimilated?.Invoke(occ) ?? true))
                storedAmount = 0f;
            else if (!allMatchingSuitsFull)
                storedAmount = Mathf.Max(0f, storedAmount - MaintenanceTricklePerPulse);
        }

        if (activeLineage == LivingLatexLineage.HumanMilk)
        {
            ApplyHumanMilkHealing(occ);
        }

        if (storedAmount <= 0.01f)
            ResetFluidPool();

        if (tubeMode == TubeMode.Maintenance)
        {
            bool assimilationDone = OnAssimilationTick == null || (IsFullyAssimilated?.Invoke(occ) ?? true);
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
            if (MilkCumDefOf.MilkCum_LivingLatexRejectionThought != null)
                occ.needs?.mood?.thoughts?.memories?.TryGainMemory(MilkCumDefOf.MilkCum_LivingLatexRejectionThought);
            if (MilkCumDefOf.MilkCum_LivingLatexRejection != null && occ.health != null)
            {
                Hediff rej = occ.health.hediffSet.GetFirstHediffOfDef(MilkCumDefOf.MilkCum_LivingLatexRejection)
                    ?? occ.health.AddHediff(MilkCumDefOf.MilkCum_LivingLatexRejection);
                if (rej != null) rej.Severity = 1.0f;
            }
            Messages.Message(
                "MilkCum.LivingLatexTube.Rejection".Translate(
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
            Pawn suitProd = ap.TryGetComp<CompShowProducer>()?.producer;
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
                        Pawn suitProd = ap.TryGetComp<CompShowProducer>()?.producer;
                        if (suitProd != null && storedProducer != null && suitProd != storedProducer) continue;
                        if (ap.HitPoints < ap.MaxHitPoints) { allMatchingFull = false; break; }
                    }
                }
            }
        }
        return anyRepaired;
    }

    static void ApplyHumanMilkHealing(Pawn occ)
    {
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
            bestFresh.Heal(healAmt);
        else if (bestScar != null)
            bestScar.Heal(HumanMilkScarHealPerPulse);
    }

    void ApplyStasisHediff(Pawn pawn)
    {
        if (pawn?.health == null || MilkCumDefOf.MilkCum_TubeStasis == null) return;
        if (pawn.health.hediffSet.GetFirstHediffOfDef(MilkCumDefOf.MilkCum_TubeStasis) == null)
            pawn.health.AddHediff(MilkCumDefOf.MilkCum_TubeStasis);
        if (pawn.needs?.mood != null)
            stasisMoodSnapshot = pawn.needs.mood.CurLevel;
    }

    void EnsureStasisHediff(Pawn pawn)
    {
        if (pawn?.health == null || MilkCumDefOf.MilkCum_TubeStasis == null) return;
        if (pawn.health.hediffSet.GetFirstHediffOfDef(MilkCumDefOf.MilkCum_TubeStasis) == null)
            pawn.health.AddHediff(MilkCumDefOf.MilkCum_TubeStasis);
    }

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
    {
        if (pawn?.health?.hediffSet == null || MilkCumDefOf.MilkCum_TubeStasis == null) return;
        Hediff h = pawn.health.hediffSet.GetFirstHediffOfDef(MilkCumDefOf.MilkCum_TubeStasis);
        if (h != null)
            pawn.health.RemoveHediff(h);
    }

    static void ApplyResidueHediff(Pawn pawn)
    {
        if (pawn?.health == null || MilkCumDefOf.MilkCum_SlipperyLatexResidue == null) return;
        Hediff h = pawn.health.hediffSet.GetFirstHediffOfDef(MilkCumDefOf.MilkCum_SlipperyLatexResidue)
            ?? pawn.health.AddHediff(MilkCumDefOf.MilkCum_SlipperyLatexResidue);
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
            Log.Warning($"[MilkCum] Post-soak bukkake skipped: {ex.Message}");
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
                SpawnStampedLatexStacks(refund, pos, map, savedProducer, savedKind, savedLineage);
        }

        ResetFluidPool();
        base.Destroy(mode);
    }

    static ThingDef LineageFilthDef(LivingLatexLineage lineage)
    {
        return lineage switch
        {
            LivingLatexLineage.HumanMilk => MilkCumDefOf.MilkCum_HumanMilkFilth
                ?? DefDatabase<ThingDef>.GetNamedSilentFail("MilkCum_HumanMilkFilth")
                ?? ThingDefOf.Filth_Vomit,
            LivingLatexLineage.GirlCum => DefDatabase<ThingDef>.GetNamedSilentFail("FilthGirlCum")
                ?? DefDatabase<ThingDef>.GetNamedSilentFail("Filth_GirlCum")
                ?? MilkCumDefOf.MilkCum_HumanMilkFilth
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
    {
        if (tex == null) return;
        pos.y = y;
        if (!LayerMats.TryGetValue(tex, out Material mat))
        {
            mat = MaterialPool.MatFrom(tex, ShaderDatabase.Transparent, Color.white);
            LayerMats[tex] = mat;
        }
        _mpb ??= new MaterialPropertyBlock();
        _mpb.SetColor(ShaderPropertyIDs.Color, color);
        Matrix4x4 matrix = Matrix4x4.TRS(pos, Quaternion.identity, new Vector3(PodDrawSize.x, 1f, PodDrawSize.y));
        Graphics.DrawMesh(MeshPool.plane10, matrix, mat, 0, null, 0, _mpb);
    }

    public override string GetInspectString()
    {
        string baseStr = base.GetInspectString();
        var parts = new List<string>();
        if (!baseStr.NullOrEmpty()) parts.Add(baseStr);

        parts.Add("MilkCum.LivingLatexTube.InspectFluid".Translate(
            storedAmount.ToString("F2"),
            MaxCapacity.ToString("F1"),
            Comp_LivingLatexFluid.LineageLabel(storedLineage)));
        parts.Add("MilkCum.LivingLatexTube.InspectProducer".Translate(
            storedProducer?.LabelShort ?? "MilkCum.LivingLatexTube.ProducerNone".Translate()));
        if (targetProducer != null)
            parts.Add("MilkCum.LivingLatexTube.InspectPreferred".Translate(targetProducer.LabelShort));
        parts.Add("MilkCum.LivingLatexTube.InspectMode".Translate(ModeLabel(tubeMode)));
        if (Occupant != null)
            parts.Add("MilkCum.LivingLatexTube.InspectOccupant".Translate(Occupant.LabelShort));

        return string.Join("\n", parts);
    }

    static string ModeLabel(TubeMode mode) => mode == TubeMode.Stasis
        ? "MilkCum.LivingLatexTube.ModeStasis".Translate()
        : "MilkCum.LivingLatexTube.ModeMaintenance".Translate();

    public override IEnumerable<Gizmo> GetGizmos()
    {
        foreach (Gizmo g in base.GetGizmos())
            yield return g;

        yield return new Command_Toggle
        {
            defaultLabel = "MilkCum.LivingLatexTube.AutoRefuel".Translate(),
            defaultDesc = "MilkCum.LivingLatexTube.AutoRefuelDesc".Translate(),
            icon = MilkCumDefOf.MilkCum_LivingLatex?.uiIcon ?? TexCommand.ForbidOff,
            isActive = () => allowAutoRefuel,
            toggleAction = () => allowAutoRefuel = !allowAutoRefuel,
        };

        yield return new Command_Action
        {
            defaultLabel = ModeLabel(tubeMode),
            defaultDesc = "MilkCum.LivingLatexTube.ModeDesc".Translate(),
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
            defaultLabel = "MilkCum.LivingLatexTube.SetProducer".Translate(
                targetProducer?.LabelShort ?? "MilkCum.LivingLatexTube.ProducerAuto".Translate()),
            defaultDesc = "MilkCum.LivingLatexTube.SetProducerDesc".Translate(),
            icon = TexCommand.ClearPrioritizedWork,
            action = OpenPreferredProducerMenu,
        };

        if (HasOccupant)
        {
            yield return new Command_Action
            {
                defaultLabel = "MilkCum.LivingLatexTube.WakeEject".Translate(),
                defaultDesc = "MilkCum.LivingLatexTube.WakeEjectDesc".Translate(Occupant.LabelShort),
                icon = ContentFinder<Texture2D>.Get("UI/Commands/PodEject", false) ?? TexCommand.ForbidOn,
                action = () => EjectContents(interrupted: tubeMode == TubeMode.Maintenance),
            };
        }

        if (storedAmount >= 0.01f)
        {
            float perUnit = Comp_LivingLatexFluid.EssencePerUnit(storedLineage);
            int reclaimable = Mathf.FloorToInt((storedAmount + 0.001f) / perUnit);
            yield return new Command_Action
            {
                defaultLabel = "MilkCum.LivingLatexTube.DrainReclaim".Translate(reclaimable),
                defaultDesc = "MilkCum.LivingLatexTube.DrainReclaimDesc".Translate(reclaimable),
                icon = ContentFinder<Texture2D>.Get("UI/Commands/PodEject", false) ?? TexCommand.RemoveRoutePlannerWaypoint,
                action = DrainAndReclaim,
            };
        }
    }

    void OpenPreferredProducerMenu()
    {
        var opts = new List<FloatMenuOption>
        {
            new FloatMenuOption("MilkCum.LivingLatexTube.ProducerAuto".Translate(), () => targetProducer = null)
        };

        if (Map?.mapPawns != null)
        {
            var seen = new HashSet<Pawn>();
            foreach (Pawn p in Map.mapPawns.FreeColonistsAndPrisonersSpawned)
            {
                if (p == null || !seen.Add(p)) continue;
                Pawn captured = p;
                bool conflicts = storedAmount > 0.01f && storedProducer != null && storedProducer != captured;
                opts.Add(new FloatMenuOption(
                    conflicts
                        ? "MilkCum.LivingLatexTube.ProducerConflict".Translate(captured.LabelShort)
                        : captured.LabelShort,
                    conflicts ? null : () => targetProducer = captured));
            }
        }

        Find.WindowStack.Add(new FloatMenu(opts));
    }

    public static Building_LivingLatexTube FindBestTubeForPawn(Pawn pawn, bool requireMatchAndFluid = true)
    {
        Map map = pawn?.MapHeld;
        if (map?.listerBuildings == null || MilkCumDefOf.MilkCum_LivingLatexTube == null) return null;

        Building_LivingLatexTube best = null;
        float bestDist = float.MaxValue;
        List<Building> buildings = map.listerBuildings.allBuildingsColonist;
        for (int i = 0; i < buildings.Count; i++)
        {
            if (buildings[i] is not Building_LivingLatexTube tube || tube.Destroyed || !tube.Spawned) continue;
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
