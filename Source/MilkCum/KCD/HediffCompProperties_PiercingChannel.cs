using Verse;

namespace KCDsPiercings
{
    public class HediffCompProperties_PiercingChannel : HediffCompProperties
    {
        public float healSeverityPerDay = 0.06f;
        public float closeSeverityPerDay = 0.04f;

        public HediffCompProperties_PiercingChannel()
            => compClass = typeof(HediffComp_PiercingChannel);
    }
}