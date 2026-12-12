using MilkCum.Core;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Data;
using RimWorld;
using Verse;

using static MilkCum.Milk.Helpers.Categories;

namespace MilkCum.Milk.Helpers;

public static class PawnMilkQueryExtensions
{
    /// <summary>支持的身份返回代码默认 MilkSettings；逐人权限在产奶表改。见 记忆库/要点.md。
    /// 成人默认 canBeFed=false，避免主表「被喂食」全员绿勾噪音；幼体默认 true。</summary>
    public static MilkSettings GetDefaultMilkSetting(this Pawn pawn)
    {
        if (pawn == null) { return null; }
        MilkSettings Make()
        {
            var ms = new MilkSettings();
            DevelopmentalStage stage = pawn.ageTracker?.CurLifeStage?.developmentalStage
                ?? DevelopmentalStage.Adult;
            if (stage == DevelopmentalStage.Adult) ms.canBeFed = false;
            return ms;
        }
        if (pawn.RaceProps?.Humanlike == true)
            return Make();
        return GetPawnCategory(pawn) switch
        {
            PawnCategory.Animal or PawnCategory.Mechanoid or PawnCategory.Entity
                => Make(),
            _ => null,
        };
    }

    public static float BaseNutritionPerDay(this Pawn p)
    {
        return p.ageTracker.CurLifeStage.hungerRateFactor * p.RaceProps.baseHungerRate * 2.6666667E-05f * 60000f;
    }

    public static bool IsMilkable(this Pawn pawn) => EqualMilkingSettings.IsMilkable(pawn);
    public static bool HasNutritiousMilk(this Pawn pawn) => pawn.IsMilkable() && (pawn.MilkDef().ingestible?.CachedNutrition ?? 0) > 0;
    public static bool HasDrugMilk(this Pawn pawn) => pawn.IsMilkable() && ((pawn.MilkDef().ingestible?.drugCategory ?? DrugCategory.None) != DrugCategory.None);
    public static bool HasEdibleMilk(this Pawn pawn) => pawn.HasNutritiousMilk() || pawn.HasDrugMilk();
    public static bool IsLactating(this Pawn pawn) => pawn?.health?.hediffSet?.HasHediff(HediffDefOf.Lactating) ?? false;

    /// <summary>
    /// 产奶相关 UI：按部位，不看原版性别。泌乳中 || 有 RJW 乳池（乳房 hediff）||
    /// 雌性可产奶动物预配置（无乳房 hediff 时仍可提前指定）。见 记忆库/要点.md。
    /// </summary>
    public static bool ShowsMilkRestrictionColumns(this Pawn producer)
    {
        if (producer == null) return false;
        if (producer.IsLactating()) return true;
        if ((producer.GetBreastPoolEntries()?.Count ?? 0) > 0) return true;
        return producer.RaceProps?.Animal == true
            && producer.gender == Gender.Female
            && producer.IsMilkable();
    }

    /// <summary>
    /// 有能在高潮时射出液体的 RJW 性器官（Fluid 非空且 produceFluidOnOrgasm）。
    /// 与产奶列独立，可并存。见 记忆库/要点.md。
    /// </summary>
    public static bool HasOrgasmFluidGenitals(this Pawn pawn)
    {
        if (pawn == null) return false;
        try
        {
            return Cumpilation.Common.FluidUtility.GetGenitalsWithFluids(pawn, filterForShootsOnOrgasm: true).Count > 0;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>是否有药物诱发的泌乳（催乳素耐受或成瘾），用于显示/添加「药物泌乳负担」等。</summary>
    public static bool HasDrugInducedLactation(this Pawn pawn)
    {
        if (pawn?.health?.hediffSet == null) return false;
        return (EMDefOf.EM_Prolactin_Tolerance != null && pawn.health.hediffSet.GetFirstHediffOfDef(EMDefOf.EM_Prolactin_Tolerance) != null)
            || (EMDefOf.EM_Prolactin_Addiction != null && pawn.health.hediffSet.GetFirstHediffOfDef(EMDefOf.EM_Prolactin_Addiction) != null);
    }

    public static bool AllowToBeFed(this Pawn pawn) => pawn.CompEquallyMilkable()?.MilkSettings?.canBeFed ?? false;

    public static bool SetAllowToBeFed(this Pawn pawn, bool allow)
    {
        MilkSettings milkSettings = pawn.CompEquallyMilkable()?.MilkSettings;
        if (milkSettings == null) return false;
        milkSettings.canBeFed = allow;
        return true;
    }

    /// <summary>指定谁可以使用产出的奶/精液制品：无 producer 允许；自己始终允许；否则看产主 allowedConsumers，空=仅产主本人（囚犯/奴隶亦同，不默认允许殖民者，见 7.4）。劣质奶禁婴儿/幼体。</summary>
    public static bool CanConsumeMilkProduct(this Pawn consumer, Thing food)
    {
        if (consumer == null || food == null) return true;
        if (MilkQualityHelper.IsBabyBlockedByPoorMilk(consumer, food)) return false;
        var comp = food.TryGetComp<CompShowProducer>();
        if (comp?.producer == null) return true;
        return consumer.CanReceiveProducerFluid(comp.producer);
    }

    /// <summary>接受指定产主的精/流体（自动椅灌入等同吃制品权限）：无产主允许；自己始终允许；否则看产主 allowedConsumers，空=仅产主本人。</summary>
    public static bool CanReceiveProducerFluid(this Pawn consumer, Pawn producer)
    {
        if (consumer == null) return false;
        if (producer == null) return true;
        if (producer == consumer) return true;
        var producerComp = producer.CompEquallyMilkable();
        if (producerComp?.allowedConsumers == null || producerComp.allowedConsumers.Count == 0)
            return false;
        return producerComp.allowedConsumers.Contains(consumer);
    }

    public static ThingDef MilkDef(this Pawn pawn) => EqualMilkingSettings.GetMilkProductDef(pawn);
    public static float MilkAmount(this Pawn pawn) => EqualMilkingSettings.GetMilkAmount(pawn);
    public static float MilkMarketValue(this Pawn pawn) => pawn.MilkDef()?.BaseMarketValue ?? 0;
    public static bool MilkTypeCanBreastfeed(this Pawn mom) => EqualMilkingSettings.MilkTypeCanBreastfeed(mom);
    public static bool CanBreastfeedEver(this Pawn mom, Pawn baby) => EqualMilkingSettings.CanBreastfeedEver(mom, baby);
}