using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace RDF.Creatures
{
    public class IncidentWorker_RDFFacehuggerInfestation : IncidentWorker
    {
        protected override bool CanFireNowSub(IncidentParms parms)
        {
            if (!(parms.target is Map map))
                return false;

            if (DefDatabase<ThingDef>.GetNamedSilentFail(RDFFacehuggerNestSpawnUtility.NestDefName) == null)
                return false;

            if (DefDatabase<PawnKindDef>.GetNamedSilentFail(RDFFacehuggerLifecycleUtility.AdultKindDefName) == null)
                return false;

            return RDFFacehuggerNestSpawnUtility.TryFindCaveCell(map, out _);
        }

        protected override bool TryExecuteWorker(IncidentParms parms)
        {
            if (!(parms.target is Map map))
                return false;

            IntVec3 nestCell;
            if (!RDFFacehuggerNestSpawnUtility.TryFindCaveCell(map, out nestCell))
                return false;

            Thing nest = RDFFacehuggerNestSpawnUtility.SpawnNest(map, nestCell);
            if (nest == null)
                return false;

            PawnKindDef kind = DefDatabase<PawnKindDef>.GetNamedSilentFail(
                RDFFacehuggerLifecycleUtility.AdultKindDefName);
            if (kind == null)
                return false;

            List<Thing> lookTargets = new List<Thing> { nest };
            int count = Rand.RangeInclusive(2, 4);
            for (int i = 0; i < count; i++)
            {
                IntVec3 cell;
                if (!TryFindNearbySpawnCell(map, nestCell, out cell))
                    cell = nestCell;

                try
                {
                    Pawn pawn = PawnGenerator.GeneratePawn(kind, null);
                    if (pawn != null)
                    {
                        GenSpawn.Spawn(pawn, cell, map, WipeMode.VanishOrMoveAside);
                        lookTargets.Add(pawn);
                    }
                }
                catch (Exception ex)
                {
                    Log.Error("[RDF Creatures] Facehugger infestation failed generating pawn: " + ex);
                }
            }

            SendStandardLetter(parms, new LookTargets(lookTargets), Array.Empty<NamedArgument>());
            return true;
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
}
