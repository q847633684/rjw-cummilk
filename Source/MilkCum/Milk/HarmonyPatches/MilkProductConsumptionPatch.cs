using System.Reflection;
using HarmonyLib;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;
using RimWorld;
using Verse;
using Verse.AI;

namespace MilkCum.Milk.HarmonyPatches;

/// <summary>
/// 食用限制：JobDriver_Ingest 再校验 + FoodUtility.WillEat（瓶喂婴儿/AI 寻食）。
/// 勿在 Notify_Starting 里 EndCurrentJob（复审 N2）。
/// </summary>
public static class JobDriver_Ingest_MilkProductCheck
{
    static MethodBase GetIngestReservationsMethod()
    {
        return AccessTools.Method(typeof(JobDriver_Ingest), nameof(JobDriver.TryMakePreToilReservations), new[] { typeof(bool) });
    }

    public static void ApplyOptionalPatches(HarmonyLib.Harmony harmony)
    {
        var ingest = GetIngestReservationsMethod();
        if (ingest == null)
            Log.Warning("[MilkCum] JobDriver_Ingest.TryMakePreToilReservations(bool) not found; milk product ingest re-check skipped.");
        else
            harmony.Patch(ingest, postfix: new HarmonyMethod(typeof(JobDriver_Ingest_MilkProductCheck), nameof(TryMakePreToilReservations_Postfix)));

        // 1.7：WillEat(this Pawn p, Thing food, Pawn getter, bool careIfNotAcceptableForTitle, bool allowVenerated)
        // 只挂 Thing 重载（ThingDef 无 CompShowProducer）；瓶喂/AI 寻食都走这里
        var willEatThing = AccessTools.Method(typeof(FoodUtility), nameof(FoodUtility.WillEat),
            new[] { typeof(Pawn), typeof(Thing), typeof(Pawn), typeof(bool), typeof(bool) });
        if (willEatThing == null)
            Log.Warning("[MilkCum] FoodUtility.WillEat(Pawn, Thing, ...) not found; baby bottle / AI eat gate skipped.");
        else
            harmony.Patch(willEatThing, postfix: new HarmonyMethod(typeof(JobDriver_Ingest_MilkProductCheck), nameof(WillEat_Postfix)));

        int optPatched = 0;
        foreach (MethodInfo m in AccessTools.GetDeclaredMethods(typeof(FoodUtility)))
        {
            if (m == null || m.Name != "FoodOptimality" || m.ReturnType != typeof(float)) continue;
            var ps = m.GetParameters();
            bool hasThing = false, hasPawn = false;
            for (int i = 0; i < ps.Length; i++)
            {
                if (ps[i].ParameterType == typeof(Thing)) hasThing = true;
                if (ps[i].ParameterType == typeof(Pawn)) hasPawn = true;
            }
            if (!hasThing || !hasPawn) continue;
            harmony.Patch(m, postfix: new HarmonyMethod(typeof(JobDriver_Ingest_MilkProductCheck), nameof(FoodOptimality_Postfix)));
            optPatched++;
        }
        if (optPatched == 0)
            Log.Warning("[MilkCum] FoodUtility.FoodOptimality not found; quality-prefer bottle feed skipped.");
    }

    static void TryMakePreToilReservations_Postfix(JobDriver __instance, bool errorOnFailed, ref bool __result)
    {
        if (__instance is not JobDriver_Ingest) return;
        if (!__result || __instance.pawn == null || __instance.job == null) return;
        Thing food = __instance.job.GetTarget(TargetIndex.A).Thing;
        if (food == null) return;
        if (__instance.pawn.CanConsumeMilkProduct(food)) return;
        if (MilkQualityHelper.IsBabyBlockedByPoorMilk(__instance.pawn, food))
            JobFailReason.Is("MilkCum.FailPoorMilkForBaby".Translate());
        __result = false;
    }

    /// <summary>1.7 WillEat(Pawn, Thing, ...)：儿童自吃、大人瓶喂婴儿、AI 寻食统一走 CanConsumeMilkProduct。</summary>
    static void WillEat_Postfix(ref bool __result, Pawn p, Thing food)
    {
        if (!__result || p == null || food == null) return;
        if (!p.CanConsumeMilkProduct(food))
            __result = false;
    }

    static void FoodOptimality_Postfix(ref float __result, object[] __args)
    {
        if (__args == null || __args.Length < 2) return;
        Thing food = null;
        Pawn eater = null;
        for (int i = 0; i < __args.Length; i++)
        {
            if (food == null && __args[i] is Thing t) food = t;
            if (eater == null && __args[i] is Pawn p) eater = p;
        }
        if (__args.Length >= 2 && __args[0] is Pawn e0 && __args[1] is Thing t1)
        {
            eater = e0;
            food = t1;
        }
        else if (__args.Length >= 2 && __args[0] is Thing t0 && __args[1] is Pawn e1)
        {
            food = t0;
            eater = e1;
        }
        if (eater == null || food == null) return;
        __result += MilkQualityFoodPreference.OptimalityBonus(eater, food);
    }
}

