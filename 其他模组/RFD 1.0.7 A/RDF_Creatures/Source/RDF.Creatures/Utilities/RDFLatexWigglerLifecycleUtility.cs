using Verse;

namespace RDF.Creatures
{
    public static class RDFLatexWigglerLifecycleUtility
    {
        public const string WigglerKindDefName = "RDF_LatexWiggler";

        public static int SpawnWildWigglers(IntVec3 position, Map map, int count)
        {
            if (map == null || !position.IsValid || count <= 0)
                return 0;

            PawnKindDef kind = DefDatabase<PawnKindDef>.GetNamedSilentFail(WigglerKindDefName);
            if (kind == null)
            {
                Log.Error("[RDF Creatures] Latex Wiggler PawnKindDef is missing.");
                return 0;
            }

            int spawned = 0;
            int safeCount = count > 6 ? 6 : count;
            for (int i = 0; i < safeCount; i++)
            {
                Pawn wiggler;
                try
                {
                    wiggler = PawnGenerator.GeneratePawn(kind, null);
                }
                catch (System.Exception ex)
                {
                    Log.Error("[RDF Creatures] Failed generating Latex Wiggler: " + ex);
                    continue;
                }

                if (wiggler == null)
                    continue;

                GenSpawn.Spawn(wiggler, position, map, WipeMode.VanishOrMoveAside);
                spawned++;
            }

            return spawned;
        }
    }
}
