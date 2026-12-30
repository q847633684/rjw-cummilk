using HarmonyLib;
using rjw;
using Verse;
using BodyFluid.Lactation;

namespace BodyFluid.RJW;

/// <summary>
/// 排精量仍由 RJW GetFluidAmount 计算；本补丁只在阴茎结果上乘解剖节点睾丸产量倍率。
/// </summary>
[HarmonyPatch(typeof(HediffComp_SexPart), nameof(HediffComp_SexPart.GetFluidAmount))]
public static class Patch_SexPart_GonadFluidYield
{
    [HarmonyPostfix]
    public static void Postfix(HediffComp_SexPart __instance, ref float __result)
    {
        if (__result <= 0f || __instance?.parent == null) return;
        Hediff parent = __instance.parent;
        Pawn pawn = parent.pawn;
        if (pawn == null || pawn.RaceProps?.Humanlike != true) return;
        if (!Genital_Helper.is_penis(parent)) return;

        Comp_PawnAnatomy anatomy = pawn.GetAnatomyComp();
        if (anatomy == null) return;
        if (!anatomy.HasActiveNodes)
            anatomy.SyncFromRjwParts();

        float mult = anatomy.GetTestisYieldMultiplier();
        if (mult < 0f) mult = 0f;
        if (System.Math.Abs(mult - 1f) <= 0.001f) return;
        __result *= mult;
    }
}
