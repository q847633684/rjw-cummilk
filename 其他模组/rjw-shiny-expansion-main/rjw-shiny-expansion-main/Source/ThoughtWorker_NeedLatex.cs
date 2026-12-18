using RimWorld;
using Verse;

namespace ShinyExpansion
{
    /// <summary>
    /// Present: wearing latex clothing (not vacbed). Stage tracks current need band.
    /// </summary>
    public class ThoughtWorker_NeedLatexClothing : ThoughtWorker
    {
        protected override ThoughtState CurrentStateInternal(Pawn p)
        {
            if (!Need_LatexLover.HasLatexLoverQuirk(p))
                return ThoughtState.Inactive;
            if (Need_LatexLover.IsBoundInLatexVacbed(p))
                return ThoughtState.Inactive;
            if (!Need_LatexLover.IsWearingLatexClothing(p))
                return ThoughtState.Inactive;

            var need = p.needs?.TryGetNeed(ShinyExpansionDefOf.Latex) as Need_LatexLover;
            if (need == null)
                return ThoughtState.Inactive;

            return ThoughtState.ActiveAtStage(Need_LatexLover.NeedBand(need.CurLevelPercentage));
        }
    }

    /// <summary>
    /// Present: sealed in vacbed. Stage tracks current need band.
    /// </summary>
    public class ThoughtWorker_NeedLatexVacbed : ThoughtWorker
    {
        protected override ThoughtState CurrentStateInternal(Pawn p)
        {
            if (!Need_LatexLover.HasLatexLoverQuirk(p))
                return ThoughtState.Inactive;
            if (!Need_LatexLover.IsBoundInLatexVacbed(p))
                return ThoughtState.Inactive;

            var need = p.needs?.TryGetNeed(ShinyExpansionDefOf.Latex) as Need_LatexLover;
            if (need == null)
                return ThoughtState.Inactive;

            return ThoughtState.ActiveAtStage(Need_LatexLover.NeedBand(need.CurLevelPercentage));
        }
    }

    /// <summary>
    /// Past residual after clothing: not in latex, last fill was clothing.
    /// Stage follows need as it decays — no fixed duration.
    /// </summary>
    public class ThoughtWorker_NeedLatexClothingMemory : ThoughtWorker
    {
        protected override ThoughtState CurrentStateInternal(Pawn p)
        {
            if (!Need_LatexLover.HasLatexLoverQuirk(p))
                return ThoughtState.Inactive;
            if (Need_LatexLover.IsBoundInLatexVacbed(p) || Need_LatexLover.IsWearingLatexClothing(p))
                return ThoughtState.Inactive;

            var need = p.needs?.TryGetNeed(ShinyExpansionDefOf.Latex) as Need_LatexLover;
            if (need == null || need.LastSource != LatexSatisfactionSource.Clothing)
                return ThoughtState.Inactive;

            return ThoughtState.ActiveAtStage(Need_LatexLover.NeedBand(need.CurLevelPercentage));
        }
    }

    /// <summary>
    /// Past residual after vacbed: not in latex, last fill was vacbed.
    /// Stage follows need as it decays — no fixed duration.
    /// </summary>
    public class ThoughtWorker_NeedLatexVacbedMemory : ThoughtWorker
    {
        protected override ThoughtState CurrentStateInternal(Pawn p)
        {
            if (!Need_LatexLover.HasLatexLoverQuirk(p))
                return ThoughtState.Inactive;
            if (Need_LatexLover.IsBoundInLatexVacbed(p) || Need_LatexLover.IsWearingLatexClothing(p))
                return ThoughtState.Inactive;

            var need = p.needs?.TryGetNeed(ShinyExpansionDefOf.Latex) as Need_LatexLover;
            if (need == null || need.LastSource != LatexSatisfactionSource.Vacbed)
                return ThoughtState.Inactive;

            return ThoughtState.ActiveAtStage(Need_LatexLover.NeedBand(need.CurLevelPercentage));
        }
    }

    public class ThoughtWorker_NeedLatex : ThoughtWorker
    {
        protected override ThoughtState CurrentStateInternal(Pawn p) => ThoughtState.Inactive;
    }
}
