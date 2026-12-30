using System.Collections.Generic;
using BodyFluid.Core;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

public class CompProperties_BedsideStationStorage : CompProperties
{
    public int maxStacks = 12;
    /// <summary>冷量满时腐败速度倍率（0 = 不腐败）。</summary>
    public float poweredRotFactor = 0f;
    /// <summary>断电后余冷从满掉到空所需游戏日数。</summary>
    public float coldBufferDays = 3f;
    /// <summary>通电后冷量从空充到满所需游戏小时数。</summary>
    public float coldChargeHours = 2f;

    public CompProperties_BedsideStationStorage()
    {
        compClass = typeof(Comp_BedsideStationStorage);
    }
}

/// <summary>
/// 床边集液站内置储存：只收本站便携泵排空路线的产出（不接受搬运放入，内容物不在地图上，搬运工不会取走）。
/// 通电充满冷量后按 <see cref="CompProperties_BedsideStationStorage.poweredRotFactor"/> 推进腐败（默认 0=不坏）；
/// 断电/关闭后冷量约 <see cref="CompProperties_BedsideStationStorage.coldBufferDays"/> 日线性衰减，腐败倍率随冷量回升。
/// 产主印章随物品保留；取出/食用走右键菜单，食用仍受产主名单限制。见 记忆库/要点.md。
/// </summary>
[StaticConstructorOnStartup]
public class Comp_BedsideStationStorage : ThingComp, IThingHolder
{
    static readonly Texture2D EjectIcon = ContentFinder<Texture2D>.Get("UI/Commands/PodEject");

    ThingOwner<Thing> innerContainer;
    /// <summary>0～1：满=冷藏，空=常温。断电后缓慢衰减。</summary>
    float coldCharge;
    /// <summary>站内按瓶装物折算后不足 1 件的液体余量（按液体种类），避免零头丢失。</summary>
    Dictionary<string, float> fluidRemainder = new Dictionary<string, float>();

    public CompProperties_BedsideStationStorage Props => (CompProperties_BedsideStationStorage)props;

    public ThingOwner<Thing> Container => innerContainer;
    public int StackCount => innerContainer?.Count ?? 0;

    /// <summary>内置储存占用比例（按堆数 / maxStacks），供地图液位条。</summary>
    public float StorageFill01 => Mathf.Clamp01(StackCount / (float)Mathf.Max(1, Props.maxStacks));

    public bool IsPowered
    {
        get
        {
            return BodyFluid.Lactation.BuildingPowerUtility.IsPowered(parent);
        }
    }

    /// <summary>当前腐败倍率：冷量满时用 poweredRotFactor，空时为 1。</summary>
    float CurrentRotFactor
    {
        get
        {
            float cold = Mathf.Clamp01(coldCharge);
            float powered = Mathf.Clamp01(Props.poweredRotFactor);
            return Mathf.Lerp(1f, powered, cold);
        }
    }

    public override void Initialize(CompProperties props)
    {
        base.Initialize(props);
        innerContainer ??= new ThingOwner<Thing>(this, false, LookMode.Deep);
    }

    public ThingOwner GetDirectlyHeldThings() => innerContainer;

    public void GetChildHolders(List<IThingHolder> outChildren)
    {
        ThingOwnerUtility.AppendThingHoldersFromThings(outChildren, GetDirectlyHeldThings());
    }

    /// <summary>能否整份并入现有堆叠（同产主同 Def 且未超堆叠上限）。</summary>
    bool CanMergeFully(Thing thing)
    {
        for (int i = 0; i < innerContainer.Count; i++)
        {
            Thing t = innerContainer[i];
            if (t.CanStackWith(thing) && t.stackCount + thing.stackCount <= t.def.stackLimit)
                return true;
        }
        return false;
    }

    static string RemainderKey(BodyFluid.Fluids.InfusedFluidKind kind, Pawn source)
        => ((int)kind) + ":" + (source?.thingIDNumber ?? 0);

    public float GetFluidRemainder(BodyFluid.Fluids.InfusedFluidKind kind)
    {
        if (fluidRemainder == null) return 0f;
        float sum = 0f;
        string prefix = ((int)kind) + ":";
        foreach (var kv in fluidRemainder)
            if (kv.Key != null && kv.Key.StartsWith(prefix))
                sum += Mathf.Max(0f, kv.Value);
        return sum;
    }

    public float GetFluidRemainder(BodyFluid.Fluids.InfusedFluidKind kind, Pawn source)
        => fluidRemainder != null && fluidRemainder.TryGetValue(RemainderKey(kind, source), out float v) ? Mathf.Max(0f, v) : 0f;

