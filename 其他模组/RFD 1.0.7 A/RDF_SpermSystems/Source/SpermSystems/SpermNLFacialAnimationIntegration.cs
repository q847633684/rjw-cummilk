using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Verse;

namespace RDF.SpermSystems.NLFacial
{
    [StaticConstructorOnStartup]
    public static class RDFSpermNLFacialIntegration
    {
        private const float ForcedMood = 0.46f;
        private const float ForcedPain = 1.00f;
        private const int TemporaryPriority = 50000;

        private static readonly string[] StruggleInBondageGearAnimations =
        {
            "Wear",
            "Wear2",
            "Wear3"
        };

        private static readonly Dictionary<Building_SpermFeedingMachine, Pawn> ActivePawns =
            new Dictionary<Building_SpermFeedingMachine, Pawn>();

        private static MethodInfo playTemporaryAnimation;
        private static MethodInfo playingTemporaryAnimation;
        private static MethodInfo cancelTemporaryAnimation;
        private static bool initialized;

        static RDFSpermNLFacialIntegration()
        {
            Initialize();
        }

        private static void Initialize()
        {
            if (initialized)
            {
                return;
            }

            initialized = true;

            try
            {
                Type helperType = AccessTools.TypeByName("FacialAnimation.FAHelper");
                Type controllerType = AccessTools.TypeByName(
                    "FacialAnimation.FacialAnimationControllerComp");

                if (helperType == null || controllerType == null)
                {
                    Log.Warning(
                        "[RDF Sperm] NL Facial Animation types were not found. " +
                        "Feeding-machine facial integration is disabled.");
                    return;
                }

                MethodInfo getMood = AccessTools.Method(
                    helperType,
                    "GetMood",
                    new Type[] { typeof(Pawn) });

                MethodInfo getPain = AccessTools.Method(
                    helperType,
                    "GetPain",
                    new Type[] { typeof(Pawn) });

                playTemporaryAnimation = AccessTools.Method(
                    controllerType,
                    "PlayTemporaryAnimation",
                    new Type[] { typeof(Pawn), typeof(int), typeof(string[]) });

                playingTemporaryAnimation = AccessTools.Method(
                    controllerType,
                    "PlayingTemporaryAnimation",
                    new Type[] { typeof(Pawn) });

                cancelTemporaryAnimation = AccessTools.Method(
                    controllerType,
                    "CancelTemporaryAnimation",
                    new Type[] { typeof(Pawn) });

                MethodInfo machineTick = AccessTools.Method(
                    typeof(Building_SpermFeedingMachine),
                    "Tick");

                MethodInfo finishCycle = AccessTools.Method(
                    typeof(Building_SpermFeedingMachine),
                    "FinishCycle");

                if (getMood == null
                    || getPain == null
                    || playTemporaryAnimation == null
                    || machineTick == null
                    || finishCycle == null)
                {
                    Log.Warning(
                        "[RDF Sperm] NL Facial Animation API did not match the " +
                        "expected 1.6 reference. Integration is disabled safely.");
                    return;
                }

                Harmony harmony = new Harmony(
                    "rdf.rubberdollfactory.spermsystems.nlfacial");

                harmony.Patch(
                    getMood,
                    null,
                    new HarmonyMethod(
                        typeof(RDFSpermNLFacialIntegration),
                        "GetMoodPostfix"),
                    null,
                    null);

                harmony.Patch(
                    getPain,
                    null,
                    new HarmonyMethod(
                        typeof(RDFSpermNLFacialIntegration),
                        "GetPainPostfix"),
                    null,
                    null);

                harmony.Patch(
                    machineTick,
                    null,
                    new HarmonyMethod(
                        typeof(RDFSpermNLFacialIntegration),
                        "MachineTickPostfix"),
                    null,
                    null);

                harmony.Patch(
                    finishCycle,
                    new HarmonyMethod(
                        typeof(RDFSpermNLFacialIntegration),
                        "FinishCyclePrefix"),
                    null,
                    null,
                    null);

                Log.Message(
                    "[RDF Sperm] NL Facial Animation feeding-machine bridge loaded. " +
                    "Status override: Mood 0.46 / Pain 1.00; " +
                    "expression family: StruggleInBondageGear (Wear/Wear2/Wear3).");
            }
            catch (Exception ex)
            {
                Log.Warning(
                    "[RDF Sperm] NL Facial Animation integration failed safely: " +
                    ex);
            }
        }

