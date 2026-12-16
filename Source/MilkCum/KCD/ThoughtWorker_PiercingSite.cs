using RimWorld;
using Verse;

namespace KCDsPiercings
{
    /// <summary>
    /// The default worker for every thought in the mod: ThoughtWorker_Hediff, plus the manners to
    /// stand down when a bespoke reaction has been written for the jewelry actually worn.
    ///
    /// This is set once, on KCD_BodyModThoughtBase, which every other thought inherits. Thoughts
    /// with no bespoke variant behave exactly as they did before.
    /// </summary>
    public class ThoughtWorker_PiercingSite : ThoughtWorker_Hediff
    {
        protected override ThoughtState CurrentStateInternal(Pawn p)
        {
            ThoughtState state = base.CurrentStateInternal(p);
            if (!state.Active)
            {
                return state;
            }

            if (PiercingThoughtOverrides.IsReplacedFor(p, def, def.hediff))
            {
                return ThoughtState.Inactive;
            }

            return state;
        }

        public override float MoodMultiplier(Pawn p)
        {
            return PiercingMoodPooling.MoodMultiplier(p, def);
        }

        public override string PostProcessDescription(Pawn p, string description)
        {
            return PiercingMoodPooling.AnnotateDescription(p, def, base.PostProcessDescription(p, description));
        }
    }
}
