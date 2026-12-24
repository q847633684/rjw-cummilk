using HarmonyLib;
using MilkCum.Milk.SiblingBond;
using Verse;

namespace MilkCum.Compat;

/// <summary>#57–#62 RJW-Genes 软桥占位：未装基因 mod 时零影响。</summary>
public static class SiblingGenesCompat
{
    public static void ApplyPatches(Harmony harmony)
    {
        if (harmony == null) return;
        // #60 催情信息素拦截：待 RjwGenesCompat 挂接点扩展。
    }

    public static bool ShouldBlockPheromoneSocialBoost(Pawn target, Pawn source)
    {
        if (target == null || source == null || target == source) return false;
        if (!SiblingBondUtility.TryGetAdultSiblingPartner(target, out Pawn partner)) return false;
        if (SiblingBondUtility.GetBondStage(target, partner) < SiblingBondStage.Contracted) return false;
        return source != partner;
    }
}