using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace RDF.OdysseyEvents.Biomes
{
    internal static class RDFAsteroidIncidentUtility
    {
        internal static readonly IntVec3[] Cardinal =
        {
            new IntVec3(1, 0, 0),
            new IntVec3(-1, 0, 0),
            new IntVec3(0, 0, 1),
            new IntVec3(0, 0, -1)
        };

        internal static bool IsAsteroidMap(Map map)
        {
            string defName = map?.generatorDef?.defName;
            if (string.IsNullOrEmpty(defName))
            {
                return false;
            }

            return defName == "Asteroid"
                || defName == "AsteroidBasic"
                || defName == "RDF_RubberiumAsteroid"
                || defName == "RDF_LatexCoreAsteroid"
                || defName.IndexOf("Asteroid", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        internal static bool IsAsteroidNaturalRock(Thing thing)
        {
            if (thing?.def == null)
            {
                return false;
            }

            string name = thing.def.defName;
            return name == "Vacstone"
                || name == "RDF_RockBlackCrystallizedRubber"
                || name == "RDF_RockPinkCrystallizedRubber";
        }

        internal static void AddThingsOfDef(Map map, ThingDef def, List<Thing> destination)
        {
            if (map == null || def == null || destination == null)
            {
                return;
            }

            List<Thing> things = map.listerThings.ThingsOfDef(def);
            if (things == null || things.Count == 0)
            {
                return;
            }

            for (int i = 0; i < things.Count; i++)
            {
                Thing thing = things[i];
                if (thing != null && thing.Spawned)
                {
                    destination.Add(thing);
                }
            }
        }

        internal static int DistSq(IntVec3 a, IntVec3 b)
        {
            int dx = a.x - b.x;
            int dz = a.z - b.z;
            return dx * dx + dz * dz;
        }
    }
}
