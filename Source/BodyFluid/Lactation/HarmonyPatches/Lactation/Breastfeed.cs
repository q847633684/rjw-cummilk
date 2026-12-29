using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using BodyFluid.Core;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;
/// <summary>无静态状态：baby 通过参数传入，避免多窗口/多线程下串值。</summary>
public static class FillTab_Delegate
{
    /// <summary>
    /// Controls what to hide in auto feed ITab menu.
    /// </summary>
    public static bool ShouldHideInAutoFeed(Pawn feeder, Pawn baby)
    {
        if (feeder == null) { return true; }
        return baby == null
            || ((feeder.WorkTypeIsDisabled(WorkTypeDefOf.Childcare)
            || feeder.IsWorkTypeDisabledByAge(WorkTypeDefOf.Childcare, out int _)
            || feeder.DevelopmentalStage <= DevelopmentalStage.Baby)
            && !(feeder.IsLactating() && feeder.AllowedToAutoBreastFeed(baby)));
    }
    public static int RemoveAllHidden(List<Pawn> pawns, Pawn baby)
    {
        return pawns.RemoveAll(p => ShouldHideInAutoFeed(p, baby));
    }
}
[HarmonyPatch]
public static class FillTabPatch
{
    public static MethodBase TargetMethod()
    {
        return AccessTools.Method(typeof(ITab_Pawn_Feeding), nameof(ITab_Pawn_Feeding.FillTab),
            new Type[] { typeof(Pawn), typeof(Rect), typeof(Vector2).MakeByRefType(), typeof(Vector2).MakeByRefType(), typeof(List<Pawn>) });
    }

    /// <summary>目标方法签名变动（未来版本）时静默跳过补丁，避免 Transpiler 崩。</summary>
    static bool Prepare() => TargetMethod() != null;

    static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        List<CodeInstruction> codes = new(instructions);
        MethodInfo original = AccessTools.Method(typeof(List<Pawn>), nameof(List<Pawn>.RemoveAll), new[] { typeof(Predicate<Pawn>) });
        MethodInfo hideInAutoFeed = AccessTools.Method(typeof(FillTab_Delegate), nameof(FillTab_Delegate.RemoveAllHidden));
        if (original == null || hideInAutoFeed == null)
            return codes;

