using System;
using System.Collections.Generic;
using System.Linq;
using MilkCum.Core;
using MilkCum.Core.Settings;
using MilkCum.Fluids.Shared.Comps;
using RimWorld;
using Verse;

namespace MilkCum.Fluids.Lactation.Helpers;

/// <summary>
/// 吸奶/挤奶/哺乳权限与名单：Allow*、Allowed*、名单（allowedBreastfeeders/allowedMilkers/allowedConsumers）。
/// 另包含床主、首次泌乳记忆与哺乳/育儿相关的文案逻辑。
/// 该类也允许通过公开的 Handler 列表扩展外部权限判定。
/// </summary>
public static class MilkPermissionExtensions
{
    #region 开放接口：谁可以使用我的奶 / 奶制品（供其他 mod 覆盖或扩展权限逻辑）

    /// <summary>
    /// 吸奶/挤奶权限的外部处理器。产主 producer 是否允许 doer 使用自己的奶（直接吸奶或挤奶）。
    /// 返回 true=允许，false=不允许，null=交回内置逻辑（名单 + 默认子女+伴侣）。
    /// 按注册顺序调用，第一个返回非 null 的结果即采用。
    /// </summary>
    public static readonly List<Func<Pawn, Pawn, bool?>> AllowSucklerHandlers = new List<Func<Pawn, Pawn, bool?>>();

    /// <summary>
    /// 奶制品食用权限的外部处理器。产主 producer 是否允许 consumer 食用自己的奶制品（含带 CompShowProducer 的奶/精液制品）。
    /// 返回 true=允许，false=不允许，null=交回内置逻辑（allowedConsumers 名单，空=默认子女+Lover/Spouse，见 ADR-008）。
    /// 按注册顺序调用，第一个返回非 null 的结果即采用。
    /// </summary>
    public static readonly List<Func<Pawn, Pawn, Thing, bool?>> CanConsumeMilkProductHandlers = new List<Func<Pawn, Pawn, Thing, bool?>>();

    #endregion
    public static bool AllowMilking(this Pawn pawn) => pawn.CompEquallyMilkable()?.MilkSettings?.allowMilking ?? false;
    public static bool SetAllowMilking(this Pawn pawn, bool allow)
    {
        MilkSettings milkSettings = pawn.CompEquallyMilkable()?.MilkSettings;
        if (milkSettings == null) return false;
        milkSettings.allowMilking = allow;
        return true;
    }
    public static bool AllowToBeFed(this Pawn pawn) => pawn.CompEquallyMilkable()?.MilkSettings?.canBeFed ?? false;
    public static bool SetAllowToBeFed(this Pawn pawn, bool allow)
    {
        MilkSettings milkSettings = pawn.CompEquallyMilkable()?.MilkSettings;
        if (milkSettings == null) return false;
        milkSettings.canBeFed = allow;
        return true;
    }
    public static bool AllowMilkingSelf(this Pawn pawn) => pawn.CompEquallyMilkable()?.MilkSettings?.allowMilkingSelf ?? false;
    public static bool SetAllowMilkingSelf(this Pawn pawn, bool allow)
    {
        MilkSettings milkSettings = pawn.CompEquallyMilkable()?.MilkSettings;
        if (milkSettings == null) return false;
        milkSettings.allowMilkingSelf = allow;
        return true;
    }
    /// <summary>是否允许自己食用产出的奶/精液制品。默认 false。</summary>
    public static bool AllowSelfConsumeProducts(this Pawn pawn) => pawn.CompEquallyMilkable()?.MilkSettings?.allowSelfConsumeProducts ?? false;
    /// <summary>设置是否允许自己食用产出的奶/精液制品。</summary>
    public static bool SetAllowSelfConsumeProducts(this Pawn pawn, bool allow)
    {
        MilkSettings milkSettings = pawn.CompEquallyMilkable()?.MilkSettings;
        if (milkSettings == null) return false;
        milkSettings.allowSelfConsumeProducts = allow;
        return true;
    }
    public static bool AllowBreastFeeding(this Pawn pawn) => pawn.CompEquallyMilkable()?.MilkSettings?.allowBreastFeeding ?? false;
    public static bool SetAllowBreastFeeding(this Pawn pawn, bool allow)
    {
        MilkSettings milkSettings = pawn.CompEquallyMilkable()?.MilkSettings;
        if (milkSettings == null) return false;
        milkSettings.allowBreastFeeding = allow;
        return true;
    }
    public static bool AllowBreastFeedingAdult(this Pawn pawn) => pawn.CompEquallyMilkable()?.MilkSettings?.allowBreastFeedingAdult ?? false;
    public static bool SetAllowBreastFeedingAdult(this Pawn pawn, bool allow)
    {
        MilkSettings milkSettings = pawn.CompEquallyMilkable()?.MilkSettings;
        if (milkSettings == null) return false;
        milkSettings.allowBreastFeedingAdult = allow;
        return true;
    }
    /// <summary>
    /// 按年龄/关系门控哺乳（ADR-008）：
    /// Baby → 日常 <see cref="AllowBreastFeeding"/>；
    /// Lover/Spouse（成人）→ 日常伦理，同走 <see cref="AllowBreastFeeding"/>；
    /// 其他 Child/Adult → 畜化例外：总闸 + <see cref="AllowBreastFeedingAdult"/>。
    /// </summary>
    public static bool AllowBreastFeedByAge(this Pawn pawn, Pawn baby)
    {
        if (pawn == null || baby == null || pawn == baby) return false;
        if (!baby.IsAdult()) return pawn.AllowBreastFeeding();
        // 情侣/配偶且为自由身份：日常可直接吸。奴囚配偶不默认（ADR-010，须显式名单）。
        if (pawn.IsLoverOrSpouseOf(baby) && !baby.IsUnfreeColonyHuman())
            return pawn.AllowBreastFeeding();
        return MilkCumSettings.cattleConditioningSystemEnabled && pawn.AllowBreastFeedingAdult();
    }

