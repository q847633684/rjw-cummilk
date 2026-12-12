using System;
using System.Reflection;
using MilkCum.ACI.Core.Mod;
using HarmonyLib;
using RimWorld;
using Verse;

namespace MilkCum.ACI.Patches.Harmony;

public static class PreceptCleanupPatches
{
    [HarmonyPatch(typeof(Pawn_IdeoTracker), "SetIdeo")]
    public static class Patch_Pawn_IdeoTracker_SetIdeo
    {
        public static void Postfix(Pawn_IdeoTracker __instance, Ideo ideo)
        {
            if (pawnField?.GetValue(__instance) is Pawn pawn)
            {
                ClearCachesForPawn(pawn);
            }
        }
    }

    [HarmonyPatch(typeof(Ideo), "AddPrecept", new Type[]
    {
        typeof(Precept),
        typeof(bool),
        typeof(FactionDef),
        typeof(RitualPatternDef)
    })]
    public static class Patch_Ideo_AddPrecept
    {
        public static void Postfix(Ideo __instance)
        {
            ClearCachesForIdeo(__instance);
        }
    }

    [HarmonyPatch(typeof(Ideo), "RemovePrecept")]
    public static class Patch_Ideo_RemovePrecept
    {
        public static void Postfix(Ideo __instance)
        {
            ClearCachesForIdeo(__instance);
        }
    }

    [HarmonyPatch(typeof(Pawn), "Kill")]
    [HarmonyPriority(600)]
    public static class Patch_Pawn_Kill
    {
        public static void Postfix(Pawn __instance)
        {
            ClearCache(__instance);
        }
    }

    [HarmonyPatch(typeof(Pawn), "Destroy")]
    [HarmonyPriority(600)]
    public static class Patch_Pawn_Destroy
    {
        public static void Postfix(Pawn __instance)
        {
            ClearCache(__instance);
        }
    }

    private static readonly FieldInfo pawnField = AccessTools.Field(typeof(Pawn_IdeoTracker), "pawn");

    private static void ClearCachesForPawn(Pawn pawn)
    {
        ACIMod.PreceptHandler?.ClearCacheForPawn(pawn);
        ACIMod.RelationshipService?.InvalidateCacheForPawn(pawn);
    }

    private static void ClearCachesForIdeo(Ideo ideo)
    {
        foreach (Pawn item in PawnsFinder.AllMapsWorldAndTemporary_Alive)
        {
            if (item?.Ideo == ideo)
            {
                ClearCachesForPawn(item);
            }
        }
    }

    private static void ClearCache(Pawn pawn)
    {
        ACIMod.PreceptHandler?.ClearCacheForPawn(pawn);
    }
}
