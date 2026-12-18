using HarmonyLib;
using Verse;

namespace RDF.Biomes.Wildlife
{
    [HarmonyPatch(typeof(Pawn), "SpawnSetup")]
    public static class Patch_Pawn_SpawnSetup_RubberizedWildlife
    {
        public static void Postfix(Map map, bool respawningAfterLoad, Pawn __instance)
        {
            RubberizedWildlifeUtility.TryMarkWildSpawn(__instance, map);
        }
    }

    // 1.6 rendering hook confirmed from the user's Sized Apparel source reference.
    // Priority.Last makes the RDF texture the final body choice for marked RDF wildlife only.
    [HarmonyPatch(typeof(PawnRenderNode_Body), "GraphicFor")]
    [HarmonyPriority(Priority.Last)]
    public static class Patch_PawnRenderNode_Body_RubberizedWildlife
    {
        public static void Postfix(ref Graphic __result, Pawn pawn)
        {
            __result = RubberizedWildlifeUtility.RubberGraphicFor(pawn, __result);
        }
    }
}
