using System.Collections.Generic;
using MilkCum.Core;
using MilkCum.Core.Settings;
using MilkCum.Fluids.Lactation.Data;
using RimWorld;
using Verse;

using static MilkCum.Fluids.Lactation.Helpers.Categories;

namespace MilkCum.Fluids.Lactation.Helpers;

/// <summary>
/// 泌乳状态与分类：是否可产奶、是否泌乳、泌乳状态缓存、默认奶设置。由 ExtensionHelper 拆出，见 记忆库/design/架构原则与重组建议。
/// </summary>
public static class PawnMilkStateExtensions
{
    private const int LactatingStateCacheTicks = 60;
    private static readonly Dictionary<Pawn, (bool value, int tick)> LactatingStateCache = new();

    public static MilkSettings GetDefaultMilkSetting(this Pawn pawn)
    {
        if (pawn == null) { return null; }
        if (GetPawnCategory(pawn) == PawnCategory.None) return null;
        var s = new MilkSettings();
        ApplyFactoryAccessDefaults(pawn, s);
        return s;
    }

    /// <summary>女：自挤/自用默认开；男：默认关。紧急代哺默认关。</summary>
    public static void ApplyFactoryAccessDefaults(this Pawn pawn, MilkSettings s)
    {
        if (pawn == null || s == null) return;
        bool female = pawn.gender == Gender.Female;
        bool animalOrMech = pawn.RaceProps != null && (pawn.RaceProps.Animal || pawn.RaceProps.IsMechanoid);
        // 动物/机械：自挤无意义，保持可被殖民者挤的通道总闸开；紧急关
        if (animalOrMech)
        {
            s.allowMilkingSelf = false;
            s.allowMachineMilkingSelf = false;
            s.allowSelfConsumeProducts = false;
            s.allowBreastFeeding = true;
            s.allowBreastFeedingAdult = false;
            s.enableEmergencyOtherInfantNursing = false;
            s.canBeFed = true;
            return;
        }
        s.allowMilkingSelf = female;
        s.allowMachineMilkingSelf = female;
        s.allowSelfConsumeProducts = female;
        s.allowBreastFeeding = true;
        s.allowBreastFeedingAdult = false;
        s.enableEmergencyOtherInfantNursing = false;
        s.canBeFed = true;
    }

    public static bool IsMilkable(this Pawn pawn) => MilkCumSettings.IsMilkable(pawn);
    public static bool IsLactating(this Pawn pawn) => pawn?.health?.hediffSet?.HasHediff(HediffDefOf.Lactating) ?? false;

    /// <summary>是否有药物诱发的泌乳（催乳素耐受或成瘾）；用于 UI 与添加 EM_DrugLactationBurden 等。</summary>
    public static bool HasDrugInducedLactation(this Pawn pawn)
    {
        if (pawn?.health?.hediffSet == null) return false;
        return (MilkCumDefOf.EM_Prolactin_Tolerance != null && pawn.health.hediffSet.GetFirstHediffOfDef(MilkCumDefOf.EM_Prolactin_Tolerance) != null)
            || (MilkCumDefOf.EM_Prolactin_Addiction != null && pawn.health.hediffSet.GetFirstHediffOfDef(MilkCumDefOf.EM_Prolactin_Addiction) != null);
    }

    /// <summary>统一泌乳判断：本 mod Lactating、或 RJW 的 Lactating_Drug / Lactating_Permanent / Heavy_Lactating_Permanent。带 60 tick 缓存。</summary>
    public static bool IsInLactatingState(this Pawn pawn)
    {
        if (pawn?.health?.hediffSet == null) return false;
        int now = Find.TickManager.TicksGame;
        if (LactatingStateCache.TryGetValue(pawn, out var cached) && now - cached.tick < LactatingStateCacheTicks)
            return cached.value;
        bool value = pawn.health.hediffSet.HasHediff(HediffDefOf.Lactating)
            || (DefDatabase<HediffDef>.GetNamedSilentFail("Lactating_Drug") is HediffDef d1 && pawn.health.hediffSet.HasHediff(d1))
            || (DefDatabase<HediffDef>.GetNamedSilentFail("Lactating_Permanent") is HediffDef d2 && pawn.health.hediffSet.HasHediff(d2))
            || (DefDatabase<HediffDef>.GetNamedSilentFail("Heavy_Lactating_Permanent") is HediffDef d3 && pawn.health.hediffSet.HasHediff(d3));
        LactatingStateCache[pawn] = (value, now);
        return value;
    }

    /// <summary>清除泌乳缓存（如 hediff 变更时可调，非必须）</summary>
    public static void ClearLactatingStateCache(Pawn pawn = null)
    {
        if (pawn == null) LactatingStateCache.Clear();
        else LactatingStateCache.Remove(pawn);
    }
}
