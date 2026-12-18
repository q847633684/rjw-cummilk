using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace RDF.Events.Geysers
{
    public class IncidentWorker_RDFLatexGeysers : IncidentWorker
    {
        private const string PinkVentDefName = "RDF_PinkLatexGeyser";
        private const string BlackVentDefName = "RDF_BlackLatexGeyser";
        private const string PinkTerrainDefName = "RDF_PinkLatexShallow";
        private const string BlackTerrainDefName = "RDF_BlackLatexShallow";
        private const int PreferredVentSeparation = 10;
        private const int RelaxedVentSeparation = 6;

        protected override bool CanFireNowSub(IncidentParms parms)
        {
            if (!base.CanFireNowSub(parms))
            {
                return false;
            }

            Map map = parms.target as Map;
            if (map == null || !RequiredDefsAvailable())
            {
                return false;
            }

            // The incident promises 3-6 vents. Do not allow it to fire merely because
            // one cell exists: preflight the complete requested layout so the letter
            // can never advertise more vents than the incident is capable of placing.
            int desiredCount = ResolveVentCount(parms.points);
            List<IntVec3> plannedCells;
            return TryBuildVentPlan(map, desiredCount, out plannedCells);
        }

        protected override bool TryExecuteWorker(IncidentParms parms)
        {
            Map map = parms.target as Map;
            if (map == null || !RequiredDefsAvailable())
            {
                return false;
            }

            ThingDef pinkVentDef = DefDatabase<ThingDef>.GetNamedSilentFail(PinkVentDefName);
            ThingDef blackVentDef = DefDatabase<ThingDef>.GetNamedSilentFail(BlackVentDefName);
            if (pinkVentDef == null || blackVentDef == null)
            {
                return false;
            }

            int desiredCount = ResolveVentCount(parms.points);
            List<IntVec3> plannedCells;
            if (!TryBuildVentPlan(map, desiredCount, out plannedCells) || plannedCells.Count != desiredCount)
            {
                Log.Warning("[RDF Events] Latex geyser incident aborted because a complete " + desiredCount + "-vent placement plan could not be built.");
                return false;
            }

            List<Thing> vents = new List<Thing>(desiredCount);

            // Guarantee both colors whenever at least two vents are placed.
            // The remaining vents choose independently, so one incident can create
            // genuinely mixed pink/black local hazard zones.
            bool firstBlack = Rand.Bool;

            for (int i = 0; i < plannedCells.Count; i++)
            {
                bool black;
                if (i == 0)
                {
                    black = firstBlack;
                }
                else if (i == 1)
                {
                    black = !firstBlack;
                }
                else
                {
                    black = Rand.Bool;
                }

                ThingDef ventDef = black ? blackVentDef : pinkVentDef;
                Thing vent = ThingMaker.MakeThing(ventDef);
                if (vent == null)
                {
                    Log.Warning("[RDF Events] Latex geyser incident failed because ThingMaker returned null for " + ventDef.defName + ".");
                    CleanupPartialSpawn(vents);
                    return false;
                }

                try
                {
                    Thing spawned = GenSpawn.Spawn(vent, plannedCells[i], map, WipeMode.VanishOrMoveAside);
                    if (spawned == null || !spawned.Spawned || spawned.Map != map)
                    {
                        Log.Warning("[RDF Events] Latex geyser incident failed to confirm a spawned vent at " + plannedCells[i] + ".");
                        CleanupPartialSpawn(vents);
                        return false;
                    }

                    vents.Add(spawned);
                }
                catch (Exception ex)
                {
                    Log.Warning("[RDF Events] Latex geyser failed to spawn at " + plannedCells[i] + ": " + ex.Message);
                    CleanupPartialSpawn(vents);
                    return false;
                }
            }

            // At this point a successful incident always has exactly the count that
            // will be reported to the player.
            if (vents.Count != desiredCount)
            {
                Log.Warning("[RDF Events] Latex geyser count guard caught " + vents.Count + " spawned vents for requested " + desiredCount + ". Incident cancelled.");
                CleanupPartialSpawn(vents);
                return false;
            }

            TaggedString label = "Latex geysers";
            TaggedString text = vents.Count
                + " temporary latex vents have opened near the colony. Pink and black vents may erupt together, periodically spraying nearby ground into localized shallow latex hazards. "
                + "The vents will collapse after several hours and restore the terrain they changed.";

            // Include every vent as a letter target. The previous implementation only
            // targeted vents[0], which made a multi-vent incident look like a single
            // spawn when the player clicked the letter.
            SendStandardLetter(label, text, def.letterDef, parms, new LookTargets(vents));
            Find.TickManager.slower.SignalForceNormalSpeedShort();
            return true;
        }

        private static void CleanupPartialSpawn(List<Thing> vents)
        {
            if (vents == null)
            {
                return;
            }

            for (int i = 0; i < vents.Count; i++)
            {
                Thing vent = vents[i];
                if (vent == null || vent.Destroyed)
                {
                    continue;
                }

                try
                {
                    vent.Destroy(DestroyMode.Vanish);
                }
                catch (Exception ex)
                {
                    Log.Warning("[RDF Events] Failed to clean up partial latex geyser spawn: " + ex.Message);
                }
            }
        }

        private static bool RequiredDefsAvailable()
        {
            return DefDatabase<ThingDef>.GetNamedSilentFail(PinkVentDefName) != null
                && DefDatabase<ThingDef>.GetNamedSilentFail(BlackVentDefName) != null
                && DefDatabase<TerrainDef>.GetNamedSilentFail(PinkTerrainDefName) != null
                && DefDatabase<TerrainDef>.GetNamedSilentFail(BlackTerrainDefName) != null;
        }

        private static int ResolveVentCount(float points)
        {
            int count = 3 + (int)(points / 700f);
            if (count < 3)
            {
                count = 3;
            }
            else if (count > 6)
            {
                count = 6;
            }

            return count;
        }

        private static bool TryBuildVentPlan(Map map, int desiredCount, out List<IntVec3> plannedCells)
        {
            plannedCells = new List<IntVec3>(desiredCount);
            if (map == null || desiredCount <= 0)
            {
                return false;
            }

            // Build the whole layout up front. Each tier relaxes the same restrictions
            // used by the old per-vent search, but selection now happens from an actual
            // candidate set instead of hoping 700 random rolls happen to find every vent.
            if (TryBuildVentPlanWithRules(map, desiredCount, true, PreferredVentSeparation, 70, out plannedCells))
            {
                return true;
            }

            if (TryBuildVentPlanWithRules(map, desiredCount, true, RelaxedVentSeparation, 90, out plannedCells))
            {
                return true;
            }

            return TryBuildVentPlanWithRules(map, desiredCount, false, RelaxedVentSeparation, 90, out plannedCells);
        }

        private static bool TryBuildVentPlanWithRules(Map map, int desiredCount, bool requireOutsideHome, int separation, int requestedMaxRadius, out List<IntVec3> plannedCells)
        {
            plannedCells = new List<IntVec3>(desiredCount);
            if (map == null || map.Size.x < 20 || map.Size.z < 20)
            {
                return false;
            }

            IntVec3 colonyCenter = ResolveColonyCenter(map);
            int mapRadiusLimit = Math.Max(14, Math.Min(map.Size.x, map.Size.z) / 2 - 5);
            int maxRadius = Math.Min(requestedMaxRadius, mapRadiusLimit);
            int minDistSq = 6 * 6;
            int maxDistSq = maxRadius * maxRadius;
            int sepSq = separation * separation;
            Area home = map.areaManager == null ? null : map.areaManager.Home;

            List<IntVec3> candidates = new List<IntVec3>();
            for (int x = 4; x < map.Size.x - 4; x++)
            {
                for (int z = 4; z < map.Size.z - 4; z++)
                {
                    IntVec3 cell = new IntVec3(x, 0, z);
                    int distSq = cell.DistanceToSquared(colonyCenter);
                    if (distSq < minDistSq || distSq > maxDistSq)
                    {
                        continue;
                    }

                    if (ValidVentCell(cell, map, home, requireOutsideHome))
                    {
                        candidates.Add(cell);
                    }
                }
            }

            if (candidates.Count < desiredCount)
            {
                return false;
            }

            // A greedy random pick is enough on normal maps, but retry several complete
            // plans so a poor first pick cannot block otherwise available separated cells.
            const int planAttempts = 40;
            for (int attempt = 0; attempt < planAttempts; attempt++)
            {
                List<IntVec3> pool = new List<IntVec3>(candidates);
                List<IntVec3> candidatePlan = new List<IntVec3>(desiredCount);

                while (pool.Count > 0 && candidatePlan.Count < desiredCount)
                {
                    int index = Rand.Range(0, pool.Count);
                    IntVec3 cell = pool[index];
                    pool.RemoveAt(index);

                    bool tooClose = false;
                    for (int i = 0; i < candidatePlan.Count; i++)
                    {
                        if (cell.DistanceToSquared(candidatePlan[i]) < sepSq)
                        {
                            tooClose = true;
                            break;
                        }
                    }

                    if (!tooClose)
                    {
                        candidatePlan.Add(cell);
                    }
                }

                if (candidatePlan.Count == desiredCount)
                {
                    plannedCells = candidatePlan;
                    return true;
                }
            }

            plannedCells.Clear();
            return false;
        }

        private static bool ValidVentCell(IntVec3 cell, Map map, Area home, bool requireOutsideHome)
        {
            if (!cell.InBounds(map) || !cell.Standable(map) || cell.Roofed(map))
            {
                return false;
            }

            if (requireOutsideHome && home != null && home[cell])
            {
                return false;
            }

            if (cell.GetEdifice(map) != null || cell.GetPlant(map) != null)
            {
                return false;
            }

            TerrainDef terrain = cell.GetTerrain(map);
            if (terrain == null)
            {
                return false;
            }

            string name = terrain.defName ?? string.Empty;
            if (name == "Space"
                || name.IndexOf("Ocean", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("Deep", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("Lava", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return false;
            }

            return true;
        }

        private static IntVec3 ResolveColonyCenter(Map map)
        {
            IReadOnlyList<Pawn> colonists = map.mapPawns.FreeColonistsSpawned;
            if (colonists != null && colonists.Count > 0)
            {
                long x = 0;
                long z = 0;
                int count = 0;
                for (int i = 0; i < colonists.Count; i++)
                {
                    Pawn pawn = colonists[i];
                    if (pawn == null || !pawn.Spawned)
                    {
                        continue;
                    }

                    x += pawn.Position.x;
                    z += pawn.Position.z;
                    count++;
                }

                if (count > 0)
                {
                    return new IntVec3((int)(x / count), 0, (int)(z / count));
                }
            }

            return new IntVec3(map.Size.x / 2, 0, map.Size.z / 2);
        }
    }
}
