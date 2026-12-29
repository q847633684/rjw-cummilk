using System;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace MilkCum.Milk.HarmonyPatches;

[HarmonyPatch(typeof(HaulAIUtility))]
public static class HaulAIUtility_Patch
{
    /// <summary>补上原版漏掉的 IsValidStorageFor。1.7：HaulAIUtility 在 Verse.AI，签名含 Pawn 与 fitInStoreCell。</summary>
    [HarmonyPrefix]
    [HarmonyPatch(nameof(HaulAIUtility.HaulToCellStorageJob))]
    public static bool HaulToCellStorageJob_Prefix(ref Job __result, Pawn p, Thing t, IntVec3 storeCell, bool fitInStoreCell)
    {
        // Use safe try catch to avoid errors when other mods modify IsValidStorageFor
        try
        {
            if (t?.MapHeld == null || t.TryGetComp<MilkCum.Milk.Comps.CompShowProducer>() == null) return true;
            if (!storeCell.IsValidStorageFor(t.MapHeld, t))
            {
                __result = null;
                return false;
            }
            return true;
        }
        catch
        {
            return true;
        }
    }
}