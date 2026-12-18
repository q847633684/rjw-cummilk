using System.Collections.Generic;
using RimWorld;
using Verse;

namespace RDF.Events.Flooding
{
    public class IncidentWorker_RDFLatexFlooding : IncidentWorker
    {
        private const string OdysseyPackageId = "Ludeon.RimWorld.Odyssey";
        private const string SeasonalFloodThingDefName = "SeasonalFlood";

        protected override bool CanFireNowSub(IncidentParms parms)
        {
            if (!base.CanFireNowSub(parms)
                || !ModsConfig.IsActive(OdysseyPackageId)
                || !RDFLatexFloodTerrainBridge.Installed)
            {
                return false;
            }

            Map map = parms.target as Map;
            if (map == null
                || DefDatabase<ThingDef>.GetNamedSilentFail(SeasonalFloodThingDefName) == null
                || DefDatabase<TerrainDef>.GetNamedSilentFail("RDF_PinkLatexFlood") == null
                || DefDatabase<TerrainDef>.GetNamedSilentFail("RDF_BlackLatexFlood") == null)
            {
                return false;
            }

            IntVec3 ignored;
            return TryFindFloodSource(map, out ignored);
        }

        protected override bool TryExecuteWorker(IncidentParms parms)
        {
            Map map = parms.target as Map;
            if (map == null || !RDFLatexFloodTerrainBridge.Installed)
            {
                return false;
            }

            IntVec3 source;
            if (!TryFindFloodSource(map, out source))
            {
                return false;
            }

            ThingDef seasonalFloodDef = DefDatabase<ThingDef>.GetNamedSilentFail(SeasonalFloodThingDefName);
            if (seasonalFloodDef == null)
            {
                return false;
            }

            RDFLatexFloodColor color = Rand.Bool
                ? RDFLatexFloodColor.Pink
                : RDFLatexFloodColor.Black;

            MapComponent_RDFLatexFloodTracker tracker = map.GetComponent<MapComponent_RDFLatexFloodTracker>();
            if (tracker == null)
            {
                return false;
            }

            tracker.Begin(color);

            try
            {
                Thing controller = ThingMaker.MakeThing(seasonalFloodDef);
                GenSpawn.Spawn(controller, source, map);
            }
            catch
            {
                tracker.Cancel();
                return false;
            }

            string colorName = color == RDFLatexFloodColor.Black ? "black" : "pink";
            TaggedString label = "Latex flooding";
            TaggedString text = ("A surge of " + colorName
                + " liquid latex is spreading outward from inland water. "
                + "The flood uses Odyssey's seasonal flood behavior and will recede on its own. "
                + "Pawns and animals entering the latex receive the corresponding environmental coating.");

            SendStandardLetter(label, text, def.letterDef, parms, LookTargets.Invalid);
            Find.TickManager.slower.SignalForceNormalSpeedShort();
            return true;
        }

        private static bool TryFindFloodSource(Map map, out IntVec3 result)
        {
            result = IntVec3.Invalid;
            if (map == null)
            {
                return false;
            }

            List<IntVec3> candidates = new List<IntVec3>();
            for (int z = 0; z < map.Size.z; z++)
            {
                for (int x = 0; x < map.Size.x; x++)
                {
                    IntVec3 cell = new IntVec3(x, 0, z);
                    TerrainDef terrain = cell.GetTerrain(map);
                    if (!IsInlandFloodSource(terrain))
                    {
                        continue;
                    }

                    candidates.Add(cell);
                }
            }

            if (candidates.Count == 0)
            {
                return false;
            }

            result = candidates.RandomElement();
            return result.IsValid;
        }

        private static bool IsInlandFloodSource(TerrainDef terrain)
        {
            if (terrain == null || string.IsNullOrEmpty(terrain.defName))
            {
                return false;
            }

            string name = terrain.defName;
            if (name.IndexOf("Ocean") >= 0 || name == "Space")
            {
                return false;
            }

            if (name == "WaterShallow"
                || name == "WaterMovingShallow"
                || name == "WaterMovingChestDeep"
                || name == "Marsh"
                || name == "MarshyTerrain"
                || name == "HotSpring")
            {
                return true;
            }

            // RDF Biomes and other freshwater-like inland liquid terrains.
            if ((name.IndexOf("Latex") >= 0 || name.IndexOf("Water") >= 0)
                && name.IndexOf("Deep") < 0)
            {
                return true;
            }

            return false;
        }
    }
}
