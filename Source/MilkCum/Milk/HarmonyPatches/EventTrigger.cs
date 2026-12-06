using HarmonyLib;
using Verse;
using MilkCum.Milk.Helpers;
using RimWorld;
namespace MilkCum.Milk.HarmonyPatches;

[HarmonyPatch(typeof(Game))]
public static class Game_Patch
{
    // Add Custom Comps to Defs at game start
    [HarmonyPrefix]
    [HarmonyPatch(nameof(Game.InitNewGame))]
    public static void InitNewGame_Prefix()
    {
        EventHelper.TriggerPostNewGame();

    }
    // Postfix：地图/pawn 已读档后再跑存档兼容（审查 2.2；Prefix 时 PawnsFinder 为空）
    [HarmonyPostfix]
    [HarmonyPatch(nameof(Game.LoadGame))]
    public static void LoadGame_Postfix()
    {
        EventHelper.TriggerPostLoadGame();
    }
}
[HarmonyPatch(typeof(DefGenerator))]
public static class DefGenerator_Patch
{
    [HarmonyPrefix]
    [HarmonyPatch(nameof(DefGenerator.GenerateImpliedDefs_PreResolve))]
    public static void GenerateImpliedDefs_PreResolve_Prefix()
    {
        EventHelper.TriggerPostLoadLong();
    }
}