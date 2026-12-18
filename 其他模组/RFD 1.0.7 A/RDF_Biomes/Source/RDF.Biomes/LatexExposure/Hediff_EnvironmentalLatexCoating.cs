using Verse;

namespace RDF.Biomes.LatexExposure
{
    // No render nodes, overlays, colors or graphics are attached to these Hediffs.
    // They are deliberately separate from RDF Furniture's rendered Liquid Latex coating.
    public class Hediff_EnvironmentalLatexCoating : HediffWithComps
    {
        public override void Tick()
        {
            base.Tick();

            if (pawn == null || pawn.health == null || pawn.Dead)
            {
                return;
            }

            int now = Find.TickManager.TicksGame;

            if (now % 250 == pawn.thingIDNumber % 250)
            {
                // Matching terrain keeps the coating from decaying while exposure is active.
                if (!RDFLatexExposureUtility.IsStandingInMatchingLatex(pawn, def))
                {
                    Severity -= RDFLatexExposureUtility.DecayPer250Ticks;
                    if (Severity <= 0.001f)
                    {
                        pawn.health.RemoveHediff(this);
                        return;
                    }
                }
            }

            // Pink latex has a small optional RJW arousal effect.
            // It does nothing when RJW is absent, and never affects non-adults.
            if (def == RDFLatexExposureDefOf.RDF_PinkLatexCoating
                && now % 600 == pawn.thingIDNumber % 600)
            {
                RDFLatexExposureUtility.ApplySmallRJWArousal(pawn, Severity);
            }
        }
    }
}
