using System.Collections.Generic;

namespace BodyFluid.Data;

public static partial class BreastPoolSideMetrics
{
    public static void AggregateBaseCaps(IReadOnlyList<BreastPoolEntry> entries, float adaptMult, out float leftCap, out float rightCap)
    {
        leftCap = 0f;
        rightCap = 0f;
        if (entries == null || !float.IsFinite(adaptMult) || adaptMult <= 0f) return;
        for (int i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            float c = e.Capacity * adaptMult;
            if (!float.IsFinite(c) || c <= 0f) continue;
            if (e.IsLeft) leftCap += c;
            else rightCap += c;
        }
    }
}
