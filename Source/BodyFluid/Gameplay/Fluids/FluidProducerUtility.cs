using System.Collections.Generic;
using BodyFluid.Core;
using RimWorld;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Fluids;

/// <summary>
/// 液体产主统一规则：
/// 1. 产主有效 = 非空、未 Discarded、未 Destroyed（死亡但尸体仍在的小人仍算有效产主）。
/// 2. 转存（袋、腔室、床边站、对连溢出）只保留液体原本的产主，绝不用操作者/排出者/推送者/伴侣/穿戴者补上缺失的产主。
/// 3. 产主缺失或无效的液体不存入；已存在的无产主分项在读档后和使用前清掉。
/// 4. 生成时盖章（原生尿记排尿/推送者，泵产出记穿戴者/stampProducer）不属于转存补记，保持不变。
/// </summary>
public static class FluidProducerUtility
{
    /// <summary>产主是否有效。死亡小人只要未被销毁/丢弃仍视为有效。</summary>
    public static bool IsValidProducer(Pawn producer)
        => producer != null && !producer.Discarded && !producer.Destroyed;

    // ---------------- 无菌袋 ----------------

    /// <summary>清掉无菌袋里产主缺失/无效的分项；袋子本身保留（可能变空袋）。</summary>
    public static void PurgeProducerless(Comp_SterileBag bag)
    {
        var entries = bag?.EntriesForProducerPurge;
        if (entries == null || entries.Count == 0) return;
        bool removed = false;
        for (int i = entries.Count - 1; i >= 0; i--)
        {
            var e = entries[i];
            if (e == null || e.amount <= 0.0001f || !IsValidProducer(e.sourceProducer))
            {
                entries.RemoveAt(i);
                removed = true;
            }
        }
        if (removed) bag.ApplyDrawColor();
    }

    // ---------------- 身体腔室 ----------------

    /// <summary>清掉腔室里产主缺失/无效的灌注分项，并同步严重度（清空时移除 hediff）。</summary>
    public static void PurgeProducerless(HediffComp_FluidInfusion chamber)
    {
        var entries = chamber?.entries;
        if (entries == null || entries.Count == 0) return;
        bool removed = false;
        for (int i = entries.Count - 1; i >= 0; i--)
        {
            var e = entries[i];
            if (e == null || e.amount <= 0.0001f || !IsValidProducer(e.sourceProducer))
            {
                entries.RemoveAt(i);
                removed = true;
            }
        }
        if (removed) chamber.SyncSeverityFromEntries();
    }

    public static void PurgeProducerlessChambers(Pawn pawn)
    {
        if (pawn?.health?.hediffSet == null) return;
        PurgeProducerless(FluidInfusionUtility.TryGet(pawn, FluidInfusionChamber.Bladder));
        PurgeProducerless(FluidInfusionUtility.TryGet(pawn, FluidInfusionChamber.Womb));
        PurgeProducerless(FluidInfusionUtility.TryGet(pawn, FluidInfusionChamber.Anus));
    }

    // ---------------- 床边站零头 ----------------

    public static void PurgeProducerlessRemainders(Comp_BedsideStationStorage storage)
        => storage?.PurgeProducerlessRemainders();

    // ---------------- 体液物品 ----------------

    /// <summary>新生成后的宽限 tick：生成与盖章之间不会跨 tick，留足余量避免误删刚生成未盖章的物品。</summary>
    const int FreshGraceTicks = 250;

    static HashSet<ThingDef> deletableFluidItemDefs;
    static HashSet<ThingDef> cryoExemptDefs;
    static ThingDef bedsideStationDef;
    static bool bedsideStationDefResolved;

    static HashSet<ThingDef> CryoExemptDefs()
    {
        if (cryoExemptDefs != null) return cryoExemptDefs;
        var set = new HashSet<ThingDef>();
        void AddNamed(string n)
        {
            ThingDef d = DefDatabase<ThingDef>.GetNamedSilentFail(n);
            if (d != null) set.Add(d);
        }
        AddNamed("BodyFluid_FrozenBreastMilk");
        AddNamed("BodyFluid_FrozenSemenStraw");
        cryoExemptDefs = set;
        return set;
    }

