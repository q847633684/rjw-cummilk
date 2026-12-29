using System;

namespace MilkCum.Milk.Helpers;

/// <summary>
/// 吞服 Lactating GiveHediff 的作用域标记：仅此窗口内 TryMergeWith 可置 pendingDrugMerge，
/// 避免基因/调试器合并残留串到下次吃药。
/// </summary>
public static class DrugMergeIngestionScope
{
    [ThreadStatic]
    static int depth;

    public static bool IsActive => depth > 0;

    public static void Enter() => depth++;

    public static void Exit()
    {
        if (depth > 0) depth--;
    }
}
