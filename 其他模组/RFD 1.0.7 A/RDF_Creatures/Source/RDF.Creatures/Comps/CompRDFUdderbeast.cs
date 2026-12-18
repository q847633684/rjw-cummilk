using RimWorld;
using Verse;

namespace RDF.Creatures
{
    public class CompProperties_RDFUdderbeast : CompProperties
    {
        public CompProperties_RDFUdderbeast()
        {
            compClass = typeof(CompRDFUdderbeast);
        }
    }

    /// <summary>
    /// Keeps the approved female-presenting/mechanically-intersex Udderbeast anatomy
    /// stable after RJW initialization and after save/load.
    /// </summary>
    public class CompRDFUdderbeast : ThingComp
    {
        private string anatomyStatus = "RJW anatomy: not checked yet";
        private int nextCalmThoughtTick;
        private Pawn Pawn => parent as Pawn;

        public override void PostPostMake()
        {
            base.PostPostMake();
            RefreshAnatomy();
        }

        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            base.PostSpawnSetup(respawningAfterLoad);
            RefreshAnatomy();
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref nextCalmThoughtTick, "rdfUdderbeastNextCalmThoughtTick", 0);
        }

        public override void CompTickRare()
        {
            base.CompTickRare();
            RefreshAnatomy();

            Pawn pawn = Pawn;
            if (pawn == null || !pawn.Spawned || pawn.Map == null || pawn.Downed || pawn.Faction != Faction.OfPlayer)
                return;

            int now = Find.TickManager != null ? Find.TickManager.TicksGame : 0;
            if (now < nextCalmThoughtTick)
                return;

            Pawn colonist = RDFCreatureThoughtUtility.FindClosestAdultPlayerColonist(pawn, 6f);
            if (colonist != null)
            {
                RDFCreatureThoughtUtility.TryGainMemory(colonist, "RDF_UdderbeastCalm", pawn);
                nextCalmThoughtTick = now + 30000;
            }
        }

        private void RefreshAnatomy()
        {
            if (Pawn != null)
                anatomyStatus = RDFRJWAnatomyUtility.EnsureUdderbeastIntersexAnatomy(Pawn);
        }

        public override string CompInspectStringExtra()
        {
            return anatomyStatus;
        }
    }
}
