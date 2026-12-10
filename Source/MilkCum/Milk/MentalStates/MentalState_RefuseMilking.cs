using RimWorld;
using Verse;
using Verse.AI;

namespace MilkCum.Milk.MentalStates;

/// <summary>抗拒挤奶：约半天内拒绝他人挤奶/吸奶。见 记忆库/逻辑.md §12.15。</summary>
public class MentalState_RefuseMilking : MentalState
{
	public override RandomSocialMode SocialModeMax() => RandomSocialMode.Quiet;
}
