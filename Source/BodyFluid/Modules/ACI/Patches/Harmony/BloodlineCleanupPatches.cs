using BodyFluid.ACI.Core.Mod;
using BodyFluid.ACI.Core.Utilities;
using BodyFluid.ACI.Systems.Genetics;
using HarmonyLib;
using Verse;

namespace BodyFluid.ACI.Patches.Harmony;

public static class BloodlineCleanupPatches
{
    [HarmonyPatch(typeof(Pawn), "Kill")]
    [HarmonyPriority(600)]
    public static class Patch_Pawn_Kill
    {
        public static void Postfix(Pawn __instance)
        {
            CleanupPawnData(__instance);
        }
    }

    [HarmonyPatch(typeof(Pawn), "Destroy")]
    [HarmonyPriority(600)]
    public static class Patch_Pawn_Destroy
    {
        public static void Postfix(Pawn __instance)
        {
            CleanupPawnData(__instance);
            if (__instance != null)
            {
                Find.World?.GetComponent<BloodlineGeneWorldData>()?.DeregisterPawn(__instance);
            }
        }
    }

    [HarmonyPatch(typeof(Pawn), "Discard")]
    [HarmonyPriority(600)]
    public static class Patch_Pawn_Discard
    {
        public static void Postfix(Pawn __instance)
        {
            CleanupPawnData(__instance);
        }
    }

    private static void CleanupPawnData(Pawn pawn)
    {
        if (pawn != null)
        {
            BloodlineUtility.RemovePawnFromTracking(pawn);
            ACIMod.PreceptHandler?.ClearCacheForPawn(pawn);
            ACIMod.RelationshipService?.InvalidateCacheForPawn(pawn);
        }
    }
}
