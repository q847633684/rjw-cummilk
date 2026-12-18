using System.Collections.Generic;
using Verse;

namespace RDF.Events.Raids
{
    internal static class RDFDollRaidRegistry
    {
        private static readonly HashSet<int> RaidPawnIds = new HashSet<int>();

        public static void Register(Pawn pawn)
        {
            if (pawn != null)
            {
                RaidPawnIds.Add(pawn.thingIDNumber);
            }
        }

        public static void Unregister(Pawn pawn)
        {
            if (pawn != null)
            {
                RaidPawnIds.Remove(pawn.thingIDNumber);
            }
        }

        public static bool Contains(Pawn pawn)
        {
            return pawn != null && RaidPawnIds.Contains(pawn.thingIDNumber);
        }
    }
}
