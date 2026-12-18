using RimWorld;
using Verse;

namespace RDF.Creatures
{
    /// <summary>
    /// Facehugger-specific internal egg growth.
    /// At full development the implanted cluster releases juvenile Facehuggers.
    /// Mature clusters can also release when the host dies; immature clusters
    /// remain on the corpse and can be recovered by butchering.
    /// </summary>
    public class Hediff_RDFFacehuggerEggs : Hediff_RDFInternalGrowth
    {
        private const float MatureDeathReleaseSeverity = 0.66f;
        private bool released;

        public bool Released
        {
            get => released;
            set => released = value;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref released, "rdfFacehuggerEggsReleased", false);
        }

        public override void Tick()
        {
            base.Tick();

            if (released || pawn == null || pawn.Dead)
                return;

            if (Severity < 0.999f)
                return;

            // Do not consume the cluster while the host is off-map. It will
            // emerge as soon as the pawn is back on a live map.
            if (!pawn.Spawned || pawn.Map == null)
                return;

            ReleaseJuveniles(pawn, "The RDF facehugger eggs in {0} have emerged.");
        }

        public override void Notify_PawnDied(DamageInfo? dinfo, Hediff culprit = null)
        {
            base.Notify_PawnDied(dinfo, culprit);

            if (released || pawn == null)
                return;

            // Mature young can escape immediately from a dead host. Earlier
            // clusters remain with the corpse and are handled by the butcher patch.
            if (Severity < MatureDeathReleaseSeverity)
                return;

            if (pawn.MapHeld == null || !pawn.PositionHeld.IsValid)
                return;

            ReleaseJuveniles(pawn, "Mature RDF facehugger young have escaped from {0} after death.");
        }

        public int ClaimForButchering()
        {
            if (released)
                return 0;

            released = true;
            return InternalCount < 1 ? 1 : InternalCount;
        }

        private void ReleaseJuveniles(Pawn host, string messageFormat)
        {
            int count = InternalCount < 1 ? 1 : InternalCount;
            int spawned = RDFFacehuggerLifecycleUtility.SpawnJuveniles(
                host.PositionHeld,
                host.MapHeld,
                count);

            if (spawned <= 0)
                return;

            released = true;

            // The host receives an aftermath memory only when alive; nearby adult colonists
            // can react to witnessing either a living emergence or a death-release.
            if (!host.Dead)
                RDFCreatureThoughtUtility.TryGainMemory(host, "RDF_FacehuggerEmergenceAftermath");

            RDFCreatureThoughtUtility.GiveNearbyAdultColonistsMemory(
                host.MapHeld,
                host.PositionHeld,
                9f,
                "RDF_WitnessedFacehuggerEmergence",
                host,
                host);

            if (!host.Dead && host.health != null)
                host.health.RemoveHediff(this);

            if (PawnUtility.ShouldSendNotificationAbout(host))
            {
                Messages.Message(
                    string.Format(messageFormat, host.LabelShortCap),
                    host,
                    MessageTypeDefOf.NegativeHealthEvent);
            }
        }

        public override string TipStringExtra
        {
            get
            {
                string baseTip = base.TipStringExtra;
                string count = "Implanted eggs: " + (InternalCount < 1 ? 1 : InternalCount);
                return string.IsNullOrEmpty(baseTip) ? count : baseTip + "\n" + count;
            }
        }
    }
}
