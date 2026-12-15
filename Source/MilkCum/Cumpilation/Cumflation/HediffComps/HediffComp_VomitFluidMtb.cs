using RimWorld;
using Verse;

namespace Cumpilation.Cumflation;

public class HediffComp_VomitFluidMtb : HediffComp
{
    public HediffCompProperties_VomitFluidMtb Props => (HediffCompProperties_VomitFluidMtb) this.props;

    // 1.7 原生变步长节拍；JobDef 走 DefOf。
    public override void CompPostTickInterval(ref float severityAdjustment, int delta)
    {
        // Do nothing on very small stuffings or invalid pawn state
        if (this.parent == null || this.parent.Severity <= 0.2f) return;
        if (this.Pawn == null || !this.Pawn.Spawned || this.Pawn.Dead || this.Pawn.Downed || this.Pawn.Map == null || this.Pawn.jobs == null)
            return;

        float chance = Props.scaleWithSeverity ? Props.mtbDays * (1f / this.parent.Severity) : Props.mtbDays;

        if (chance > 0f && base.Pawn.IsHashIntervalTick(60, delta) && Rand.MTBEventOccurs(chance, 60000f, 60f))
        {
            // TODO: LicentiaLab has Extra behaviour that Likes_Cumflation won't throw up
            this.Pawn.jobs.StartJob(JobMaker.MakeJob(DefOfs.Cumpilation_VomitFluid), lastJobEndCondition: Verse.AI.JobCondition.InterruptForced, resumeCurJobAfterwards: true);
        }
    }
}
