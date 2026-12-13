using MilkCum.Milk.Helpers;
using RimWorld;
using Verse;

namespace MilkCum.Milk.Thoughts;

/// <summary>塞子×胀奶：舒适偏移接到情境心情（无独立 Comfort Stat）。</summary>
public class ThoughtWorker_PlugEngorgeComfort : ThoughtWorker
{
    protected override ThoughtState CurrentStateInternal(Pawn p)
    {
        if (p?.RaceProps?.Humanlike != true) return ThoughtState.Inactive;
        float off = PlugEngorgementHelper.GetComfortOffset(p);
        if (off >= -0.01f) return ThoughtState.Inactive;
        // stage0 轻、stage1 重
        return ThoughtState.ActiveAtStage(off <= -0.035f ? 1 : 0);
    }
}
