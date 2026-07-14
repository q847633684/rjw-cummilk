using HarmonyLib;
using MilkCum.Fluids.Shared.Comps;
using RimWorld;
using System.Collections;
using Verse;

namespace MilkCum.Integration.VNPE;

/// <summary>
/// Optional compatibility for VNPE nutrient tap conversion:
/// when output is dispensed from EM_HumanMilkNet, mark the item as human-sourced.
/// </summary>
internal static class VnpeNutrientPasteCompat
{
    public static void ApplyIfPossible(HarmonyLib.Harmony harmony)
    {
        if (harmony == null)
        {
            return;
        }

        var tapType = AccessTools.TypeByName("VNPE.Building_NutrientPasteTap");
        var target = AccessTools.Method(tapType, "TryDispenseFoodOverride");
        if (target == null)
        {
            Log.Message("[MilkCum][VNPECompat] Skipped: VNPE target method not found.");
            return;
        }

        harmony.Patch(target, postfix: new HarmonyMethod(typeof(VnpeNutrientPasteCompat), nameof(Postfix)));
        Log.Message("[MilkCum][VNPECompat] Patched VNPE.Building_NutrientPasteTap.TryDispenseFoodOverride.");
    }

    private static void Postfix(object __instance, ref Thing __result)
    {
        if (__instance == null || __result == null)
        {
            return;
        }

        var comp = __result.TryGetComp<CompShowProducer>();
        if (comp == null || comp.producer != null || comp.producerKind != null)
        {
            return;
        }

        object resourceComp = Traverse.Create(__instance).Field("resourceComp").GetValue()
            ?? Traverse.Create(__instance).Property("resourceComp").GetValue();
        if (resourceComp == null)
        {
            return;
        }

        object pipeNet = Traverse.Create(resourceComp).Property("PipeNet").GetValue()
            ?? Traverse.Create(resourceComp).Field("PipeNet").GetValue();
        if (pipeNet == null)
        {
            return;
        }

        Def pipeNetDef = Traverse.Create(pipeNet).Field("def").GetValue<Def>()
            ?? Traverse.Create(pipeNet).Property("def").GetValue<Def>();
        if (pipeNetDef?.defName != "EM_HumanMilkNet")
        {
            return;
        }

        Pawn producer = TryResolveProducerFromPipeNet(pipeNet);
        if (producer != null)
        {
            comp.producer = producer;
            comp.producerKind = producer.kindDef;
        }
        else
        {
            // fallback: keep "human-sourced" tag when exact producer cannot be traced.
            comp.producerKind = PawnKindDefOf.Colonist;
        }
    }

    private static Pawn TryResolveProducerFromPipeNet(object pipeNet)
    {
        if (pipeNet == null)
        {
            return null;
        }

        object storagesObj = Traverse.Create(pipeNet).Field("storages").GetValue()
            ?? Traverse.Create(pipeNet).Property("storages").GetValue();
        if (storagesObj is not IEnumerable storages)
        {
            return null;
        }

        Pawn best = null;
        foreach (object storage in storages)
        {
            if (storage == null)
            {
                continue;
            }

            ThingWithComps parent = Traverse.Create(storage).Field("parent").GetValue<ThingWithComps>()
                ?? Traverse.Create(storage).Property("parent").GetValue<ThingWithComps>();
            if (parent == null)
            {
                continue;
            }

            // Case 1: storage parent itself is a produced item holder with producer metadata.
            CompShowProducer parentProducer = parent.TryGetComp<CompShowProducer>();
            if (parentProducer?.producer?.RaceProps.Humanlike == true)
            {
                best = parentProducer.producer;
            }

            // Case 2: storage parent is a container building (e.g., onahole bed storage), inspect held items.
            if (parent is IThingHolder holder)
            {
                ThingOwner things = holder.GetDirectlyHeldThings();
                if (things == null)
                {
                    continue;
                }

                for (int i = things.Count - 1; i >= 0; i--)
                {
                    Thing t = things[i];
                    if (t == null)
                    {
                        continue;
                    }
                    CompShowProducer show = t.TryGetComp<CompShowProducer>();
                    if (show?.producer?.RaceProps.Humanlike == true)
                    {
                        best = show.producer;
                        break;
                    }
                }
            }
        }

        return best;
    }
}
