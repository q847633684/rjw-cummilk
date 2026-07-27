using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Verse;
using RimWorld;
using UnityEngine;
using MilkCum.Core;
using MilkCum.Fluids.Shared.Comps;
using PipeSystem;
namespace MilkCum.PipeSystem;
[StaticConstructorOnStartup]
internal static class ApplyPatches
{
    private static readonly HarmonyLib.Harmony Harmony;
    public static Dictionary<ThingDef, List<PipeNetDef>> pipeNets = new();
    private static string Pipe => "EM_Pipe".Translate();
    private static string Tap => "EM_Tap".Translate();
    private static string Hidden => "EM_Hidden".Translate();
    private static string Valve => "EM_Valve".Translate();


    static ApplyPatches()
    {
        if (MilkCumSafeBoot.Enabled)
        {
            Harmony = null;
            return;
        }
        Harmony = new HarmonyLib.Harmony("com.akaster.rimworld.mod.equalmilking.pipe");
        Log.Message("[MilkCum]: Vanilla Expanded Framework Loaded, Adding Pipe Systems...");
        AddResourceConversions();
        EventHelper.OnPostLoadLong += RegisterPipeNets;
        EventHelper.OnPostLoadLong += ResolveLang;
        EventHelper.OnPostLoadGame += AdjustContainerSize;
        EventHelper.OnPostNewGame += AdjustContainerSize;
        // 勿 Harmony.PatchAll()：会把整个 MilkCum 程序集再打一遍（含 PostIngested 等），导致双重 postfix / 启动失败
        new PatchClassProcessor(Harmony, typeof(Building_Milking_PlaceMilkThing_Patch)).Patch();
        // DrawAt 与进图 SetAllGraphicsDirty 同窗；硬崩排查期默认不挂（功能仅附件绘制）。
        // new PatchClassProcessor(Harmony, typeof(ThingWithComps_DrawAt_Patch)).Patch();
        new PatchClassProcessor(Harmony, typeof(Alert_NoStorage_Patch)).Patch();
    }

    /// <summary>PipeNetDef / DesignatorDropdownGroupDef 不进主程序集 DefOf；缺 Def 时 Warning 早退，勿硬 GetNamed 炸启动。</summary>
    private static T GetOptionalDef<T>(string defName) where T : Def
    {
        T def = DefDatabase<T>.GetNamedSilentFail(defName);
        if (def == null)
            Log.Warning($"[MilkCum] PipeSystem: missing {typeof(T).Name} '{defName}'; related pipe setup skipped.");
        return def;
    }

