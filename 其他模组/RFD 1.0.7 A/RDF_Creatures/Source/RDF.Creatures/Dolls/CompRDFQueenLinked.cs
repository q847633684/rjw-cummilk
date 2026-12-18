using System.Linq;
using RimWorld;
using Verse;
using Verse.AI.Group;

namespace RDF.Creatures
{
    public class CompProperties_RDFQueenLinked : CompProperties
    {
        public CompProperties_RDFQueenLinked()
        {
            compClass = typeof(CompRDFQueenLinked);
        }
    }

    /// <summary>
    /// Stores a Living Display Doll's current Queen link.
    /// Unlinked dolls automatically attach to the nearest Doll Queen on the same map.
    /// Combat behavior is handled by the temporary Queen-defense Lord in v0.22b2.
    /// </summary>
    public class CompRDFQueenLinked : ThingComp
    {
        private Pawn queen;
        private Pawn Pawn => parent as Pawn;

        public Pawn Queen => queen;
        public bool HasQueen => queen != null && !queen.DestroyedOrNull() && !queen.Dead;

        public void SetQueen(Pawn newQueen)
        {
            if (queen == newQueen)
                return;

            queen = newQueen;
        }

        public void ClearQueen()
        {
            queen = null;
        }

        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            base.PostSpawnSetup(respawningAfterLoad);
            TryAttachToNearestQueen();
        }

        public override void CompTickRare()
        {
            base.CompTickRare();

            if (!HasQueen)
            {
                TryAttachToNearestQueen();
                return;
            }

            RDFDollQueenStandbyBehaviorUtility.TryMaintainCohesion(Pawn, queen);
        }

        public override void PostPostApplyDamage(DamageInfo dinfo, float totalDamageDealt)
        {
            base.PostPostApplyDamage(dinfo, totalDamageDealt);

            Pawn doll = Pawn;
            Pawn attacker = dinfo.Instigator as Pawn;
            if (doll == null || doll.Dead || !HasQueen || attacker == null || attacker == doll || attacker.Dead)
                return;

            // A normal RimWorld slaughter order is colony management, not a hostile
            // attack. Do not make the surviving brood retaliate against the handler.
            if (attacker.CurJobDef == JobDefOf.Slaughter)
                return;

            // Ignore accidental/friendly fire. The brood only retaliates when the
            // pawn that dealt the damage is actually hostile to the Doll or Queen.
            // This keeps same-faction/allied stray shots from starting a brood fight
            // while still allowing genuinely hostile pawns/animals to trigger defense.
            if (!attacker.HostileTo(doll) && !attacker.HostileTo(queen))
                return;

            RDFDollQueenDefenseUtility.AlertQueenGroup(queen, attacker);
        }

        private void TryAttachToNearestQueen()
        {
            Pawn doll = Pawn;
            if (doll == null || !doll.Spawned || doll.Map == null || doll.Dead || HasQueen)
                return;

            Pawn nearest = doll.Map.mapPawns.AllPawnsSpawned
                .Where(p => p?.def?.defName == "RDF_DollQueen" && !p.Dead)
                .Where(q => LinkedCount(q) < RDFCreatureConstants.DollQueenPermanentDollCap)
                .OrderBy(q => q.Position.DistanceToSquared(doll.Position))
                .FirstOrDefault();

            if (nearest == null)
                return;

            queen = nearest;

            if (nearest.Faction == Faction.OfPlayer && doll.Faction != Faction.OfPlayer)
                doll.SetFaction(Faction.OfPlayer);
            else if (nearest.Faction != null && doll.Faction == null)
                doll.SetFaction(nearest.Faction);
        }

        private static int LinkedCount(Pawn targetQueen)
        {
            if (targetQueen?.Map == null)
                return 0;

            return targetQueen.Map.mapPawns.AllPawnsSpawned
                .Count(p => p?.def?.defName == "RDF_LivingDisplayDoll" &&
                            p.TryGetComp<CompRDFQueenLinked>()?.Queen == targetQueen);
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_References.Look(ref queen, "rdfLinkedQueen");
        }

        public override string CompInspectStringExtra()
        {
            if (!HasQueen)
                return "Linked Queen: none";

            string behavior = RDFDollQueenStandbyBehaviorUtility.StandbyStatus(Pawn, queen);
            return "Linked Queen: " + Queen.LabelShortCap + "\nBrood behavior: " + behavior;
        }
    }
}
