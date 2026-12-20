using Verse;
using RimWorld;

namespace KCDsPiercings
{
    public class HediffCompProperties_PiercingChannel : HediffCompProperties
    {
        public float healSeverityPerDay = 0.06f;
        public float closeSeverityPerDay = 0.04f;

        public HediffCompProperties_PiercingChannel()
            => compClass = typeof(HediffComp_PiercingChannel);
    }

    /// <summary>空孔缓慢闭合；戴饰品时通道朝愈合阶段增长。</summary>
    public class HediffComp_PiercingChannel : HediffComp
    {
        HediffCompProperties_PiercingChannel Props => (HediffCompProperties_PiercingChannel)props;

        public override void CompPostTickInterval(ref float severityAdjustment, int delta)
        {
            base.CompPostTickInterval(ref severityAdjustment, delta);
            if (!(parent is Hediff_Piercing piercing)) return;
            if (BodyModExtension.IsBotched(piercing.def)) return;
            if (piercing.IsChainLinkSlave) return;

            float perDay;
            if (piercing.HasJewelry)
                perDay = Props.healSeverityPerDay;
            else if (piercing.HoleStretched || piercing.HolePermanent)
                perDay = 0f;
            else
                perDay = -Props.closeSeverityPerDay;

            if (perDay == 0f) return;
            severityAdjustment += perDay * delta / GenDate.TicksPerDay;
        }
    }
}
