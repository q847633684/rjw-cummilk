using RimWorld;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;

namespace BodyFluid.Gear;

public class ThoughtWorker_Plugged : ThoughtWorker
{
    protected override ThoughtState CurrentStateInternal(Pawn pawn)
    {
        if (pawn.apparel == null) return ThoughtState.Inactive;

        HediffDef pluggedDef = PluggedHediffUtil.Def;
        if (pluggedDef == null) return ThoughtState.Inactive;

        // RISK-03：health/hediffSet 判空防御。
        Hediff hed = pawn.health?.hediffSet?.GetFirstHediffOfDef(pluggedDef);
        if (hed == null) return ThoughtState.Inactive;

        int stage;
        if (hed.Severity < 0.2f) stage = 0;
        else if (hed.Severity < 0.4f) stage = 1;
        else if (hed.Severity < 0.6f) stage = 2;
        else if (hed.Severity < 0.8f) stage = 3;
        else stage = 4;

        // 润滑：紧绷观感降一档（仍保留塞感，不抹成 Inactive）
        if (stage > 0 && GirlCumDownstreamHelper.IsLubricated(pawn))
            stage--;

        return ThoughtState.ActiveAtStage(stage);
    }
}