    public Pawn GetFluidRemainderSource(BodyFluid.Fluids.InfusedFluidKind kind)
    {
        if (fluidRemainder == null) return null;
        string prefix = ((int)kind) + ":";
        foreach (var kv in fluidRemainder)
        {
            if (kv.Key == null || !kv.Key.StartsWith(prefix) || kv.Value <= 0.00001f) continue;
            int colon = kv.Key.IndexOf(':');
            if (colon < 0 || !int.TryParse(kv.Key.Substring(colon + 1), out int id) || id == 0) continue;
            return FindProducerById(id);
        }
        return null;
    }

    public void SetFluidRemainder(BodyFluid.Fluids.InfusedFluidKind kind, float value, Pawn source)
    {
        fluidRemainder ??= new Dictionary<string, float>();
        string key = RemainderKey(kind, source);
        if (value <= 0.00001f)
        {
            fluidRemainder.Remove(key);
            return;
        }
        fluidRemainder[key] = value;
    }

    static Pawn FindProducerById(int id)
    {
        foreach (Pawn p in PawnsFinder.AllMapsWorldAndTemporary_AliveOrDead)
            if (p != null && p.thingIDNumber == id) return p;
        return null;
    }

    /// <summary>清掉产主缺失/无效的液体零头。</summary>
    public void PurgeProducerlessRemainders()
    {
        if (fluidRemainder == null || fluidRemainder.Count == 0) return;
        List<string> remove = null;
        foreach (var kv in fluidRemainder)
        {
            int colon = kv.Key?.IndexOf(':') ?? -1;
            Pawn src = null;
            if (colon >= 0 && int.TryParse(kv.Key.Substring(colon + 1), out int id) && id != 0)
                src = FindProducerById(id);
            if (kv.Value <= 0.00001f || !BodyFluid.Fluids.FluidProducerUtility.IsValidProducer(src))
                (remove ??= new List<string>()).Add(kv.Key);
        }
        if (remove == null) return;
        for (int i = 0; i < remove.Count; i++)
            fluidRemainder.Remove(remove[i]);
    }

    /// <summary>收入一份未生成的产出；满库或不可收时返回 false，由调用方落地。</summary>
    public bool TryAccept(Thing thing)
    {
        if (thing == null || thing.Destroyed || thing.Spawned || thing.holdingOwner != null)
            return false;
        if (!parent.Spawned || innerContainer == null)
            return false;
        if (innerContainer.Count >= Props.maxStacks && !CanMergeFully(thing))
            return false;
        return innerContainer.TryAdd(thing, true);
    }

    void UpdateColdCharge(int deltaTicks)
    {
        if (deltaTicks <= 0)
            return;
        coldCharge = BodyFluid.Lactation.ColdReserveUtility.TickCharge01(
            coldCharge, IsPowered, deltaTicks, Props.coldChargeHours, Props.coldBufferDays);
    }

    public override void CompTickRare()
    {
        base.CompTickRare();
        int rare = GenTicks.TickRareInterval;
        UpdateColdCharge(rare);
        if (innerContainer == null || innerContainer.Count == 0)
            return;
        int delta = GenMath.RoundRandom(rare * CurrentRotFactor);
        if (delta <= 0)
            return;
        for (int i = innerContainer.Count - 1; i >= 0; i--)
        {
            if (i >= innerContainer.Count)
                continue;
            Thing t = innerContainer[i];
            t.TryGetComp<CompRottable>()?.CompTickInterval(delta);
            if (t.Destroyed && innerContainer.Contains(t))
                innerContainer.Remove(t);
        }
    }

    public void DropAll()
    {
        if (innerContainer == null || innerContainer.Count == 0 || !parent.Spawned)
            return;
        innerContainer.TryDropAll(parent.Position, parent.Map, ThingPlaceMode.Near);
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        base.PostDeSpawn(map, mode);
        if (innerContainer != null && innerContainer.Count > 0 && map != null)
            innerContainer.TryDropAll(parent.Position, map, ThingPlaceMode.Near);
    }

