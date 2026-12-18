using System;
using System.Reflection;
using RimWorld;
using UnityEngine;
using Verse;

namespace RDF.Events.Fog
{
    // RJW Events' PsychicArouse patches rjw.Need_Sex.fall_per_tick.
    // RDF Pink Fog uses the same native hook, but installs it through reflection so
    // RJW and Harmony remain true optional dependencies of RDF Events.
    [StaticConstructorOnStartup]
    public static class RDFPinkFogRJWNativeDecayPatch
    {
        private const string RJWPackageId = "rim.job.world";
        private const string PinkFogConditionDefName = "RDF_PinkLatexFog";
        private const string PinkCoatingDefName = "RDF_PinkLatexCoating";
        private const string HarmonyId = "rdf.events.pinkfog.rjwneed";

        private static bool patchInstalled;

        static RDFPinkFogRJWNativeDecayPatch()
        {
            if (!ModsConfig.IsActive(RJWPackageId))
            {
                return;
            }

            TryInstallPatch();
        }

        private static void TryInstallPatch()
        {
            try
            {
                Type needSexType = FindType("rjw.Need_Sex");
                Type harmonyType = FindType("HarmonyLib.Harmony");
                Type harmonyMethodType = FindType("HarmonyLib.HarmonyMethod");
                if (needSexType == null || harmonyType == null || harmonyMethodType == null)
                {
                    Log.Warning("[RDF Events] Pink Fog RJW pressure could not initialize because RJW/Harmony types were not found.");
                    return;
                }

                MethodInfo target = needSexType.GetMethod(
                    "fall_per_tick",
                    BindingFlags.Static | BindingFlags.NonPublic);
                MethodInfo postfixMethod = typeof(RDFPinkFogRJWNativeDecayPatch).GetMethod(
                    "Postfix",
                    BindingFlags.Static | BindingFlags.Public);

                if (target == null || postfixMethod == null)
                {
                    Log.Warning("[RDF Events] Pink Fog RJW pressure could not find rjw.Need_Sex.fall_per_tick.");
                    return;
                }

                object harmony = Activator.CreateInstance(harmonyType, new object[] { HarmonyId });
                object postfix = Activator.CreateInstance(harmonyMethodType, new object[] { postfixMethod });

                MethodInfo patchMethod = null;
                MethodInfo[] methods = harmonyType.GetMethods(BindingFlags.Instance | BindingFlags.Public);
                for (int i = 0; i < methods.Length; i++)
                {
                    MethodInfo method = methods[i];
                    if (method.Name != "Patch")
                    {
                        continue;
                    }

                    ParameterInfo[] parameters = method.GetParameters();
                    if (parameters.Length == 5
                        && parameters[0].ParameterType == typeof(MethodBase)
                        && parameters[1].ParameterType == harmonyMethodType
                        && parameters[2].ParameterType == harmonyMethodType
                        && parameters[3].ParameterType == harmonyMethodType
                        && parameters[4].ParameterType == harmonyMethodType)
                    {
                        patchMethod = method;
                        break;
                    }
                }

                if (patchMethod == null)
                {
                    Log.Warning("[RDF Events] Pink Fog RJW pressure could not find Harmony.Patch.");
                    return;
                }

                patchMethod.Invoke(harmony, new object[] { target, null, postfix, null, null });
                patchInstalled = true;
                Log.Message("[RDF Events] Pink Fog native RJW Sex-need pressure installed.");
            }
            catch (Exception ex)
            {
                Log.Warning("[RDF Events] Pink Fog RJW pressure patch failed: " + ex.Message);
            }
        }

        private static Type FindType(string fullName)
        {
            Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < assemblies.Length; i++)
            {
                Type type = assemblies[i].GetType(fullName, false);
                if (type != null)
                {
                    return type;
                }
            }
            return null;
        }

        // Harmony-compatible postfix signature for rjw.Need_Sex.fall_per_tick(Pawn pawn).
        // RJW treats a LOWER Sex-need level as more sexually frustrated/aroused.
        public static void Postfix(Pawn pawn, ref float __result)
        {
            if (!patchInstalled || pawn == null || pawn.Dead || pawn.MapHeld == null)
            {
                return;
            }

            if (pawn.RaceProps == null
                || !pawn.RaceProps.Humanlike
                || pawn.RaceProps.IsMechanoid
                || (pawn.DevelopmentalStage & DevelopmentalStage.Adult) == 0
                || pawn.health == null)
            {
                return;
            }

            Map map = pawn.MapHeld;
            if (!HasPinkFog(map))
            {
                return;
            }

            HediffDef pinkCoatingDef = DefDatabase<HediffDef>.GetNamedSilentFail(PinkCoatingDefName);
            if (pinkCoatingDef == null)
            {
                return;
            }

            Hediff coating = pawn.health.hediffSet.GetFirstHediffOfDef(pinkCoatingDef);
            if (coating == null || coating.Severity <= 0f)
            {
                return;
            }

            // 1x at zero coating, rising smoothly to 4x at full coating.
            // PsychicArouse can still multiply this further using RJW Events' own patch.
            float multiplier = 1f + 3f * Mathf.Clamp01(coating.Severity);
            __result *= multiplier;
        }

        private static bool HasPinkFog(Map map)
        {
            if (map == null || map.gameConditionManager == null)
            {
                return false;
            }

            System.Collections.Generic.List<GameCondition> conditions = map.gameConditionManager.ActiveConditions;
            for (int i = 0; i < conditions.Count; i++)
            {
                GameCondition condition = conditions[i];
                if (condition != null
                    && condition.def != null
                    && condition.def.defName == PinkFogConditionDefName)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
