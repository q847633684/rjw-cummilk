using Verse;
using Verse.AI;
using Cumpilation.Cumflation;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace Cumpilation.Leaking;

public class ThinkNode_ConditionalCumflationSeverity : ThinkNode_Conditional
{
    protected override bool Satisfied(Pawn pawn)
    {
        Hediff cumflationHediff = CumflationUtility.TryGetCumflationHediff(pawn);
        if (cumflationHediff == null)
        {
            return false;
        }
        // 若奶非常满而 Cumflation 只是略高于阈值，则优先让挤奶 Job 抢人，暂缓自动泄精
        var comp = pawn.Comp_BodyFluidMilkable();
        if (comp != null && comp.Fullness >= comp.maxFullness * 0.9f && cumflationHediff.Severity < 1.0f)
        {
            return false;
        }
        return cumflationHediff.Severity > Settings.AutoDeflateMinSeverity;
    }
}