    /// <summary>doer 是否为 producer 的 Lover 或 Spouse。</summary>
    public static bool IsLoverOrSpouseOf(this Pawn producer, Pawn doer)
    {
        if (producer?.relations == null || doer == null) return false;
        return producer.relations.DirectRelationExists(PawnRelationDefOf.Lover, doer)
            || producer.relations.DirectRelationExists(PawnRelationDefOf.Spouse, doer);
    }

    /// <summary>殖民地奴隶或囚犯（非自愿劳动力）。见 ADR-010。</summary>
    public static bool IsUnfreeColonyHuman(this Pawn pawn) =>
        pawn != null && (pawn.IsPrisonerOfColony || pawn.IsSlaveOfColony);

    /// <summary>自由殖民者（非囚非奴）。</summary>
    public static bool IsFreeColonistHuman(this Pawn pawn) =>
        pawn != null && Categories.GetPawnCategory(pawn) == Categories.PawnCategory.Colonist;

    /// <summary>奴/囚产主：奶按殖民地资源默认，而非家庭伦理。ADR-010。</summary>
    public static bool IsColonyResourceMilkProducer(this Pawn pawn)
    {
        if (pawn == null) return false;
        var c = Categories.GetPawnCategory(pawn);
        return c == Categories.PawnCategory.Prisoner || c == Categories.PawnCategory.Slave;
    }

    /// <summary>空名单默认：谁可直接吸。奴囚喝者永不默认；其余回落家庭圈（ADR-008/010）。</summary>
    public static bool IsDefaultAllowedBreastfeedTarget(Pawn producer, Pawn doer)
    {
        if (producer == null || doer == null) return false;
        if (doer.IsUnfreeColonyHuman()) return false;
        return IsDefaultAllowedSuckler(producer, doer);
    }

    /// <summary>空名单默认：谁可挤该产主。奴囚产主 → 自由殖民者；殖民者产主 → 家庭圈且挤奶者非奴囚。</summary>
    public static bool IsDefaultAllowedMilker(Pawn producer, Pawn doer)
    {
        if (producer == null || doer == null) return false;
        if (producer.IsColonyResourceMilkProducer())
            return doer.IsFreeColonistHuman();
        if (doer.IsUnfreeColonyHuman()) return false;
        return IsDefaultAllowedSuckler(producer, doer);
    }

    /// <summary>空名单默认：谁可喝制品。奴囚产主 → 自由殖民者；殖民者产主 → 家庭圈且喝者非奴囚（奴囚默认不能喝殖民者奶）。</summary>
    public static bool IsDefaultAllowedConsumer(Pawn producer, Pawn consumer)
    {
        if (producer == null || consumer == null) return false;
        if (consumer.IsUnfreeColonyHuman()) return false;
        if (producer.IsColonyResourceMilkProducer())
            return consumer.IsFreeColonistHuman();
        return IsDefaultAllowedSuckler(producer, consumer);
    }

