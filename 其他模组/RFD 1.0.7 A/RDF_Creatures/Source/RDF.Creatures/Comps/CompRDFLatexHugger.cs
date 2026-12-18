using System.Linq;
using Verse;
using RimWorld;

namespace RDF.Creatures
{
    public class CompProperties_RDFLatexHugger : CompProperties
    {
        public float passiveAffinityGain = 0.35f;
        public int affinityCheckInterval = 1000;

        public CompProperties_RDFLatexHugger()
        {
            compClass = typeof(CompRDFLatexHugger);
        }
    }

    public class CompRDFLatexHugger : ThingComp
    {
        private CompProperties_RDFLatexHugger Props => (CompProperties_RDFLatexHugger)props;
        private CompRDFCreatureAffinity AffinityComp => parent.TryGetComp<CompRDFCreatureAffinity>();

        public override void CompTickRare()
        {
            base.CompTickRare();
            Pawn pawn = parent as Pawn;
            if (pawn == null || !pawn.Spawned || pawn.Map == null || pawn.Downed) return;
            if (pawn.Faction == null || !pawn.Faction.IsPlayer) return;

            var affinity = AffinityComp;
            if (affinity == null) return;

            Pawn target = affinity.FavoritePerson;
            if (target == null || target.DestroyedOrNull() || target.Map != pawn.Map)
            {
                target = pawn.Map.mapPawns.FreeColonistsSpawned
                    .Where(p => !p.Downed && p.Awake())
                    .OrderBy(p => p.Position.DistanceToSquared(pawn.Position))
                    .FirstOrDefault();
            }

            if (target == null) return;

            if (pawn.Position.DistanceToSquared(target.Position) <= 64f)
                affinity.RecordInteraction(target, Props.passiveAffinityGain);
        }

        public override string CompInspectStringExtra()
        {
            var affinity = AffinityComp;
            if (affinity?.FavoritePerson == null)
                return "Favorite person: none";
            return "Favorite person: " + affinity.FavoritePerson.LabelShort + "\nAffinity: " + affinity.Affinity.ToString("F1");
        }
    }
}
