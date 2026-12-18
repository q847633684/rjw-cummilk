
using System.Linq;
using RimWorld;
using Verse;

namespace RDF.Creatures
{
    public class CompProperties_RDFPlugtail : CompProperties
    {
        public CompProperties_RDFPlugtail()
        {
            compClass = typeof(CompRDFPlugtail);
        }
    }

    public class CompRDFPlugtail : ThingComp
    {
        private static readonly string[] TailPatterns =
        {
            "SolidPink",
            "BlackPinkTip",
            "RingedPinkBlack",
            "MetallicPink",
            "TranslucentPink"
        };

        private string tailPattern;
        private Pawn favoritePerson;
        private int nextFavoriteNearbyThoughtTick;
        private string rjwStatus = "RJW anatomy: not checked yet";

        private Pawn Pawn => parent as Pawn;

        public string TailPattern
        {
            get
            {
                EnsureTailPattern();
                return tailPattern;
            }
        }

        public Pawn FavoritePerson
        {
            get
            {
                EnsureFavoritePerson();
                return favoritePerson;
            }
        }

        public override void PostPostMake()
        {
            base.PostPostMake();
            EnsureTailPattern();
            rjwStatus = RDFRJWAnatomyUtility.EnsurePlugtailAnatomy(Pawn);
        }

        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            base.PostSpawnSetup(respawningAfterLoad);
            EnsureTailPattern();
            rjwStatus = RDFRJWAnatomyUtility.EnsurePlugtailAnatomy(Pawn);
            EnsureFavoritePerson();
            Pawn?.Drawer?.renderer?.SetAllGraphicsDirty();
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref tailPattern, "rdfPlugtailTailPattern", null);
            Scribe_References.Look(ref favoritePerson, "rdfPlugtailFavoritePerson");
            Scribe_Values.Look(ref nextFavoriteNearbyThoughtTick, "rdfPlugtailNextFavoriteThoughtTick", 0);

            if (Scribe.mode == LoadSaveMode.PostLoadInit)
                EnsureTailPattern();
        }

        public override void CompTickRare()
        {
            base.CompTickRare();

            // Keep anatomy synchronized when a juvenile naturally enters its reproductive
            // adult life stage; this also repairs late RJW sexualization without a reload.
            rjwStatus = RDFRJWAnatomyUtility.EnsurePlugtailAnatomy(Pawn);

            Pawn pawn = Pawn;
            if (pawn == null || !pawn.Spawned || pawn.Map == null)
                return;

            // A real vanilla-style animal bond always takes priority over the
            // fallback favorite-person assignment.
            Pawn bonded = FindBondedColonist();
            if (bonded != null && bonded != favoritePerson)
                favoritePerson = bonded;
            else if (favoritePerson == null || favoritePerson.Dead)
                EnsureFavoritePerson();

            Pawn favorite = favoritePerson;
            int now = Find.TickManager != null ? Find.TickManager.TicksGame : 0;
            if (favorite != null && favorite.Spawned && favorite.Map == pawn.Map &&
                favorite.Position.DistanceToSquared(pawn.Position) <= 144 &&
                now >= nextFavoriteNearbyThoughtTick)
            {
                RDFCreatureThoughtUtility.TryGainMemory(favorite, "RDF_PlugtailNearby", pawn);
                nextFavoriteNearbyThoughtTick = now + 15000;
            }
        }

        public override void PostPostApplyDamage(DamageInfo dinfo, float totalDamageDealt)
        {
            base.PostPostApplyDamage(dinfo, totalDamageDealt);

            Pawn pawn = Pawn;
            Pawn favorite = FavoritePerson;
            if (pawn == null || favorite == null || totalDamageDealt <= 0f)
                return;

            RDFCreatureThoughtUtility.TryGainMemory(favorite, "RDF_PlugtailHurt", pawn);
        }

        private void EnsureTailPattern()
        {
            if (string.IsNullOrEmpty(tailPattern))
                tailPattern = TailPatterns.RandomElement();
        }

        private Pawn FindBondedColonist()
        {
            Pawn pawn = Pawn;
            if (pawn?.relations?.DirectRelations == null)
                return null;

            Pawn bonded = pawn.relations.DirectRelations
                .Where(r => r != null &&
                            r.def == PawnRelationDefOf.Bond &&
                            r.otherPawn != null &&
                            !r.otherPawn.Dead &&
                            r.otherPawn.Faction == Faction.OfPlayer &&
                            r.otherPawn.RaceProps != null &&
                            r.otherPawn.RaceProps.Humanlike)
                .Select(r => r.otherPawn)
                .FirstOrDefault();

            return bonded;
        }

        private void EnsureFavoritePerson()
        {
            Pawn pawn = Pawn;
            if (pawn == null)
                return;

            Pawn bonded = FindBondedColonist();
            if (bonded != null)
            {
                favoritePerson = bonded;
                return;
            }

            if (favoritePerson != null &&
                !favoritePerson.Dead &&
                favoritePerson.Faction == Faction.OfPlayer)
                return;

            if (pawn.Map == null || pawn.Faction != Faction.OfPlayer)
                return;

            favoritePerson = pawn.Map.mapPawns.FreeColonistsSpawned
                .Where(p => p != null && !p.Dead && p.RaceProps != null && p.RaceProps.Humanlike)
                .OrderBy(p => p.Position.DistanceToSquared(pawn.Position))
                .FirstOrDefault();
        }

        public override string CompInspectStringExtra()
        {
            string favorite = FavoritePerson != null
                ? FavoritePerson.LabelShortCap
                : "none yet";

            return "Plugtail tail: " + TailPattern +
                   "\nFavorite person: " + favorite +
                   "\n" + rjwStatus;
        }
    }
}