    /// <summary>UI/预填：默认制品消费者（奴囚产主=同地图自由殖民者）。</summary>
    public static List<Pawn> GetDefaultConsumers(Pawn producer)
    {
        var seen = new HashSet<Pawn>();
        var list = new List<Pawn>();
        if (producer == null) return list;
        if (producer.IsColonyResourceMilkProducer())
        {
            Map map = producer.MapHeld;
            if (map?.mapPawns?.FreeColonistsSpawned == null) return list;
            foreach (Pawn p in map.mapPawns.FreeColonistsSpawned)
            {
                if (p == null || p.Destroyed || !p.IsFreeColonistHuman()) continue;
                if (seen.Add(p)) list.Add(p);
            }
            return list;
        }
        foreach (Pawn p in YieldDefaultSucklers(producer))
        {
            if (p.IsUnfreeColonyHuman()) continue;
            if (seen.Add(p)) list.Add(p);
        }
        return list;
    }

    /// <summary>UI/预填：默认挤奶者（奴囚产主=同地图自由殖民者）。</summary>
    public static List<Pawn> GetDefaultMilkers(Pawn producer)
    {
        if (producer != null && producer.IsColonyResourceMilkProducer())
            return GetDefaultConsumers(producer);
        var seen = new HashSet<Pawn>();
        var list = new List<Pawn>();
        foreach (Pawn p in YieldDefaultSucklers(producer))
        {
            if (p.IsUnfreeColonyHuman()) continue;
            if (seen.Add(p)) list.Add(p);
        }
        return list;
    }

    /// <summary>指定“谁可以使用我的奶”：产奶者名单，默认预填子女+伴侣；吸奶与挤奶均按此名单。含年龄/畜化门控（ADR-008）。</summary>
    public static bool AllowedToBreastFeed(this Pawn pawn, Pawn baby)
    {
        if (baby?.MapHeld == null || pawn?.MapHeld == null || baby.MapHeld != pawn.MapHeld) { return false; }
        try
        {
            if (baby.IsForbiddenHeld(pawn)) { return false; }
        }
        catch
        {
            return false;
        }
        if (pawn == baby) { return false; }
        if (!pawn.AllowBreastFeedByAge(baby)) { return false; }
        if (!pawn.CanBreastfeedEver(baby)) { return false; }
        bool listed = IsAllowedBreastfeed(pawn, baby);
        bool wet = EmergencyNursingHelper.AllowsWetNurse(pawn, baby);
        bool emergency = !listed && !wet && EmergencyNursingHelper.AllowsEmergency(pawn, baby);
        if (!listed && !wet && !emergency) { return false; }
        var babyComp = baby.CompEquallyMilkable();
        if (babyComp != null && !babyComp.AllowedToBeAutoFedBy(pawn)) { return false; }
        return true;
    }

    /// <summary>产主 producer 的“父母”之一是否为 doer（用于默认名单排除父母，只保留子女+伴侣）。</summary>
    public static bool IsParentOf(this Pawn producer, Pawn doer)
    {
        if (producer?.relations?.DirectRelations == null || doer == null) return false;
        return producer.relations.DirectRelations.Any(r => r.def == PawnRelationDefOf.Parent && r.otherPawn == doer);
    }

    /// <summary>仅根据关系与设置生成默认允许集合（不查 comp）。供 GetDefaultSucklers 与 IsDefaultAllowedSuckler 共用。</summary>
    public static IEnumerable<Pawn> YieldDefaultSucklers(Pawn producer)
    {
        if (producer?.relations == null) yield break;
        bool incChild = MilkCumSettings.defaultSucklerIncludeChildren;
        bool incLover = MilkCumSettings.defaultSucklerIncludeLover;
        bool incSpouse = MilkCumSettings.defaultSucklerIncludeSpouse;
        bool exclParent = MilkCumSettings.defaultSucklerExcludeParents;
        if (incChild && producer.relations.Children != null)
        {
            foreach (Pawn p in producer.relations.Children)
                if (p != null && !p.Destroyed)
                    yield return p;
        }
        if ((incLover || incSpouse) && producer.relations.DirectRelations != null)
        {
            foreach (DirectPawnRelation r in producer.relations.DirectRelations)
            {
                if (r.otherPawn == null || r.otherPawn.Destroyed) continue;
                if (r.def == PawnRelationDefOf.Lover && !incLover) continue;
                if (r.def == PawnRelationDefOf.Spouse && !incSpouse) continue;
                if (r.def != PawnRelationDefOf.Lover && r.def != PawnRelationDefOf.Spouse) continue;
                if (exclParent && producer.IsParentOf(r.otherPawn)) continue;
                yield return r.otherPawn;
            }
        }
    }