        private static bool IsInsideFeedingMachine(Pawn pawn)
        {
            if (pawn == null)
            {
                return false;
            }

            return pawn.ParentHolder is Building_SpermFeedingMachine;
        }

        public static void GetMoodPostfix(Pawn __0, ref float __result)
        {
            if (IsInsideFeedingMachine(__0))
            {
                __result = ForcedMood;
            }
        }

        public static void GetPainPostfix(Pawn __0, ref float __result)
        {
            if (IsInsideFeedingMachine(__0))
            {
                __result = ForcedPain;
            }
        }

        public static void MachineTickPostfix(
            Building_SpermFeedingMachine __instance)
        {
            if (__instance == null)
            {
                return;
            }

            Pawn occupant = __instance.Occupant;
            Pawn previous;

            if (ActivePawns.TryGetValue(__instance, out previous))
            {
                if (occupant != previous)
                {
                    StopTemporaryExpression(previous);
                    ActivePawns.Remove(__instance);
                }
            }

            if (occupant == null)
            {
                return;
            }

            if (!ActivePawns.ContainsKey(__instance))
            {
                StartTemporaryExpression(occupant);
                ActivePawns[__instance] = occupant;
                return;
            }

            // Very low-frequency self-heal in case another animation system
            // cleared the temporary list while the pawn is still contained.
            if (Find.TickManager != null
                && Find.TickManager.TicksGame % 60 == 0
                && !IsTemporaryAnimationPlaying(occupant))
            {
                StartTemporaryExpression(occupant);
            }
        }

        public static void FinishCyclePrefix(
            Building_SpermFeedingMachine __instance)
        {
            if (__instance == null)
            {
                return;
            }

            Pawn occupant = __instance.Occupant;
            if (occupant != null)
            {
                StopTemporaryExpression(occupant);
            }

            ActivePawns.Remove(__instance);
        }

        private static void StartTemporaryExpression(Pawn pawn)
        {
            if (pawn == null || playTemporaryAnimation == null)
            {
                return;
            }

            try
            {
                object result = playTemporaryAnimation.Invoke(
                    null,
                    new object[]
                    {
                        pawn,
                        TemporaryPriority,
                        StruggleInBondageGearAnimations
                    });

                bool success = result is bool && (bool)result;
                if (!success)
                {
                    Log.Warning(
                        "[RDF Sperm] NL Facial Animation could not start the " +
                        "StruggleInBondageGear expression set for " +
                        pawn.LabelShort + ".");
                }
            }
            catch (Exception ex)
            {
                Log.Warning(
                    "[RDF Sperm] Could not start NL Facial Animation expression: " +
                    ex.Message);
            }
        }

        private static bool IsTemporaryAnimationPlaying(Pawn pawn)
        {
            if (pawn == null || playingTemporaryAnimation == null)
            {
                return false;
            }

            try
            {
                object result = playingTemporaryAnimation.Invoke(
                    null,
                    new object[] { pawn });

                return result is bool && (bool)result;
            }
            catch
            {
                return false;
            }
        }

        private static void StopTemporaryExpression(Pawn pawn)
        {
            if (pawn == null)
            {
                return;
            }

            try
            {
                if (cancelTemporaryAnimation != null)
                {
                    cancelTemporaryAnimation.Invoke(
                        null,
                        new object[] { pawn });
                    return;
                }

                // Fallback for a future NLFA build where the private cancel
                // helper changes but the public PlayTemporaryAnimation remains.
                if (playTemporaryAnimation != null)
                {
                    playTemporaryAnimation.Invoke(
                        null,
                        new object[]
                        {
                            pawn,
                            TemporaryPriority,
                            new string[0]
                        });
                }
            }
            catch (Exception ex)
            {
                Log.Warning(
                    "[RDF Sperm] Could not clear NL Facial Animation expression: " +
                    ex.Message);
            }
        }
    }
}
