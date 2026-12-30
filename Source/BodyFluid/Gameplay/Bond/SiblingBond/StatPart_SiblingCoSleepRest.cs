using RimWorld;
using Verse;

namespace BodyFluid.Bond;

/// <summary>同胞伴侣同床共眠休息恢复倍率（原生 StatPart 挂于 RestRateMultiplier）。</summary>
public class StatPart_SiblingCoSleepRest : StatPart
{
    public override void TransformValue(StatRequest req, ref float val)
    {
        if (req.Thing is not Pawn pawn) return;
        float mult = SiblingBondEnvironmentHelper.CoSleepRestMultiplier(pawn);
        if (mult != 1f)
            val *= mult;
    }

    public override string ExplanationPart(StatRequest req)
    {
        if (req.Thing is not Pawn pawn) return null;
        float mult = SiblingBondEnvironmentHelper.CoSleepRestMultiplier(pawn);
        if (mult == 1f) return null;
        return "BodyFluid.SiblingBond.CoSleepRestStat".Translate() + ": " + mult.ToStringByStyle(ToStringStyle.PercentZero, ToStringNumberSense.Factor);
    }
}