        for (int i = 0; i < codes.Count; i++)
        {
            if (!codes[i].Calls(original)) continue;
            // 栈上 [list, predicate]：predicate 可能来自 newobj/ldsfld/ldftn，不假定前一条是 ldftn。
            // FillTab 为 static(Pawn baby, ...)，Ldarg_0 即 baby（由 Prepare 的精确签名保证）。
            if (i < 1) break;
            // RISK-02：替换指令须继承原调用的 labels/blocks，避免分支目标丢失。
            CodeInstruction pop = new(OpCodes.Pop);
            pop.labels.AddRange(codes[i].labels);
            pop.blocks.AddRange(codes[i].blocks);
            codes[i] = pop;
            codes.Insert(i + 1, new CodeInstruction(OpCodes.Ldarg_0));
            codes.Insert(i + 2, new CodeInstruction(OpCodes.Call, hideInAutoFeed));
            break;
        }
        return codes.AsEnumerable();
    }

}
[HarmonyPatch(typeof(ITab_Pawn_Feeding))]
public static class ITab_Pawn_Feeding_Patch
{
    /// <summary>
    /// Change label from Childcare to Breastfeed for appropriate feeder
    /// Should change labels for pawns that cannot do childcare but can breastfeed
    /// </summary>
    [HarmonyPostfix]
    [HarmonyPatch(nameof(ITab_Pawn_Feeding.GenerateFloatMenuOption))]
    public static void GenerateFloatMenuOption_Postfix(ref FloatMenuOption __result, AutofeedMode setting, ITab_Pawn_Feeding.BabyFeederPair pair)
    {
        try
        {
        if (setting == AutofeedMode.Childcare)
        {
            if (pair.feeder == null || pair.baby == null) return;
            __result.Label = pair.feeder.ChildcareText(pair.baby);
        }
        }
        catch (Exception ex)
        {
            Log.Warning($"[BodyFluid] ITab_Pawn_Feeding.GenerateFloatMenuOption postfix: {ex.Message}");
        }
    }
}
/// <summary>喂食页不再改 DrawRow。本类补动物自动喂养 Autofeed。</summary>
[HarmonyPatch(typeof(Pawn_MindState))]
public static class Pawn_MindState_Patch
{
    /// <summary>
    /// Allow childcare for Pawns that doesn't have Developmental stage baby
    /// </summary>
    [HarmonyPrefix]
    [HarmonyPatch(nameof(Pawn_MindState.AutofeedSetting))]
    public static bool AutofeedSetting_Prefix(Pawn_MindState __instance, ref AutofeedMode __result, Pawn feeder)
    {
        if (__instance?.pawn == null) return true;
        if (feeder == __instance.pawn) { __result = AutofeedMode.Never; return false; }
        if (!__instance.pawn.RaceProps.Humanlike && !__instance.pawn.IsAdult())
        {
            __result = __instance.autoFeeders.TryGetValue(feeder, AutofeedMode.Childcare);
            return false;
        }
        return true;
    }
    /// <summary>
    /// Allow assigning childcare to Pawns that can't do childcare
    /// TODO Clean up logic
    /// </summary>
    [HarmonyPrefix]
    [HarmonyPatch(nameof(Pawn_MindState.SetAutofeeder))]
    public static bool SetAutofeeder_Prefix(Pawn_MindState __instance, Pawn feeder, AutofeedMode setting)
    {
        if (feeder == null || __instance?.pawn == null) return true;
        if (feeder.AllowedToAutoBreastFeed(__instance.pawn))
        {
            if (setting == AutofeedMode.Childcare)
            {
                __instance.autoFeeders.Remove(feeder);
            }
            else
            {
                __instance.autoFeeders.SetOrAdd(feeder, setting);
            }
        }
        if (feeder.workSettings == null) // Prevent null reference exception, and try to be compatible with other mods that makes animal working
        {
            return false;
        }
        if (feeder.IsColonyMech) // Prevent messaging mech is not allowed to childcare
        {
            return false;
        }
        return true;
    }

}
//Allow non-humanlike to breastfeed
[HarmonyPatch(typeof(ChildcareUtility))]
public static class ChildcareUtility_Patch
{
    [HarmonyPostfix]
    [HarmonyPatch(nameof(ChildcareUtility.CanFeed))]
    public static void CanFeed_PostFix(Pawn mom, ref bool __result, ref ChildcareUtility.BreastfeedFailReason? reason)
    {
        try
        {
        if (!mom.IsLactating() || (mom.RaceProps.Humanlike && !mom.IsAdult()))
        {
            reason = ChildcareUtility.BreastfeedFailReason.MomNotLactating;
            __result = false;
            return;
        }
        // 仅放开「非人类」限制；倒地/精神崩溃等仍不可哺
        if (reason == ChildcareUtility.BreastfeedFailReason.MomNotHumanLike)
        {
            if (mom.Downed || mom.InMentalState)
            {
                __result = false;
                return;
            }
            reason = null;
            __result = true;
        }
        }
        catch (Exception ex)
        {
            Log.Warning($"[BodyFluid] ChildcareUtility.CanFeed postfix: {ex.Message}");
        }
    }
    /// <summary>
    /// This function is also used to determine who is a baby by vanilla. Don't bypass age check
    /// </summary>
    /// <param name="__result"></param>
    /// <param name="baby"></param>
    /// <param name="reason"></param>
    [HarmonyPostfix]
    [HarmonyPatch(nameof(ChildcareUtility.CanSuckle))]
    public static void CanSuckle_PostFix(ref bool __result, Pawn baby, ref ChildcareUtility.BreastfeedFailReason? reason)
    {
        try
        {
        if (__result || reason == ChildcareUtility.BreastfeedFailReason.BabyNull || reason == ChildcareUtility.BreastfeedFailReason.BabyDead) { return; }
        if (reason == ChildcareUtility.BreastfeedFailReason.BabyNotHumanlike)
        {
            if (baby.IsBabyForNursing())
            {
                reason = null;
                __result = true;
            }
            else
            {
                reason = ChildcareUtility.BreastfeedFailReason.BabyTooOld;
                __result = false;
            }
        }
        else if (reason == ChildcareUtility.BreastfeedFailReason.BabyTooOld)
        {
            if (!baby.RaceProps.Humanlike && baby.IsBabyForNursing())
            {
                reason = null;
                __result = true;
            }
        }
        if (baby.IsShambler)
        {
            reason = ChildcareUtility.BreastfeedFailReason.BabyShambler;
            __result = false;
        }
        }
        catch (Exception ex)
        {
            Log.Warning($"[BodyFluid] ChildcareUtility.CanSuckle postfix: {ex.Message}");
        }
    }
    // Allow finding non-humanlike babies
    [HarmonyTranspiler]
    [HarmonyPatch(nameof(ChildcareUtility.FindAutofeedBaby))]
    public static IEnumerable<CodeInstruction> FindAutofeedBaby_Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        List<CodeInstruction> codes = new(instructions);
        MethodInfo original = AccessTools.Method(typeof(MapPawns), nameof(MapPawns.FreeHumanlikesOfFaction), new[] { typeof(Faction) });
        MethodInfo getBreastfeedablePawns = AccessTools.Method(typeof(BodyFluidSettings), nameof(BodyFluidSettings.GetAutoBreastfeedablePawnsList));
        if (original == null || getBreastfeedablePawns == null)
            return codes;

