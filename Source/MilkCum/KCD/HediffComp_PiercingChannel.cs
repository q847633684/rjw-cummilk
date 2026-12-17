using RimWorld;
using Verse;

namespace KCDsPiercings
{
    /// <summary>空孔缓慢闭合；戴饰品时通道朝愈合阶段增长。</summary>
    public class HediffComp_PiercingChannel : HediffComp
    {
        HediffCompProperties_PiercingChannel Props => (HediffCompProperties_PiercingChannel)props;

        public override void CompPostTick(ref float severityAdjustment)
        {
            base.CompPostTick(ref severityAdjustment);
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
            severityAdjustment += perDay / GenDate.TicksPerDay;
        }
    }
}