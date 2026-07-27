using MilkCum.Fluids.Lactation.Comps;
using MilkCum.Fluids.Lactation.Helpers;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Integration;

/// <summary>
/// 第三方模组接入 TianTian.MilkCum 乳池的推荐入口。
/// <para>
/// RJW 前提：完整乳池能力依赖 RJW（解剖部件 / 乳房列表等）。本 API 以
/// <see cref="ModIntegrationGates.RjwModActive"/> 为安全闸——闸为 false 时方法直接失败/空操作；
/// 这不是「无 RJW 也可运行」模式，而是避免缺依赖时误写状态。
/// </para>
/// <para>
/// 请经本 API 读写乳池（优先 <see cref="TryDrainPoolForConsume"/>），勿直接写
/// <c>CompMilkable.fullness</c> 或 <c>HediffComp_Lactating.Charge</c>
/// （设置里虽可开启对二者的自动桥接，仍建议优先走本入口）。
/// </para>
/// </summary>
public static class EqualMilkLactationApi
{
    /// <summary>取得小人身上的 <see cref="CompEquallyMilkable"/>（无则 null）。</summary>
    public static CompEquallyMilkable TryGetMilkPoolComp(Pawn pawn) => pawn?.CompEquallyMilkable();

    /// <summary>将当前泌乳 Hediff 的 Charge 与乳池总满度对齐，并视降幅调用 <c>OnGathered</c>。</summary>
    public static void SyncLactatingChargeFromPool(Pawn pawn) => pawn?.LactatingHediffComp()?.SyncChargeFromPool();

    /// <summary>
    /// 需 RJW 已激活；<see cref="ModIntegrationGates.RjwModActive"/> 仅为安全闸，非无 RJW 支持。
    /// </summary>
    static bool TryGetPoolCompIfRjw(Pawn pawn, out CompEquallyMilkable comp)
    {
        comp = null;
        if (!ModIntegrationGates.RjwModActive || pawn == null) return false;
        comp = pawn.CompEquallyMilkable();
        return comp != null;
    }

    /// <summary>
    /// 将乳池总目标设为 <paramref name="targetPoolUnits"/>（池单位，与 UI/Charge 同单位），按比例分摊到各乳池 key；
    /// 联动排空炎症缓解、短时进水突发、<see cref="SyncLactatingChargeFromPool"/>。
    /// 要求 RJW 激活，否则返回 false。
    /// </summary>
    public static bool TryApplyTotalPoolTarget(Pawn pawn, float targetPoolUnits)
    {
        if (!TryGetPoolCompIfRjw(pawn, out var comp)) return false;
        float stretch = Mathf.Max(0.01f, comp.GetPoolStretchCapacityTotal());
        comp.ApplyExternalTotalTarget(targetPoolUnits, stretch, "EqualMilkLactationApi.TryApplyTotalPoolTarget");
        return true;
    }

    /// <summary>
    /// 按游戏内「手挤」规则从乳池扣量（导管压力/炎症阻力等）：与玩家挤奶一致；扣后同步 Charge。
    /// 若需无视导管、纯比例改变总量，请用 <see cref="TryApplyTotalPoolTarget"/>。
    /// 要求 RJW 激活，否则返回 0。
    /// </summary>
    /// <returns>实际扣掉的池单位量。</returns>
    public static float TryDrainPoolForConsume(Pawn pawn, float amountPoolUnits)
    {
        if (amountPoolUnits <= 0f || !TryGetPoolCompIfRjw(pawn, out var comp)) return 0f;
        float drained = comp.DrainForConsume(amountPoolUnits, null, false);
        if (drained > 0f) SyncLactatingChargeFromPool(pawn);
        return drained;
    }
}
