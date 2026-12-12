using RimWorld;
using Verse;

namespace MilkCum.UI;

/// <summary>生命周期：成/幼/婴文字，避免原版 LifeStage 白实心圆难辨。</summary>
public class PawnColumnWorker_MilkLifeStage : PawnColumnWorker_MilkTextCenter
{
    protected override string GetTextFor(Pawn pawn)
    {
        DevelopmentalStage stage = StageOf(pawn);
        return stage switch
        {
            DevelopmentalStage.Baby => "MilkCum.LifeStageBaby".Translate(),
            DevelopmentalStage.Child => "MilkCum.LifeStageChild".Translate(),
            _ => "MilkCum.LifeStageAdult".Translate(),
        };
    }

    protected override string GetTip(Pawn pawn)
    {
        LifeStageDef def = pawn?.ageTracker?.CurLifeStage;
        if (def == null) return null;
        return def.LabelCap;
    }

    public override int Compare(Pawn a, Pawn b)
        => ((int)StageOf(a)).CompareTo((int)StageOf(b));

    static DevelopmentalStage StageOf(Pawn pawn)
        => pawn?.ageTracker?.CurLifeStage?.developmentalStage ?? DevelopmentalStage.Adult;
}
