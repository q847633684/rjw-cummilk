using System;
using System.Collections.Generic;
using System.Linq;
using MilkCum.Core;
using MilkCum.Core.Settings;
using MilkCum.Fluids.Lactation.Comps;
using MilkCum.Fluids.Lactation.Data;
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
    /// 按年龄/关系门控哺乳：
    /// Baby → <see cref="AllowBreastFeeding"/>；
    /// Lover/Spouse → <see cref="AllowBreastFeeding"/>；
    /// 其他成人 → <see cref="AllowBreastFeedingAdult"/>（指定「允许成年非亲属吸」）。
    /// </summary>
    public static bool AllowBreastFeedByAge(this Pawn pawn, Pawn baby)
    {
        if (pawn == null || baby == null || pawn == baby) return false;
        if (!baby.IsAdult()) return pawn.AllowBreastFeeding();
        if (pawn.IsLoverOrSpouseOf(baby))
            return pawn.AllowBreastFeeding();
        return pawn.AllowBreastFeedingAdult();
    }

    /// <summary>doer 是否为 producer 的 Lover 或 Spouse。</summary>
    public static bool IsLoverOrSpouseOf(this Pawn producer, Pawn doer)
    {
        if (producer?.relations == null || doer == null) return false;
        return producer.relations.DirectRelationExists(PawnRelationDefOf.Lover, doer)
            || producer.relations.DirectRelationExists(PawnRelationDefOf.Spouse, doer);
    }

    /// <summary>殖民地奴隶或囚犯。</summary>
    public static bool IsUnfreeColonyHuman(this Pawn pawn) =>
        pawn != null && (pawn.IsPrisonerOfColony || pawn.IsSlaveOfColony);

    /// <summary>自由殖民者（非囚非奴）。</summary>
    public static bool IsFreeColonistHuman(this Pawn pawn) =>
        pawn != null && Categories.GetPawnCategory(pawn) == Categories.PawnCategory.Colonist;

    /// <summary>奴/囚产主（一键开放殖民者挤/喝用）。家庭圈默认与自由产主相同。</summary>
    public static bool IsColonyResourceMilkProducer(this Pawn pawn)
    {
        if (pawn == null) return false;
        var c = Categories.GetPawnCategory(pawn);
        return c == Categories.PawnCategory.Prisoner || c == Categories.PawnCategory.Slave;
    }

    /// <summary>女类人产主：配偶+子女家庭默认；男类人：默认全关；动物/机械：默认自由殖民者可挤/喝。</summary>
    public static bool UsesFemaleFamilyMilkDefaults(Pawn producer) =>
        producer != null && producer.RaceProps != null && producer.RaceProps.Humanlike && producer.gender == Gender.Female;

    public static bool UsesMaleRestrictiveMilkDefaults(Pawn producer) =>
        producer != null && producer.RaceProps != null && producer.RaceProps.Humanlike && producer.gender != Gender.Female;

    /// <summary>空名单默认：谁可直接吸。仅女家庭圈：配偶 + 未断奶子女。</summary>
    public static bool IsDefaultAllowedBreastfeedTarget(Pawn producer, Pawn doer)
    {
        if (producer == null || doer == null || doer.IsUnfreeColonyHuman()) return false;
        if (!UsesFemaleFamilyMilkDefaults(producer)) return false;
        if (producer.IsLoverOrSpouseOf(doer)) return true;
        if (IsChildOf(producer, doer) && !doer.IsAdult()) return true;
        return false;
    }

    /// <summary>空名单默认：手挤/机挤。女：配偶+子女（含已断奶）；动物：自由殖民者；男：无。</summary>
    public static bool IsDefaultAllowedMilker(Pawn producer, Pawn doer)
    {
        if (producer == null || doer == null) return false;
        if (UsesMaleRestrictiveMilkDefaults(producer)) return false;
        if (UsesFemaleFamilyMilkDefaults(producer))
        {
            if (doer.IsUnfreeColonyHuman()) return false;
            if (producer.IsLoverOrSpouseOf(doer)) return true;
            return IsChildOf(producer, doer);
        }
        // 动物/机械等：默认自由殖民者可挤
        return doer.IsFreeColonistHuman();
    }

    /// <summary>空名单默认：奶制品。规则同挤奶。</summary>
    public static bool IsDefaultAllowedConsumer(Pawn producer, Pawn consumer) =>
        IsDefaultAllowedMilker(producer, consumer);

    /// <summary>空名单默认：精液制品。男产主默认全关；女不产精时不用。</summary>
    public static bool IsDefaultAllowedCumConsumer(Pawn producer, Pawn consumer) => false;

    public static bool IsChildOf(Pawn parent, Pawn child)
    {
        if (parent?.relations?.Children == null || child == null) return false;
        return parent.relations.Children.Contains(child);
    }

    /// <summary>UI：默认奶制品消费者。</summary>
    public static List<Pawn> GetDefaultConsumers(Pawn producer)
    {
        var list = new List<Pawn>();
        var seen = new HashSet<Pawn>();
        foreach (Pawn p in YieldDefaultMilkersOrConsumers(producer))
            if (seen.Add(p)) list.Add(p);
        return list;
    }

    /// <summary>UI：默认手挤者。</summary>
    public static List<Pawn> GetDefaultMilkers(Pawn producer) => GetDefaultConsumers(producer);

    /// <summary>UI：默认机挤者。</summary>
    public static List<Pawn> GetDefaultMachineMilkers(Pawn producer) => GetDefaultConsumers(producer);

    /// <summary>UI：默认精液制品消费者（默认空）。</summary>
    public static List<Pawn> GetDefaultCumConsumers(Pawn producer) => new List<Pawn>();

    /// <summary>UI：默认可吸者（配偶+未断奶子女）。</summary>
    public static List<Pawn> GetDefaultSucklers(Pawn producer)
    {
        var list = new List<Pawn>();
        var seen = new HashSet<Pawn>();
        foreach (Pawn p in YieldDefaultBreastfeeders(producer))
            if (seen.Add(p)) list.Add(p);
        return list;
    }

    public static IEnumerable<Pawn> YieldDefaultBreastfeeders(Pawn producer)
    {
        if (!UsesFemaleFamilyMilkDefaults(producer) || producer.relations == null) yield break;
        if (producer.relations.Children != null)
        {
            foreach (Pawn p in producer.relations.Children)
                if (p != null && !p.Destroyed && !p.IsAdult() && !p.IsUnfreeColonyHuman())
                    yield return p;
        }
        foreach (Pawn p in YieldLoverSpouse(producer))
            yield return p;
    }

    public static IEnumerable<Pawn> YieldDefaultMilkersOrConsumers(Pawn producer)
    {
        if (UsesMaleRestrictiveMilkDefaults(producer)) yield break;
        if (UsesFemaleFamilyMilkDefaults(producer))
        {
            if (producer.relations?.Children != null)
            {
                foreach (Pawn p in producer.relations.Children)
                    if (p != null && !p.Destroyed && !p.IsUnfreeColonyHuman())
                        yield return p;
            }
            foreach (Pawn p in YieldLoverSpouse(producer))
                yield return p;
            yield break;
        }
        Map map = producer?.MapHeld;
        if (map?.mapPawns?.FreeColonistsSpawned == null) yield break;
        foreach (Pawn p in map.mapPawns.FreeColonistsSpawned)
            if (p != null && !p.Destroyed && p.IsFreeColonistHuman())
                yield return p;
    }

    static IEnumerable<Pawn> YieldLoverSpouse(Pawn producer)
    {
        if (producer?.relations?.DirectRelations == null) yield break;
        foreach (DirectPawnRelation r in producer.relations.DirectRelations)
        {
            if (r.otherPawn == null || r.otherPawn.Destroyed) continue;
            if (r.def != PawnRelationDefOf.Lover && r.def != PawnRelationDefOf.Spouse) continue;
            if (r.otherPawn.IsUnfreeColonyHuman()) continue;
            yield return r.otherPawn;
        }
    }

    /// <summary>产主的「父母」之一是否为 doer。</summary>
    public static bool IsParentOf(this Pawn producer, Pawn doer)
    {
        if (producer?.relations?.DirectRelations == null || doer == null) return false;
        return producer.relations.DirectRelations.Any(r => r.def == PawnRelationDefOf.Parent && r.otherPawn == doer);
    }

    /// <summary>兼容旧名：默认吸奶集合。</summary>
    public static IEnumerable<Pawn> YieldDefaultSucklers(Pawn producer) => YieldDefaultBreastfeeders(producer);

    /// <summary>兼容旧名。</summary>
    public static bool IsDefaultAllowedSuckler(Pawn producer, Pawn doer) =>
        IsDefaultAllowedBreastfeedTarget(producer, doer) || IsDefaultAllowedMilker(producer, doer);

    /// <summary>产主是否允许 baby 直接吸。紧急代哺可绕过名单；已删除湿妈。</summary>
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
        bool emergency = !listed && EmergencyNursingHelper.AllowsEmergency(pawn, baby);
        if (!listed && !emergency) { return false; }
        var babyComp = baby.CompEquallyMilkable();
        if (babyComp != null && !babyComp.AllowedToBeAutoFedBy(pawn)) { return false; }
        return true;
    }

    /// <summary>吸奶名单判定。</summary>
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
                catch (Exception) { }
            }
        }
        var comp = producer?.CompEquallyMilkable();
        if (comp == null) return true;
        if (comp.allowedBreastfeeders == null) return false;
        if (comp.allowedBreastfeeders.Count == 0)
            return IsDefaultAllowedBreastfeedTarget(producer, doer);
        return comp.allowedBreastfeeders.Contains(doer);
    }

    public static bool AllowMachineMilkingSelf(this Pawn pawn) =>
        pawn.CompEquallyMilkable()?.MilkSettings?.allowMachineMilkingSelf ?? false;

    public static bool SetAllowMachineMilkingSelf(this Pawn pawn, bool allow)
    {
        MilkSettings milkSettings = pawn.CompEquallyMilkable()?.MilkSettings;
        if (milkSettings == null) return false;
        milkSettings.allowMachineMilkingSelf = allow;
        return true;
    }

    /// <summary>手挤权限。本人看 allowMilkingSelf。</summary>
    public static bool IsAllowedHandMilking(Pawn producer, Pawn doer)
    {
        if (producer == null || doer == null) return false;
        if (producer == doer) return producer.AllowMilkingSelf();
        return IsAllowedOnList(producer, doer, c => c.allowedMilkers, IsDefaultAllowedMilker);
    }

    /// <summary>机器挤权限。本人看 allowMachineMilkingSelf；doer 为 null 时见 <see cref="IsAllowedUnattendedMachineMilking"/>。</summary>
    public static bool IsAllowedMachineMilking(Pawn producer, Pawn doer)
    {
        if (producer == null) return false;
        if (doer == null) return IsAllowedUnattendedMachineMilking(producer);
        if (producer == doer) return producer.AllowMachineMilkingSelf();
        return IsAllowedOnList(producer, doer, c => c.allowedMachineMilkers, IsDefaultAllowedMilker);
    }

    /// <summary>Onahole 等无人 doer 的机挤：允许自机挤，或图上任一名单/默认可通过的自由殖民者。</summary>
    public static bool IsAllowedUnattendedMachineMilking(Pawn producer)
    {
        if (producer == null) return false;
        if (producer.AllowMachineMilkingSelf()) return true;
        Map map = producer.MapHeld;
        if (map?.mapPawns?.FreeColonistsSpawned == null) return false;
        foreach (Pawn c in map.mapPawns.FreeColonistsSpawned)
        {
            if (c == null || c.Destroyed || c == producer) continue;
            if (!c.IsFreeColonistHuman()) continue;
            if (IsAllowedOnList(producer, c, x => x.allowedMachineMilkers, IsDefaultAllowedMilker))
                return true;
        }
        return false;
    }

    /// <summary>手挤或机挤任一允许（心情等聚合）。</summary>
    public static bool IsAllowedMilking(Pawn producer, Pawn doer) =>
        IsAllowedHandMilking(producer, doer) || IsAllowedMachineMilking(producer, doer);

    static bool IsAllowedOnList(Pawn producer, Pawn doer, Func<CompEquallyMilkable, List<Pawn>> listGetter, Func<Pawn, Pawn, bool> defaultFn)
    {
        if (AllowSucklerHandlers.Count > 0)
        {
            foreach (var handler in AllowSucklerHandlers)
            {
                try
                {
                    bool? result = handler(producer, doer);
                    if (result.HasValue) return result.Value;
                }
                catch (Exception) { }
            }
        }
        var comp = producer.CompEquallyMilkable();
        if (comp == null) return true;
        List<Pawn> list = listGetter(comp);
        if (list == null) return false;
        if (list.Count == 0) return defaultFn(producer, doer);
        return list.Contains(doer);
    }

    /// <summary>返回吸奶或挤奶任一允许。</summary>
    public static bool IsAllowedSuckler(Pawn producer, Pawn doer) =>
        IsAllowedBreastfeed(producer, doer) || IsAllowedMilking(producer, doer);

    /// <summary>奶/精液制品食用。精液制品走 allowedCumConsumers。</summary>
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
                catch (Exception) { }
            }
        }
        bool cumProduct = IsCumProductDef(food.def);
        var producerComp = producer.CompEquallyMilkable();
        if (cumProduct)
        {
            if (producerComp?.allowedCumConsumers == null || producerComp.allowedCumConsumers.Count == 0)
                return IsDefaultAllowedCumConsumer(producer, consumer);
            return producerComp.allowedCumConsumers.Contains(consumer);
        }
        if (producerComp?.allowedConsumers == null || producerComp.allowedConsumers.Count == 0)
            return IsDefaultAllowedConsumer(producer, consumer);
        return producerComp.allowedConsumers.Contains(consumer);
    }

    static bool IsCumProductDef(ThingDef def)
    {
        if (def == null) return false;
        string n = def.defName ?? "";
        return n.IndexOf("Cum", StringComparison.OrdinalIgnoreCase) >= 0
            || n.IndexOf("Semen", StringComparison.OrdinalIgnoreCase) >= 0;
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
                && pawn.ageTracker.AgeBiologicalYearsFloat > MilkCumSettings.AnimalBabyAgeYears;
        }
        if (pawn.RaceProps.IsMechanoid)
        {
            return (pawn.ageTracker.CurLifeStage?.developmentalStage ?? DevelopmentalStage.Adult) > DevelopmentalStage.Baby
                && pawn.ageTracker.AgeBiologicalYearsFloat > MilkCumSettings.MechanoidBabyAgeYears;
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