    /// <summary>默认允许集合的单人判断：doer 是否在 YieldDefaultSucklers 中。不分配 List。</summary>
    public static bool IsDefaultAllowedSuckler(Pawn producer, Pawn doer)
    {
        if (producer == null || doer == null) return false;
        foreach (Pawn p in YieldDefaultSucklers(producer))
            if (p == doer) return true;
        return false;
    }

    /// <summary>获取默认“可使用我的奶”名单（用于预填/UI）；逻辑与 YieldDefaultSucklers 一致，去重后返回 List。</summary>
    public static List<Pawn> GetDefaultSucklers(Pawn producer)
    {
        var seen = new HashSet<Pawn>();
        var list = new List<Pawn>();
        foreach (Pawn p in YieldDefaultSucklers(producer))
        {
            if (seen.Add(p)) list.Add(p);
        }
        return list;
    }

    /// <summary>吸奶时是否“自愿”：产主允许 doer 直接吸奶/哺乳。优先走 AllowSucklerHandlers 开放接口；当显式名单为空时回落到默认子女+伴侣规则。</summary>
    public static bool IsAllowedBreastfeed(Pawn producer, Pawn doer)
    {
        if (producer != null && doer != null && AllowSucklerHandlers.Count > 0)
        {
            foreach (var handler in AllowSucklerHandlers)
            {
                try
                {
                    bool? result = handler(producer, doer);
                    if (result.HasValue) return result.Value;
                }
                catch (Exception)
                {
                    // 单 handler 异常不阻断其他 handler 与内置逻辑
                }
            }
        }
        var comp = producer?.CompEquallyMilkable();
        if (comp == null) return true;
        if (comp.allowedBreastfeeders == null) return false;
        if (comp.allowedBreastfeeders.Count == 0)
            return IsDefaultAllowedBreastfeedTarget(producer, doer);
        return comp.allowedBreastfeeders.Contains(doer);
    }

    /// <summary>挤奶时是否“自愿”：产主允许 doer 对该产主挤奶。本人看 <see cref="AllowMilkingSelf"/>；优先走 AllowSucklerHandlers；空名单见 ADR-010。</summary>
    public static bool IsAllowedMilking(Pawn producer, Pawn doer)
    {
        if (producer == null || doer == null) return false;
        // 自挤：与 JobGiver_MilkSelf / 权限窗「允许自挤」对齐，避免写成 Forced。
        if (producer == doer)
            return producer.AllowMilkingSelf();
        if (AllowSucklerHandlers.Count > 0)
        {
            foreach (var handler in AllowSucklerHandlers)
            {
                try
                {
                    bool? result = handler(producer, doer);
                    if (result.HasValue) return result.Value;
                }
                catch (Exception)
                {
                    // 单 handler 异常不阻断其他 handler 与内置逻辑
                }
            }
        }
        var comp = producer.CompEquallyMilkable();
        if (comp == null) return true;
        if (comp.allowedMilkers == null) return false;
        if (comp.allowedMilkers.Count == 0)
            return IsDefaultAllowedMilker(producer, doer);
        return comp.allowedMilkers.Contains(doer);
    }

    /// <summary>返回吸奶或挤奶任一允许（聚合判断）。</summary>
    public static bool IsAllowedSuckler(Pawn producer, Pawn doer) => IsAllowedBreastfeed(producer, doer) || IsAllowedMilking(producer, doer);

