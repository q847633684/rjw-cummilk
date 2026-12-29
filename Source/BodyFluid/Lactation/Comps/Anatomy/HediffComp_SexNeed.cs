using RimWorld;
using rjw;
using Verse;

namespace BodyFluid.Lactation;

public class HediffCompProperties_SexNeed : HediffCompProperties
{
    public float sexAdjustment;
    public float finishAdjustment;

    public HediffCompProperties_SexNeed() => compClass = typeof(HediffComp_SexNeed);
}

/// <summary>振动器穿戴时调节 RJW 性需求（自 S16 / RainsS16Addons 收编）。</summary>
public class HediffComp_SexNeed : HediffComp
{
    int previousStage = -1;

    HediffCompProperties_SexNeed Props => (HediffCompProperties_SexNeed)props;

    public override void CompPostTickInterval(ref float severityAdjustment, int delta)
    {
        base.CompPostTickInterval(ref severityAdjustment, delta);

        if (Pawn == null) return;
        var sexNeed = Pawn.needs?.TryGetNeed<Need_Sex>();
        if (sexNeed == null)
            return;

        var effecter = parent.TryGetComp<HediffComp_Effecter>();
        int orgasmStageMax = effecter?.Props.severityIndices.max ?? int.MaxValue;

        if (previousStage < parent.CurStageIndex && previousStage == orgasmStageMax)
            sexNeed.CurLevel = sexNeed.CurLevel + Props.finishAdjustment;
        else if (Pawn.IsHashIntervalTick(200, delta))
            sexNeed.CurLevel = sexNeed.CurLevel + Props.sexAdjustment * 0.0033333334f;

        if (previousStage != parent.CurStageIndex)
            previousStage = parent.CurStageIndex;
    }
}