using System.Reflection;
using HarmonyLib;
using MilkCum.Core;
using MilkCum.Milk.Helpers;
using RimWorld;
using Verse;

namespace MilkCum.Compat;

/// <summary>S16（Euclidean.s16.core）乳头环/夹/杠铃/乳贴/乳头震动器与乳井胸口饰品互斥。</summary>
public static class S16NippleJewelryCompat
{
    const string S16PackageId = "Euclidean.s16.core";

    public static void ApplyPatches(Harmony harmony)
    {
        if (harmony == null || !ModsConfig.IsActive(S16PackageId)) return;
        MethodInfo wear = AccessTools.Method(typeof(Pawn_ApparelTracker), "Wear");
        if (wear == null)
        {
            Log.Warning("[MilkCum] S16 nipple jewelry: Pawn_ApparelTracker.Wear not found.");
            return;
        }
        harmony.Patch(wear,
            prefix: new HarmonyMethod(typeof(S16NippleJewelryCompat), nameof(Wear_Prefix)),
            postfix: new HarmonyMethod(typeof(S16NippleJewelryCompat), nameof(Wear_Postfix)));
        MilkCumLog.DevMessage("[MilkCum] S16 nipple jewelry mutual exclusion active.");
    }

    static bool Wear_Prefix(Apparel newApparel, Pawn ___pawn, ref bool __result)
    {
        if (___pawn == null || newApparel?.def == null) return true;
        if (!MilkCumNippleJewelryHelper.IsS16ConflictingNippleApparel(newApparel.def)) return true;
        if (!MilkCumNippleJewelryHelper.PawnWearsMilkCumNippleJewelry(___pawn)) return true;
        __result = false;
        return false;
    }

    static void Wear_Postfix(Apparel newApparel, Pawn ___pawn)
    {
        if (___pawn == null || newApparel?.def == null) return;
        if (!MilkCumNippleJewelryHelper.IsMilkCumNippleJewelry(newApparel.def)) return;
        MilkCumNippleJewelryHelper.DropS16Conflicts(___pawn);
    }
}