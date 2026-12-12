using MilkCum.Milk.World;
using RimWorld;
using Verse;

namespace MilkCum.Milk.Thoughts;

/// <summary>情境：确立的乳母/乳子同图同阵营时轻度好感。</summary>
public class ThoughtWorker_WetNurseBond : ThoughtWorker
{
    protected override ThoughtState CurrentSocialStateInternal(Pawn p, Pawn other)
    {
        if (p == null || other == null || p == other) return false;
        if (!p.RaceProps.Humanlike || !other.RaceProps.Humanlike) return false;
        if (!p.Spawned || !other.Spawned || p.Map != other.Map) return false;
        if (p.Faction == null || other.Faction == null || p.Faction != other.Faction) return false;
        if (p.HostileTo(other)) return false;
        var gc = GameComponent_MilkFlavorMemory.Get();
        if (gc == null) return false;
        if (gc.IsWetNurseOf(p, other) || gc.IsWetNurseOf(other, p))
            return ThoughtState.ActiveAtStage(0);
        return false;
    }
}
