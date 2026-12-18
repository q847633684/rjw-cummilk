using Verse;

namespace RDF.Creatures
{
    public class CompProperties_RDFCreatureAffinity : CompProperties
    {
        public float affinityGainPerInteraction = 1f;
        public float favoriteThreshold = 10f;

        public CompProperties_RDFCreatureAffinity()
        {
            compClass = typeof(CompRDFCreatureAffinity);
        }
    }

    /// <summary>
    /// Reusable Favorite Person / companion affinity component.
    /// Used by Plugtail, Latex Hugger, Inflatail, Siren and Living Display Doll fallback behavior.
    /// </summary>
    public class CompRDFCreatureAffinity : ThingComp
    {
        private Pawn favoritePerson;
        private float affinity;
        private int lastInteractionTick = -1;

        public Pawn FavoritePerson => favoritePerson;
        public float Affinity => affinity;
        public int LastInteractionTick => lastInteractionTick;

        public void RecordInteraction(Pawn pawn, float amount = 1f)
        {
            if (pawn == null || pawn.DestroyedOrNull()) return;

            if (favoritePerson == null)
            {
                favoritePerson = pawn;
                affinity = 0f;
            }
            else if (favoritePerson != pawn && amount > affinity)
            {
                favoritePerson = pawn;
                affinity = 0f;
            }

            if (favoritePerson == pawn)
                affinity += amount;

            lastInteractionTick = Find.TickManager?.TicksGame ?? -1;
        }

        public void SetFavoritePerson(Pawn pawn, float startingAffinity = 0f)
        {
            favoritePerson = pawn;
            affinity = startingAffinity;
            lastInteractionTick = Find.TickManager?.TicksGame ?? -1;
        }

        public void ClearFavoritePerson()
        {
            favoritePerson = null;
            affinity = 0f;
            lastInteractionTick = -1;
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_References.Look(ref favoritePerson, "rdfFavoritePerson");
            Scribe_Values.Look(ref affinity, "rdfAffinity", 0f);
            Scribe_Values.Look(ref lastInteractionTick, "rdfLastInteractionTick", -1);
        }
    }
}
