using MilkCum.Core;
using MilkCum.Core.Settings;
using RimWorld;
using Verse;

namespace MilkCum.CattleConditioning.Ideo;

/// <summary>总闸关闭时早退（畜化阶段钳制随之失效，但仍需避免残留阶段判断）。</summary>
public class ThoughtWorker_MC_Precept_Lactating_Childbearer : ThoughtWorker_Precept
{
    protected override ThoughtState ShouldHaveThought(Pawn p)
    {
        if (!MilkCumSettings.cattleConditioningSystemEnabled)
            return false;
        if (!p.health.hediffSet.HasHediff(HediffDefOf.Lactating)
            || (p.health.hediffSet.GetFirstHediffOfDef(MilkCumDefOf.MC_CattleConditioning)?.CurStageIndex ?? 0) >= 4)
            return false;
        return McIdeoLactationUtility.IsChildbearer(p) ? ThoughtState.ActiveAtStage(0) : ThoughtState.Inactive;
    }
}
