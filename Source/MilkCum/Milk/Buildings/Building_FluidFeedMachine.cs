using System;
using System.Collections.Generic;
using Cumpilation.Cumflation;
using Cumpilation.Reactions;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;
using RimWorld;
using rjw;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.Buildings;

public class FluidFeedEntry
{
    public string thingDefName;
    public float nutritionPerUnit = -1f;
    public Color color = new Color32(248, 244, 230, 255);
    public string fluidDefName;
    public bool isMilk;
    public bool isCum;
    public bool isGirlCum;
}

public class DefModExtension_FluidFeedMachine : DefModExtension
{
    public List<FluidFeedEntry> acceptedFluids = new();
}

/// <summary>
/// Universal automated fluid feeding station accepting XML-configured nutritional fluids
/// (animal milk, human milk, cum, girl cum — never MilkCum_LivingLatex).
/// Preserves producer stamps in a nutrition pool and feeds directly through a hose port,
/// bypassing locked/gagged hoods without unlocking or removing them.
/// </summary>
[StaticConstructorOnStartup]
public class Building_FluidFeedMachine : Building
{
    public const float DefaultMaxNutrition = 10f;

    static readonly Vector2 MachineDrawSize = new(3f, 2f);

    static readonly Texture2D TexIdle = ContentFinder<Texture2D>.Get("Things/Building/FluidFeedMachine/SpermFeedMachine_Idle", false);
    static readonly Texture2D TexActive = ContentFinder<Texture2D>.Get("Things/Building/FluidFeedMachine/SpermFeedMachine_Active", false);
    static readonly Texture2D TexHose = ContentFinder<Texture2D>.Get("Things/Building/FluidFeedMachine/SpermFeedMachine_Hose", false);
    static readonly Texture2D[] TexFill =
    {
        ContentFinder<Texture2D>.Get("Things/Building/FluidFeedMachine/SpermFeedMachine_Fill_1", false),
        ContentFinder<Texture2D>.Get("Things/Building/FluidFeedMachine/SpermFeedMachine_Fill_2", false),
        ContentFinder<Texture2D>.Get("Things/Building/FluidFeedMachine/SpermFeedMachine_Fill_3", false),
        ContentFinder<Texture2D>.Get("Things/Building/FluidFeedMachine/SpermFeedMachine_Fill_4", false),
        ContentFinder<Texture2D>.Get("Things/Building/FluidFeedMachine/SpermFeedMachine_Fill_5", false),
        ContentFinder<Texture2D>.Get("Things/Building/FluidFeedMachine/SpermFeedMachine_Fill_6", false),
    };
    static readonly Texture2D[] TexFlow =
    {
        ContentFinder<Texture2D>.Get("Things/Building/FluidFeedMachine/SpermFeedMachine_Flow_0", false),
        ContentFinder<Texture2D>.Get("Things/Building/FluidFeedMachine/SpermFeedMachine_Flow_1", false),
        ContentFinder<Texture2D>.Get("Things/Building/FluidFeedMachine/SpermFeedMachine_Flow_2", false),
        ContentFinder<Texture2D>.Get("Things/Building/FluidFeedMachine/SpermFeedMachine_Flow_3", false),
        ContentFinder<Texture2D>.Get("Things/Building/FluidFeedMachine/SpermFeedMachine_Flow_4", false),
        ContentFinder<Texture2D>.Get("Things/Building/FluidFeedMachine/SpermFeedMachine_Flow_5", false),
        ContentFinder<Texture2D>.Get("Things/Building/FluidFeedMachine/SpermFeedMachine_Flow_6", false),
        ContentFinder<Texture2D>.Get("Things/Building/FluidFeedMachine/SpermFeedMachine_Flow_7", false),
    };

    static readonly Dictionary<Texture2D, Material> LayerMats = new();
    static MaterialPropertyBlock _mpb;

    CompPowerTrader powerComp;
    CompBreakdownable breakdownComp;

    public float storedNutrition;
    public float maxNutrition = DefaultMaxNutrition;
    public ThingDef currentFluidDef;
    public Pawn currentProducer;
    public PawnKindDef currentProducerKind;
    public bool allowAutoRefuel = true;
    public bool allowVoluntaryUse = true;
    public bool allowPrisonerFeed = true;