        for (int i = 0; i < codes.Count; i++)
        {
            if (!codes[i].Calls(original)) continue;
            // 调用前栈为 [MapPawns, Faction]。弹出这两个参数后再压入 mom，改调 GetAutoBreastfeedablePawnsList(Pawn)。
            // RISK-02：原调用的 labels/blocks 必须整体移到替换序列的【第一条】指令（Pop Faction）上——
            // 若留在中间或新的 call 上，分支目标会跳过两次 Pop 造成栈错乱；新 call 不再赋空标签。
            CodeInstruction call = codes[i];
            var popFaction = new CodeInstruction(OpCodes.Pop);
            popFaction.labels.AddRange(call.labels);
            popFaction.blocks.AddRange(call.blocks);
            codes.Insert(i, popFaction);
            codes.Insert(i + 1, new CodeInstruction(OpCodes.Pop));
            codes.Insert(i + 2, new CodeInstruction(OpCodes.Ldarg_0));
            codes[i + 3] = new CodeInstruction(OpCodes.Call, getBreastfeedablePawns);
            break;
        }
        return codes;
    }
    // CanFeedBaby 同时覆盖瓶喂与亲喂；吸奶名单限制放在 ChildcareHelper / CanMomBreastfeedBabyNow，勿在此拦截瓶喂。

    /// <summary>人类原版保育派工预检：胸部密封 / 带锁泵开着且无钥关不了泵 → 不派工，避免秒失败环。</summary>
    [HarmonyPostfix]
    [HarmonyPatch(nameof(ChildcareUtility.CanMomBreastfeedBabyNow))]
    public static void CanMomBreastfeedBabyNow_Postfix(Pawn mom, Pawn baby, ref bool __result)
    {
        if (!__result || mom == null) return;
        try
        {
            if (BodyFluid.Lactation.BodyPortResolver.IsMouthBlocked(baby, out _)
                || !BodyFluid.Lactation.AccessPolicy.CanUsePort(mom, mom, BodyFluid.Data.UnifiedBodyPort.Breasts, out _))
                __result = false;
        }
        catch (Exception ex)
        {
            Log.Warning($"[BodyFluid] CanMomBreastfeedBabyNow postfix: {ex.Message}");
        }
    }

    /// <summary>
    /// Allow suckle to gain energy instead of nutrition, bypass vanilla suckle
    /// </summary>
    /// <param name="__result"></param>
    /// <param name="baby"></param>
    /// <param name="feeder"></param>
    /// <returns></returns>
    [HarmonyPrefix]
    [HarmonyPatch(nameof(ChildcareUtility.SuckleFromLactatingPawn))]
    public static bool SuckleFromLactatingPawn_Prefix(ref bool __result, Pawn baby, Pawn feeder, int delta)
    {
        __result = ChildcareHelper.SuckleFromLactatingPawn(baby, feeder, delta);
        return false;
    }
    /// <summary>
    /// Avoid not lactating not player facing.
    /// 1.7 签名：Translate(BreastfeedFailReason, Pawn hauler, Pawn mom, Pawn baby)。
    /// </summary>
    [HarmonyPrefix]
    [HarmonyPatch(nameof(ChildcareUtility.Translate))]
    public static void Translate_Prefix(ref ChildcareUtility.BreastfeedFailReason reason, Pawn hauler, Pawn mom, Pawn baby)
    {
        if (reason == ChildcareUtility.BreastfeedFailReason.MomNotLactating)
        {
            reason = ChildcareUtility.BreastfeedFailReason.MomNotEnoughMilk;
        }
    }
}
[HarmonyPatch(typeof(JobDriver_Breastfeed))]
public static class JobDriver_Breastfeed_Patch
{
    [HarmonyPrefix]
    [HarmonyPatch(nameof(JobDriver_Breastfeed.Breastfeed))]
    public static bool Breastfeed_Prefix(ref Toil __result, JobDriver_Breastfeed __instance)
    {
        __result = ChildcareHelper.Breastfeed(__instance.pawn, __instance.Baby, __instance.ReadyForNextToil);
        return false;
    }
}
[HarmonyPatch(typeof(WorkGiver_Breastfeed))]
public static class WorkGiver_Breastfeed_Patch
{
    // Enable Autofeed mechanoids
    [HarmonyPostfix]
    [HarmonyPatch(nameof(WorkGiver_Breastfeed.PotentialWorkThingsGlobal))]
    public static void PotentialWorkThingsGlobal_Postfix(ref IEnumerable<Thing> __result, Pawn pawn)
    {
        if (BodyFluidSettings.humanlikeBreastfeed.BreastfeedMechanoid
        || BodyFluidSettings.humanlikeBreastfeed.OverseerBreastfeed
        || BodyFluidSettings.animalBreastfeed.BreastfeedMechanoid
        || BodyFluidSettings.mechanoidBreastfeed.BreastfeedMechanoid)
        {
            __result = __result.Concat(pawn.Map.mapPawns.SpawnedColonyMechs.Where(x => x.needs?.energy?.CurLevelPercentage < 0.2f));
        }
    }
}
[HarmonyPatch(typeof(HediffComp_Chargeable))]
public static class HediffComp_Chargeable_Patch
{
    /// <summary>主线程吸奶复用，避免每 tick new List。</summary>
    private static readonly List<string> GreedyConsumeDrainedKeys = new();

