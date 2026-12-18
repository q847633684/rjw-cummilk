using Verse;

namespace ShinyExpansion
{
    public class CompProperties_LatexVacbed : CompProperties
    {
        public CompProperties_LatexVacbed()
        {
            this.compClass = typeof(CompLatexVacbed);
        }
    }

    public class CompLatexVacbed : ThingComp
    {
        public CompProperties_LatexVacbed Props => (CompProperties_LatexVacbed)this.props;

        // Placeholder for any future runtime state (e.g. seal timer, quality effects)
        public override void CompTick()
        {
            base.CompTick();
            // Could force a mental state or job lock here if desired.
        }
    }
}
