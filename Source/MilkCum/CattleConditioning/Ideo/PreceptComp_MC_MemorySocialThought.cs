using MilkCum.Core.Settings;
using RimWorld;
using Verse;

namespace MilkCum.CattleConditioning.Ideo;

/// <summary>HC <c>PreceptComp_MemorySocialThought</c>：在 <see cref="HistoryEventArgsNames.Victim"/> 存在且与 Doer 不同时，为进食者记录对产主的社交记忆。</summary>
public class PreceptComp_MC_MemorySocialThought : PreceptComp_SelfTookMemoryThought
{
	public override void Notify_MemberTookAction(HistoryEvent ev, Precept precept, bool canApplySelfTookThoughts)
	{
		if (!MilkCumSettings.cattleConditioningSystemEnabled)
			return;
		if (ev.def != eventDef || !canApplySelfTookThoughts)
			return;
		Pawn doer = ev.args.GetArg<Pawn>(HistoryEventArgsNames.Doer);
		if (doer?.needs?.mood == null)
			return;
		if (!ev.args.TryGetArg(HistoryEventArgsNames.Victim, out Pawn other) || other == null || other == doer)
			return;
		Thought_Memory thoughtMemory = ThoughtMaker.MakeThought(thought, precept);
		doer.needs.mood.thoughts.memories.TryGainMemory(thoughtMemory, other);
	}
}
