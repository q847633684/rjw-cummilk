using HarmonyLib;
using RimWorld;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;

namespace BodyFluid.Gear;

/// <summary>
/// Unified dispatcher for ApparelGraphicRecordGetter.TryGetGraphicApparel (replaces 4 separate patches).
/// Runs nano bodysuit &amp; gag prefixes, then realistic visuals &amp; transparent pump/active-latex postfixes.
/// </summary>
[HarmonyPatch(typeof(ApparelGraphicRecordGetter), nameof(ApparelGraphicRecordGetter.TryGetGraphicApparel))]
public static class Patch_ApparelGraphic_Unified
{
    public static bool Prefix(Apparel apparel, BodyTypeDef bodyType, ref bool __result, ref ApparelGraphicRecord rec)
    {
        if (!Patch_NanoBodysuitGraphic.TryHandlePrefix(apparel, bodyType, ref __result, ref rec))
            return false;
        if (!BodyFluid.RJW.GagApparelGraphicPatch.TryHandlePrefix(apparel, ref __result, ref rec))
            return false;
        return true;
    }

    [HarmonyPriority(Priority.Last)]
    public static void Postfix(Apparel apparel, ref ApparelGraphicRecord rec, ref bool __result)
    {
        Patch_ApparelGraphic_RealisticVisuals.ApplyPostfix(apparel, ref rec, ref __result);
        Patch_ApparelGraphicRecordGetter_PortablePumpTransparent.ApplyPostfix(apparel, ref rec, ref __result);
    }
}
