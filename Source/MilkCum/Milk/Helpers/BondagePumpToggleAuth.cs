using MilkCum.RJW;
using RimWorld;
using Verse;

namespace MilkCum.Milk.Helpers;

/// <summary>
/// 带锁泵 Gizmo 开关：只认配对 Holokey（名单管意愿，不管锁）。
/// 接触类关泵同样只要 Holokey，见 Comp CanActorStop*ForAccess。见 记忆库/逻辑.md §12.17。
/// </summary>
public static class BondagePumpToggleAuth
{
    public static bool CanOperate(Pawn actor, Pawn wearer, Apparel lockedPump)
    {
        if (actor == null || wearer == null || lockedPump == null || actor.Destroyed || wearer.Destroyed)
            return false;
        return RjwBondageHelper.HasMatchingHolokey(actor, lockedPump);
    }
}
