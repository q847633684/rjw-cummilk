using System.Collections.Generic;
using RimWorld;
using Verse;
using BodyFluid.RJW;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

/// <summary>10.8-6：人类泌乳且奶量较多但超过 2 游戏日未被挤奶时显示不适心情。</summary>
public class ThoughtWorker_LongTimeNotMilked : ThoughtWorker
{
    static readonly List<BreastPoolEntry> NotMilkedPoolScratch = new(8);

    private const int TicksPerDay = 60000;
    private const int DaysThreshold = 2;

    protected override ThoughtState CurrentStateInternal(Pawn p)
    {
        if (p?.RaceProps?.Humanlike != true) return ThoughtState.Inactive;
        var comp = p.Comp_BodyFluidMilkable();
        if (comp == null || !p.IsLactating()) return ThoughtState.Inactive;
        p.GetBreastPoolEntries(NotMilkedPoolScratch);
        var entries = NotMilkedPoolScratch;
        if (entries.Count == 0 || !RJWBreastTypeProfile.AggregateAllowEngorgedHediff(entries))
            return ThoughtState.Inactive;
        float maxF = UnityEngine.Mathf.Max(0.01f, comp.maxFullness);
        if (comp.Fullness / maxF < 0.3f) return ThoughtState.Inactive;
        var lact = p.LactatingHediffComp();
        int lastTick = lact != null && lact.LastEffectiveEmptyTick >= 0
            ? lact.LastEffectiveEmptyTick
            : comp.LastGatheredTick;
        int elapsed = lastTick >= 0
            ? Find.TickManager.TicksGame - lastTick
            : (p.LactatingHediffWithComps()?.ageTicks ?? 0);
        if (elapsed < TicksPerDay * DaysThreshold) return ThoughtState.Inactive;
        return ThoughtState.ActiveAtStage(0);
    }
}
