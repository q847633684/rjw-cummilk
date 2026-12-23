using RimWorld;
using Verse;

namespace MilkCum.Milk.Helpers;

/// <summary>建筑通电判定：无电源组件视为通电；可选把故障停机算作未通电。</summary>
public static class BuildingPowerUtility
{
    public static bool IsPowered(Thing thing, bool checkBreakdown = false)
    {
        if (thing == null) return false;
        CompPowerTrader power = thing.TryGetComp<CompPowerTrader>();
        if (power != null && !power.PowerOn) return false;
        if (!checkBreakdown) return true;
        CompBreakdownable breakdown = thing.TryGetComp<CompBreakdownable>();
        return breakdown == null || !breakdown.BrokenDown;
    }
}
