using RimWorld;
using Verse;

namespace MilkCum.Fluids.Cum.Fluids
{
    /// <summary>
    /// Biosculpter cycle config: clamp target hediff severity down to reduceTo.
    /// </summary>
    public class CompProperties_BiosculpterPod_ReduceSeverityCycle : CompProperties_BiosculpterPod_BaseCycle
    {
        public HediffDef hediffDef;
        public float reduceTo = 0.3f;

        public CompProperties_BiosculpterPod_ReduceSeverityCycle()
        {
            compClass = typeof(Comp_BiosculpterPod_ReduceSeverityCycle);
        }
    }
}