    public override void PostDestroy(DestroyMode mode, Map previousMap)
    {
        base.PostDestroy(mode, previousMap);
        innerContainer?.ClearAndDestroyContents();
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Deep.Look(ref innerContainer, "emStationStorage", this);
        Scribe_Values.Look(ref coldCharge, "BodyFluid.StationColdCharge", 0f);
        Scribe_Collections.Look(ref fluidRemainder, "BodyFluid.StationFluidRemainderByProducer", LookMode.Value, LookMode.Value);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            fluidRemainder ??= new Dictionary<string, float>();
            PurgeProducerlessRemainders();
            innerContainer ??= new ThingOwner<Thing>(this, false, LookMode.Deep);
            coldCharge = Mathf.Clamp01(coldCharge);
        }
    }

    public override string CompInspectStringExtra()
    {
        string s = "BodyFluid.BedsideStationStorageInspect".Translate(StackCount, Props.maxStacks);
        if (StackCount <= 0)
            return s;
        // 通电满冷 → 通电预冷 → 断电余冷 → 断电无冷
        if (IsPowered && coldCharge >= 0.99f)
            s += "\n" + "BodyFluid.BedsideStationPreserving".Translate();
        else if (IsPowered)
        {
            float hoursLeft = (1f - coldCharge) * Mathf.Max(0.01f, Props.coldChargeHours);
            s += "\n" + "BodyFluid.BedsideStationChargingCold".Translate(hoursLeft.ToString("0.0"));
        }
        else if (coldCharge > 0.01f)
        {
            float daysLeft = coldCharge * Mathf.Max(0.01f, Props.coldBufferDays);
            s += "\n" + "BodyFluid.BedsideStationResidualCold".Translate(daysLeft.ToString("0.0"));
        }
        else
            s += "\n" + "BodyFluid.BedsideStationNotPreserving".Translate();
        return s;
    }

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo g in base.CompGetGizmosExtra())
            yield return g;
        if (StackCount == 0 || parent.Faction != Faction.OfPlayer)
            yield break;
        yield return new Command_Action
        {
            defaultLabel = "BodyFluid.BedsideStationDropAll".Translate(),
            defaultDesc = "BodyFluid.BedsideStationDropAllDesc".Translate(),
            icon = EjectIcon,
            action = DropAll
        };
    }

    public override IEnumerable<FloatMenuOption> CompFloatMenuOptions(Pawn selPawn)
    {
        foreach (FloatMenuOption o in base.CompFloatMenuOptions(selPawn))
            yield return o;
        if (selPawn == null || innerContainer == null || innerContainer.Count == 0)
            yield break;
        if (!selPawn.CanReach(parent, PathEndMode.Touch, Danger.Deadly))
        {
            yield return new FloatMenuOption("BodyFluid.BedsideStationTake".Translate(parent.LabelShort) + ": " + "NoPath".Translate().CapitalizeFirst(), null);
            yield break;
        }

        if (innerContainer.Count == 1)
        {
            Thing single = innerContainer[0];
            if (single != null)
            {
                yield return MakeTakeOption(selPawn, single);
                FloatMenuOption eatOpt = MakeEatOption(selPawn, single);
                if (eatOpt != null)
                    yield return eatOpt;
            }
            yield break;
        }

        var takeOptions = new List<FloatMenuOption>(innerContainer.Count);
        var eatOptions = new List<FloatMenuOption>(innerContainer.Count);
        for (int i = 0; i < innerContainer.Count; i++)
        {
            Thing t = innerContainer[i];
            if (t == null) continue;
            takeOptions.Add(MakeTakeOption(selPawn, t));
            FloatMenuOption eatOpt = MakeEatOption(selPawn, t);
            if (eatOpt != null)
                eatOptions.Add(eatOpt);
        }

        if (takeOptions.Count > 0)
        {
            yield return new FloatMenuOption(
                "BodyFluid.BedsideStationTakeSubmenu".Translate(takeOptions.Count),
                () => Find.WindowStack.Add(new FloatMenu(takeOptions)));
        }

        if (eatOptions.Count > 0)
        {
            yield return new FloatMenuOption(
                "BodyFluid.BedsideStationEatSubmenu".Translate(eatOptions.Count),
                () => Find.WindowStack.Add(new FloatMenu(eatOptions)));
        }
    }

    FloatMenuOption MakeTakeOption(Pawn selPawn, Thing target)
    {
        return new FloatMenuOption("BodyFluid.BedsideStationTake".Translate(target.LabelCap), () =>
        {
            Job job = JobMaker.MakeJob(BodyFluidDefOf.BodyFluid_TakeFromBedsideStation, parent, target);
            job.count = target.stackCount;
            selPawn.jobs.TryTakeOrderedJob(job, JobTag.Misc);
        });
    }

    FloatMenuOption MakeEatOption(Pawn selPawn, Thing target)
    {
        if (!target.def.IsIngestible || selPawn.needs?.food == null)
            return null;
        if (!selPawn.CanConsumeMilkProduct(target) || !FoodUtility.WillEat(selPawn, target, selPawn))
            return new FloatMenuOption("BodyFluid.BedsideStationEat".Translate(target.LabelCap) + ": " + "BodyFluid.BedsideStationNotAllowed".Translate(), null);
        return new FloatMenuOption("BodyFluid.BedsideStationEat".Translate(target.LabelCap), () =>
        {
            Job job = JobMaker.MakeJob(BodyFluidDefOf.BodyFluid_EatFromBedsideStation, parent, target);
            selPawn.jobs.TryTakeOrderedJob(job, JobTag.Misc);
        });
    }
}
