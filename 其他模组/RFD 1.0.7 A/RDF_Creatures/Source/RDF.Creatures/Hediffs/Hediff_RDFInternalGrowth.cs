using Verse;

namespace RDF.Creatures
{
    /// <summary>
    /// Shared persistent internal-count Hediff base for Facehugger eggs and Latex Wiggler colonies.
    /// Severity mapping remains creature-specific.
    /// </summary>
    public class Hediff_RDFInternalGrowth : HediffWithComps
    {
        private int internalCount = 1;
        private bool detected = true;

        public int InternalCount
        {
            get => internalCount;
            set => internalCount = value < 0 ? 0 : value;
        }

        public bool Detected
        {
            get => detected;
            set => detected = value;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref internalCount, "rdfInternalCount", 1);
            Scribe_Values.Look(ref detected, "rdfDetected", true);
        }
    }
}