    [Unsaved] int lastFeedVisualTick = -9999;

    public bool IsPowered => (powerComp == null || powerComp.PowerOn) && (breakdownComp == null || !breakdownComp.BrokenDown);
    public bool IsFeedingActive => IsPowered && Find.TickManager != null && Find.TickManager.TicksGame - lastFeedVisualTick <= 45;
    public float FillRatio => Mathf.Clamp01(storedNutrition / Mathf.Max(0.01f, maxNutrition));
    public float NutritionRemaining => Mathf.Max(0f, maxNutrition - storedNutrition);

    public override void SpawnSetup(Map map, bool respawningAfterLoad)
    {
        base.SpawnSetup(map, respawningAfterLoad);
        powerComp = GetComp<CompPowerTrader>();
        breakdownComp = GetComp<CompBreakdownable>();
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref storedNutrition, "storedNutrition", 0f);
        Scribe_Values.Look(ref maxNutrition, "maxNutrition", DefaultMaxNutrition);
        Scribe_Defs.Look(ref currentFluidDef, "currentFluidDef");
        Scribe_References.Look(ref currentProducer, "currentProducer", saveDestroyedThings: true);
        Scribe_Defs.Look(ref currentProducerKind, "currentProducerKind");
        Scribe_Values.Look(ref allowAutoRefuel, "allowAutoRefuel", true);
        Scribe_Values.Look(ref allowVoluntaryUse, "allowVoluntaryUse", true);
        Scribe_Values.Look(ref allowPrisonerFeed, "allowPrisonerFeed", true);
    }

    public FluidFeedEntry GetEntryFor(ThingDef thingDef)
    {
        if (thingDef == null) return null;
        if (MilkCumDefOf.MilkCum_LivingLatex != null && thingDef == MilkCumDefOf.MilkCum_LivingLatex)
            return null;

        DefModExtension_FluidFeedMachine ext = def.GetModExtension<DefModExtension_FluidFeedMachine>();
        if (ext?.acceptedFluids == null) return null;
        for (int i = 0; i < ext.acceptedFluids.Count; i++)
        {
            FluidFeedEntry e = ext.acceptedFluids[i];
            if (e != null && e.thingDefName == thingDef.defName)
                return e;
        }
        return null;
    }

    public static float UnitNutrition(ThingDef thingDef, FluidFeedEntry entry)
    {
        if (entry != null && entry.nutritionPerUnit > 0f)
            return entry.nutritionPerUnit;
        float cached = thingDef?.ingestible?.CachedNutrition ?? 0f;
        if (cached > 0f) return cached;
        float stat = thingDef?.statBases?.GetStatValueFromList(StatDefOf.Nutrition, 0f) ?? 0f;
        return stat > 0f ? stat : 0.02f;
    }

    public Color CurrentFluidColor()
    {
        FluidFeedEntry entry = GetEntryFor(currentFluidDef);
        return entry?.color ?? new Color32(248, 244, 230, 255);
    }

    public bool AcceptsFluidThing(Thing thing)
    {
        if (thing == null || thing.Destroyed || thing.stackCount <= 0) return false;
        if (MilkCumDefOf.MilkCum_LivingLatex != null && thing.def == MilkCumDefOf.MilkCum_LivingLatex)
            return false;

        FluidFeedEntry entry = GetEntryFor(thing.def);
        if (entry == null) return false;

        float unitNut = UnitNutrition(thing.def, entry);
        if (NutritionRemaining < unitNut * 0.5f) return false;

        Pawn prod = thing.TryGetComp<CompShowProducer>()?.producer;
        if (storedNutrition > 0.001f && currentFluidDef != null)
        {
            return thing.def == currentFluidDef && prod == currentProducer;
        }
        return true;
    }

    public int NeededUnitsFor(Thing thing)
    {
        if (!AcceptsFluidThing(thing)) return 0;
        FluidFeedEntry entry = GetEntryFor(thing.def);
        float unitNut = UnitNutrition(thing.def, entry);
        return Math.Max(0, Mathf.FloorToInt(NutritionRemaining / Math.Max(0.0001f, unitNut) + 0.001f));
    }

    public int AddFluidFromThing(Thing thing)
    {
        if (!AcceptsFluidThing(thing)) return 0;
        FluidFeedEntry entry = GetEntryFor(thing.def);
        float unitNut = UnitNutrition(thing.def, entry);
        int canFit = Math.Max(0, Mathf.CeilToInt(NutritionRemaining / Math.Max(0.0001f, unitNut) - 0.001f));
        int take = Math.Min(thing.stackCount, Math.Max(1, canFit));
        if (take <= 0) return 0;

        CompShowProducer show = thing.TryGetComp<CompShowProducer>();
        if (storedNutrition <= 0.001f)
        {
            currentFluidDef = thing.def;
            currentProducer = show?.producer;
            currentProducerKind = show?.producerKind ?? currentProducer?.kindDef;
        }

        storedNutrition = Mathf.Min(maxNutrition, storedNutrition + take * unitNut);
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

    public bool HasUsableFluidFor(Pawn eater, bool forced)
    {
        if (eater?.needs?.food == null || !IsPowered) return false;
        if (storedNutrition <= 0.001f || currentFluidDef == null) return false;
        if (!forced)
        {
            if (!allowVoluntaryUse) return false;
            if (!eater.CanReceiveProducerFluid(currentProducer)) return false;
        }
        else if (!allowPrisonerFeed && (eater.IsPrisonerOfColony || eater.IsSlaveOfColony))
        {
            return false;
        }
        return true;
    }

    public float FeedPulse(Pawn eater, bool forced, float nutritionWant, ref bool recordedIncrement)
    {
        if (!HasUsableFluidFor(eater, forced)) return 0f;
        Need_Food food = eater.needs.food;
        float gap = food.MaxLevel - food.CurLevel;
        if (gap <= 0.0001f) return 0f;

        float given = Mathf.Min(nutritionWant, Mathf.Min(storedNutrition, gap));
        if (given <= 0f) return 0f;

        FluidFeedEntry entry = GetEntryFor(currentFluidDef);
        float unitNut = UnitNutrition(currentFluidDef, entry);
        float units = given / Math.Max(0.0001f, unitNut);

        food.CurLevel = Mathf.Min(food.MaxLevel, food.CurLevel + given);
        storedNutrition = Mathf.Max(0f, storedNutrition - given);
        lastFeedVisualTick = Find.TickManager?.TicksGame ?? 0;

        RecordFluidIntake(eater, entry, units, ref recordedIncrement);

        if (entry?.isCum == true)
            ApplyLightCumstuffing(eater, units);

        if (storedNutrition <= 0.001f)
            ResetPool();

        return given;
    }

    void RecordFluidIntake(Pawn eater, FluidFeedEntry entry, float units, ref bool recordedIncrement)
    {
        if (eater == null || eater.records == null || eater.IsAnimal() || entry == null || entry.fluidDefName.NullOrEmpty())
            return;

        SexFluidDef sexFluid = DefDatabase<SexFluidDef>.GetNamedSilentFail(entry.fluidDefName);
        if (sexFluid == null) return;
        Fluid_Record_Mapping mapping = ReactionUtility.LookupFluid(sexFluid);
        if (mapping == null) return;

        if (!recordedIncrement)
        {
            recordedIncrement = true;
            if (mapping.numConsumedRecord != null)
                eater.records.Increment(mapping.numConsumedRecord);
            if (Cumpilation.Settings.EnableProgressingConsumptionThoughts)
                ReactionUtility.TryGiveThought(mapping, eater);
        }
        if (mapping.amountConsumedRecord != null && units > 0f)
            eater.records.AddTo(mapping.amountConsumedRecord, units);
    }

    void ApplyLightCumstuffing(Pawn eater, float units)
    {
        try
        {
            if (eater == null || units <= 0f || !StuffingUtility.CanBeStuffed(eater)) return;
            SexFluidDef cum = Cumpilation.DefOfs.Cum;
            if (cum == null || !StuffingUtility.CanStuff(cum)) return;
            float severityDelta = StuffingUtility.DetermineStuffingSeverity(eater, units * 0.5f, cum);
            if (severityDelta <= 0f) return;

            Hediff h = StuffingUtility.GetOrCreateStuffHediff(eater, cum);
            if (h == null) return;
            h.Severity = Mathf.Clamp01(h.Severity + Mathf.Min(0.03f, severityDelta));
            if (currentProducer != null)
                Cumpilation.Common.FluidUtility.StoreFluidSource(h, currentProducer, cum, units * 0.5f);
        }
        catch (Exception ex)
        {
            Log.Warning($"[MilkCum] Light cumstuffing on feed skipped: {ex.Message}");
        }
    }

    public void ApplyPostFeedThought(Pawn eater, bool forced, FluidFeedEntry entrySnapshot)
    {
        var memories = eater?.needs?.mood?.thoughts?.memories;
        if (memories == null) return;

        if (forced)
        {
            if (MilkCumDefOf.MilkCum_FluidFeedForced != null)
                memories.TryGainMemory(MilkCumDefOf.MilkCum_FluidFeedForced);
        }
        else if (MilkCumDefOf.MilkCum_FluidFeedVoluntary != null)
        {
            Thought_Memory mem = (Thought_Memory)ThoughtMaker.MakeThought(MilkCumDefOf.MilkCum_FluidFeedVoluntary);
            if (mem != null)
            {
                if (entrySnapshot?.isMilk == true && MilkCumDefOf.MilkCum_FluidFeedVoluntary.stages?.Count > 1)
                    mem.SetForcedStage(1);
                memories.TryGainMemory(mem);
            }
        }
    }

    public void DrainAndReclaim()
    {
        if (currentFluidDef != null && storedNutrition > 0.001f && Map != null)
        {
            FluidFeedEntry entry = GetEntryFor(currentFluidDef);
            float unitNut = UnitNutrition(currentFluidDef, entry);
            int totalUnits = Mathf.FloorToInt(storedNutrition / Math.Max(0.0001f, unitNut) + 0.0001f);
            int limit = Math.Max(1, currentFluidDef.stackLimit);
            while (totalUnits > 0)
            {
                int count = Math.Min(totalUnits, limit);
                totalUnits -= count;
                Thing stack = ThingMaker.MakeThing(currentFluidDef);
                stack.stackCount = count;
                CompShowProducer show = stack.TryGetComp<CompShowProducer>();
                if (show != null)
                {
                    show.producer = currentProducer;
                    show.producerKind = currentProducerKind ?? currentProducer?.kindDef;
                    show.milkQuality = -1f;
                }
                GenPlace.TryPlaceThing(stack, InteractionCell.IsValid ? InteractionCell : Position, Map, ThingPlaceMode.Near);
            }
        }
        ResetPool();
    }

    void ResetPool()
    {
        storedNutrition = 0f;
        currentFluidDef = null;
        currentProducer = null;
        currentProducerKind = null;
    }

    /// <summary>True if the pawn is wearing a hood/mask that blocks normal oral eating (nano locked hood, kitten masks, lockable oral blockers, or RJW oral blockers).</summary>
    public static bool IsMouthBlockedByApparel(Pawn pawn)
    {
        List<Apparel> worn = pawn?.apparel?.WornApparel;
        if (worn == null) return false;

        if (!NanoBodysuitUtility.CanQueryMouth(pawn)) return true;

        for (int i = 0; i < worn.Count; i++)
        {
            Apparel ap = worn[i];
            if (ap == null) continue;
            string dn = ap.def?.defName;
            if (dn == "LL_LivingLatexKittenMask" || dn == "LL_TransparentLivingLatexKittenMask")
                return true;

            Comp_LockableApparel lockComp = ap.TryGetComp<Comp_LockableApparel>();
            if (lockComp != null && lockComp.IsLocked && lockComp.LockProps.blocksOralWhenLocked)
                return true;

            if (ap.def is bondage_gear_def bgd && bgd.blocks_oral)
                return true;
        }
        return false;
    }

    protected override void DrawAt(Vector3 drawLoc, bool flip = false)
    {
        float baseY = AltitudeLayer.Building.AltitudeFor();
        bool active = IsFeedingActive;

        DrawLayer(active ? TexActive : TexIdle, drawLoc, baseY, Color.white);

        if (storedNutrition > 0.001f)
        {
            int level = Mathf.Clamp(Mathf.CeilToInt(FillRatio * 6f), 1, 6);
            DrawLayer(TexFill[level - 1], drawLoc, baseY + 0.02f, CurrentFluidColor());
        }

        DrawLayer(TexHose, drawLoc, baseY + 0.04f, Color.white);

        if (active && Find.TickManager != null)
        {
            int frame = (Find.TickManager.TicksGame / 6) % TexFlow.Length;
            DrawLayer(TexFlow[frame], drawLoc, baseY + 0.06f, CurrentFluidColor());
        }

        Comps_PostDraw();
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
        Matrix4x4 matrix = Matrix4x4.TRS(pos, Quaternion.identity, new Vector3(MachineDrawSize.x, 1f, MachineDrawSize.y));
        Graphics.DrawMesh(MeshPool.plane10, matrix, mat, 0, null, 0, _mpb);
    }

    public override string GetInspectString()
    {
        string baseStr = base.GetInspectString();
        var parts = new List<string>();
        if (!baseStr.NullOrEmpty()) parts.Add(baseStr);

        parts.Add("MilkCum.FluidFeedMachine.InspectNutrition".Translate(
            storedNutrition.ToString("F2"),
            maxNutrition.ToString("F2")));
        parts.Add("MilkCum.FluidFeedMachine.InspectFluid".Translate(
            currentFluidDef?.LabelCap ?? "MilkCum.LivingLatexTube.ProducerNone".Translate()));
        if (currentProducer != null)
            parts.Add("MilkCum.FluidFeedMachine.InspectProducer".Translate(currentProducer.LabelShort));
        return string.Join("\n", parts);
    }

    public override IEnumerable<Gizmo> GetGizmos()
    {
        foreach (Gizmo g in base.GetGizmos())
            yield return g;

        yield return new Command_Toggle
        {
            defaultLabel = "MilkCum.FluidFeedMachine.AutoRefuel".Translate(),
            defaultDesc = "MilkCum.FluidFeedMachine.AutoRefuelDesc".Translate(),
            icon = TexCommand.ForbidOff,
            isActive = () => allowAutoRefuel,
            toggleAction = () => allowAutoRefuel = !allowAutoRefuel,
        };

        yield return new Command_Toggle
        {
            defaultLabel = "MilkCum.FluidFeedMachine.AllowVoluntary".Translate(),
            defaultDesc = "MilkCum.FluidFeedMachine.AllowVoluntaryDesc".Translate(),
            icon = TexCommand.RearmTrap,
            isActive = () => allowVoluntaryUse,
            toggleAction = () => allowVoluntaryUse = !allowVoluntaryUse,
        };

        yield return new Command_Toggle
        {
            defaultLabel = "MilkCum.FluidFeedMachine.AllowPrisoner".Translate(),
            defaultDesc = "MilkCum.FluidFeedMachine.AllowPrisonerDesc".Translate(),
            icon = TexCommand.AttackMelee,
            isActive = () => allowPrisonerFeed,
            toggleAction = () => allowPrisonerFeed = !allowPrisonerFeed,
        };

        if (storedNutrition > 0.001f && currentFluidDef != null)
        {
            yield return new Command_Action
            {
                defaultLabel = "MilkCum.FluidFeedMachine.DrainReclaim".Translate(),
                defaultDesc = "MilkCum.FluidFeedMachine.DrainReclaimDesc".Translate(currentFluidDef.LabelCap),
                icon = ContentFinder<Texture2D>.Get("UI/Commands/PodEject", false) ?? TexCommand.RemoveRoutePlannerWaypoint,
                action = DrainAndReclaim,
            };
        }
    }

    public static Building_FluidFeedMachine FindBestMachineForPawn(Pawn pawn, bool forced)
    {
        Map map = pawn?.MapHeld;
        if (map?.listerBuildings == null) return null;
        Building_FluidFeedMachine best = null;
        float bestDist = float.MaxValue;
        List<Building> buildings = map.listerBuildings.allBuildingsColonist;
        for (int i = 0; i < buildings.Count; i++)
        {
            if (buildings[i] is not Building_FluidFeedMachine machine || machine.Destroyed || !machine.Spawned) continue;
            if (!machine.HasUsableFluidFor(pawn, forced)) continue;
            if (map.reservationManager.IsReserved(machine)) continue;
            if (!pawn.CanReach(machine.InteractionCell, Verse.AI.PathEndMode.OnCell, Danger.Some)) continue;
            float d = machine.Position.DistanceToSquared(pawn.PositionHeld);
            if (d < bestDist)
            {
                bestDist = d;
                best = machine;
            }
        }
        return best;
    }
}
