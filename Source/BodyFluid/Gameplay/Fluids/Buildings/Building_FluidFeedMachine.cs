using System;
using System.Collections.Generic;
using Cumpilation.Cumflation;
using Cumpilation.Reactions;
using BodyFluid.Core;
using RimWorld;
using rjw;
using UnityEngine;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Fluids;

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
/// (animal milk, human milk, cum, girl cum — never BodyFluid_LivingLatex).
/// Preserves producer stamps in a nutrition pool and follows unified Head port access rules
/// (AccessPolicy / AccessExecutor: unlocked hoods auto-open, locked headgear requires a keyholder).
/// </summary>
[StaticConstructorOnStartup]
public class Building_FluidFeedMachine : Building, IProducerFluidTank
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

    CompPowerTrader powerComp;
    CompBreakdownable breakdownComp;

    public float storedNutrition;
    public float maxNutrition = DefaultMaxNutrition;
    public ThingDef currentFluidDef;
    public Pawn currentProducer;
    public PawnKindDef currentProducerKind;
    public bool allowAutoRefuel = true;
    public bool AllowAutoRefuel { get => allowAutoRefuel; set => allowAutoRefuel = value; }
    public bool allowVoluntaryUse = true;
    public bool allowPrisonerFeed = true;
    /// <summary>4.8 动物奶管网自动补液开关（仅当外部 PipeSystem 存在且贴管时展示，绝不接收人奶/精液）。</summary>
    public bool autoPipeRefillAnimalMilk;

    /// <summary>4.8 跨模块外部奶管可用性检查委托（由 BodyFluid.PipeSystem 注入）。</summary>
    public static Func<Building_FluidFeedMachine, bool> ExternalPipeAvailableCheck;

    [Unsaved] int lastFeedVisualTick = -9999;

    public bool IsPowered => BuildingPowerUtility.IsPowered(this, checkBreakdown: true);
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
        ProducerFluidTankUi.ExposeProducer(ref currentProducer, ref currentProducerKind, "currentProducer", "currentProducerKind");
        ProducerFluidTankUi.ExposeAutoRefuel(ref allowAutoRefuel);
        Scribe_Values.Look(ref allowVoluntaryUse, "allowVoluntaryUse", true);
        Scribe_Values.Look(ref allowPrisonerFeed, "allowPrisonerFeed", true);
        Scribe_Values.Look(ref autoPipeRefillAnimalMilk, "autoPipeRefillAnimalMilk", false);
    }

    static bool IsAllowedExternalAnimalMilkDef(ThingDef milkDef)
    {
        if (milkDef == null) return false;
        if (BodyFluidDefOf.BodyFluid_HumanMilk != null && milkDef == BodyFluidDefOf.BodyFluid_HumanMilk) return false;
        if (BodyFluidDefOf.BodyFluid_LivingLatex != null && milkDef == BodyFluidDefOf.BodyFluid_LivingLatex) return false;
        if (BodyFluidDefOf.BodyFluid_AlienMilk != null && milkDef == BodyFluidDefOf.BodyFluid_AlienMilk) return false;
        string dn = milkDef.defName ?? "";
        if (dn.IndexOf("HumanMilk", StringComparison.OrdinalIgnoreCase) >= 0
            || dn.IndexOf("Cum", StringComparison.OrdinalIgnoreCase) >= 0
            || dn.IndexOf("Semen", StringComparison.OrdinalIgnoreCase) >= 0
            || dn.IndexOf("Latex", StringComparison.OrdinalIgnoreCase) >= 0)
            return false;
        return dn == "Milk";
    }

    /// <summary>4.8 外部管道补液校验：严格拒绝任何人奶与精液，仅允许动物奶（原版 Milk）在兼容当前储液池时补入。</summary>
    public bool CanAcceptExternalAnimalMilk(ThingDef milkDef)
    {
        if (!Spawned || Destroyed || !IsPowered) return false;
        if (!IsAllowedExternalAnimalMilkDef(milkDef)) return false;
        FluidFeedEntry entry = GetEntryFor(milkDef);
        if (entry == null || !entry.isMilk || entry.isCum || entry.isGirlCum) return false;
        float unitNut = UnitNutrition(milkDef, entry);
        if (NutritionRemaining < unitNut * 0.5f) return false;
        if (storedNutrition > 0.001f && currentFluidDef != null)
            return currentFluidDef == milkDef && currentProducer == null;
        return true;
    }

    /// <summary>4.8 外部管道向喂食机补入动物奶（amount 为动物奶份数），返回实际消耗份数。</summary>
    public float TryAcceptExternalAnimalMilk(ThingDef milkDef, float amount)
    {
        if (amount <= 0f || !CanAcceptExternalAnimalMilk(milkDef)) return 0f;
        FluidFeedEntry entry = GetEntryFor(milkDef);
        float unitNut = UnitNutrition(milkDef, entry);
        if (unitNut <= 0.0001f) return 0f;
        float maxUnits = NutritionRemaining / unitNut;
        float take = Mathf.Min(amount, maxUnits);
        if (take <= 0.0001f) return 0f;

        if (storedNutrition <= 0.001f)
        {
            currentFluidDef = milkDef;
            currentProducer = null;
            currentProducerKind = null;
        }
        storedNutrition = Mathf.Min(maxNutrition, storedNutrition + take * unitNut);
        return take;
    }

    public FluidFeedEntry GetEntryFor(ThingDef thingDef)
    {
        if (thingDef == null) return null;
        if (BodyFluidDefOf.BodyFluid_LivingLatex != null && thingDef == BodyFluidDefOf.BodyFluid_LivingLatex)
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
        if (BodyFluidDefOf.BodyFluid_LivingLatex != null && thing.def == BodyFluidDefOf.BodyFluid_LivingLatex)
            return false;
        Pawn prod = thing.TryGetComp<Comp_ShowProducer>()?.producer;
        if (BodyFluid.Compat.RjwGenesCompat.HasMilkPenis(prod) && BodyFluid.Compat.RjwGenesCompat.IsSemenProduct(thing))
            return false;

        FluidFeedEntry entry = GetEntryFor(thing.def);
        if (entry == null) return false;

        float unitNut = UnitNutrition(thing.def, entry);
        if (NutritionRemaining < unitNut * 0.5f) return false;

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

        Comp_ShowProducer show = thing.TryGetComp<Comp_ShowProducer>();
        if (storedNutrition <= 0.001f)
        {
            currentFluidDef = thing.def;
            currentProducer = show?.producer;
            currentProducerKind = show?.producerKind ?? currentProducer?.kindDef;
        }

        storedNutrition = Mathf.Min(maxNutrition, storedNutrition + take * unitNut);
        LatexCommonUtil.ConsumeThingStack(thing, take);
        return take;
    }

    public bool HasUsableFluidFor(Pawn eater, bool forced, Pawn operatorPawn = null)
    {
        if (eater?.needs?.food == null || !IsPowered) return false;
        if (storedNutrition <= 0.001f || currentFluidDef == null) return false;
        // 统一走三模块权限校验嘴部（未锁纳米衣自动开嘴；持钥强喂允许临时开嘴；锁死无钥拦截）
        Pawn actor = operatorPawn ?? eater;
        if (!BodyFluid.Lactation.AccessPolicy.CanUsePort(actor, eater, BodyFluid.Data.UnifiedBodyPort.Head, out _, bypassWillingness: forced))
            return false;
        if (!forced)
        {
            if (!allowVoluntaryUse) return false;
            FluidFeedEntry entry = GetEntryFor(currentFluidDef);
            bool milkOrGirlCum = entry?.isCum != true;
            if (!eater.CanReceiveProducerFluid(currentProducer, milkOrGirlCum)) return false;
        }
        else if (!allowPrisonerFeed && (eater.IsPrisonerOfColony || eater.IsSlaveOfColony))
        {
            return false;
        }
        return true;
    }

    public float FeedPulse(Pawn eater, bool forced, float nutritionWant, ref bool recordedIncrement, Pawn operatorPawn = null)
    {
        if (!HasUsableFluidFor(eater, forced, operatorPawn)) return 0f;
        Need_Food food = eater.needs.food;
        float gap = food.MaxLevel - food.CurLevel;
        if (gap <= 0.0001f) return 0f;

        float stomachMult = LatexAssimilationSystem.GetFluidNutritionBonusMultiplier(eater);
        float given = Mathf.Min(nutritionWant, Mathf.Min(storedNutrition, gap / stomachMult));
        if (given <= 0f) return 0f;

        FluidFeedEntry entry = GetEntryFor(currentFluidDef);
        float unitNut = UnitNutrition(currentFluidDef, entry);
        float units = given / Math.Max(0.0001f, unitNut);

        food.CurLevel = Mathf.Min(food.MaxLevel, food.CurLevel + given * stomachMult);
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
            Log.Warning($"[BodyFluid] Light cumstuffing on feed skipped: {ex.Message}");
        }
    }

    public void ApplyPostFeedThought(Pawn eater, bool forced, FluidFeedEntry entrySnapshot)
    {
        var memories = eater?.needs?.mood?.thoughts?.memories;
        if (memories == null) return;

        if (forced)
        {
            if (BodyFluidDefOf.BodyFluid_FluidFeedForced != null)
                memories.TryGainMemory(BodyFluidDefOf.BodyFluid_FluidFeedForced);
        }
        else if (BodyFluidDefOf.BodyFluid_FluidFeedVoluntary != null)
        {
            Thought_Memory mem = (Thought_Memory)ThoughtMaker.MakeThought(BodyFluidDefOf.BodyFluid_FluidFeedVoluntary);
            if (mem != null)
            {
                if (entrySnapshot?.isMilk == true && BodyFluidDefOf.BodyFluid_FluidFeedVoluntary.stages?.Count > 1)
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
            LatexCommonUtil.SpawnStampedStacks(
                currentFluidDef,
                totalUnits,
                InteractionCell.IsValid ? InteractionCell : Position,
                Map,
                currentProducer,
                currentProducerKind,
                LivingLatexLineage.None);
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

    /// <summary>True if the pawn is wearing a hood/mask that blocks normal oral eating (delegated to BodyPortResolver).</summary>
    public static bool IsMouthBlockedByApparel(Pawn pawn)
        => BodyFluid.Lactation.BodyPortResolver.IsMouthBlocked(pawn, out _);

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
        => LatexCommonUtil.DrawLayer(tex, pos, y, MachineDrawSize, color);

    public override string GetInspectString()
    {
        string baseStr = base.GetInspectString();
        var parts = new List<string>();
        if (!baseStr.NullOrEmpty()) parts.Add(baseStr);

        parts.Add("BodyFluid.FluidFeedMachine.InspectNutrition".Translate(
            storedNutrition.ToString("F2"),
            maxNutrition.ToString("F2")));
        parts.Add("BodyFluid.FluidFeedMachine.InspectFluid".Translate(
            currentFluidDef?.LabelCap ?? "BodyFluid.LivingLatexTube.ProducerNone".Translate()));
        if (currentProducer != null)
            parts.Add("BodyFluid.FluidFeedMachine.InspectProducer".Translate(currentProducer.LabelShort));
        return string.Join("\n", parts);
    }

    public override IEnumerable<Gizmo> GetGizmos()
    {
        foreach (Gizmo g in base.GetGizmos())
            yield return g;

        yield return ProducerFluidTankUi.AutoRefuelToggle(this, "BodyFluid.FluidFeedMachine.AutoRefuel", "BodyFluid.FluidFeedMachine.AutoRefuelDesc", TexCommand.ForbidOff);

        yield return new Command_Toggle
        {
            defaultLabel = "BodyFluid.FluidFeedMachine.AllowVoluntary".Translate(),
            defaultDesc = "BodyFluid.FluidFeedMachine.AllowVoluntaryDesc".Translate(),
            icon = TexCommand.RearmTrap,
            isActive = () => allowVoluntaryUse,
            toggleAction = () => allowVoluntaryUse = !allowVoluntaryUse,
        };

        yield return new Command_Toggle
        {
            defaultLabel = "BodyFluid.FluidFeedMachine.AllowPrisoner".Translate(),
            defaultDesc = "BodyFluid.FluidFeedMachine.AllowPrisonerDesc".Translate(),
            icon = TexCommand.AttackMelee,
            isActive = () => allowPrisonerFeed,
            toggleAction = () => allowPrisonerFeed = !allowPrisonerFeed,
        };

        if (ExternalPipeAvailableCheck != null && ExternalPipeAvailableCheck(this))
        {
            yield return new Command_Toggle
            {
                defaultLabel = "BodyFluid.FluidFeedMachine.AutoPipeAnimalMilk".Translate(),
                defaultDesc = "BodyFluid.FluidFeedMachine.AutoPipeAnimalMilkDesc".Translate(),
                icon = TexCommand.ForbidOff,
                isActive = () => autoPipeRefillAnimalMilk,
                toggleAction = () => autoPipeRefillAnimalMilk = !autoPipeRefillAnimalMilk,
            };
        }

        if (storedNutrition > 0.001f && currentFluidDef != null)
        {
            yield return new Command_Action
            {
                defaultLabel = "BodyFluid.FluidFeedMachine.DrainReclaim".Translate(),
                defaultDesc = "BodyFluid.FluidFeedMachine.DrainReclaimDesc".Translate(currentFluidDef.LabelCap),
                icon = DrainReclaimIcon,
                action = DrainAndReclaim,
            };
        }
    }

    static Texture2D _cachedDrainReclaimIcon;
    static Texture2D DrainReclaimIcon => _cachedDrainReclaimIcon ??= ContentFinder<Texture2D>.Get("UI/Commands/PodEject", false) ?? TexCommand.RemoveRoutePlannerWaypoint;

    public static Building_FluidFeedMachine FindBestMachineForPawn(Pawn pawn, bool forced, Pawn operatorPawn = null)
    {
        Map map = pawn?.MapHeld;
        if (map?.listerBuildings == null || BodyFluidDefOf.BodyFluid_FluidFeedMachine == null) return null;
        Building_FluidFeedMachine best = null;
        float bestDist = float.MaxValue;
        foreach (Building b in map.listerBuildings.AllBuildingsColonistOfDef(BodyFluidDefOf.BodyFluid_FluidFeedMachine))
        {
            if (b is not Building_FluidFeedMachine machine || machine.Destroyed || !machine.Spawned) continue;
            if (!machine.HasUsableFluidFor(pawn, forced, operatorPawn)) continue;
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
