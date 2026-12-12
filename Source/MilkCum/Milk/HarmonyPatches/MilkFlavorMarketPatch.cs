using HarmonyLib;
using MilkCum.Milk.Comps;
using RimWorld;
using Verse;

namespace MilkCum.Milk.HarmonyPatches;

/// <summary>Alien 风味制品市价 ×1.15。</summary>
[HarmonyPatch(typeof(StatExtension), nameof(StatExtension.GetStatValue), typeof(Thing), typeof(StatDef), typeof(bool), typeof(int))]
public static class MilkFlavorMarketPatch
{
    [HarmonyPostfix]
    static void Postfix(Thing thing, StatDef stat, ref float __result)
    {
        if (stat != StatDefOf.MarketValue || thing == null) return;
        var show = thing.TryGetComp<CompShowProducer>();
        if (show?.flavorOrigin == MilkFlavorOrigin.Alien)
            __result *= 1.15f;
    }
}
