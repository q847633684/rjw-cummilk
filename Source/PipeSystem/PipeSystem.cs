using HarmonyLib;
using Verse;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using System.Linq;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;
using PipeSystem;
namespace MilkCum.PipeSystem;
[StaticConstructorOnStartup]
internal static class ApplyPatches
{
    private static readonly Harmony Harmony;
    public static Dictionary<ThingDef, List<PipeNetDef>> pipeNets = new();
    private static string Pipe => "MilkCum_Pipe".Translate();
    private static string Tap => "MilkCum_Tap".Translate();
    private static string Hidden => "MilkCum_Hidden".Translate();
    private static string Valve => "MilkCum_Valve".Translate();


    static ApplyPatches()
    {
        Harmony = new Harmony("com.akaster.rimworld.mod.milkcum.pipe");
        if (Prefs.DevMode)
            Log.Message("[MilkCum] Vanilla Expanded Framework loaded; adding pipe systems.");
        AddResourceConversions();
        EventHelper.OnPostLoadLong += RegisterPipeNets;
        EventHelper.OnPostLoadLong += ResolveLang;
        EventHelper.OnPostLoadGame += AdjustContainerSize;
        EventHelper.OnPostNewGame += AdjustContainerSize;
        // 只挂本文件内的管道补丁，禁止 PatchAll 整个 MilkCum 程序集（避免与主入口重复挂载）
        new PatchClassProcessor(Harmony, typeof(Building_Milking_PlaceMilkThing_Patch)).Patch();
        new PatchClassProcessor(Harmony, typeof(ThingWithComps_DrawAt_Patch)).Patch();
        new PatchClassProcessor(Harmony, typeof(Alert_NoStorage_Patch)).Patch();
        PipeConvertMilkQualityStamp.TryApply(Harmony);
        PortablePumpBedDrainHelper.TryRouteToPipeNet = TryRouteBedsidePumpToPipeNet;
    }

