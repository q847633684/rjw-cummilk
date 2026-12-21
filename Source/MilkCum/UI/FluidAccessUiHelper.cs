using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;
using MilkCum.RJW;
using RimWorld;
using Verse;

namespace MilkCum.UI;

/// <summary>体液权限 UI 共用：锁标判定、机械体/实体入口。</summary>
public static class FluidAccessUiHelper
{
    /// <summary>
    /// 胸 / 下体 / 导尿管 / 后庭 / 头套任一处于上锁或封堵时返回 true。
    /// 阶段一已并入 AnusLocked；含 UrethraLocked。
    /// </summary>
    public static bool HasAnyAccessLockOrSeal(Pawn pawn)
    {
        if (pawn == null) return false;

        Comp_NanoBodysuit nano = NanoBodysuitUtility.GetWornComp(pawn);
        if (nano != null)
        {
            if (nano.HoodLocked || nano.BreastsLocked || nano.GenitalsLocked || nano.AnusLocked || nano.UrethraLocked)
                return true;
            // 头套封嘴也算封堵入口
            if (nano.MouthCovered && nano.IsHololocked)
                return true;
        }

        if (RjwBondageHelper.GetWornLockedPortablePump(pawn) != null)
            return true;
        if (RjwBondageHelper.IsLockedPumpSealed(pawn))
            return true;

        // 带锁衣物（贞操带等）与导尿管类装备
        if (pawn.apparel?.WornApparel != null)
        {
            for (int i = 0; i < pawn.apparel.WornApparel.Count; i++)
            {
                Apparel ap = pawn.apparel.WornApparel[i];
                if (ap == null) continue;
                if (Comp_LockableApparel.IsLockedApparel(ap))
                    return true;
                string dn = ap.def?.defName ?? "";
                if (dn.IndexOf("Catheter", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
                if (dn.IndexOf("Chastity", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            }
        }
        return false;
    }

    /// <summary>机械体或 Anomaly 收容实体需要选中底栏 Gizmo（不进 RJW 三表）。</summary>
    public static bool NeedsSelectedFluidAccessGizmo(Pawn pawn)
    {
        if (pawn?.RaceProps == null) return false;
        if (!PawnColumnWorker_ProducerRestrictions.ShouldShowFor(pawn)) return false;

        if (pawn.RaceProps.IsMechanoid)
            return MilkCum.Core.MilkCumSettings.mechanoidBreastfeed?.AllowBreastfeeding == true;

        if (ModsConfig.AnomalyActive && pawn.IsEntity)
        {
            // 实体产奶路径开启时（异形奶 Def 存在且可被注入产奶组件）
            return MilkCum.Core.MilkCumDefOf.MilkCum_AlienMilk != null
                || pawn.IsLactating()
                || pawn.CompMilkCumMilkable() != null;
        }
        return false;
    }
}
