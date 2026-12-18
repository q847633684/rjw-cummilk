using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;

namespace RDF.Biomes.Wildlife
{
    /// <summary>
    /// Pawn.ButcherProducts is the vanilla individual-pawn butcher product generator.
    /// We run late and swap only the marked animal's species meat + hide after vanilla/modded
    /// quantity calculations, preserving every calculated stack count.
    /// </summary>
    [HarmonyPatch(typeof(Pawn), "ButcherProducts")]
    [HarmonyPriority(Priority.Last)]
    public static class Patch_Pawn_ButcherProducts_RubberizedResources
    {
        public static void Postfix(Pawn __instance, ref IEnumerable<Thing> __result)
        {
            if (__instance == null || __result == null ||
                !RubberizedWildlifeUtility.HasMarker(__instance))
                return;

            __result = RubberizedAnimalResourceUtility.ReplaceMarkedButcherProducts(__instance, __result);
        }
    }

    /// <summary>
    /// Vanilla shearing/milking output is generated inside CompHasGatherableBodyResource.Gathered.
    /// For a marked Muffalo only, temporarily swap that CompShearable's woolDef while Gathered runs.
    /// This preserves vanilla fullness, woolAmount, handler yield calculations and external multipliers.
    /// The shared CompProperties value is restored immediately in the postfix/finalizer.
    /// </summary>
    [HarmonyPatch(typeof(CompHasGatherableBodyResource), "Gathered")]
    [HarmonyPriority(Priority.First)]
    public static class Patch_Gathered_RubberizedMuffaloWool
    {
        public static void Prefix(CompHasGatherableBodyResource __instance, out ThingDef __state)
        {
            __state = null;

            if (!RubberizedAnimalResourceUtility.IsMarkedMuffaloShearing(__instance))
                return;

            CompProperties_Shearable shearProps = __instance.props as CompProperties_Shearable;
            ThingDef replacement = RubberizedAnimalResourceUtility.RubberizedWool;
            if (shearProps == null || replacement == null)
                return;

            __state = shearProps.woolDef;
            shearProps.woolDef = replacement;
        }

        public static void Postfix(CompHasGatherableBodyResource __instance, ThingDef __state)
        {
            Restore(__instance, __state);
        }

        public static System.Exception Finalizer(CompHasGatherableBodyResource __instance,
                                                 ThingDef __state,
                                                 System.Exception __exception)
        {
            Restore(__instance, __state);
            return __exception;
        }

        private static void Restore(CompHasGatherableBodyResource instance, ThingDef previous)
        {
            if (previous == null || instance == null)
                return;

            CompProperties_Shearable shearProps = instance.props as CompProperties_Shearable;
            if (shearProps != null)
                shearProps.woolDef = previous;
        }
    }
}