    private static bool TryRouteBedsidePumpToPipeNet(Pawn wearer, Thing station, Thing thing)
    {
        if (!BuiltInPipeSystemToggle.IsEnabled) return false;
        if (station?.Map == null || thing?.def == null || !pipeNets.TryGetValue(thing.def, out List<PipeNetDef> allowedNets) || allowedNets.NullOrEmpty())
            return false;

        Map map = station.Map;
        CellRect searchRect = GenAdj.OccupiedRect(station).ExpandedBy(1);
        foreach (IntVec3 cell in searchRect)
        {
            if (!cell.InBounds(map)) continue;
            List<Thing> things = map.thingGrid.ThingsListAtFast(cell);
            for (int i = 0; i < things.Count; i++)
            {
                if (things[i] is not ThingWithComps twc) continue;
                PipeNet net = twc.GetPipeNetForThing(thing.def);
                if (net == null) continue;
                // BUG-10 残余：管网余量不足时按可容纳量部分入管（与 PlaceMilkThing 同口径），
                // 剩余堆叠交还调用方走站内储存/落地，不再整堆掉地上。
                int offer = Mathf.Min(thing.stackCount, Mathf.Max(0, Mathf.FloorToInt(net.AvailableCapacity + 1e-4f)));
                if (offer <= 0) continue;
                net.DistributeAmongStorage(offer, out float stored);
                int taken = Mathf.Clamp(Mathf.FloorToInt(stored + 1e-4f), 0, offer);
                thing.stackCount -= taken;
                if (thing.stackCount <= 0)
                {
                    thing.Destroy(DestroyMode.Vanish);
                    return true;
                }
                return false;
            }
        }
        return false;
    }
    public static void ResolveLang()
    {
        if (MilkCumDefOf.MilkCum_PipeNetworks != null)
            MilkCumDefOf.MilkCum_PipeNetworks.label = Lang.Join(Lang.Milk, Pipe);
        var taps = DefDatabase<DesignatorDropdownGroupDef>.GetNamedSilentFail("MilkCum_MilkTaps");
        if (taps != null) taps.label = Lang.Join(Lang.Milk, Tap);
        var pipes = DefDatabase<DesignatorDropdownGroupDef>.GetNamedSilentFail("MilkCum_MilkPipes");
        if (pipes != null) pipes.label = Lang.Join(Lang.Milk, Pipe);

        if (MilkCumDefOf.MilkCum_MilkTap != null) MilkCumDefOf.MilkCum_MilkTap.label = Lang.Join(Lang.Milk, Tap);
        if (MilkCumDefOf.MilkCum_HumanMilkTap != null) MilkCumDefOf.MilkCum_HumanMilkTap.label = Lang.Join(Lang.Human, Lang.Milk, Tap);
        if (MilkCumDefOf.MilkCum_MilkPipe != null) MilkCumDefOf.MilkCum_MilkPipe.label = Lang.Join(Lang.Milk, Pipe);
        if (MilkCumDefOf.MilkCum_UndergroundMilkPipe != null) MilkCumDefOf.MilkCum_UndergroundMilkPipe.label = Lang.Join(Hidden, Lang.Milk, Pipe);
        if (MilkCumDefOf.MilkCum_MilkValve != null) MilkCumDefOf.MilkCum_MilkValve.label = Lang.Join(Lang.Milk, Valve);
        if (MilkCumDefOf.MilkCum_MilkContainer != null) MilkCumDefOf.MilkCum_MilkContainer.label = Lang.Join(Lang.Milk, Lang.Container);

        var milkNet = DefDatabase<PipeNetDef>.GetNamedSilentFail("MilkCum_MilkNet");
        if (milkNet?.resource != null) milkNet.resource.name = Lang.Milk;
        var humanNet = DefDatabase<PipeNetDef>.GetNamedSilentFail("MilkCum_HumanMilkNet");
        if (humanNet?.resource != null) humanNet.resource.name = Lang.Join(Lang.Human, Lang.Milk);
    }
    public static void RegisterPipeNets()
    {
        List<ThingDef> milkingBuilding = DefDatabase<ThingDef>.AllDefs.Where(x => x.thingClass == typeof(Building_Milking)).ToList();
        // BUG-01：仅白名单管网注入 Building_Milking。原实现把除两个奶网外的全部第三方
        // PipeNetDef（水、燃料等）塞进所有挤奶建筑，污染第三方管网建筑组件。
        foreach (PipeNetDef def in DefDatabase<PipeNetDef>.AllDefs)
        {
            if (def.defName != "MilkCum_MilkNet" && def.defName != "MilkCum_HumanMilkNet") continue;
            foreach (ThingDef thingDef in milkingBuilding)
            {
                if (thingDef.comps.OfType<CompProperties_Resource>().Any(c => c.pipeNet == def)) continue;
                thingDef.comps.Add(new CompProperties_Resource { pipeNet = def });
            }
        }
        foreach (CompProperties_ConvertThingToResource compProperties_ConvertThingToResource in DefDatabase<ThingDef>.AllDefs.SelectMany(x => x.comps).Where(x => x is CompProperties_ConvertThingToResource).Cast<CompProperties_ConvertThingToResource>())
        {
            if (!pipeNets.ContainsKey(compProperties_ConvertThingToResource.thing)) { pipeNets[compProperties_ConvertThingToResource.thing] = new List<PipeNetDef>(); }
            pipeNets[compProperties_ConvertThingToResource.thing].AddDistinct(compProperties_ConvertThingToResource.pipeNet);
        }
        //Some only has convert to thing, like nutrient paste expanded
        foreach (CompProperties_ConvertResourceToThing compProperties_ConvertResourceToThing in DefDatabase<ThingDef>.AllDefs.SelectMany(x => x.comps).Where(x => x is CompProperties_ConvertResourceToThing).Cast<CompProperties_ConvertResourceToThing>())
        {
            if (!pipeNets.ContainsKey(compProperties_ConvertResourceToThing.thing)) { pipeNets[compProperties_ConvertResourceToThing.thing] = new List<PipeNetDef>(); }
            pipeNets[compProperties_ConvertResourceToThing.thing].AddDistinct(compProperties_ConvertResourceToThing.pipeNet);
        }
    }
    public static void AdjustContainerSize()
    {
        // Adjust milk container capacity dynamically
        if (MilkCumDefOf.MilkCum_MilkContainer == null) return;
        foreach (CompProperties_ResourceStorage comp in MilkCumDefOf.MilkCum_MilkContainer.comps.Where(x => x is CompProperties_ResourceStorage).Cast<CompProperties_ResourceStorage>())
        {
            foreach (KeyValuePair<ThingDef, List<PipeNetDef>> pair in pipeNets)
            {
                if (pair.Value.Contains(comp.pipeNet))
                {
                    comp.storageCapacity = Mathf.Max(comp.storageCapacity, pair.Key.stackLimit * 10);
                    break;
                }
            }
        }
    }
    public static void AddResourceConversions()
    {
        // 7.6：仅动物产出的原版 Milk 进入管道；人奶 MilkCum_HumanMilk 与精液 Cumpilation_Cum 均不进入管道，直接落格。
        ThingDef milkDef = DefDatabase<ThingDef>.GetNamedSilentFail("Milk");
        PipeNetDef milkNet = DefDatabase<PipeNetDef>.GetNamedSilentFail("MilkCum_MilkNet");
        if (milkDef == null || milkNet == null) return;
        if (MilkCumDefOf.MilkCum_MilkingPump?.comps != null)
            MilkCumDefOf.MilkCum_MilkingPump.comps.Add(new CompProperties_ConvertThingToResource { thing = milkDef, pipeNet = milkNet });
        if (MilkCumDefOf.MilkCum_MilkingElectric?.comps != null)
            MilkCumDefOf.MilkCum_MilkingElectric.comps.Add(new CompProperties_ConvertThingToResource { thing = milkDef, pipeNet = milkNet });
    }
    public static bool IsConnectedToPipeNetStorage(this ThingWithComps thing, PipeNetDef def)
    {
        foreach (CompResource compResource in thing.GetComps<CompResource>())
        {
            if (compResource.PipeNet != null && compResource.PipeNet.def == def)
            {
                return compResource.PipeNet.storages.Count > 0;
            }
        }
        return false;
    }
    public static PipeNet GetPipeNetForThing(this ThingWithComps thing, ThingDef thingDef)
    {
        if (!pipeNets.TryGetValue(thingDef, out List<PipeNetDef> allowedNets)) { return null; }
        // OPT-06：热路径避免 FirstOrDefault 闭包分配。
        foreach (CompResource res in thing.GetComps<CompResource>())
        {
            if (res.PipeNet == null || res.PipeNet.AvailableCapacity <= 0) continue;
            if (allowedNets?.Contains(res.PipeNet.def) == true) return res.PipeNet;
        }
        return null;
    }
    /// <summary>管网出液 ThingMaker 时盖中性质量 0.65（管网无质量轴）。见 记忆库/兼容.md。</summary>
    public static class PipeConvertMilkQualityStamp
    {
        [System.ThreadStatic] static bool stampNextMilk;

