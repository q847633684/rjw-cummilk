using System;
using System.Reflection;
using Verse;

namespace RDF.Events.Flooding
{
    // Odyssey's SeasonalFlood writes one of its temporary Flood-tag terrains through
    // TerrainGrid. This bridge changes only that requested flood terrain on the target
    // map. The underlying SeasonalFlood controller and temporary-terrain restoration
    // remain vanilla/Odyssey behavior.
    [StaticConstructorOnStartup]
    public static class RDFLatexFloodTerrainBridge
    {
        private const string HarmonyId = "rdf.events.latexflood.terrain";
        private const string OdysseyPackageId = "Ludeon.RimWorld.Odyssey";

        private static bool installed;
        private static FieldInfo terrainGridMapField;
        private static PropertyInfo terrainGridMapProperty;

        public static bool Installed
        {
            get { return installed; }
        }

        static RDFLatexFloodTerrainBridge()
        {
            if (!ModsConfig.IsActive(OdysseyPackageId))
            {
                return;
            }

            TryInstall();
        }

        private static void TryInstall()
        {
            try
            {
                Type harmonyType = FindType("HarmonyLib.Harmony");
                Type harmonyMethodType = FindType("HarmonyLib.HarmonyMethod");
                if (harmonyType == null || harmonyMethodType == null)
                {
                    Log.Warning("[RDF Events] Latex flooding is disabled because Harmony is not loaded.");
                    return;
                }

                Type terrainGridType = typeof(TerrainGrid);
                CacheMapAccessor(terrainGridType);

                MethodInfo prefixMethod = typeof(RDFLatexFloodTerrainBridge).GetMethod(
                    "Prefix",
                    BindingFlags.Static | BindingFlags.Public);
                if (prefixMethod == null)
                {
                    return;
                }

                object harmony = Activator.CreateInstance(harmonyType, new object[] { HarmonyId });
                object prefix = Activator.CreateInstance(harmonyMethodType, new object[] { prefixMethod });
                MethodInfo patchMethod = FindHarmonyPatchMethod(harmonyType, harmonyMethodType);
                if (patchMethod == null)
                {
                    Log.Warning("[RDF Events] Latex flooding could not find Harmony.Patch.");
                    return;
                }

                int patchedMethods = 0;
                MethodInfo[] methods = terrainGridType.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                for (int i = 0; i < methods.Length; i++)
                {
                    MethodInfo method = methods[i];
                    if (method.Name != "SetTempTerrain" && method.Name != "SetTerrain")
                    {
                        continue;
                    }

                    ParameterInfo[] parameters = method.GetParameters();
                    bool hasTerrainDef = false;
                    for (int p = 0; p < parameters.Length; p++)
                    {
                        if (parameters[p].ParameterType == typeof(TerrainDef))
                        {
                            hasTerrainDef = true;
                            break;
                        }
                    }

                    if (!hasTerrainDef)
                    {
                        continue;
                    }

                    patchMethod.Invoke(harmony, new object[] { method, prefix, null, null, null });
                    patchedMethods++;
                }

                installed = patchedMethods > 0;
                if (installed)
                {
                    Log.Message("[RDF Events] Odyssey SeasonalFlood latex-terrain bridge installed on " + patchedMethods + " TerrainGrid method(s).");
                }
                else
                {
                    Log.Warning("[RDF Events] Latex flooding found no compatible TerrainGrid terrain-write method.");
                }
            }
            catch (Exception ex)
            {
                installed = false;
                Log.Warning("[RDF Events] Latex flooding terrain bridge failed: " + ex.Message);
            }
        }

        private static void CacheMapAccessor(Type terrainGridType)
        {
            terrainGridMapField = terrainGridType.GetField(
                "map",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

            if (terrainGridMapField == null)
            {
                terrainGridMapProperty = terrainGridType.GetProperty(
                    "Map",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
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

        private static Map GetMap(object terrainGrid)
        {
            if (terrainGrid == null)
            {
                return null;
            }

            try
            {
                if (terrainGridMapField != null)
                {
                    return terrainGridMapField.GetValue(terrainGrid) as Map;
                }

                if (terrainGridMapProperty != null)
                {
                    return terrainGridMapProperty.GetValue(terrainGrid, null) as Map;
                }
            }
            catch
            {
            }

            return null;
        }

        // Generic Harmony prefix: object[] lets this remain compatible with either
        // TerrainGrid.SetTempTerrain or the temporary-aware SetTerrain overload.
        public static void Prefix(object __instance, object[] __args)
        {
            if (!installed || __args == null || __args.Length == 0)
            {
                return;
            }

            Map map = GetMap(__instance);
            if (map == null)
            {
                return;
            }

            MapComponent_RDFLatexFloodTracker tracker = map.GetComponent<MapComponent_RDFLatexFloodTracker>();
            if (tracker == null || !tracker.Active)
            {
                return;
            }

            TerrainDef replacement = tracker.ReplacementFloodTerrain;
            if (replacement == null)
            {
                return;
            }

            for (int i = 0; i < __args.Length; i++)
            {
                TerrainDef incoming = __args[i] as TerrainDef;
                if (incoming != null && IsVanillaFloodTerrain(incoming))
                {
                    __args[i] = replacement;
                }
            }
        }

        private static bool IsVanillaFloodTerrain(TerrainDef terrain)
        {
            if (terrain == null || string.IsNullOrEmpty(terrain.defName))
            {
                return false;
            }

            string name = terrain.defName;
            return name == "ShallowFloodwater"
                || name == "MarshFlood"
                || name == "ToxicFlood"
                || name == "SpringFlood";
        }
    }
}