    public static void ResolveLang()
    {
        if (MilkCumDefOf.EM_PipeNetworks != null)
            MilkCumDefOf.EM_PipeNetworks.label = Lang.Join(Lang.Milk, Pipe);

        DesignatorDropdownGroupDef taps = GetOptionalDef<DesignatorDropdownGroupDef>("EM_MilkTaps");
        if (taps != null)
            taps.label = Lang.Join(Lang.Milk, Tap);
        DesignatorDropdownGroupDef pipes = GetOptionalDef<DesignatorDropdownGroupDef>("EM_MilkPipes");
        if (pipes != null)
            pipes.label = Lang.Join(Lang.Milk, Pipe);

        if (MilkCumDefOf.EM_MilkTap != null) MilkCumDefOf.EM_MilkTap.label = Lang.Join(Lang.Milk, Tap);
        if (MilkCumDefOf.EM_HumanMilkTap != null) MilkCumDefOf.EM_HumanMilkTap.label = Lang.Join(Lang.Human, Lang.Milk, Tap);
        if (MilkCumDefOf.EM_MilkPipe != null) MilkCumDefOf.EM_MilkPipe.label = Lang.Join(Lang.Milk, Pipe);
        if (MilkCumDefOf.EM_UndergroundMilkPipe != null) MilkCumDefOf.EM_UndergroundMilkPipe.label = Lang.Join(Hidden, Lang.Milk, Pipe);
        if (MilkCumDefOf.EM_MilkValve != null) MilkCumDefOf.EM_MilkValve.label = Lang.Join(Lang.Milk, Valve);
        if (MilkCumDefOf.EM_MilkContainer != null) MilkCumDefOf.EM_MilkContainer.label = Lang.Join(Lang.Milk, Lang.Container);

        PipeNetDef milkNet = GetOptionalDef<PipeNetDef>("EM_MilkNet");
        if (milkNet?.resource != null)
            milkNet.resource.name = Lang.Milk;
        PipeNetDef humanMilkNet = GetOptionalDef<PipeNetDef>("EM_HumanMilkNet");
        if (humanMilkNet?.resource != null)
            humanMilkNet.resource.name = Lang.Join(Lang.Human, Lang.Milk);
    }
    public static void RegisterPipeNets()
    {
        // SilentFail：缺管网 Def 时跳过「排除自身」逻辑即可，勿硬 GetNamed。
        PipeNetDef ourMilkNet = DefDatabase<PipeNetDef>.GetNamedSilentFail("EM_MilkNet");
        PipeNetDef ourHumanMilkNet = DefDatabase<PipeNetDef>.GetNamedSilentFail("EM_HumanMilkNet");
        List<ThingDef> milkingBuilding = DefDatabase<ThingDef>.AllDefs.Where(x => x.thingClass == typeof(Building_Milking)).ToList();
        foreach (PipeNetDef def in DefDatabase<PipeNetDef>.AllDefs)
        {
            foreach (ThingDef thingDef in milkingBuilding)
            {
                if (def == ourMilkNet || def == ourHumanMilkNet) { continue; }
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
        if (MilkCumDefOf.EM_MilkContainer == null) return;
        foreach (CompProperties_ResourceStorage comp in MilkCumDefOf.EM_MilkContainer.comps.Where(x => x is CompProperties_ResourceStorage).Cast<CompProperties_ResourceStorage>())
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
        // 7.6：仅动物产出的原版 Milk 进入管道；人奶 EM_HumanMilk 与精液 Cumpilation_Cum 不进入管道，直接落格。
        ThingDef milkDef = DefDatabase<ThingDef>.GetNamedSilentFail("Milk");
        PipeNetDef milkNet = GetOptionalDef<PipeNetDef>("EM_MilkNet");
        if (milkDef == null || milkNet == null)
        {
            Log.Warning("[MilkCum] PipeSystem: missing Milk ThingDef and/or EM_MilkNet; skip milking pump resource conversion.");
            return;
        }
        if (MilkCumDefOf.EM_MilkingPump == null || MilkCumDefOf.EM_MilkingElectric == null)
        {
            Log.Warning("[MilkCum] PipeSystem: missing EM_MilkingPump / EM_MilkingElectric; skip milking pump resource conversion.");
            return;
        }
        MilkCumDefOf.EM_MilkingPump.comps.Add(new CompProperties_ConvertThingToResource { thing = milkDef, pipeNet = milkNet });
        MilkCumDefOf.EM_MilkingElectric.comps.Add(new CompProperties_ConvertThingToResource { thing = milkDef, pipeNet = milkNet });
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
        /// <summary>人奶（有 producer 且为人形）不进管道/大桶，直接放置；仅动物奶进入管道。</summary>
        public static bool Prefix(Building_Milking __instance, ref Thing milkThing)
        {
            if (milkThing.TryGetComp<CompShowProducer>() is CompShowProducer comp && comp.producer != null && comp.producer.RaceProps.Humanlike)
                return true; // 人奶：不送管道，保持原方法放置到地上。
            if (__instance.GetPipeNetForThing(milkThing.def) is PipeNet pipeNet)
            {
                pipeNet.DistributeAmongStorage(milkThing.stackCount, out float stored);
                milkThing.stackCount -= (int)stored;
                if (milkThing.stackCount <= 0) { milkThing.Destroy(DestroyMode.Vanish); return false; }
            }
            return true;
        }
    }
    /// <summary>
    /// Actually draw the damn attachments
    /// </summary>
    [HarmonyPatch(typeof(ThingWithComps), "DrawAt")]
    public static class ThingWithComps_DrawAt_Patch
    {
        public static void Postfix(ThingWithComps __instance, Vector3 drawLoc, bool flip)
        {
            try
            {
                if (MilkCumMod.milkCumMod == null || __instance?.def == null) return;
                if (__instance.def.modContentPack?.Name != MilkCumMod.milkCumMod.Name) return;
                var attachments = __instance.def.graphicData?.attachments;
                if (attachments == null) return;
                foreach (GraphicData attachment in attachments)
                {
                    if (attachment?.Graphic == null) continue;
                    attachment.Graphic.Draw(drawLoc, flip ? __instance.Rotation.Opposite : __instance.Rotation, __instance);
                }
            }
            catch (Exception ex)
            {
                Log.WarningOnce($"[MilkCum] DrawAt attachment failed: {ex.Message}", __instance?.thingIDNumber ?? 0);
            }
        }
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
