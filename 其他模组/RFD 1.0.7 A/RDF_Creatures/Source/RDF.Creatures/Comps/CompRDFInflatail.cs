using RimWorld;
using Verse;

namespace RDF.Creatures
{
    public class CompProperties_RDFInflatail : CompProperties
    {
        public CompProperties_RDFInflatail()
        {
            compClass = typeof(CompRDFInflatail);
        }
    }

    /// <summary>
    /// Baseline Inflatail creature comp. Keeps canine RJW anatomy species-correct and
    /// carries only lightweight favorite-person reaction flavor. The discarded staged
    /// tail/sex-need/temperature/satisfaction mechanic is intentionally not present.
    /// </summary>
    public class CompRDFInflatail : ThingComp
    {
        private string anatomyStatus = "RJW anatomy: not checked yet";
        private int nextCompanionThoughtTick;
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
            Scribe_Values.Look(ref nextCompanionThoughtTick, "rdfInflatailNextCompanionThoughtTick", 0);
        }

        public override void CompTickRare()
        {
            base.CompTickRare();
            RefreshAnatomy();

            Pawn pawn = Pawn;
            if (pawn == null || !pawn.Spawned || pawn.Map == null || pawn.Faction != Faction.OfPlayer)
                return;

            CompRDFCreatureAffinity affinity = parent.TryGetComp<CompRDFCreatureAffinity>();
            Pawn favorite = affinity?.FavoritePerson;
            if (favorite == null || favorite.Dead || favorite.Faction != Faction.OfPlayer)
            {
                favorite = RDFCreatureThoughtUtility.FindBondedPlayerColonist(pawn)
                           ?? RDFCreatureThoughtUtility.FindClosestAdultPlayerColonist(pawn, 10f);
                if (favorite != null)
                    affinity?.SetFavoritePerson(favorite, 0f);
            }

            int now = Find.TickManager != null ? Find.TickManager.TicksGame : 0;
            if (favorite != null && favorite.Spawned && favorite.Map == pawn.Map &&
                favorite.Position.DistanceToSquared(pawn.Position) <= 64 &&
                now >= nextCompanionThoughtTick)
            {
                RDFCreatureThoughtUtility.TryGainMemory(favorite, "RDF_InflatailCompanion", pawn);
                nextCompanionThoughtTick = now + 15000;
            }
        }

        public override void PostPostApplyDamage(DamageInfo dinfo, float totalDamageDealt)
        {
            base.PostPostApplyDamage(dinfo, totalDamageDealt);

            Pawn pawn = Pawn;
            if (pawn == null || pawn.Faction != Faction.OfPlayer || totalDamageDealt <= 0f)
                return;

            CompRDFCreatureAffinity affinity = parent.TryGetComp<CompRDFCreatureAffinity>();
            Pawn favorite = affinity?.FavoritePerson ?? RDFCreatureThoughtUtility.FindBondedPlayerColonist(pawn);
            RDFCreatureThoughtUtility.TryGainMemory(favorite, "RDF_InflatailHurt", pawn);
        }

        private void RefreshAnatomy()
        {
            if (Pawn != null)
                anatomyStatus = RDFRJWAnatomyUtility.EnsureInflatailAnatomy(Pawn);
        }

        public override string CompInspectStringExtra()
        {
            return anatomyStatus;
        }
    }
}