    static ThingDef BedsideStationDef
    {
        get
        {
            if (!bedsideStationDefResolved)
            {
                bedsideStationDefResolved = true;
                bedsideStationDef = DefDatabase<ThingDef>.GetNamedSilentFail(PortablePumpBedDrainHelper.BedsideStationDefName);
            }
            return bedsideStationDef;
        }
    }

    /// <summary>
    /// 产主缺失/无效时允许销毁的体液物品。只列非商业/非冷冻体液及其直接注射封装；
    /// 豁免交易品/商业人奶（BodyFluid_HumanMilk 无产主即商队/事件商业来源）、冻存母乳（BodyFluid_FrozenBreastMilk）、
    /// 冻精管（BodyFluid_FrozenSemenStraw）、服装、全息钥匙、料理与动物奶制品。
    /// </summary>
    static HashSet<ThingDef> DeletableFluidItemDefs()
    {
        if (deletableFluidItemDefs != null) return deletableFluidItemDefs;
        var set = new HashSet<ThingDef>();
        void Add(ThingDef d) { if (d != null && !d.IsApparel) set.Add(d); }
        void AddNamed(string n) => Add(DefDatabase<ThingDef>.GetNamedSilentFail(n));
        Add(BodyFluidDefOf.BodyFluid_LivingLatex);
        AddNamed("Cumpilation_Cum");
        AddNamed("BodyFluid_GirlCum");
        AddNamed("BodyFluid_DonorInseminationSyringe");
        AddNamed("BodyFluid_SemenInjectionSyringe");
        deletableFluidItemDefs = set;
        return set;
    }

    public static bool IsDeletableFluidItemDef(ThingDef def)
        => def != null && DeletableFluidItemDefs().Contains(def);

    /// <summary>该物品是否为应销毁的无产主体液物品。</summary>
    public static bool ShouldDestroyProducerlessItem(Thing thing, int now)
    {
        if (thing == null || thing.Destroyed) return false;
        // 豁免冷冻样本与交易商业人奶
        if (CryoExemptDefs().Contains(thing.def)) return false;
        if (BodyFluidDefOf.BodyFluid_HumanMilk != null && thing.def == BodyFluidDefOf.BodyFluid_HumanMilk) return false;
        if (!IsDeletableFluidItemDef(thing.def)) return false;
        // 位于活跃液氮冻精罐内的样本一律豁免（含供体已故/离图冷冻保存场景）
        if (Building_CryoSemenBank.IsInActiveCryoBank(thing)) return false;
        var show = thing.TryGetComp<Comp_ShowProducer>();
        if (show == null) return false;
        if (IsValidProducer(show.producer)) return false;
        if (show.mixedProducer) return false;
        // 供体已故但保留种类印记的样本豁免（商业/遗留样本不凭空蒸发）
        if (show.producer == null && show.producerKind != null) return false;
        // 刚生成、可能尚未盖章：跳过，之后的扫描再判断
        if (show.craftedAtTick >= 0 && now - show.craftedAtTick < FreshGraceTicks && now >= show.craftedAtTick)
            return false;
        return true;
    }

    static readonly List<Thing> destroyScratch = new();
    static readonly List<IThingHolder> holderScratch = new();
    static readonly List<IThingHolder> childHoldersScratch = new();

