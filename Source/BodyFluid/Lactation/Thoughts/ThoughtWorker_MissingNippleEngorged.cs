using System.Collections.Generic;
using RimWorld;
using Verse;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

/// <summary>
/// Option B 情绪记忆：泌乳期缺失单侧或双侧乳头时产生憋胀不适（满度 ≥ 85% 进入重度阶段）。
/// 零逐帧分配（复用静态 scratch）。
/// </summary>
public class ThoughtWorker_MissingNippleEngorged : ThoughtWorker
{
    static readonly List<BreastPoolEntry> Scratch = new(4);

    protected override ThoughtState CurrentStateInternal(Pawn p)
    {
        if (p == null || !p.RaceProps.Humanlike || !p.IsLactating())
            return ThoughtState.Inactive;
        if (!p.HasRealBreastLeafParts())
            return ThoughtState.Inactive;

        bool leftBlocked = !p.IsBreastSideMissing(isLeft: true) && p.IsNippleSideMissing(isLeft: true);
        bool rightBlocked = !p.IsBreastSideMissing(isLeft: false) && p.IsNippleSideMissing(isLeft: false);
        if (!leftBlocked && !rightBlocked)
            return ThoughtState.Inactive;

        Comp_BodyFluidMilkable milk = p.Comp_BodyFluidMilkable();
        if (milk != null)
        {
            p.GetBreastPoolEntries(Scratch);
            for (int i = 0; i < Scratch.Count; i++)
            {
                BreastPoolEntry e = Scratch[i];
                if ((e.IsLeft && leftBlocked) || (!e.IsLeft && rightBlocked))
                {
                    if (e.Capacity > 0.01f && milk.GetFullnessForKey(e.Key) / e.Capacity >= 0.85f)
                        return ThoughtState.ActiveAtStage(1);
                }
            }
        }
        return ThoughtState.ActiveAtStage(0);
    }
}
