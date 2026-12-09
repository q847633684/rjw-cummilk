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
    private static string Pipe => "EM_Pipe".Translate();
    private static string Tap => "EM_Tap".Translate();
    private static string Hidden => "EM_Hidden".Translate();
    private static string Valve => "EM_Valve".Translate();


    static ApplyPatches()
    {
        Harmony = new Harmony("com.akaster.rimworld.mod.equalmilking.pipe");
        Log.Message("[Equal Milking]: Vanilla Expanded Framework Loaded, Adding Pipe Systems...");
        AddResourceConversions();
        EventHelper.OnPostLoadLong += RegisterPipeNets;
        EventHelper.OnPostLoadLong += ResolveLang;
        EventHelper.OnPostLoadGame += AdjustContainerSize;
        EventHelper.OnPostNewGame += AdjustContainerSize;
        // 只挂本文件内的管道补丁，禁止 PatchAll 整个 MilkCum 程序集（会与主入口双挂）
        new PatchClassProcessor(Harmony, typeof(Building_Milking_PlaceMilkThing_Patch)).Patch();
        new PatchClassProcessor(Harmony, typeof(ThingWithComps_DrawAt_Patch)).Patch();
        new PatchClassProcessor(Harmony, typeof(Alert_NoStorage_Patch)).Patch();
    }
    public static void ResolveLang()
    {
        if (EMDefOf.EM_PipeNetworks != null)
            EMDefOf.EM_PipeNetworks.label = Lang.Join(Lang.Milk, Pipe);
        var taps = DefDatabase<DesignatorDropdownGroupDef>.GetNamedSilentFail("EM_MilkTaps");
        if (taps != null) taps.label = Lang.Join(Lang.Milk, Tap);
        var pipes = DefDatabase<DesignatorDropdownGroupDef>.GetNamedSilentFail("EM_MilkPipes");
        if (pipes != null) pipes.label = Lang.Join(Lang.Milk, Pipe);

        if (EMDefOf.EM_MilkTap != null) EMDefOf.EM_MilkTap.label = Lang.Join(Lang.Milk, Tap);
        if (EMDefOf.EM_HumanMilkTap != null) EMDefOf.EM_HumanMilkTap.label = Lang.Join(Lang.Human, Lang.Milk, Tap);
        if (EMDefOf.EM_MilkPipe != null) EMDefOf.EM_MilkPipe.label = Lang.Join(Lang.Milk, Pipe);
        if (EMDefOf.EM_UndergroundMilkPipe != null) EMDefOf.EM_UndergroundMilkPipe.label = Lang.Join(Hidden, Lang.Milk, Pipe);
        if (EMDefOf.EM_MilkValve != null) EMDefOf.EM_MilkValve.label = Lang.Join(Lang.Milk, Valve);
        if (EMDefOf.EM_MilkContainer != null) EMDefOf.EM_MilkContainer.label = Lang.Join(Lang.Milk, Lang.Container);

        var milkNet = DefDatabase<PipeNetDef>.GetNamedSilentFail("EM_MilkNet");
        if (milkNet?.resource != null) milkNet.resource.name = Lang.Milk;
        var humanNet = DefDatabase<PipeNetDef>.GetNamedSilentFail("EM_HumanMilkNet");
        if (humanNet?.resource != null) humanNet.resource.name = Lang.Join(Lang.Human, Lang.Milk);
    }
    public static void RegisterPipeNets()
    {
        List<ThingDef> milkingBuilding = DefDatabase<ThingDef>.AllDefs.Where(x => x.thingClass == typeof(Building_Milking)).ToList();
        foreach (PipeNetDef def in DefDatabase<PipeNetDef>.AllDefs)
        {
            foreach (ThingDef thingDef in milkingBuilding)
            {
                if (def.defName == "EM_MilkNet" || def.defName == "EM_HumanMilkNet") { continue; }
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
        if (EMDefOf.EM_MilkContainer == null) return;
        foreach (CompProperties_ResourceStorage comp in EMDefOf.EM_MilkContainer.comps.Where(x => x is CompProperties_ResourceStorage).Cast<CompProperties_ResourceStorage>())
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
        // 7.6：仅动物产出的原版 Milk 进入管道；人奶 EM_HumanMilk 与精液 Cumpilation_Cum 均不进入管道，直接落格。
        ThingDef milkDef = DefDatabase<ThingDef>.GetNamedSilentFail("Milk");
        PipeNetDef milkNet = DefDatabase<PipeNetDef>.GetNamedSilentFail("EM_MilkNet");
        if (milkDef == null || milkNet == null) return;
        if (EMDefOf.EM_MilkingPump?.comps != null)
            EMDefOf.EM_MilkingPump.comps.Add(new CompProperties_ConvertThingToResource { thing = milkDef, pipeNet = milkNet });
        if (EMDefOf.EM_MilkingElectric?.comps != null)
            EMDefOf.EM_MilkingElectric.comps.Add(new CompProperties_ConvertThingToResource { thing = milkDef, pipeNet = milkNet });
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
        if (!pipeNets.ContainsKey(thingDef)) { return null; }
        return thing.GetComps<CompResource>().FirstOrDefault(x => x.PipeNet?.AvailableCapacity > 0 && pipeNets[thingDef]?.Contains(x.PipeNet.def) == true)?.PipeNet;
    }
    [HarmonyPatch(typeof(Building_Milking), nameof(Building_Milking.PlaceMilkThing))]
    public static class Building_Milking_PlaceMilkThing_Patch
    {
        /// <summary>人奶/精液不进管道（含关产主标签时）；动物奶才进管道。</summary>
        public static bool Prefix(Building_Milking __instance, ref Thing milkThing)
        {
            if (milkThing == null) return true;
            if (milkThing.def == EMDefOf.EM_HumanMilk) return true;
            if (milkThing.def?.defName == "Cumpilation_Cum") return true;
            if (milkThing.TryGetComp<CompShowProducer>() is CompShowProducer comp
                && comp.producer != null && comp.producer.RaceProps.Humanlike)
                return true;
            if (__instance.GetPipeNetForThing(milkThing.def) is PipeNet pipeNet)
            {
                pipeNet.DistributeAmongStorage(milkThing.stackCount, out float stored);
                milkThing.stackCount -= Mathf.RoundToInt(stored);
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
                var pack = EqualMilkingMod.equalMilkingMod;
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
        if (this.amountStored > this.Props.storageCapacity)
        {
            this.amountStored = this.Props.storageCapacity;
        }
        // 存档键用管网 defName。Resource.name 会被改成当前语言的显示名，换语言后对不上旧档。
        string stableKey = "storedResource_" + (Props.pipeNet != null ? Props.pipeNet.defName : "Milk");
        if (Scribe.mode == LoadSaveMode.LoadingVars)
        {
            float loaded = float.NaN;
            Scribe_Values.Look(ref loaded, stableKey, float.NaN, false);
            if (float.IsNaN(loaded))
            {
                loaded = 0f;
                string legacyName = Props.Resource?.name?.Replace(" ", "_");
                if (!string.IsNullOrEmpty(legacyName))
                    Scribe_Values.Look(ref loaded, "storedResource_" + legacyName, 0f, false);
                if (loaded == 0f)
                {
                    string original = Props.pipeNet?.defName == "EM_HumanMilkNet" ? "EM_HumanMilk" : "Milk";
                    float fromOriginalName = 0f;
                    Scribe_Values.Look(ref fromOriginalName, "storedResource_" + original, 0f, false);
                    if (fromOriginalName != 0f) loaded = fromOriginalName;
                }
            }
            amountStored = loaded;
        }
        else
            Scribe_Values.Look(ref this.amountStored, stableKey, 0f, false);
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
