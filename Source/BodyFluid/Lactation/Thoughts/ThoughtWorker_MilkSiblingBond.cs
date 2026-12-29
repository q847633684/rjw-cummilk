using RimWorld;
using Verse;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

/// <summary>情境：同一乳母确立下的乳兄弟姐妹。</summary>
public class ThoughtWorker_MilkSiblingBond : ThoughtWorker
{
    protected override ThoughtState CurrentSocialStateInternal(Pawn p, Pawn other)
    {
        if (p == null || other == null || p == other) return false;
        if (!p.RaceProps.Humanlike || !other.RaceProps.Humanlike) return false;
        var gc = GameComponent_MilkFlavorMemory.Get();
        if (gc == null) return false;
        if (!gc.AreMilkSiblings(p, other)) return false;
        // 同房间工作/战斗：互助档
        bool together = p.Spawned && other.Spawned && p.Map == other.Map
            && p.GetRoom() != null && p.GetRoom() == other.GetRoom()
            && (p.Drafted || other.Drafted
                || (p.CurJob != null && other.CurJob != null && p.CurJob.def == other.CurJob.def));
        return ThoughtState.ActiveAtStage(together ? 1 : 0);
    }
}