    /// <summary>
    /// 指定谁可以使用产出的奶/精液制品：无 producer 允许；本人看 allowSelfConsumeProducts；
    /// 否则看产主 allowedConsumers；空名单见 ADR-008/010（殖民者家庭圈 / 奴囚→殖民者资源；奴囚永不默认喝殖民者奶）。
    /// 优先走 CanConsumeMilkProductHandlers 开放接口。
    /// </summary>
    public static bool CanConsumeMilkProduct(this Pawn consumer, Thing food)
    {
        if (consumer == null || food == null) return true;
        var comp = food.TryGetComp<CompShowProducer>();
        if (comp?.producer == null) return true;
        if (comp.producer == consumer) return comp.producer.AllowSelfConsumeProducts();
        Pawn producer = comp.producer;
        if (CanConsumeMilkProductHandlers.Count > 0)
        {
            foreach (var handler in CanConsumeMilkProductHandlers)
            {
                try
                {
                    bool? result = handler(producer, consumer, food);
                    if (result.HasValue) return result.Value;
                }
                catch (Exception)
                {
                    // 单 handler 异常不阻断其他 handler 与内置逻辑
                }
            }
        }
        var producerComp = producer.CompEquallyMilkable();
        if (producerComp?.allowedConsumers == null || producerComp.allowedConsumers.Count == 0)
            return IsDefaultAllowedConsumer(producer, consumer);
        return producerComp.allowedConsumers.Contains(consumer);
    }

    /// <summary>床的分配对象（床主）。兼容无 AssigningPawn �?RimWorld 版本，通过 CompAssignableToPawn 获取</summary>
    public static Pawn GetBedOwner(this Building_Bed bed)
    {
        if (bed == null) return null;
        var c = bed.GetComp<CompAssignableToPawn>();
        return c?.AssignedPawns?.FirstOrDefault();
    }

    public static bool AllowedToAutoBreastFeed(this Pawn pawn, Pawn baby)
    {
        if (pawn == null || baby == null) { return false; }
        if (!pawn.AllowedToBreastFeed(baby)) { return false; }
        var babyComp = baby.CompEquallyMilkable();
        if (babyComp == null) { return false; }
        if (!babyComp.AllowedToBeAutoFedBy(pawn)) { return false; }
        return true;
    }

    /// <summary>分娩后首次泌乳成就类记忆；仅当尚未拥有该记忆时发放，供原�?RJW 分娩入口统一调用</summary>
    public static void TryGiveFirstLactationBirthMemory(Pawn mother)
    {
        if (mother == null || MilkCumDefOf.EM_FirstLactationBirth == null || mother.needs?.mood?.thoughts?.memories == null) return;
        if (mother.needs.mood.thoughts.memories.Memories.Any(m => m.def == MilkCumDefOf.EM_FirstLactationBirth)) return;
        mother.needs.mood.thoughts.memories.TryGainMemory(MilkCumDefOf.EM_FirstLactationBirth);
    }

    public static bool IsAdult(this Pawn pawn)
    {
        if (pawn.ageTracker == null) { return true; }
        if (pawn.RaceProps.Humanlike)
        {
            return (pawn.ageTracker.CurLifeStage?.developmentalStage ?? DevelopmentalStage.Adult) > DevelopmentalStage.Baby;
        }
        if (pawn.IsNormalAnimal())
        {
            return (pawn.ageTracker.CurLifeStage?.developmentalStage ?? DevelopmentalStage.Adult) > DevelopmentalStage.Baby
                && pawn.ageTracker.AgeBiologicalYearsFloat > MilkCumSettings.animalBreastfeed.BabyAge;
        }
        if (pawn.RaceProps.IsMechanoid)
        {
            return (pawn.ageTracker.CurLifeStage?.developmentalStage ?? DevelopmentalStage.Adult) > DevelopmentalStage.Baby
                && pawn.ageTracker.AgeBiologicalYearsFloat > MilkCumSettings.mechanoidBreastfeed.BabyAge;
        }
        return true;
    }

    public static bool CanBreastfeedButNotChildcare(this Pawn pawn, Pawn baby)
    {
        if (pawn.AllowedToAutoBreastFeed(baby) && pawn.IsLactating() // Can breastfeed
            && (pawn.WorkTypeIsDisabled(WorkTypeDefOf.Childcare) || pawn.IsWorkTypeDisabledByAge(WorkTypeDefOf.Childcare, out _))) // But not childcare
        {
            return true;
        }
        return false;
    }

    public static string ChildcareText(this Pawn pawn, Pawn baby)
    {
        if (pawn.CanBreastfeedButNotChildcare(baby))
        {
            return Lang.Breastfeed;
        }
        if (pawn.AllowedToAutoBreastFeed(baby) && pawn.IsLactating())
        {
            return AutofeedMode.Childcare.Translate().CapitalizeFirst() + " & " + Lang.Breastfeed;
        }
        return AutofeedMode.Childcare.Translate().CapitalizeFirst();
    }
}
