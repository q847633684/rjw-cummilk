using HarmonyLib;
using rjw;
using Verse;

namespace MilkCum.RJW;

[HarmonyPatch(typeof(Hediff_BasePregnancy), nameof(Hediff_BasePregnancy.PostBirth))]
public static class Patch_Hediff_BasePregnancy
{
    /// <summary>转发至 <see cref="RjwBirthHelper"/>；壳内无公式。</summary>
    [HarmonyPrefix]
    public static void PostBirth_Prefix(Pawn mother, Pawn baby)
    {
        RjwBirthHelper.NotifyPostBirth(mother, baby);
    }
}
