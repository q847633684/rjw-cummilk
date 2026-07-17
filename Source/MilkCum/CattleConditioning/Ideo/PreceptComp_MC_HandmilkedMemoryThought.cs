using MilkCum.Core;
using MilkCum.Core.Settings;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.CattleConditioning.Ideo;

/// <summary>HC <c>PreceptComp_HandmilkedMemoryThought</c> 等价：按 <see cref="MilkCumDefOf.MC_CattleConditioning"/> 阶段选心情阶段。</summary>
public class PreceptComp_MC_HandmilkedMemoryThought : PreceptComp_SelfTookMemoryThought
{
    public override void Notify_MemberTookAction(HistoryEvent ev, Precept precept, bool canApplySelfTookThoughts)
    {
        if (!MilkCumSettings.cattleConditioningSystemEnabled)
            return;
        if (ev.def != eventDef || !canApplySelfTookThoughts)
            return;
        Pawn milked = ev.args.GetArg<Pawn>(HistoryEventArgsNames.Victim);
        if (milked?.needs?.mood == null)
            return;
        Thought_Memory thoughtMemory = ThoughtMaker.MakeThought(thought, precept);
        int cattleCap = Mathf.Max(0, (MilkCumDefOf.MC_CattleConditioning?.stages?.Count ?? 1) - 1);
        int thoughtCap = Mathf.Max(0, (thought?.stages?.Count ?? 1) - 1);
        int idx = Mathf.Min((milked.health.hediffSet.GetFirstHediffOfDef(MilkCumDefOf.MC_CattleConditioning)?.CurStageIndex).GetValueOrDefault(), cattleCap, thoughtCap);
        thoughtMemory.SetForcedStage(idx);
        if (thoughtMemory is Thought_MemorySocial social)
            social.Init();
        milked.needs.mood.thoughts.memories.TryGainMemory(thoughtMemory, ev.args.GetArg<Pawn>(HistoryEventArgsNames.Doer));
    }
}
