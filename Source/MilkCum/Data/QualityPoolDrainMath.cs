using System.Collections.Generic;

namespace MilkCum.Milk.Data;

/// <summary>奶质盖章：只把本次乳池实扣侧算进病侧压质。Charge 分摊侧不写入。</summary>
public static class QualityPoolDrainMath
{
    /// <summary>用本次扣池记下的侧覆盖集合。drainedThisCall 为 null 时清空。</summary>
    public static void Replace(HashSet<string> target, IReadOnlyList<string> drainedThisCall)
    {
        if (target == null) return;
        target.Clear();
        if (drainedThisCall == null) return;
        for (int i = 0; i < drainedThisCall.Count; i++)
        {
            string key = drainedThisCall[i];
            if (!string.IsNullOrEmpty(key))
                target.Add(key);
        }
    }

    /// <summary>valid 为 false 时检查全部 drainedKeys；valid 为 true 时只检查本次乳池实扣侧。</summary>
    public static bool CountsTowardMastitisCap(bool valid, HashSet<string> poolDrainedKeys, string key)
    {
        if (!valid) return true;
        return poolDrainedKeys != null && poolDrainedKeys.Contains(key);
    }
}
