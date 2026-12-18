using RimWorld;
using Verse;

namespace RDF.Creatures
{
    /// <summary>
    /// Persistent Latex Wiggler colony. The colony grows inside the host and stabilizes
    /// at full severity rather than automatically emerging. Mature colonies can escape
    /// from a dead host; earlier colonies remain in the corpse until butchering.
    /// </summary>
    public class Hediff_RDFLatexWigglerColony : Hediff_RDFInternalGrowth
    {
        private const float MatureDeathReleaseSeverity = 0.60f;
        private bool released;

        public bool Released => released;

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref released, "rdfLatexWigglerReleased", false);
        }

        public override void Tick()
        {
            base.Tick();

            if (released || pawn == null || pawn.Dead)
                return;

            UpdateColonyCount();
        }

        public override void Notify_PawnDied(DamageInfo? dinfo, Hediff culprit = null)
        {
            base.Notify_PawnDied(dinfo, culprit);

            if (released || pawn == null)
                return;

            UpdateColonyCount();

            // Mature colonies immediately leave a dead host. Earlier infections
            // remain inside the corpse and are released when it is butchered.
            if (Severity < MatureDeathReleaseSeverity)
                return;

            if (pawn.MapHeld == null || !pawn.PositionHeld.IsValid)
                return;

            int spawned = RDFLatexWigglerLifecycleUtility.SpawnWildWigglers(
                pawn.PositionHeld,
                pawn.MapHeld,
                ColonyCount);

            if (spawned > 0)
            {
                released = true;
                RDFCreatureThoughtUtility.GiveNearbyAdultColonistsMemory(
                    pawn.MapHeld,
                    pawn.PositionHeld,
                    9f,
                    "RDF_WitnessedWigglerRelease",
                    pawn,
                    pawn);

                if (PawnUtility.ShouldSendNotificationAbout(pawn))
                {
                    Messages.Message(
                        "The latex wiggler colony has escaped from " + pawn.LabelShortCap + " after death.",
                        pawn,
                        MessageTypeDefOf.ThreatSmall);
                }
            }
        }

        public int ClaimForButchering()
        {
            if (released)
                return 0;

            UpdateColonyCount();
            released = true;
            return ColonyCount;
        }

        private int ColonyCount
        {
            get
            {
                if (InternalCount < 1)
                    return 1;
                if (InternalCount > 6)
                    return 6;
                return InternalCount;
            }
        }

        private void UpdateColonyCount()
        {
            int count;
            if (Severity >= 0.95f) count = 6;
            else if (Severity >= 0.80f) count = 5;
            else if (Severity >= 0.60f) count = 4;
            else if (Severity >= 0.40f) count = 3;
            else if (Severity >= 0.20f) count = 2;
            else count = 1;

            InternalCount = count;
        }

        public override string TipStringExtra
        {
            get
            {
                string baseTip = base.TipStringExtra;
                string count = "Estimated colony size: " + ColonyCount;
                return string.IsNullOrEmpty(baseTip) ? count : baseTip + "\n" + count;
            }
        }
    }
}