    /// <summary>低频兜底清理失联无产主体液物品：仅扫描体液 Def、Pawn 库存、已登记储液建筑/床边站与商队，严禁扫全图 BuildingArtificial。</summary>
    public static void CleanupProducerlessItems()
    {
        if (Scribe.mode != LoadSaveMode.Inactive) return;
        if (Current.ProgramState != ProgramState.Playing) return;
        int now = Find.TickManager?.TicksGame ?? 0;
        destroyScratch.Clear();

        List<Map> maps = Find.Maps;
        if (maps != null)
        {
            ThingDef stationDef = BedsideStationDef;
            for (int m = 0; m < maps.Count; m++)
            {
                Map map = maps[m];
                if (map?.listerThings == null) continue;
                foreach (ThingDef fluidDef in DeletableFluidItemDefs())
                {
                    List<Thing> listed = map.listerThings.ThingsOfDef(fluidDef);
                    if (listed == null) continue;
                    for (int i = 0; i < listed.Count; i++)
                    {
                        Thing t = listed[i];
                        if (t != null && ShouldDestroyProducerlessItem(t, now)) destroyScratch.Add(t);
                    }
                }
                List<Pawn> holders = map.mapPawns?.AllPawns;
                if (holders != null)
                {
                    for (int i = 0; i < holders.Count; i++)
                        if (holders[i] != null) CollectHeld(holders[i], now);
                }
                // 仅扫床边集液站等已知储液建筑，严禁扫全图 BuildingArtificial
                if (stationDef != null)
                {
                    List<Thing> stations = map.listerThings.ThingsOfDef(stationDef);
                    if (stations != null)
                    {
                        for (int i = 0; i < stations.Count; i++)
                        {
                            var station = stations[i]?.TryGetComp<Comp_BedsideStationStorage>();
                            if (station != null) CollectHeld(station, now);
                        }
                    }
                }
            }
        }

        var caravans = Find.WorldObjects?.Caravans;
        if (caravans != null)
        {
            for (int c = 0; c < caravans.Count; c++)
            {
                var caravan = caravans[c];
                if (caravan == null) continue;
                CollectHeld(caravan, now);
            }
        }

        for (int i = 0; i < destroyScratch.Count; i++)
        {
            Thing t = destroyScratch[i];
            if (t == null || t.Destroyed) continue;
            try { t.Destroy(DestroyMode.Vanish); } catch { }
        }
        destroyScratch.Clear();
    }

    static void CollectHeld(IThingHolder root, int now)
    {
        holderScratch.Clear();
        holderScratch.Add(root);
        for (int h = 0; h < holderScratch.Count && h < 4096; h++)
        {
            ThingOwner held = null;
            try { held = holderScratch[h]?.GetDirectlyHeldThings(); } catch { }
            if (held == null) continue;
            for (int i = 0; i < held.Count; i++)
            {
                Thing t = held[i];
                if (t == null) continue;
                if (ShouldDestroyProducerlessItem(t, now)) destroyScratch.Add(t);
                if (t is IThingHolder child && !holderScratch.Contains(child)) holderScratch.Add(child);
            }
            // 小人身上的健康/携带等子持有者（复用静态 scratch，零堆分配）
            if (holderScratch[h] is Pawn pawn)
            {
                try
                {
                    childHoldersScratch.Clear();
                    pawn.GetChildHolders(childHoldersScratch);
                    for (int k = 0; k < childHoldersScratch.Count; k++)
                        if (childHoldersScratch[k] != null && !holderScratch.Contains(childHoldersScratch[k]))
                            holderScratch.Add(childHoldersScratch[k]);
                    childHoldersScratch.Clear();
                }
                catch { }
            }
        }
        holderScratch.Clear();
    }

    /// <summary>读档完成后：清理腔室与床边站零头（无菌袋在自身 PostLoadInit 清理）。</summary>
    public static void CleanupAfterLoad()
    {
        ThingDef stationDef = BedsideStationDef;
        List<Map> maps = Find.Maps;
        if (maps != null)
        for (int m = 0; m < maps.Count; m++)
        {
            Map map = maps[m];
            if (map == null) continue;
            foreach (Pawn p in map.mapPawns.AllPawns)
                PurgeProducerlessChambers(p);
            if (stationDef != null && map.listerThings != null)
            {
                List<Thing> stations = map.listerThings.ThingsOfDef(stationDef);
                if (stations != null)
                {
                    for (int i = 0; i < stations.Count; i++)
                    {
                        var st = stations[i]?.TryGetComp<Comp_BedsideStationStorage>();
                        if (st != null) PurgeProducerlessRemainders(st);
                    }
                }
            }
        }
        var caravans = Find.WorldObjects?.Caravans;
        if (caravans != null)
        {
            for (int c = 0; c < caravans.Count; c++)
            {
                var pawns = caravans[c]?.PawnsListForReading;
                if (pawns == null) continue;
                for (int i = 0; i < pawns.Count; i++)
                    PurgeProducerlessChambers(pawns[i]);
            }
        }
    }
}
