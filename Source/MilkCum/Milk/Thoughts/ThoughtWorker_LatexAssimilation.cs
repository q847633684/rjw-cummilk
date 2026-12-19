using MilkCum.Milk.Comps;
using RimWorld;
using Verse;

namespace MilkCum.Milk.Thoughts;

public abstract class ThoughtWorker_LatexLayerRejectionBase : ThoughtWorker
{
    protected abstract int Layer { get; }

    protected override ThoughtState CurrentStateInternal(Pawn p)
    {
        float sev = LatexAssimilationSystem.GetWorstLayerRejectionSeverity(p, Layer);
        if (sev < 0f) return ThoughtState.Inactive;
        if (sev < LatexAssimilationSystem.Stage2Threshold) return ThoughtState.ActiveAtStage(0);
        if (sev < LatexAssimilationSystem.Stage3Threshold) return ThoughtState.ActiveAtStage(1);
        if (sev < LatexAssimilationSystem.Stage4Threshold) return ThoughtState.ActiveAtStage(2);
        return ThoughtState.Inactive;
    }
}

public class ThoughtWorker_LatexLayerRejection_Layer1 : ThoughtWorker_LatexLayerRejectionBase
{
    protected override int Layer => 1;
}

public class ThoughtWorker_LatexLayerRejection_Layer2 : ThoughtWorker_LatexLayerRejectionBase
{
    protected override int Layer => 2;
}

public class ThoughtWorker_LatexLayerRejection_Layer3 : ThoughtWorker_LatexLayerRejectionBase
{
    protected override int Layer => 3;
}

public class ThoughtWorker_LatexLayerRejection_Layer4 : ThoughtWorker_LatexLayerRejectionBase
{
    protected override int Layer => 4;
}

/// <summary>Mild resonance (+3 mood) when wearer != producer, resonant, and 25% &lt;= assimilation &lt; 70%.</summary>
public class ThoughtWorker_LatexResonance_Mild : ThoughtWorker
{
    protected override ThoughtState CurrentStateInternal(Pawn p)
    {
        HediffComp_LatexAssimilation ctrl = LatexAssimilationSystem.GetController(p);
        if (ctrl == null || !ctrl.cachedHasResonanceMild || ctrl.cachedHasResonanceStrong)
            return ThoughtState.Inactive;
        return ThoughtState.ActiveDefault;
    }
}

/// <summary>Strong resonance (+6 mood) when wearer != producer, resonant, and assimilation &gt;= 70%.</summary>
public class ThoughtWorker_LatexResonance_Strong : ThoughtWorker
{
    protected override ThoughtState CurrentStateInternal(Pawn p)
    {
        HediffComp_LatexAssimilation ctrl = LatexAssimilationSystem.GetController(p);
        if (ctrl == null || !ctrl.cachedHasResonanceStrong)
            return ThoughtState.Inactive;
        return ThoughtState.ActiveDefault;
    }
}
