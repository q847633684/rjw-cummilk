using System;
using System.Collections.Generic;
using System.Reflection;
using RimWorld;
using Verse;

namespace RDF.Events.Infestations
{
    // References inspected before implementation:
    // - Core IncidentDef Infestation (ThreatBig / points-scaled infestation role)
    // - RDF Creatures RDFFacehuggerNestSpawnUtility + CompRDFFacehuggerNest
    // - RDF Creatures IncidentWorker_RDFFacehuggerInfestation
    //
    // RDF Events owns storyteller triggering, while placement and nest creation are
    // delegated to RDF Creatures' existing utility through reflection. This keeps
    // rdf.creatures a soft dependency and preserves its cave/roof/nest-spacing rules.
    public class IncidentWorker_RDFFacehuggerInfestation : IncidentWorker
    {
        private const string FacehuggerKindDefName = "RDF_Facehugger";
        private const string NestDefName = "RDF_FacehuggerNest";

        protected override bool CanFireNowSub(IncidentParms parms)
        {
            if (!base.CanFireNowSub(parms))
            {
                return false;
            }

            Map map = parms.target as Map;
            if (map == null
                || DefDatabase<PawnKindDef>.GetNamedSilentFail(FacehuggerKindDefName) == null
                || DefDatabase<ThingDef>.GetNamedSilentFail(NestDefName) == null
                || !RDFFacehuggerNestBridge.Available)
            {
                return false;
            }

            IntVec3 cell;
            return RDFFacehuggerNestBridge.TryFindCaveCell(map, out cell);
        }

        protected override bool TryExecuteWorker(IncidentParms parms)
        {
            Map map = parms.target as Map;
            PawnKindDef kind = DefDatabase<PawnKindDef>.GetNamedSilentFail(FacehuggerKindDefName);
            if (map == null || kind == null || !RDFFacehuggerNestBridge.Available)
            {
                return false;
            }

            int desiredNests = ResolveNestCount(parms.points);
            int activePerNest = ResolveActiveFacehuggersPerNest(parms.points);
            List<Thing> lookTargets = new List<Thing>();
            int nestsSpawned = 0;

            for (int nestIndex = 0; nestIndex < desiredNests; nestIndex++)
            {
                IntVec3 nestCell;
                if (!RDFFacehuggerNestBridge.TryFindCaveCell(map, out nestCell))
                {
                    break;
                }

                Thing nest = RDFFacehuggerNestBridge.SpawnNest(map, nestCell);
                if (nest == null)
                {
                    continue;
                }

                lookTargets.Add(nest);
                nestsSpawned++;

                int activeCount = activePerNest + Rand.RangeInclusive(0, 1);
                for (int i = 0; i < activeCount; i++)
                {
                    Pawn facehugger = TrySpawnFacehugger(kind, map, nestCell);
                    if (facehugger != null)
                    {
                        lookTargets.Add(facehugger);
                    }
                }
            }

            if (nestsSpawned <= 0)
            {
                return false;
            }

            SendStandardLetter(parms, new LookTargets(lookTargets), Array.Empty<NamedArgument>());
            Find.TickManager.slower.SignalForceNormalSpeedShort();
            return true;
        }

        private static int ResolveNestCount(float points)
        {
            if (points >= 1100f)
            {
                return 3;
            }

            if (points >= 600f)
            {
                return 2;
            }

            return 1;
        }

        private static int ResolveActiveFacehuggersPerNest(float points)
        {
            return points >= 900f ? 2 : 1;
        }

        private static Pawn TrySpawnFacehugger(PawnKindDef kind, Map map, IntVec3 center)
        {
            IntVec3 cell;
            if (!TryFindNearbySpawnCell(map, center, out cell))
            {
                cell = center;
            }

            try
            {
                Pawn pawn = PawnGenerator.GeneratePawn(kind, null);
                if (pawn == null)
                {
                    return null;
                }

                GenSpawn.Spawn(pawn, cell, map, WipeMode.VanishOrMoveAside);
                return pawn;
            }
            catch (Exception ex)
            {
                Log.Error("[RDF Events] Facehugger infestation failed generating pawn: " + ex);
                return null;
            }
        }

        private static bool TryFindNearbySpawnCell(Map map, IntVec3 center, out IntVec3 result)
        {
            for (int attempt = 0; attempt < 30; attempt++)
            {
                IntVec3 cell = center + new IntVec3(
                    Rand.RangeInclusive(-4, 4),
                    0,
                    Rand.RangeInclusive(-4, 4));

                if (cell.InBounds(map) && cell.Standable(map))
                {
                    result = cell;
                    return true;
                }
            }

            result = IntVec3.Invalid;
            return false;
        }
    }

    internal static class RDFFacehuggerNestBridge
    {
        private const string UtilityTypeName = "RDF.Creatures.RDFFacehuggerNestSpawnUtility";

        private static readonly Type UtilityType = FindType(UtilityTypeName);
        private static readonly MethodInfo TryFindCaveCellMethod = UtilityType != null
            ? UtilityType.GetMethod("TryFindCaveCell", BindingFlags.Public | BindingFlags.Static)
            : null;
        private static readonly MethodInfo SpawnNestMethod = UtilityType != null
            ? UtilityType.GetMethod("SpawnNest", BindingFlags.Public | BindingFlags.Static)
            : null;

        public static bool Available
        {
            get { return TryFindCaveCellMethod != null && SpawnNestMethod != null; }
        }

        public static bool TryFindCaveCell(Map map, out IntVec3 result)
        {
            result = IntVec3.Invalid;
            if (!Available || map == null)
            {
                return false;
            }

            try
            {
                object[] args = new object[] { map, IntVec3.Invalid };
                object raw = TryFindCaveCellMethod.Invoke(null, args);
                bool success = raw is bool && (bool)raw;
                if (success && args[1] is IntVec3)
                {
                    result = (IntVec3)args[1];
                }

                return success && result.IsValid;
            }
            catch (Exception ex)
            {
                Log.Warning("[RDF Events] Facehugger nest placement bridge failed: " + ex.Message);
                return false;
            }
        }

        public static Thing SpawnNest(Map map, IntVec3 cell)
        {
            if (!Available || map == null || !cell.IsValid)
            {
                return null;
            }

            try
            {
                return SpawnNestMethod.Invoke(null, new object[] { map, cell }) as Thing;
            }
            catch (Exception ex)
            {
                Log.Warning("[RDF Events] Facehugger nest spawn bridge failed: " + ex.Message);
                return null;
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
    }
}
