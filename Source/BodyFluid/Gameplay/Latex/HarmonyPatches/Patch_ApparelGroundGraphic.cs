using HarmonyLib;
using RimWorld;
using Verse;

namespace BodyFluid.Latex;

/// <summary>
/// Ground apparel graphics are shared per def. Living latex lineage is per item,
/// so the ground draw swaps in a cached stylized graphic when lineage is set.
/// </summary>
[HarmonyPatch(typeof(Thing), nameof(Thing.Graphic), MethodType.Getter)]
public static class Patch_Thing_ApparelGroundLineageGraphic
{
    public static void Postfix(Thing __instance, ref Graphic __result)
    {
        if (__result == null || __instance is not Apparel apparel)
            return;
        Graphic stylized = LatexApparelVisualCache.StylizeGroundGraphic(__result, apparel);
        if (!ReferenceEquals(stylized, __result))
            __result = stylized;
    }
}
