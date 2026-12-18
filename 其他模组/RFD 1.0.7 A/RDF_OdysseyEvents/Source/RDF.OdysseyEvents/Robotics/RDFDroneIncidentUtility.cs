using System;
using System.Collections.Generic;
using RimWorld;
using RDF.OdysseyEvents.Biomes;
using Verse;

namespace RDF.OdysseyEvents.Robotics
{
    internal static class RDFDroneIncidentUtility
    {
        private static readonly string[] AllDroneKindNames =
        {
            "RDF_UtilityDrone_MkI", "RDF_UtilityDrone_MkII", "RDF_UtilityDrone_MkIII",
            "RDF_ComfortDrone_MkI", "RDF_ComfortDrone_MkII", "RDF_ComfortDrone_MkIII",
            "RDF_FactoryDrone_MkI", "RDF_FactoryDrone_MkII", "RDF_FactoryDrone_MkIII",
            "RDF_HostServiceDrone_MkI", "RDF_HostServiceDrone_MkII", "RDF_HostServiceDrone_MkIII",
            "RDF_SecurityDrone_MkI", "RDF_SecurityDrone_MkII", "RDF_SecurityDrone_MkIII",
            "RDF_OverseerDrone_MkI", "RDF_OverseerDrone_MkII", "RDF_OverseerDrone_MkIII"
        };

        internal static bool IsAsteroidMap(Map map)
        {
            return RDFAsteroidIncidentUtility.IsAsteroidMap(map);
        }

        internal static bool AnyDroneKindAvailable()
        {
            for (int i = 0; i < AllDroneKindNames.Length; i++)
            {
                if (DefDatabase<PawnKindDef>.GetNamedSilentFail(AllDroneKindNames[i]) != null)
                {
                    return true;
                }
            }

            return false;
        }

        internal static PawnKindDef ResolveKind(string role, int tier)
        {
            string name = "RDF_" + role + "Drone_Mk" + (tier == 1 ? "I" : tier == 2 ? "II" : "III");
            return DefDatabase<PawnKindDef>.GetNamedSilentFail(name);
        }

        internal static PawnKindDef ResolveStrandedKind()
        {
            int tier;
            float tierRoll = Rand.Value;
            if (tierRoll < 0.82f)
            {
                tier = 1;
            }
            else if (tierRoll < 0.98f)
            {
                tier = 2;
            }
            else
            {
                tier = 3;
            }

            string role;
            float roleRoll = Rand.Value;
            if (roleRoll < 0.45f)
            {
                role = "Utility";
            }
            else if (roleRoll < 0.90f)
            {
                role = "Factory";
            }
            else
            {
                role = "Comfort";
            }

            PawnKindDef kind = ResolveKind(role, tier);
            if (kind != null)
            {
                return kind;
            }

            // Conservative fallback to known Mk-I recovery candidates.
            kind = ResolveKind(role, 1);
            return kind ?? DefDatabase<PawnKindDef>.GetNamedSilentFail("RDF_UtilityDrone_MkI");
        }

        internal static Corpse MakeRecoverableCorpse(PawnKindDef kind, Map map)
        {
            if (kind == null || map == null)
            {
                return null;
            }

            Pawn pawn = PawnGenerator.GeneratePawn(new PawnGenerationRequest(
                kind,
                Faction.OfPlayer,
                PawnGenerationContext.NonPlayer,
                map.Tile,
                forceGenerateNewPawn: true,
                allowDead: false,
                allowDowned: false,
                canGeneratePawnRelations: false,
                mustBeCapableOfViolence: false,
                forceNoIdeo: true,
                forceNoBackstory: true,
                forbidAnyTitle: true,
                forceDead: true,
                forceRecruitable: false,
                dontGiveWeapon: true,
                forceNoGear: true));

            return pawn != null ? pawn.Corpse : null;
        }

        internal static bool TryFindOpenSpawnCell(Map map, out IntVec3 cell)
        {
            cell = IntVec3.Invalid;
            if (map == null)
            {
                return false;
            }

            return CellFinderLoose.TryFindRandomNotEdgeCellWith(
                8,
                c => c.InBounds(map)
                    && c.Standable(map)
                    && !c.Fogged(map)
                    && c.GetEdifice(map) == null
                    && c.GetFirstPawn(map) == null,
                map,
                out cell);
        }

        internal static List<Thing> CollectAsteroidNaturalRocks(Map map)
        {
            List<Thing> result = new List<Thing>();
            if (map == null)
            {
                return result;
            }

            string[] defNames =
            {
                "Vacstone",
                "RDF_RockBlackCrystallizedRubber",
                "RDF_RockPinkCrystallizedRubber"
            };

            for (int i = 0; i < defNames.Length; i++)
            {
                ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(defNames[i]);
                if (def == null)
                {
                    continue;
                }

                List<Thing> things = map.listerThings.ThingsOfDef(def);
                for (int j = 0; j < things.Count; j++)
                {
                    Thing thing = things[j];
                    if (thing != null && thing.Spawned)
                    {
                        result.Add(thing);
                    }
                }
            }

            return result;
        }

        internal static bool IsNaturalAsteroidRockAt(IntVec3 cell, Map map)
        {
            if (!cell.InBounds(map))
            {
                return false;
            }

            Thing edifice = cell.GetEdifice(map);
            return RDFAsteroidIncidentUtility.IsAsteroidNaturalRock(edifice);
        }

        internal static bool TryFindAsteroidCacheCenter(Map map, out IntVec3 center)
        {
            center = IntVec3.Invalid;
            List<Thing> candidates = CollectAsteroidNaturalRocks(map);
            if (candidates.Count == 0)
            {
                return false;
            }

            int start = Rand.Range(0, candidates.Count);
            int checks = Math.Min(candidates.Count, 240);
            for (int n = 0; n < checks; n++)
            {
                Thing candidate = candidates[(start + n) % candidates.Count];
                if (candidate == null || !candidate.Spawned)
                {
                    continue;
                }

                IntVec3 c = candidate.Position;
                if (c.CloseToEdge(map, 5))
                {
                    continue;
                }

                bool valid = true;
                CellRect shell = CellRect.CenteredOn(c, 3);
                foreach (IntVec3 cell in shell)
                {
                    if (!IsNaturalAsteroidRockAt(cell, map))
                    {
                        valid = false;
                        break;
                    }
                }

                if (valid)
                {
                    center = c;
                    return true;
                }
            }

            return false;
        }
    }
}
