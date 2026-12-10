using MilkCum.RJW;
using RimWorld;
using Verse;

namespace MilkCum.Milk.Helpers;

/// <summary>
/// 带锁泵 Gizmo 开关共用门槛：Holokey ∧ 机挤（自=allowSelfMachine / 他=机挤名单）。
/// 接触类关泵只要 Holokey，见 Comp CanActorStop*ForAccess。见 记忆库/逻辑.md §12.17。
/// </summary>
public static class BondagePumpToggleAuth
{
	public static bool CanOperate(Pawn actor, Pawn wearer, Apparel lockedPump)
	{
		if (actor == null || wearer == null || lockedPump == null || actor.Destroyed || wearer.Destroyed)
			return false;
		if (!RjwBondageHelper.HasMatchingHolokey(actor, lockedPump))
			return false;
		if (actor == wearer)
			return wearer.CompEquallyMilkable()?.MilkSettings?.allowSelfMachine == true;
		return ExtensionHelper.IsAllowedMachineMilker(wearer, actor);
	}
}
