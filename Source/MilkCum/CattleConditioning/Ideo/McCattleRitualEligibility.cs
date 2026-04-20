using System.Linq;
using MilkCum.Core;
using MilkCum.Fluids.Lactation.Helpers;
using RimWorld;
using Verse;

namespace MilkCum.CattleConditioning.Ideo;

/// <summary>HC ExCattleUtils 中与仪式/Meme 相关的判定，改为乳池 + <see cref="MilkCumDefOf.MC_CattleConditioning"/>。</summary>
public static class McCattleRitualEligibility
{
    public const int CattleStageIndex = 3;
    private const float LactatorLThreshold = 0.5f;
    private const float MaxLactatorLThreshold = 0.95f;

    public static bool ColonyCanMilk(Pawn p) =>
        p != null && !p.InMentalState && !p.HostileTo(Faction.OfPlayer) && (p.Faction?.IsPlayer) == true && (p.HostFaction?.IsPlayer).GetValueOrDefault(true);

    public static bool IsMaxLactatorForRitual(Pawn pawn) =>
        pawn?.health?.hediffSet != null
        && pawn.health.hediffSet.HasHediff(HediffDefOf.Lactating)
        && (pawn.LactatingHediffComp()?.CurrentLactationAmount ?? 0f) >= MaxLactatorLThreshold;

    public static bool IsLactatorForRitual(Pawn pawn) =>
        pawn?.health?.hediffSet != null
        && pawn.health.hediffSet.HasHediff(HediffDefOf.Lactating)
        && (pawn.LactatingHediffComp()?.CurrentLactationAmount ?? 0f) >= LactatorLThreshold;

    public static bool IsExCattleForRitual(Pawn pawn)
    {
        if (!IsMaxLactatorForRitual(pawn))
            return false;
        if (MilkCumDefOf.MC_CattleConditioning == null)
            return true;
        var cattle = pawn.health.hediffSet.GetFirstHediffOfDef(MilkCumDefOf.MC_CattleConditioning);
        return cattle == null || cattle.CurStageIndex < CattleStageIndex;
    }

    public static int CountExCattle(Pawn pawn)
    {
        if (pawn?.Map == null)
            return 0;
        int count = 0;
        foreach (Pawn p in pawn.Map.mapPawns.FreeColonistsSpawned)
        {
            if (IsExCattleForRitual(p))
                count++;
        }
        return count;
    }

    public static int CountLactator(Pawn pawn)
    {
        if (pawn?.Map == null)
            return 0;
        int count = 0;
        foreach (Pawn p in pawn.Map.mapPawns.FreeColonistsAndPrisonersSpawned)
        {
            if (IsLactatorForRitual(p))
                count++;
        }
        return count;
    }

    public static bool ExCattleFulfilled(Pawn pawn)
    {
        if (pawn?.Map == null || MilkCumDefOf.MC_ExHumanCattleExalted == null)
            return false;
        int ideoMembers = pawn.Map.mapPawns.FreeColonistsSpawned.Count(p => p.Ideo?.HasPrecept(MilkCumDefOf.MC_ExHumanCattleExalted) == true);
        return CountExCattle(pawn) * 5 >= ideoMembers;
    }

    public static bool LactatorFulfilled(Pawn pawn)
    {
        if (pawn?.Map == null || MilkCumDefOf.MC_ExHumanCattleExalted == null)
            return false;
        int ideoMembers = pawn.Map.mapPawns.FreeColonistsSpawned.Count(p => p.Ideo?.HasPrecept(MilkCumDefOf.MC_ExHumanCattleExalted) == true);
        return CountLactator(pawn) * 5 >= ideoMembers;
    }

    /// <summary>与 HC ExCattleUtils.IsSociallyAcceptableLactating 同意图，戒律 thought 改为 MC_*。</summary>
    public static bool IsSociallyAcceptableLactating(Pawn pawn)
    {
        if (pawn == null)
            return false;
        bool isChildbearer = McIdeoLactationUtility.IsChildbearer(pawn);
        bool upsetBearer = pawn.Ideo?.PreceptsListForReading.Any(pr => pr.def.comps.Any(c =>
            c is PreceptComp_SituationalThought s && s.thought == MilkCumDefOf.MC_Lactating_Unacceptable_Childbearer)) == true;
        bool upsetNotBearer = pawn.Ideo?.PreceptsListForReading.Any(pr => pr.def.comps.Any(c =>
            c is PreceptComp_SituationalThought s && s.thought == MilkCumDefOf.MC_Lactating_Unacceptable_NotChildbearer)) == true;
        return (isChildbearer && !upsetBearer) || (!isChildbearer && !upsetNotBearer);
    }

    /// <summary>与 HC RitualRoleIdeoRehabilitatee 同意图：高泌乳 + 畜化阶段 ≥ accepting（阶段索引 ≥ <see cref="CattleStageIndex"/>）。</summary>
    public static bool QualifiesAsRehabilitatee(Pawn p)
    {
        if (p?.health?.hediffSet == null || MilkCumDefOf.MC_CattleConditioning == null)
            return false;
        if (!IsMaxLactatorForRitual(p))
            return false;
        var cattle = p.health.hediffSet.GetFirstHediffOfDef(MilkCumDefOf.MC_CattleConditioning);
        return cattle != null && cattle.CurStageIndex >= CattleStageIndex;
    }
}
