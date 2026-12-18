using System;
using System.Reflection;
using Verse;

namespace RDF.Events.Raids
{
    // Living Display Dolls normally auto-link to the nearest Doll Queen when they spawn.
    // Raid dolls must remain hostile even if the player owns a Queen, so suppress only
    // that one attach routine while a pawn is registered as part of an active Doll Raid.
    // Reflection keeps RDF Creatures and Harmony as soft code dependencies.
    [StaticConstructorOnStartup]
    public static class RDFDollRaidQueenLinkGuard
    {
        private const string HarmonyId = "rdf.events.dollraid.queenlink";

        static RDFDollRaidQueenLinkGuard()
        {
            TryInstall();
        }

        private static void TryInstall()
        {
            try
            {
                Type compType = FindType("RDF.Creatures.CompRDFQueenLinked");
                Type harmonyType = FindType("HarmonyLib.Harmony");
                Type harmonyMethodType = FindType("HarmonyLib.HarmonyMethod");
                if (compType == null || harmonyType == null || harmonyMethodType == null)
                {
                    return;
                }

                MethodInfo target = compType.GetMethod(
                    "TryAttachToNearestQueen",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                MethodInfo prefixMethod = typeof(RDFDollRaidQueenLinkGuard).GetMethod(
                    "Prefix",
                    BindingFlags.Static | BindingFlags.Public);

                if (target == null || prefixMethod == null)
                {
                    Log.Warning("[RDF Events] Doll Raid Queen-link guard could not find the RDF Creatures attach method.");
                    return;
                }

                object harmony = Activator.CreateInstance(harmonyType, new object[] { HarmonyId });
                object prefix = Activator.CreateInstance(harmonyMethodType, new object[] { prefixMethod });
                MethodInfo patchMethod = FindHarmonyPatchMethod(harmonyType, harmonyMethodType);
                if (patchMethod == null)
                {
                    Log.Warning("[RDF Events] Doll Raid Queen-link guard could not find Harmony.Patch.");
                    return;
                }

                patchMethod.Invoke(harmony, new object[] { target, prefix, null, null, null });
                Log.Message("[RDF Events] Doll Raid Queen-link guard installed.");
            }
            catch (Exception ex)
            {
                Log.Warning("[RDF Events] Doll Raid Queen-link guard failed: " + ex.Message);
            }
        }

        private static MethodInfo FindHarmonyPatchMethod(Type harmonyType, Type harmonyMethodType)
        {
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
                    return method;
                }
            }

            return null;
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

        // Harmony prefix for RDF.Creatures.CompRDFQueenLinked.TryAttachToNearestQueen().
        // Returning false skips only the Queen-link attempt for active raid dolls.
        public static bool Prefix(ThingComp __instance)
        {
            Pawn pawn = __instance != null ? __instance.parent as Pawn : null;
            return !RDFDollRaidRegistry.Contains(pawn);
        }
    }
}
