using MilkCum.Milk.Helpers;
using RimWorld;
using Verse;

namespace MilkCum.Milk.Comps;

/// <summary>仅连体衣包裹时改移速。查询 <see cref="NanoBodysuitUtility.IsWrapped"/>。</summary>
public class StatPart_NanoSuitWrapMove : StatPart
{
    public override void TransformValue(StatRequest req, ref float val)
    {
        if (req.Thing is not Pawn pawn) return;
        val += NanoBodysuitUtility.WrapMoveSpeed(pawn);
    }

    public override string ExplanationPart(StatRequest req) => null;
}
