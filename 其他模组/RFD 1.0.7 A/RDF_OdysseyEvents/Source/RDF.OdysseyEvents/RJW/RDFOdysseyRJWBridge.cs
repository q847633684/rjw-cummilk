using System;
using System.Reflection;
using Verse;

namespace RDF.OdysseyEvents.RJW
{
    /// <summary>
    /// Soft RJW bridge shared by the Odyssey Events pulse/raid integrations.
    /// No RJW assembly is referenced at compile time.
    /// </summary>
    internal static class RDFOdysseyRJWBridge
    {
        private static bool initialized;
        private static FieldInfo bestialityEnabledField;
        private static FieldInfo rapeEnabledField;
        private static MethodInfo canBeFuckedMethod;

        internal static bool IsBestialityEnabled()
        {
            EnsureInitialized();
            return ReadBoolField(bestialityEnabledField, false);
        }

        internal static bool AllowsRaidInteraction()
        {
            EnsureInitialized();
            if (rapeEnabledField != null && !ReadBoolField(rapeEnabledField, false))
            {
                return false;
            }

            if (bestialityEnabledField != null && !ReadBoolField(bestialityEnabledField, false))
            {
                return false;
            }

            return rapeEnabledField != null || bestialityEnabledField != null;
        }

        internal static bool CanBeRJWTarget(Pawn pawn)
        {
            if (pawn == null)
            {
                return false;
            }

            EnsureInitialized();
            if (canBeFuckedMethod == null)
            {
                return true;
            }

            try
            {
                object result = canBeFuckedMethod.Invoke(null, new object[] { pawn });
                return result is bool && (bool)result;
            }
            catch
            {
                return false;
            }
        }

        private static bool ReadBoolField(FieldInfo field, bool fallback)
        {
            if (field == null)
            {
                return fallback;
            }

            try
            {
                object value = field.GetValue(null);
                return value is bool ? (bool)value : fallback;
            }
            catch
            {
                return fallback;
            }
        }

        private static void EnsureInitialized()
        {
            if (initialized)
            {
                return;
            }

            initialized = true;

            Type settingsType = FindType("rjw.RJWSettings");
            if (settingsType != null)
            {
                bestialityEnabledField = settingsType.GetField(
                    "bestiality_enabled",
                    BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                rapeEnabledField = settingsType.GetField(
                    "rape_enabled",
                    BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            }

            Type xxxType = FindType("rjw.xxx");
            if (xxxType != null)
            {
                canBeFuckedMethod = xxxType.GetMethod(
                    "can_be_fucked",
                    BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic,
                    null,
                    new Type[] { typeof(Pawn) },
                    null);
            }
        }

        private static Type FindType(string fullName)
        {
            Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < assemblies.Length; i++)
            {
                try
                {
                    Type type = assemblies[i].GetType(fullName, false);
                    if (type != null)
                    {
                        return type;
                    }
                }
                catch
                {
                }
            }

            return null;
        }
    }
}
