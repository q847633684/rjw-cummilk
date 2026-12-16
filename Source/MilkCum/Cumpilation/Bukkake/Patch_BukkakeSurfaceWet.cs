using HarmonyLib;
using RimWorld;
using Verse;

namespace Cumpilation.Bukkake;

[HarmonyPatch(typeof(BukkakeUtility), nameof(BukkakeUtility.CumOn))]
public static class Patch_BukkakeUtility_CumOn_SurfaceWet
{
    public static void Postfix(Pawn receiver, HediffDef splashDef, BodyPartRecord bodyPart)
    {
        if (receiver?.health == null) return;
        bool head = HediffComp_BukkakeSurfaceWet.IsHeadBodyPart(bodyPart);
        BukkakeSurfaceDryHelper.NotifySplash(receiver, head, !head, splashDef);
    }
}