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
        new PatchClassProcessor(Harmony, typeof(ThingWithComps_DrawAt_Patch)).Patch();
        new PatchClassProcessor(Harmony, typeof(Alert_NoStorage_Patch)).Patch();
        // 委托桥：入管逻辑直接挂到主程序集 Building_Milking.PlaceMilkThing（替换原 Harmony 补丁）。
        Building_Milking.TryPlaceMilkToPipeNet = RouteMilkingMilkToPipeNet;
        PipeConvertMilkQualityStamp.TryApply(Harmony);
    }

    /// <summary>动物挤奶站产出：动物奶进管道（部分入管）。人奶和人形产主不入管。</summary>
    private static bool RouteMilkingMilkToPipeNet(Building_Milking building, Thing milkThing)
    {
        if (milkThing == null || building == null) return false;
        if (building.def != MilkCumDefOf.MilkCum_AnimalMilkingStation) return false;
        if (!BuiltInPipeSystemToggle.IsEnabled) return false;
        if (milkThing.def == MilkCumDefOf.MilkCum_HumanMilk) return false;
        if (milkThing.def?.defName == "Cumpilation_Cum") return false;
        if (milkThing.TryGetComp<CompShowProducer>() is CompShowProducer comp
            && comp.producer != null && comp.producer.RaceProps.Humanlike)
            return false;
        if (building.GetPipeNetForThing(milkThing.def) is PipeNet pipeNet)
        {
            int offer = Mathf.Min(milkThing.stackCount, Mathf.Max(0, Mathf.FloorToInt(pipeNet.AvailableCapacity + 1e-4f)));
            if (offer > 0)
            {
                pipeNet.DistributeAmongStorage(offer, out float stored);
                int taken = Mathf.Clamp(Mathf.FloorToInt(stored + 1e-4f), 0, offer);
                milkThing.stackCount -= taken;
            }
            if (milkThing.stackCount <= 0) { milkThing.Destroy(DestroyMode.Vanish); return true; }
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
        if (MilkCumDefOf.MilkCum_MilkPipe != null) MilkCumDefOf.MilkCum_MilkPipe.label = Lang.Join(Lang.Milk, Pipe);
        if (MilkCumDefOf.MilkCum_UndergroundMilkPipe != null) MilkCumDefOf.MilkCum_UndergroundMilkPipe.label = Lang.Join(Hidden, Lang.Milk, Pipe);
        if (MilkCumDefOf.MilkCum_MilkValve != null) MilkCumDefOf.MilkCum_MilkValve.label = Lang.Join(Lang.Milk, Valve);
        if (MilkCumDefOf.MilkCum_MilkContainer != null) MilkCumDefOf.MilkCum_MilkContainer.label = Lang.Join(Lang.Milk, Lang.Container);

        var milkNet = DefDatabase<PipeNetDef>.GetNamedSilentFail("MilkCum_MilkNet");
        if (milkNet?.resource != null) milkNet.resource.name = Lang.Milk;
    }
    public static void RegisterPipeNets()
    {
        // 只有动物挤奶站接入动物奶管。人形挤奶台不进管网。
        PipeNetDef milkNetDef = DefDatabase<PipeNetDef>.GetNamedSilentFail("MilkCum_MilkNet");
        ThingDef animalStation = MilkCumDefOf.MilkCum_AnimalMilkingStation;
        if (milkNetDef != null && animalStation?.comps != null
            && !animalStation.comps.OfType<CompProperties_Resource>().Any(c => c.pipeNet == milkNetDef))
        {
            animalStation.comps.Add(new CompProperties_Resource { pipeNet = milkNetDef });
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
        // 仅动物挤奶站把原版 Milk 送进管道。人奶和精液落格。
        ThingDef milkDef = DefDatabase<ThingDef>.GetNamedSilentFail("Milk");
        PipeNetDef milkNet = DefDatabase<PipeNetDef>.GetNamedSilentFail("MilkCum_MilkNet");
        if (milkDef == null || milkNet == null) return;
        if (MilkCumDefOf.MilkCum_AnimalMilkingStation?.comps != null)
            MilkCumDefOf.MilkCum_AnimalMilkingStation.comps.Add(new CompProperties_ConvertThingToResource { thing = milkDef, pipeNet = milkNet });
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
