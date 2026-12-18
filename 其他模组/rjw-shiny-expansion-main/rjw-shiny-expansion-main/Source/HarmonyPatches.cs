using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using RJWQuirks;

namespace ShinyExpansion
{
    [StaticConstructorOnStartup]
    public static class HarmonyPatches
    {
        static HarmonyPatches()
        {
            var harmony = new Harmony("rjw.shiny.expansion");
            harmony.PatchAll();
        }
    }

    [HarmonyPatch(typeof(Pawn_NeedsTracker), "ShouldHaveNeed")]
    public static class Patch_ShouldHaveNeed
    {
        static void Postfix(Pawn ___pawn, NeedDef nd, ref bool __result)
        {
            if (ShinyExpansionDefOf.Latex == null) return;
            if (nd == ShinyExpansionDefOf.Latex && Need_LatexLover.HasLatexLoverQuirk(___pawn))
                __result = true;
        }
    }

    [HarmonyPatch(typeof(ThingComp_QuirkTracker), nameof(ThingComp_QuirkTracker.TryAdd))]
    public static class Patch_QuirkTracker_TryAdd
    {
        static void Postfix(ThingComp_QuirkTracker __instance, QuirkDef def, bool __result)
        {
            if (!__result) return;
            if (ShinyExpansionDefOf.LatexLover == null || def != ShinyExpansionDefOf.LatexLover) return;
            var pawn = __instance.parent as Pawn;
            if (pawn?.needs == null) return;
            pawn.needs.AddOrRemoveNeedsAsAppropriate();
        }
    }

    [HarmonyPatch(typeof(Pawn_JobTracker), nameof(Pawn_JobTracker.StartJob))]
    public static class Patch_StartJob_BlockWhileBound
    {
        static bool Prefix(Pawn ___pawn, Job newJob)
        {
            if (___pawn == null) return true;
            if (!Need_LatexLover.IsBoundInLatexVacbed(___pawn)) return true;
            if (ShinyExpansionDefOf.VacbedToy != null && newJob?.def == ShinyExpansionDefOf.VacbedToy)
                return true;
            return false;
        }
    }

    [HarmonyPatch(typeof(Pawn_JobTracker), nameof(Pawn_JobTracker.EndCurrentJob))]
    public static class Patch_EndCurrentJob_BlockWhileSealed
    {
        static bool Prefix(Pawn ___pawn)
        {
            if (___pawn == null) return true;
            if (!Need_LatexLover.IsBoundInLatexVacbed(___pawn)) return true;
            Building_LatexVacbed bed = Need_LatexLover.GetBoundVacbed(___pawn);
            if (bed == null || !bed.IsSealed)
                return true;
            return false;
        }
    }

    [HarmonyPatch(typeof(Pawn), nameof(Pawn.TryGetAttackVerb))]
    public static class Patch_BlockCombatWhileBound
    {
        static bool Prefix(Pawn __instance, ref Verb __result)
        {
            if (Need_LatexLover.IsBoundInLatexVacbed(__instance))
            {
                __result = null;
                return false;
            }
            return true;
        }
    }

    /// <summary>Hide sealed pawn — all RenderPawnAt overloads.</summary>
    [HarmonyPatch]
    public static class Patch_HideBoundPawn_Renderer
    {
        static System.Collections.Generic.IEnumerable<MethodBase> TargetMethods()
        {
            foreach (var m in AccessTools.GetDeclaredMethods(typeof(PawnRenderer)))
            {
                if (m != null && m.Name == "RenderPawnAt")
                    yield return m;
            }
        }

        static bool Prefix(PawnRenderer __instance)
        {
            Pawn pawn = null;
            var f = AccessTools.Field(typeof(PawnRenderer), "pawn");
            if (f != null)
                pawn = f.GetValue(__instance) as Pawn;
            if (pawn == null)
            {
                var prop = AccessTools.Property(typeof(PawnRenderer), "Pawn");
                if (prop != null)
                    pawn = prop.GetValue(__instance, null) as Pawn;
            }
            if (pawn != null && Need_LatexLover.IsBoundInLatexVacbed(pawn))
                return false;
            return true;
        }
    }


    /// <summary>Also skip protected Pawn.DrawAt if it still runs on some code paths.</summary>
    [HarmonyPatch]
    public static class Patch_HideBoundPawn_DrawAt
    {
        static bool Prepare()
        {
            return TargetMethod() != null;
        }

        static MethodBase TargetMethod()
        {
            return AccessTools.Method(typeof(Pawn), "DrawAt", new[] { typeof(Vector3), typeof(bool) });
        }

        static bool Prefix(Pawn __instance)
        {
            if (__instance != null && Need_LatexLover.IsBoundInLatexVacbed(__instance))
                return false;
            return true;
        }
    }

    /// <summary>
    /// Name labels use the pawn cell. On a 2×2 vacbed, CenterCell is biased to one quadrant.
    /// Redirect the label to the bed’s true footprint center while sealed.
    /// </summary>
    /// <summary>
    /// 1.6 signature is LabelDrawPosFor(Thing, float worldOffsetZ), not (Thing) alone.
    /// </summary>
    [HarmonyPatch(typeof(GenMapUI), nameof(GenMapUI.LabelDrawPosFor), new[] { typeof(Thing), typeof(float) })]
    public static class Patch_CenterSealedPawnLabel
    {
        static void Postfix(Thing thing, float worldOffsetZ, ref Vector2 __result)
        {
            if (thing is not Pawn pawn)
                return;
            if (!Need_LatexLover.IsBoundInLatexVacbed(pawn))
                return;

            Building_LatexVacbed bed = Need_LatexLover.GetBoundVacbed(pawn);
            if (bed == null || !bed.Spawned)
                return;

            // Same math as GenMapUI.LabelDrawPosFor, using the 2×2 true center
            Vector3 world = bed.TrueCenter();
            world.z += worldOffsetZ;
            Vector2 screen = (Vector2)Find.Camera.WorldToScreenPoint(world) / Prefs.UIScale;
            screen.y = (float)UI.screenHeight - screen.y;
            __result = screen;
        }
    }

    /// <summary>
    /// Latex remains Fabric/Woody/Leathery for apparel and buildings, but must not be
    /// chosen as stuff for any weapon (spawn, traders, or player crafting bills).
    /// </summary>
    [HarmonyPatch(typeof(GenStuff), nameof(GenStuff.AllowedStuffsFor))]
    public static class Patch_NoLatexWeaponStuff
    {
        static void Postfix(BuildableDef td, ref IEnumerable<ThingDef> __result)
        {
            if (__result == null || td == null)
                return;
            if (td is not ThingDef thingDef || !thingDef.IsWeapon)
                return;

            ThingDef latex = DefDatabase<ThingDef>.GetNamedSilentFail("Latex");
            if (latex == null)
                return;

            bool found = false;
            foreach (ThingDef s in __result)
            {
                if (s == latex)
                {
                    found = true;
                    break;
                }
            }
            if (!found)
                return;

            __result = ExcludeLatex(__result, latex);
        }

        static IEnumerable<ThingDef> ExcludeLatex(IEnumerable<ThingDef> source, ThingDef latex)
        {
            foreach (ThingDef s in source)
            {
                if (s != latex)
                    yield return s;
            }
        }
    }
}
