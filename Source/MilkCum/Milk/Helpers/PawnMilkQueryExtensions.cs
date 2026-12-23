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

    public static bool IsMilkable(this Pawn pawn) => MilkCumSettings.IsMilkable(pawn);
    // RISK-03：MilkDef() 可能返回 null，判空后再读 ingestible。
    public static bool HasNutritiousMilk(this Pawn pawn) => pawn.IsMilkable() && (pawn.MilkDef()?.ingestible?.CachedNutrition ?? 0) > 0;
    public static bool HasDrugMilk(this Pawn pawn) => pawn.IsMilkable() && ((pawn.MilkDef()?.ingestible?.drugCategory ?? DrugCategory.None) != DrugCategory.None);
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

    /// <summary>当前这次泌乳是否由催乳药维持。残留耐受或成瘾本身不算。</summary>
    public static bool HasDrugInducedLactation(this Pawn pawn)
    {
        if (pawn?.health?.hediffSet == null || !pawn.IsLactating()) return false;
        return pawn.LactatingHediffComp()?.DrugInducedLactation == true;
    }

    public static bool AllowToBeFed(this Pawn pawn) => pawn.CompMilkCumMilkable()?.MilkSettings?.canBeFed ?? false;

    public static bool SetAllowToBeFed(this Pawn pawn, bool allow)
    {
        MilkSettings milkSettings = pawn.CompMilkCumMilkable()?.MilkSettings;
        if (milkSettings == null) return false;
        milkSettings.canBeFed = allow;
        return true;
    }

    /// <summary>指定谁可以使用产出的奶/精液制品：无 producer 允许；自己始终允许；否则看产主 allowedConsumers，空=仅产主本人（囚犯/奴隶亦同，不默认允许殖民者，见 7.4）。劣质奶禁婴儿/幼体。</summary>
    public static bool CanConsumeMilkProduct(this Pawn consumer, Thing food)
    {
        if (consumer == null || food == null) return true;
        if (MilkQualityHelper.IsBabyBlockedByPoorMilk(consumer, food)) return false;
        if (FluidRecipeExtender.IsExtendedMeal(food)) return true;
        var comp = food.TryGetComp<CompShowProducer>();
        if (comp?.producer == null) return true;
        return consumer.CanReceiveProducerFluid(comp.producer);
    }

    /// <summary>接受指定产主的精/流体（自动椅灌入等同吃制品权限）：无产主允许；自己始终允许；优先 allowedCumConsumers，空则回退 allowedConsumers；空=仅产主本人。</summary>
    /// <summary>统一产液消费入口。默认按精液名单；乳汁/潮吹液请走 CanReceiveProducerFluid(consumer, producer, milkOrGirlCum: true)。</summary>
    public static bool CanReceiveProducerFluid(this Pawn consumer, Pawn producer)
        => consumer.CanReceiveProducerFluid(producer, milkOrGirlCum: false);

    /// <summary>按液体分流：milkOrGirlCum 读 allowedConsumers；否则读 allowedCumConsumers（空则回退 consumers）。</summary>
    public static bool CanReceiveProducerFluid(this Pawn consumer, Pawn producer, bool milkOrGirlCum)
    {
        if (consumer == null) return false;
        if (producer == null) return true;
        if (producer == consumer) return true;
        var producerComp = producer.CompMilkCumMilkable();
        if (producerComp == null) return false;
        producerComp.EnsureAllowedLists();
        // 床边直吃等消费入口统一走 AccessGate 第1关（囚犯/奴隶绕开；有锁时持钥独占）
        return AccessGate.Can(
            milkOrGirlCum ? AccessGateAction.ConsumeMilk : AccessGateAction.ConsumeCum,
            consumer, producer, out _);
    }


    public static ThingDef MilkDef(this Pawn pawn)
    {
        if (MilkCum.Compat.RjwGenesCompat.HasCumBreasts(pawn))
            return DefDatabase<ThingDef>.GetNamedSilentFail("Cumpilation_Cum") ?? MilkCumSettings.GetMilkProductDef(pawn);
        return MilkCumSettings.GetMilkProductDef(pawn);
    }
    public static float MilkAmount(this Pawn pawn) => MilkCumSettings.GetMilkAmount(pawn);
    public static float MilkMarketValue(this Pawn pawn) => pawn.MilkDef()?.BaseMarketValue ?? 0;
    public static bool MilkTypeCanBreastfeed(this Pawn mom) => MilkCumSettings.MilkTypeCanBreastfeed(mom);
    public static bool CanBreastfeedEver(this Pawn mom, Pawn baby) => MilkCumSettings.CanBreastfeedEver(mom, baby);
}
