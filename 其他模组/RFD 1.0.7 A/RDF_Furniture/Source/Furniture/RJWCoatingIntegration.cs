using System;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace RDF.Furniture.RJWIntegration
{
    // Loaded only when RimJobWorld is active. This mirrors the already-working
    // RDF Genes Rubber Genitalia integration: RJW asks rjw.std.IsImmune before
    // transmitting an STD, and a fully sealed RDF coating answers immune.
    [StaticConstructorOnStartup]
    public static class RDFCoatingRJWBootstrap
    {
        private static MentalStateDef cachedRandomRapeMentalState;
        private static bool randomRapeMentalStateResolved;

        private static MentalStateDef RandomRapeMentalState
        {
            get
            {
                if (!randomRapeMentalStateResolved)
                {
                    randomRapeMentalStateResolved = true;
                    cachedRandomRapeMentalState = DefDatabase<MentalStateDef>.GetNamedSilentFail("RandomRape");
                }
                return cachedRandomRapeMentalState;
            }
        }

        static RDFCoatingRJWBootstrap()
        {
            try
            {
                Harmony harmony = new Harmony("rdf.rubberdollfactory.furniture.coating.rjw");
                Type stdType = AccessTools.TypeByName("rjw.std");
                MethodInfo target = stdType != null ? AccessTools.Method(stdType, "IsImmune") : null;
                MethodInfo postfix = AccessTools.Method(typeof(RDFCoatingRJWBootstrap), "STDIsImmunePostfix");

                if (target != null && postfix != null)
                {
                    harmony.Patch(target, postfix: new HarmonyMethod(postfix));
                    Log.Message("[RDF Furniture] Full Liquid Latex coating RJW STD immunity bridge loaded.");
                }
                else
                {
                    Log.Warning("[RDF Furniture] RJW is active but rjw.std.IsImmune was not found; generic full-coating disease cleanup remains active.");
                }

                PatchTurretTargetingAndFullConstraintProtection(harmony);
                PatchDollSealApparelBlocking(harmony);
                PatchDollSealExternalThoughtSuppression(harmony);
            }
            catch (Exception ex)
            {
                Log.Warning("[RDF Furniture] Could not initialize RJW full-coating STD immunity bridge: " + ex.Message);
            }
        }

        private static void PatchTurretTargetingAndFullConstraintProtection(Harmony harmony)
        {
            MethodInfo turretValidTarget = AccessTools.Method(typeof(Building_TurretGun), "IsValidTarget", new Type[] { typeof(Thing) });
            MethodInfo turretPostfix = AccessTools.Method(typeof(RDFCoatingRJWBootstrap), "TurretIsValidTargetPostfix");
            if (turretValidTarget != null && turretPostfix != null)
            {
                harmony.Patch(turretValidTarget, postfix: new HarmonyMethod(turretPostfix));
                Log.Message("[RDF Furniture] Arousal Turret target-status filter loaded.");
            }
            else
            {
                Log.Warning("[RDF Furniture] Building_TurretGun.IsValidTarget was not found; Arousal Turret status target filtering is unavailable.");
            }

            MethodInfo threatDisabled = AccessTools.Method(typeof(Pawn), "ThreatDisabled");
            MethodInfo threatPostfix = AccessTools.Method(typeof(RDFCoatingRJWBootstrap), "ThreatDisabledPostfix");
            if (threatDisabled != null && threatPostfix != null)
            {
                harmony.Patch(threatDisabled, postfix: new HarmonyMethod(threatPostfix));
                Log.Message("[RDF Furniture] Full Constraining Doll Coating threat protection loaded.");
            }

            MethodInfo takeDamage = AccessTools.Method(typeof(Thing), "TakeDamage", new Type[] { typeof(DamageInfo) });
            MethodInfo damagePrefix = AccessTools.Method(typeof(RDFCoatingRJWBootstrap), "TakeDamagePrefix");
            if (takeDamage != null && damagePrefix != null)
            {
                harmony.Patch(takeDamage, prefix: new HarmonyMethod(damagePrefix));
                Log.Message("[RDF Furniture] Full Constraining Doll Coating damage protection loaded.");
            }
        }

        private static void PatchDollSealApparelBlocking(Harmony harmony)
        {
            MethodInfo prefix = AccessTools.Method(typeof(RDFCoatingRJWBootstrap), "DollSealWearPrefix");
            if (prefix == null) return;

            MethodInfo[] methods = typeof(Pawn_ApparelTracker).GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            for (int i = 0; i < methods.Length; i++)
            {
                MethodInfo method = methods[i];
                if (method.Name != "Wear") continue;
                ParameterInfo[] pars = method.GetParameters();
                if (pars.Length > 0 && typeof(Apparel).IsAssignableFrom(pars[0].ParameterType))
                {
                    harmony.Patch(method, prefix: new HarmonyMethod(prefix));
                }
            }
        }

        private static void PatchDollSealExternalThoughtSuppression(Harmony harmony)
        {
            MethodInfo target = AccessTools.Method(typeof(ThoughtWorker_Hediff), "CurrentStateInternal", new Type[] { typeof(Pawn) });
            MethodInfo postfix = AccessTools.Method(typeof(RDFCoatingRJWBootstrap), "DollSealHediffThoughtPostfix");
            if (target != null && postfix != null)
            {
                harmony.Patch(target, postfix: new HarmonyMethod(postfix));
                Log.Message("[RDF Furniture] Doll shell RJW restraint thought replacement loaded.");
            }
            else
            {
                Log.Warning("[RDF Furniture] ThoughtWorker_Hediff.CurrentStateInternal was not found; original RJW restraint thoughts may appear beside RDF shell thoughts.");
            }
        }

        public static void DollSealHediffThoughtPostfix(ThoughtWorker_Hediff __instance, Pawn p, ref ThoughtState __result)
        {
            if (p == null || __instance == null) return;

            // This Harmony patch runs for every ThoughtWorker_Hediff evaluation.
            // Reject the unrelated thought defs before touching pawn Hediffs.
            ThoughtDef thoughtDef = null;
            try
            {
                thoughtDef = Traverse.Create(__instance).Field("def").GetValue<ThoughtDef>();
            }
            catch { }
            if (thoughtDef == null) return;

            string name = thoughtDef.defName ?? string.Empty;
            if (name != "Armbound" && name != "MasochistArmbound"
                && name != "Legbound" && name != "LegboundMasochist")
            {
                return;
            }

            if (RDFDollSealShellUtility.Stage(p) < RDFDollSealShellUtility.MaxStage) return;

            // The real restraint Hediffs remain active mechanically, but the
            // RDF shell supplies its own latex-specific thoughts instead.
            __result = ThoughtState.Inactive;
        }

        public static bool DollSealWearPrefix(Pawn_ApparelTracker __instance)
        {
            if (__instance == null) return true;
            Pawn pawn = Traverse.Create(__instance).Field("pawn").GetValue<Pawn>();
            return pawn == null || RDFDollSealShellUtility.Stage(pawn) < RDFDollSealShellUtility.MaxStage;
        }

        public static void TurretIsValidTargetPostfix(Building_TurretGun __instance, Thing __0, ref bool __result)
        {
            if (!__result || __instance == null || __instance.def == null)
            {
                return;
            }

            Pawn pawn = __0 as Pawn;
            if (pawn == null || pawn.RaceProps == null || pawn.Dead)
            {
                return;
            }

            if (RDFDollSealShellUtility.ShouldIgnoreCombatTargeting(pawn))
            {
                __result = false;
                return;
            }

            // Fully constrained dolls are secured targets, not active combatants.
            // Make every vanilla-style turret ignore them, including the RDF coating
            // turret that created the restraint in the first place.
            if (RDFConstrainingDollCoatingUtility.Stage(pawn) >= RDFConstrainingDollCoatingUtility.MaxStage)
            {
                __result = false;
                return;
            }

            if (__instance.def.defName != "RDF_ArousalTurret")
            {
                return;
            }

            // Mech support was intentionally removed. The Arousal Turret targets
            // adult humanlikes and animals only.
            if (pawn.RaceProps.IsMechanoid
                || (!pawn.RaceProps.Humanlike && !pawn.RaceProps.Animal)
                || (pawn.DevelopmentalStage & DevelopmentalStage.Adult) == 0)
            {
                __result = false;
                return;
            }

            MentalStateDef state = RandomRapeMentalState;
            if (state != null && pawn.MentalStateDef == state)
            {
                // Do not waste pulses on a pawn while the turret-applied status is
                // already running. As soon as the mental state ends, normal target
                // selection can include the pawn again.
                __result = false;
            }
        }

        public static void ThreatDisabledPostfix(Pawn __instance, ref bool __result)
        {
            if (__result || __instance == null) return;
            if (RDFConstrainingDollCoatingUtility.Stage(__instance) >= RDFConstrainingDollCoatingUtility.MaxStage
                || RDFDollSealShellUtility.ShouldIgnoreCombatTargeting(__instance))
            {
                __result = true;
            }
        }

        public static bool TakeDamagePrefix(Thing __instance, ref DamageWorker.DamageResult __result)
        {
            Pawn pawn = __instance as Pawn;
            if (pawn == null)
            {
                return true;
            }

            bool protectedByConstraining = RDFConstrainingDollCoatingUtility.Stage(pawn) >= RDFConstrainingDollCoatingUtility.MaxStage;
            bool protectedByDollSeal = RDFDollSealShellUtility.ShouldAbsorbDamage(pawn);
            if (!protectedByConstraining && !protectedByDollSeal)
            {
                return true;
            }

            // A fully constrained pawn is treated like a secured/cocooned target:
            // combat AI should ignore it, and this is a safety net for direct orders,
            // stray shots and modded targeters that bypass ThreatDisabled.
            __result = new DamageWorker.DamageResult();
            return false;
        }

        public static void STDIsImmunePostfix(ref bool __result, object[] __args)
        {
            if (__result || __args == null)
            {
                return;
            }

            for (int i = 0; i < __args.Length; i++)
            {
                Pawn pawn = __args[i] as Pawn;
                if (pawn != null && RDFLatexCoatingUtility.IsFullyCoated(pawn))
                {
                    __result = true;
                    return;
                }
            }
        }
    }
}
