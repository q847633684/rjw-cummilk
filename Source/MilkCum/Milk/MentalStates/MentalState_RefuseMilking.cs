using RimWorld;
using Verse;
using Verse.AI;

namespace MilkCum.Milk.MentalStates;

/// <summary>
/// 抗拒挤奶：约半天内拒绝<strong>他人</strong>三类接触——手挤、机挤、主动吸奶。
/// 自挤 / 便携泵 / 本人亲喂婴儿不拦。见 记忆库/逻辑.md §12.15。
/// </summary>
public class MentalState_RefuseMilking : MentalState
{
    public override RandomSocialMode SocialModeMax() => RandomSocialMode.Quiet;
}
