using RimWorld;
using Verse;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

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
        bool bond = gc.IsWetNurseOf(p, other) || gc.IsWetNurseOf(other, p);
        if (!bond) return false;
        // 贵族/强血乳子：更高档奶妈羁绊
        Pawn child = gc.IsWetNurseOf(p, other) ? other : p;
        bool noble = (ModsConfig.RoyaltyActive && child.royalty?.MostSeniorTitle != null)
            || BodyFluid.Compat.AciLactationCompat.HasStrongBlood(child);
        return ThoughtState.ActiveAtStage(noble ? 1 : 0);
    }
}
