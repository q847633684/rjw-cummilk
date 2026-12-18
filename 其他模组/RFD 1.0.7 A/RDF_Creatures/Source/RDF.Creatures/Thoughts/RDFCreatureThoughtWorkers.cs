using RimWorld;
using Verse;

namespace RDF.Creatures
{
    public class ThoughtWorker_RDFFacehuggerAttached : ThoughtWorker
    {
        protected override ThoughtState CurrentStateInternal(Pawn p)
        {
            if (!RDFCreatureThoughtUtility.CanHaveAdultReaction(p) || p.health?.hediffSet == null)
                return ThoughtState.Inactive;

            HediffDef def = DefDatabase<HediffDef>.GetNamedSilentFail("RDF_FacehuggerAttached");
            return def != null && p.health.hediffSet.HasHediff(def)
                ? ThoughtState.ActiveAtStage(0)
                : ThoughtState.Inactive;
        }
    }

    public class ThoughtWorker_RDFFacehuggerEggs : ThoughtWorker
    {
        protected override ThoughtState CurrentStateInternal(Pawn p)
        {
            if (!RDFCreatureThoughtUtility.CanHaveAdultReaction(p) || p.health?.hediffSet == null)
                return ThoughtState.Inactive;

            HediffDef def = DefDatabase<HediffDef>.GetNamedSilentFail("RDF_FacehuggerEggs");
            Hediff hediff = def != null ? p.health.hediffSet.GetFirstHediffOfDef(def) : null;
            if (hediff == null)
                return ThoughtState.Inactive;

            float severity = hediff.Severity;
            int stage = severity >= 0.90f ? 3 : severity >= 0.66f ? 2 : severity >= 0.33f ? 1 : 0;
            return ThoughtState.ActiveAtStage(stage);
        }
    }

    public class ThoughtWorker_RDFLatexWigglerColony : ThoughtWorker
    {
        protected override ThoughtState CurrentStateInternal(Pawn p)
        {
            if (!RDFCreatureThoughtUtility.CanHaveAdultReaction(p) || p.health?.hediffSet == null)
                return ThoughtState.Inactive;

            HediffDef def = DefDatabase<HediffDef>.GetNamedSilentFail("RDF_LatexWigglerColony");
            Hediff hediff = def != null ? p.health.hediffSet.GetFirstHediffOfDef(def) : null;
            if (hediff == null)
                return ThoughtState.Inactive;

            float s = hediff.Severity;
            int stage = s >= 0.95f ? 5 : s >= 0.80f ? 4 : s >= 0.60f ? 3 : s >= 0.40f ? 2 : s >= 0.20f ? 1 : 0;
            return ThoughtState.ActiveAtStage(stage);
        }
    }
}
