using HarmonyLib;
using BodyFluid.Core;
using rjw;
using Verse;

namespace BodyFluid.RJW;

/// <summary>
/// 人形 RJW 性行为年龄跟人形成年线。未满线视为 Child，满线视为 Adult。
/// 动物仍走 RJW 自己的 teenAge / 生育阶段。
/// </summary>
[HarmonyPatch(typeof(PawnExtensions), nameof(PawnExtensions.GetAgeCategory), new[] { typeof(Pawn) })]
public static class Patch_RjwSexAgeGate
{
    public static void Postfix(Pawn pawn, ref AgeCategory __result)
    {
        if (pawn?.RaceProps?.Humanlike != true || pawn.ageTracker == null) return;
        __result = pawn.ageTracker.AgeBiologicalYearsFloat >= BodyFluidSettings.HumanlikeAdultMinYears
            ? AgeCategory.Adult
            : AgeCategory.Child;
    }
}
