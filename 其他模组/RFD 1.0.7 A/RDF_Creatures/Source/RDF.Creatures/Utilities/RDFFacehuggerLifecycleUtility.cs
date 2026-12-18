using RimWorld;
using Verse;

namespace RDF.Creatures
{
    public static class RDFFacehuggerLifecycleUtility
    {
        public const string AdultKindDefName = "RDF_Facehugger";
        public const string JuvenileKindDefName = "RDF_FacehuggerJuvenile";
        public const int JuvenileGrowthTicks = 120000; // about 2 in-game days

        public static int SpawnJuveniles(IntVec3 position, Map map, int count)
        {
            if (map == null || !position.IsValid || count <= 0)
                return 0;

            PawnKindDef juvenileKind = DefDatabase<PawnKindDef>.GetNamedSilentFail(JuvenileKindDefName);
            if (juvenileKind == null)
            {
                Log.Error("[RDF Creatures] Facehugger juvenile PawnKindDef is missing.");
                return 0;
            }

            int spawned = 0;
            for (int i = 0; i < count; i++)
            {
                Pawn juvenile;
                try
                {
                    juvenile = PawnGenerator.GeneratePawn(juvenileKind, null);
                }
                catch (System.Exception ex)
                {
                    Log.Error("[RDF Creatures] Failed generating Facehugger juvenile: " + ex);
                    continue;
                }

                if (juvenile == null)
                    continue;

                GenSpawn.Spawn(juvenile, position, map, WipeMode.VanishOrMoveAside);
                CompRDFFacehugger comp = juvenile.TryGetComp<CompRDFFacehugger>();
                comp?.InitializeJuvenileTimer();
                spawned++;
            }

            return spawned;
        }

        public static bool IsJuvenile(Pawn pawn)
        {
            return pawn?.kindDef != null && pawn.kindDef.defName == JuvenileKindDefName;
        }
    }
}
