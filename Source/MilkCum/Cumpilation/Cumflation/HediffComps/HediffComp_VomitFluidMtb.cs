using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Verse;
using RimWorld;

namespace Cumpilation.Cumflation;

public class HediffCompProperties_VomitFluidMtb : HediffCompProperties
{

    /// <summary>
    /// "mean time between" measured in days. 
    /// If set to 1, there will be 1 vomiting per days (in random occurrence).
    /// If set to 2, there will be 0.5 vomiting per days, etc. 
    /// If set to 0.1, there will be 10 vomitings per days
    /// </summary>
    public float mtbDays;

    /// <summary>
    /// If true, the "chance" of application is scaled with the Severity of the Stuffing. 
    /// So if your stuffing is 1.0, it will have a "full mtbDays". 
    /// Otherwise, if your stuffing is 0.5, it will will result in half as much Vomiting.
    /// </summary>
    public bool scaleWithSeverity = true;
    public HediffCompProperties_VomitFluidMtb() => this.compClass = typeof(HediffComp_VomitFluidMtb);
}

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
