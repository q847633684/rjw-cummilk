using System.Reflection;
using HarmonyLib;
using BodyFluid.Core;
using RimWorld;
using Verse;
using Verse.AI;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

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
            Log.Warning("[BodyFluid] JobDriver_Ingest.TryMakePreToilReservations(bool) not found; milk product ingest re-check skipped.");
        else
            harmony.Patch(ingest, postfix: new HarmonyMethod(typeof(JobDriver_Ingest_MilkProductCheck), nameof(TryMakePreToilReservations_Postfix)));

        // 1.7：WillEat(this Pawn p, Thing food, Pawn getter, bool careIfNotAcceptableForTitle, bool allowVenerated)
        // 只挂 Thing 重载（ThingDef 无 Comp_ShowProducer）；瓶喂/AI 寻食都走这里
        var willEatThing = AccessTools.Method(typeof(FoodUtility), nameof(FoodUtility.WillEat),
            new[] { typeof(Pawn), typeof(Thing), typeof(Pawn), typeof(bool), typeof(bool) });
        if (willEatThing == null)
            Log.Warning("[BodyFluid] FoodUtility.WillEat(Pawn, Thing, ...) not found; baby bottle / AI eat gate skipped.");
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
            Log.Warning("[BodyFluid] FoodUtility.FoodOptimality not found; quality-prefer bottle feed skipped.");
    }

    static void TryMakePreToilReservations_Postfix(JobDriver __instance, bool errorOnFailed, ref bool __result)
    {
        if (__instance is not JobDriver_Ingest) return;
        if (!__result || __instance.pawn == null || __instance.job == null) return;
        Thing food = __instance.job.GetTarget(TargetIndex.A).Thing;
        if (food == null) return;
        if (__instance.pawn.CanConsumeMilkProduct(food)) return;
        if (MilkQualityHelper.IsBabyBlockedByPoorMilk(__instance.pawn, food))
            JobFailReason.Is("BodyFluid.FailPoorMilkForBaby".Translate());
        __result = false;
    }

    /// <summary>1.7 WillEat(Pawn, Thing, ...)：儿童自吃、大人瓶喂婴儿、AI 寻食统一走 CanConsumeMilkProduct。</summary>
    static void WillEat_Postfix(ref bool __result, Pawn p, Thing food, Pawn getter)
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
