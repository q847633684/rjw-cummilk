using System;
using System.Reflection;
using Verse;

namespace RDF.Events.Pulses
{
    /// <summary>
    /// Soft RJW bridge. RDF Events intentionally has no compile-time dependency on RJW.
    /// The pulse only runs when RJW is loaded and its bestiality setting is enabled.
    /// </summary>
    public static class RDFFeralPulseRJWBridge
    {
        private static bool initialized;
        private static FieldInfo bestialityEnabledField;
        private static MethodInfo canBeFuckedMethod;

        public static bool IsBestialityEnabled()
        {
            EnsureInitialized();
            if (bestialityEnabledField == null)
            {
                return false;
            }

            try
            {
                object value = bestialityEnabledField.GetValue(null);
                return value is bool && (bool)value;
            }
            catch
            {
                return false;
            }
        }

        public static bool CanBeRJWTarget(Pawn pawn)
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
