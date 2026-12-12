using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;
using MilkCum.Milk.HarmonyPatches;
using RimWorld;
using rjw;
using rjw.Modules.Interactions;
using UnityEngine;
using Verse;

namespace MilkCum.RJW;

/// <summary>
/// 统一注册 <c>MilkCum.RJW</c> 命名空间内全部 [HarmonyPatch]。
/// 主入口 EqualMilking 会跳过本命名空间（防双挂），故必须在此显式 PatchClassProcessor。
/// </summary>
[StaticConstructorOnStartup]
internal static class ApplyPatches
{
    private static readonly Harmony Harmony;

    static ApplyPatches()
    {
        Harmony = new Harmony("com.akaster.rimworld.mod.equalmilking.rjw");
        Log.Message("[Equal Milking]: RJW Loaded, Patching...");
        if (AccessTools.TypeByName("SexFluidDef") == null)
        {
            Log.Warning("[Equal Milking]: RJW version too old, aborting.");
            return;
        }

        int ok = 0;
        Type[] types;
        try
        {
            types = typeof(ApplyPatches).Assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException rtle)
        {
            types = rtle.Types ?? Array.Empty<Type>();
        }

        foreach (Type type in types)
        {
            if (type == null) continue;
            string ns = type.Namespace ?? "";
            if (ns != "MilkCum.RJW" && !ns.StartsWith("MilkCum.RJW."))
                continue;
            bool hasPatch;
            try
            {
                hasPatch = type.GetCustomAttributes(typeof(HarmonyPatch), false).Length > 0;
            }
            catch (AmbiguousMatchException)
            {
                hasPatch = true;
            }
            if (!hasPatch) continue;
            try
            {
                new PatchClassProcessor(Harmony, type).Patch();
                ok++;
                Log.Message($"[Equal Milking]: RJW patched {type.Name}");
            }
            catch (Exception ex)
            {
                Log.Warning($"[Equal Milking]: RJW patch skipped {type.Name}: {ex.Message}");
            }
        }
        Log.Message($"[Equal Milking]: RJW patches applied: {ok}");
        MilkCum.Milk.HarmonyPatches.HarmonyPatchSelfCheck.RunRjw();
    }
}
[HarmonyPatch(typeof(ExtensionHelper))]
public static class CompAssignableToPawn_Box_Patch
{
    [HarmonyPostfix]
    [HarmonyPatch(nameof(ExtensionHelper.MilkAmount))]
    public static void GetMilkAmount_Postfix(Pawn pawn, ref float __result)
    {
        IEnumerable<ISexPartHediff> breasts = BreastsOf(pawn);
        if (!breasts.EnumerableNullOrEmpty())
        {
            // 与 GetEffectiveBreastFluidMultiplier 同口径钳制，避免 FluidMultiplier==0 时 MilkAmount→0 死循环挤奶
            float multiplier = 0f;
            float rawSum = 0f;
            int n = 0;
            foreach (var b in breasts)
            {
                float m = b?.GetPartComp()?.FluidMultiplier ?? 0f;
                rawSum += m;
                multiplier += Mathf.Clamp(m, 0.1f, 3f);
                n++;
            }
            if (n <= 0) return;
            if (rawSum <= 0f)
                Alert_FluidMultiplier.Culprits.Add(pawn);
            else
                Alert_FluidMultiplier.Culprits.Remove(pawn);
            __result *= multiplier;
        }
    }
    [HarmonyPrefix]
    [HarmonyPatch(nameof(ExtensionHelper.MilkDef))]
    public static bool GetMilkProductDef_Prefix(Pawn pawn, ref ThingDef __result)
    {
        // 基因 / Anomaly 实体奶优先，勿被 RJW Fluid.consumable 截断
        if (ModsConfig.AnomalyActive && pawn.IsEntity && EMDefOf.EM_AlienMilk != null)
            return true;
        if (pawn.genes?.GenesListForReading.Any(x => x.Active && x.def.defName.StartsWith(Constants.MILK_TYPE_PREFIX)) == true)
            return true;

        __result = null;
        IEnumerable<ISexPartHediff> breasts = BreastsOf(pawn);
        if (!breasts.EnumerableNullOrEmpty())
        {
            foreach (ISexPartHediff breast in breasts)
            {
                if (breast.GetPartComp()?.Fluid?.consumable is ThingDef consumable && consumable.defName != "Milk")
                {
                    __result = consumable;
                    return false;
                }
            }
        }
        return true;
    }

    static IEnumerable<ISexPartHediff> BreastsOf(Pawn pawn)
    {
        var breasts = pawn?.GetLewdParts()?.Breasts;
        if (breasts == null) yield break;
        foreach (var breast in breasts)
            if (breast?.SexPart != null) yield return breast.SexPart;
    }
}
[HarmonyPatch(typeof(Hediff_BasePregnancy))]
public static class Hediff_BasePregnancy_Patch
{
    /// <summary>同 tick 内多胎 PostBirth（月经 MultiplePregnancy）只做一次乳池/Lactating，避免反复 ApplyBirthPoolValues。</summary>
    static int _lastBirthPoolTick = -1;
    static int _lastBirthPoolMotherId = -1;

    /// <summary>RJW 分娩：与原版 DoBirthSpawn 一致，为母亲加 Lactating 并统一调用 ApplyBirthPoolValues（设计原则 2：分娩入口统一）。</summary>
    [HarmonyPrefix]
    [HarmonyPatch(nameof(Hediff_BasePregnancy.PostBirth))]
    public static void PostBirth_Prefix(Pawn mother, Pawn baby)
    {
        if (mother?.health?.hediffSet == null) return;
        if (mother.IsMilkable())
        {
            int tick = Find.TickManager?.TicksGame ?? -1;
            int motherId = mother.thingIDNumber;
            bool firstThisTick = tick < 0 || motherId != _lastBirthPoolMotherId || tick != _lastBirthPoolTick;
            if (firstThisTick)
            {
                _lastBirthPoolTick = tick;
                _lastBirthPoolMotherId = motherId;
                Hediff lactating = mother.health.GetOrAddHediff(HediffDefOf.Lactating, mother.GetBreastOrChestPart());
                if (lactating != null)
                    lactating.Severity = Mathf.Max(lactating.Severity, 0.9999f);
                PoolModelBirthHelper.ApplyBirthPoolValues(mother);
                ExtensionHelper.TryGiveFirstLactationBirthMemory(mother);
                LactationPhysiologyHelper.NotifyBirthLactation(mother);
            }
        }
        // 新生儿进吸奶名单（每胎都要加；EnsureAllowedLists 在已预填后不再回填子女）
        if (baby != null && !baby.Destroyed
            && mother.CompEquallyMilkable() is CompEquallyMilkable comp
            && mother.CanBreastfeedEver(baby))
        {
            comp.EnsureAllowedLists();
            if (!comp.allowedSucklers.Contains(baby))
                comp.allowedSucklers.Add(baby);
        }
    }
}
