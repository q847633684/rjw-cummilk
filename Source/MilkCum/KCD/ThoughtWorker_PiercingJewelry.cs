using RimWorld;
using Verse;

namespace KCDsPiercings
{
    /// <summary>
    /// A reaction written for one specific piece of jewelry at one specific site. Fires only when
    /// the pawn is wearing that jewelry there, and silences the thought it replaces while it does.
    ///
    /// Stages track the hediff's healing arc exactly as the generic thoughts do, so a bespoke
    /// reaction needs the same three stages as the piercing it speaks for.
    /// </summary>
    public class ThoughtWorker_PiercingJewelry : ThoughtWorker_Hediff
    {
        protected override ThoughtState CurrentStateInternal(Pawn p)
        {
            ThoughtState state = base.CurrentStateInternal(p);
            if (!state.Active)
            {
                return state;
            }

            var ext = def.GetModExtension<PiercingThoughtExtension>();
            if (ext?.jewelry == null)
            {
                return ThoughtState.Inactive;
            }

            return PiercingThoughtOverrides.WornJewelry(p, def.hediff) == ext.jewelry
                ? state
                : ThoughtState.Inactive;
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