        public static void TryApply(Harmony harmony)
        {
            var makeThing = AccessTools.Method(typeof(ThingMaker), nameof(ThingMaker.MakeThing), new[] { typeof(ThingDef), typeof(ThingDef) });
            if (makeThing != null)
                harmony.Patch(makeThing, postfix: new HarmonyMethod(typeof(PipeConvertMilkQualityStamp), nameof(MakeThing_Postfix)));

            // VEF：出液为 CompConvertToThing（Props 名 ConvertResourceToThing）
            PatchConvertType(harmony, typeof(CompConvertToThing));
        }

        static void PatchConvertType(Harmony harmony, System.Type type)
        {
            if (type == null) return;
            foreach (var m in AccessTools.GetDeclaredMethods(type))
            {
                if (m == null || m.IsSpecialName) continue;
                string mn = m.Name;
                // 仅出液相关；不挂 CompTick，避免同帧误盖其它 MakeThing
                if (mn != "ConvertResourceToThing" && mn != "SpawnThing"
                    && mn.IndexOf("Convert", System.StringComparison.OrdinalIgnoreCase) < 0
                    && mn.IndexOf("Spawn", System.StringComparison.OrdinalIgnoreCase) < 0)
                    continue;
                if (m.GetParameters().Length > 4) continue;
                try
                {
                    harmony.Patch(m,
                        prefix: new HarmonyMethod(typeof(PipeConvertMilkQualityStamp), nameof(Convert_Prefix)),
                        postfix: new HarmonyMethod(typeof(PipeConvertMilkQualityStamp), nameof(Convert_Postfix)));
                }
                catch { /* 跳过不可补丁签名 */ }
            }
        }

        static void Convert_Prefix() => stampNextMilk = true;
        static void Convert_Postfix() => stampNextMilk = false;

        static void MakeThing_Postfix(Thing __result)
        {
            if (!stampNextMilk || __result == null) return;
            // MilkCumSettings 为 internal；未开质量时 Inspect/市价本就不读 milkQuality
            if (__result.def != MilkCumDefOf.MilkCum_HumanMilk
                && __result.def != DefDatabase<ThingDef>.GetNamedSilentFail("Milk"))
                return;
            var show = __result.TryGetComp<CompShowProducer>();
            if (show == null || show.milkQuality >= 0f) return;
            show.milkQuality = 0.65f;
        }
    }