/// <summary>
/// 吃完带产主盖章的制品：伴侣 → 正面；无亲密关系的陌生人 → 产主羞耻/食用者轻度不适。
/// 挂 ThingComp.PostIngested，但只处理 CompShowProducer，避免同物多 Comp 重复触发。
/// </summary>
[HarmonyPatch(typeof(ThingComp), nameof(ThingComp.PostIngested))]
public static class Patch_PostIngested_PartnerAteMyProduct
{
    [HarmonyPostfix]
    static void Postfix(ThingComp __instance, Pawn ingester)
    {
        if (ingester == null || __instance is not CompShowProducer show) return;
        // 动物舔食不触发人类产主「陌生人喝了我的奶」社交羞耻
        if (!ingester.RaceProps.Humanlike) return;
        Pawn producer = show.producer;
        if (producer == null || producer.Destroyed || producer == ingester) return;
        LactationSocialHelper.NotifyMilkConsumed(ingester, producer);
        if (!CanHaveSocialFoodThought(producer) && !CanHaveSocialFoodThought(ingester)) return;

        // 伴侣（Lover / Fiance / Spouse）
        if (producer.IsLovePartnerOf(ingester))
        {
            if (CanHaveSocialFoodThought(producer) && MilkCumDefOf.MilkCum_PartnerAteMyProduct != null)
                producer.needs.mood.thoughts.memories.TryGainMemory(MilkCumDefOf.MilkCum_PartnerAteMyProduct);
            return;
        }

        // 伦理尴尬（姻亲/成年直系/成年乳母）；命中则不再叠陌生人羞耻
        if (LactationSocialHelper.TryMilkEthicsAwkward(producer, ingester, isSuckle: false))
            return;

        // 直系血亲/子女/兄弟姐妹：不触发陌生人羞耻（名单只控能不能吃）
        if (IsCloseBloodKin(producer, ingester)) return;

        // 无关系者，或好感度 ≤0 / 敌对（有其它直接关系且好感>0 的熟人放过）
        int opinion = producer.relations?.OpinionOf(ingester) ?? 0;
        bool hostile = producer.HostileTo(ingester);
        bool unrelated = !HasAnyDirectRelation(producer, ingester);
        if (!unrelated && opinion > 0 && !hostile) return;

        if (CanHaveSocialFoodThought(producer) && MilkCumDefOf.MilkCum_StrangerAteMyProduct != null)
            producer.needs.mood.thoughts.memories.TryGainMemory(MilkCumDefOf.MilkCum_StrangerAteMyProduct, ingester);
        if (CanHaveSocialFoodThought(ingester) && MilkCumDefOf.MilkCum_AteStrangersMilk != null)
            ingester.needs.mood.thoughts.memories.TryGainMemory(MilkCumDefOf.MilkCum_AteStrangersMilk, producer);
    }

    static bool CanHaveSocialFoodThought(Pawn p)
    {
        if (p == null || p.Dead || p.Destroyed) return false;
        if (!p.RaceProps.Humanlike) return false;
        if (p.needs?.mood?.thoughts?.memories == null) return false;
        // 彻底失去自我意识则不产情绪
        if (p.health?.capacities != null && !p.health.capacities.CapableOf(PawnCapacityDefOf.Consciousness))
            return false;
        return true;
    }

    static bool IsCloseBloodKin(Pawn a, Pawn b)
    {
        if (a?.relations == null || b?.relations == null) return false;
        return a.relations.DirectRelationExists(PawnRelationDefOf.Parent, b)
            || a.relations.DirectRelationExists(PawnRelationDefOf.Child, b)
            || a.relations.DirectRelationExists(PawnRelationDefOf.Sibling, b)
            || a.relations.DirectRelationExists(PawnRelationDefOf.HalfSibling, b)
            || b.relations.DirectRelationExists(PawnRelationDefOf.Parent, a)
            || b.relations.DirectRelationExists(PawnRelationDefOf.Child, a)
            || b.relations.DirectRelationExists(PawnRelationDefOf.Sibling, a)
            || b.relations.DirectRelationExists(PawnRelationDefOf.HalfSibling, a);
    }

    static bool HasAnyDirectRelation(Pawn a, Pawn b)
    {
        if (a?.relations == null || b == null) return false;
        var list = a.relations.DirectRelations;
        if (list == null) return false;
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i]?.otherPawn == b) return true;
        }
        return false;
    }
}
