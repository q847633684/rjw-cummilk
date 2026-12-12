using MilkCum.Milk.World;
using RimWorld;
using Verse;

namespace MilkCum.Milk.Thoughts;

/// <summary>情境：同一乳母确立下的乳兄弟姐妹。</summary>
public class ThoughtWorker_MilkSiblingBond : ThoughtWorker
{
    protected override ThoughtState CurrentSocialStateInternal(Pawn p, Pawn other)
    {
        if (p == null || other == null || p == other) return false;
        if (!p.RaceProps.Humanlike || !other.RaceProps.Humanlike) return false;
        var gc = GameComponent_MilkFlavorMemory.Get();
        if (gc == null) return false;
        return gc.AreMilkSiblings(p, other) ? ThoughtState.ActiveAtStage(0) : false;
    }
}