    [HarmonyPatch(typeof(Building_Milking), nameof(Building_Milking.PlaceMilkThing))]
    public static class Building_Milking_PlaceMilkThing_Patch
    {
        /// <summary>人奶/精液不进管道（含关产主标签时）；动物奶才进管道。</summary>
        public static bool Prefix(Building_Milking __instance, ref Thing milkThing)
        {
            if (milkThing == null) return true;
            if (!BuiltInPipeSystemToggle.IsEnabled) return true;
            if (milkThing.def == MilkCumDefOf.MilkCum_HumanMilk) return true;
            if (milkThing.def?.defName == "Cumpilation_Cum") return true;
            if (milkThing.TryGetComp<CompShowProducer>() is CompShowProducer comp
                && comp.producer != null && comp.producer.RaceProps.Humanlike)
                return true;
            if (__instance.GetPipeNetForThing(milkThing.def) is PipeNet pipeNet)
            {
                int offer = Mathf.Min(milkThing.stackCount, Mathf.Max(0, Mathf.FloorToInt(pipeNet.AvailableCapacity + 1e-4f)));
                if (offer > 0)
                {
                    pipeNet.DistributeAmongStorage(offer, out float stored);
                    int taken = Mathf.Clamp(Mathf.FloorToInt(stored + 1e-4f), 0, offer);
                    milkThing.stackCount -= taken;
                }
                if (milkThing.stackCount <= 0) { milkThing.Destroy(DestroyMode.Vanish); return false; }
            }
            return true;
        }
    }
    /// <summary>为本模带 attachments 的建筑画附加图；用 Def 集合 O(1) 判重，避免每帧字符串比较。</summary>
    [HarmonyPatch(typeof(ThingWithComps), "DrawAt")]
    public static class ThingWithComps_DrawAt_Patch
    {
        static HashSet<ThingDef> _attachDefs;
        static HashSet<ThingDef> AttachDefs
        {
            get
            {
                if (_attachDefs != null) return _attachDefs;
                _attachDefs = new HashSet<ThingDef>();
                var pack = MilkCumMod.milkCumMod;
                if (pack == null) return _attachDefs;
                foreach (ThingDef d in DefDatabase<ThingDef>.AllDefs)
                {
                    if (ReferenceEquals(d.modContentPack, pack) && d.graphicData?.attachments != null)
                        _attachDefs.Add(d);
                }
                return _attachDefs;
            }
        }

        public static void Postfix(ThingWithComps __instance, Vector3 drawLoc, bool flip)
        {
            if (!AttachDefs.Contains(__instance.def)) return;
            foreach (GraphicData attachment in __instance.def.graphicData.attachments)
                attachment.Graphic.Draw(drawLoc, flip ? __instance.Rotation.Opposite : __instance.Rotation, __instance);
        }
    }
}
public class CompMultiResourceStorage : CompResourceStorage
{
    public override void PostExposeData()
    {
        // 键用管网 defName（勿用本地化 Resource.name）。不做旧键回填。
        string stableKey = "storedResource_" + (Props.pipeNet != null ? Props.pipeNet.defName : "Milk");
        Scribe_Values.Look(ref this.amountStored, stableKey, 0f, false);
        if (this.amountStored > this.Props.storageCapacity)
            this.amountStored = this.Props.storageCapacity;
        Scribe_Values.Look(ref this.ticksWithoutPower, "tickWithoutPower", 0, false);
        Scribe_Values.Look(ref this.markedForExtract, "markedForExtract", false, false);
        Scribe_Values.Look(ref this.markedForTransfer, "markedForTransfer", false, false);
        Scribe_Values.Look(ref this.markedForRefill, "markedForRefill", false, false);
    }
}
public class CompProperties_MultiResourceStorage : CompProperties_ResourceStorage
{
    public CompProperties_MultiResourceStorage()
    {
        this.compClass = typeof(CompMultiResourceStorage);
    }
}
[HarmonyPatch(typeof(Alert_NoStorage))]
public static class Alert_NoStorage_Patch
{
    /// <summary>
    /// Remove no storage alert for milking buildings
    /// </summary>
    /// <param name="__result"></param>
    [HarmonyPostfix]
    [HarmonyPatch(nameof(Alert_NoStorage.ThingsList))]
    public static void ThingsList_Postfix(ref List<Thing> __result)
    {
        __result.RemoveAll(x => x is Building_Milking);
    }
}
