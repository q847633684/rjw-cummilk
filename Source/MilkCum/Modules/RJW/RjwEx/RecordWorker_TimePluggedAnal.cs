using RimWorld;
using Verse;

namespace rjwex;

public class RecordWorker_TimePluggedAnal : RecordWorker
{
    public override bool ShouldMeasureTimeNow(Pawn pawn)
    {
        HediffDef plugged = PluggedHediffUtil.Def;
        return plugged != null && pawn.health.hediffSet.HasHediff(plugged);
    }
}
