using System.Collections.Generic;
using RimWorld;
using Verse;

namespace KCDsPiercings
{
    /// <summary>
    /// How a pawn feels about wearing a KIND of jewelry, anywhere on them, escalating with how
    /// much of it they have on.
    ///
    /// This is the counterpart to the per-site thoughts. Those say "I have a pierced earlobe";
    /// this says "I am wearing bells". Both apply at once, which is the intended reading: the
    /// site describes the piercing, the type describes what has been done with it.
    ///
    /// Unlike the site thoughts it has no healing arc, so its stages are a count ladder instead:
    /// see PiercingThoughtExtension.countThresholds. One bell is embarrassing, six is a costume.
    /// </summary>
    public class ThoughtWorker_JewelryWorn : ThoughtWorker
    {
        private static readonly List<int> DefaultThresholds = new List<int> { 1, 3, 6 };

        protected override ThoughtState CurrentStateInternal(Pawn p)
        {
            var ext = def.GetModExtension<PiercingThoughtExtension>();
            if (ext?.jewelry == null || def.stages.NullOrEmpty())
            {
                return ThoughtState.Inactive;
            }

            int worn = CountWorn(p, ext.jewelry);
            if (worn < 1)
            {
                return ThoughtState.Inactive;
            }

            return ThoughtState.ActiveAtStage(StageFor(worn, ext.countThresholds, def.stages.Count));
        }

        private static int CountWorn(Pawn p, ThingDef jewelry)
        {
            List<Hediff> hediffs = p?.health?.hediffSet?.hediffs;
            if (hediffs == null)
            {
                return 0;
            }

            int count = 0;
            foreach (Hediff hediff in hediffs)
            {
                if (hediff is Hediff_Piercing piercing && piercing.HasJewelry && piercing.jewelryDef == jewelry)
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>
        /// The highest stage whose threshold the pawn has reached, clamped to the stages that
        /// actually exist so a short thought can't index past its own prose.
        /// </summary>
        private static int StageFor(int worn, List<int> thresholds, int stageCount)
        {
            if (thresholds.NullOrEmpty())
            {
                thresholds = DefaultThresholds;
            }

            int stage = 0;
            for (int i = 0; i < thresholds.Count && i < stageCount; i++)
            {
                if (worn >= thresholds[i])
                {
                    stage = i;
                }
            }

            return stage < stageCount ? stage : stageCount - 1;
        }
    }
}