    /// <summary>
    /// 吸奶：desiredCharge / 返回值均为「营养」单位（见 FoodEnergyHelper.TryConsumeBreastMilk）。
    /// 1 池单位 = 1 件奶 = CachedNutrition；扣池 nutrition/PerPoolUnit，返回 drained×PerPoolUnit（真正 1:1）。
    /// </summary>
    [HarmonyPrefix]
    [HarmonyPatch(nameof(HediffComp_Chargeable.GreedyConsume))]
    public static bool GreedyConsume_Prefix(HediffComp_Chargeable __instance, ref float __result, float desiredCharge)
    {
        if (__instance is HediffComp_BodyFluidLactating lactating && __instance.Pawn.IsMilkable())
        {
            float nutriPerPool = MilkNutrition.PerPoolUnit(__instance.Pawn);
            bool nonFood = (__instance.Pawn.MilkDef()?.ingestible?.CachedNutrition ?? 0f) <= 1E-6f;
            float stackMult = Mathf.Max(0.01f, BodyFluidSettings.GetLactatingStackYieldMultiplier(__instance.Pawn));
            // 堆叠倍率抬喂给量；双库按未乘倍率扣
            float nutritionWanted = desiredCharge / stackMult;
            float drainedNutrition;
            var comp = __instance.Pawn.Comp_BodyFluidMilkable();
            if (comp != null)
            {
                GreedyConsumeDrainedKeys.Clear();
                var sideOpts = new DrainSideOptions
                {
                    SidePreference = comp.MilkSettings?.preferBreastfeedSide ?? BreastSidePreference.Auto,
                    PreferHealthy = true
                };
                drainedNutrition = comp.DrainDualStore(
                    nutritionWanted, GreedyConsumeDrainedKeys, wantIsNutrition: true, sideOptions: sideOpts);
                // 双池玩法 5：母性应激喷乳（亲生/收养婴儿饥饿且母亲双池近空、有饱食余量、12h 冷却已过）
                Pawn mother = __instance.Pawn;
                if (drainedNutrition < nutritionWanted * 0.5f
                    && mother != null
                    && mother.needs?.food != null
                    && mother.needs.food.CurLevel > 0.25f
                    && mother.CurJob?.targetA.Thing is Pawn baby
                    && baby != mother
                    && baby.DevelopmentalStage <= DevelopmentalStage.Baby
                    && (baby.relations?.DirectRelationExists(PawnRelationDefOf.Parent, mother) == true))
                {
                    int now = Find.TickManager?.TicksGame ?? 0;
                    if (comp.lastEmergencyLetdownTick < 0 || now - comp.lastEmergencyLetdownTick >= 30000)
                    {
                        float needNut = Mathf.Min(nutritionWanted - drainedNutrition, 0.35f);
                        float cost = needNut * 1.5f;
                        if (mother.needs.food.CurLevel - cost >= 0.15f && needNut > 0.01f)
                        {
                            mother.needs.food.CurLevel -= cost;
                            drainedNutrition += needNut;
                            comp.lastEmergencyLetdownTick = now;
                            if (mother.needs.mood?.thoughts?.memories != null && BodyFluidDefOf.BodyFluid_MaternalEmergencyLetdown != null)
                                mother.needs.mood.thoughts.memories.TryGainMemory(BodyFluidDefOf.BodyFluid_MaternalEmergencyLetdown);
                            if (mother.Spawned && mother.Map != null)
                                MoteMaker.ThrowText(mother.DrawPos, mother.Map, "BodyFluid.MaternalEmergencyLetdownMote".Translate(), 3.0f);
                        }
                    }
                }
                (__instance.parent as HediffWithComps_BodyFluidLactating)?.OnGatheredLetdownByKeys(GreedyConsumeDrainedKeys);
                if (drainedNutrition > 0f)
                    comp.lastSuckleMilkQuality = MilkQualityHelper.QualityForGather(__instance.Pawn, GreedyConsumeDrainedKeys);
            }
            else
            {
                return true;
            }
            __result = Mathf.Min(desiredCharge, drainedNutrition * stackMult);
            return false;
        }
        return true;
    }
}
