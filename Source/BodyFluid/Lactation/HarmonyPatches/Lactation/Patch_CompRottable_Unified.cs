using System.Collections.Generic;
using System.Reflection;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Gear;
using HarmonyLib;
using RimWorld;
using Verse;

namespace BodyFluid.Lactation;

/// <summary>
/// Unified CompRottable.TickInterval patch:
/// - Freezes rot while stored in an active cryo semen bank.
/// - Halves rot speed for fungoid-origin milk products.
/// </summary>
[HarmonyPatch]
public static class Patch_CompRottable_Unified
{
    static HashSet<ThingDef> _showProducerDefs;

    static HashSet<ThingDef> ShowProducerDefs
    {
        get
        {
            if (_showProducerDefs != null) return _showProducerDefs;
            var all = DefDatabase<ThingDef>.AllDefsListForReading;
            var set = new HashSet<ThingDef>();
            if (all == null || all.Count == 0) return set;
            for (int i = 0; i < all.Count; i++)
            {
                ThingDef def = all[i];
                if (def != null && def.GetCompProperties<CompProperties_ShowProducer>() != null)
                    set.Add(def);
            }
            _showProducerDefs = set;
            return _showProducerDefs;
        }
    }

    static MethodBase TargetMethod()
        => AccessTools.Method(typeof(CompRottable), "TickInterval", new[] { typeof(int) });

    static bool Prepare() => TargetMethod() != null;

    [HarmonyPrefix]
    static bool Prefix(CompRottable __instance, out float __state)
    {
        if (Building_CryoSemenBank.HasAnyActiveBank)
        {
            Thing parent = __instance.parent;
            if (parent != null && parent.Spawned && parent.Map != null
                && Building_CryoSemenBank.IsCellInActiveCryoBank(parent.Map, parent.Position))
            {
                __state = -1f;
                return false;
            }
        }
        __state = __instance.RotProgress;
        return true;
    }

    [HarmonyPostfix]
    static void Postfix(CompRottable __instance, float __state)
    {
        if (__state < 0f) return;
        Thing parent = __instance.parent;
        if (parent?.def == null || !ShowProducerDefs.Contains(parent.def)) return;
        var show = parent.TryGetComp<Comp_ShowProducer>();
        if (show?.flavorOrigin != MilkFlavorOrigin.Fungoid) return;
        float delta = __instance.RotProgress - __state;
        if (delta <= 0f) return;
        __instance.RotProgress = __state + delta * 0.5f;
    }
}
