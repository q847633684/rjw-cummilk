using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using MilkCum.ACI;
using MilkCum.Compat;
using MilkCum.Milk.HarmonyPatches;
using MilkCum.RJW;
using RimWorld;
using Verse;

namespace MilkCum.Core;

/// <summary>
/// 主程序集 Harmony 唯一注册入口。按固定顺序显式挂接；禁止全程序集盲扫。
/// PipeSystem 独立 DLL 自挂，不在此列。见 记忆库/兼容.md。
/// </summary>
public static class PatchBootstrap
{
    public static void ApplyAll(Harmony harmony)
    {
        if (harmony == null) return;

        Type[] asmTypes = GetAssemblyTypes(typeof(MilkCumBootstrap).Assembly);

        // 1) PackageIdAlias 已在 MilkCumMod 构造期 ApplyEarly

        // 2) Core Milk：[HarmonyPatch] 属性类（含 Comps 内嵌补丁；跳过需手动挂的 CompMilkable_Patch）
        ApplyNamespaceBounded(harmony, asmTypes,
            ns => ns == "MilkCum.Milk.HarmonyPatches"
                || ns.StartsWith("MilkCum.Milk.HarmonyPatches.")
                || ns == "MilkCum.Milk.Comps"
                || ns.StartsWith("MilkCum.Milk.Comps.")
                || ns == "MilkCum.Milk.Helpers"
                || ns.StartsWith("MilkCum.Milk.Helpers.")
                || ns == "MilkCum.Milk.SiblingBond"
                || ns.StartsWith("MilkCum.Milk.SiblingBond."),
            skip: new HashSet<Type> { typeof(CompMilkable_Patch) });

        new PatchClassProcessor(harmony, typeof(MilkCum.Milk.Jobs.Patch_Bill_PawnAllowedToStartAnew_WornLatexUpgrade)).Patch();
        CompMilkable_Patch.ApplyPatches(harmony);
        JobDriver_Ingest_MilkProductCheck.ApplyOptionalPatches(harmony);
        ProlactinAddictionPatch.ApplyIfPossible(harmony);

        // 3) Cumpilation（历史命名空间 Cumpilation.*，Def 类名依赖；目录在 MilkCum/Cumpilation）
        ApplyNamespaceBounded(harmony, asmTypes,
            ns => ns == "Cumpilation" || ns.StartsWith("Cumpilation."));
        try
        {
            CumpilationIntegration.ApplyPatches(harmony);
        }
        catch (Exception ex)
        {
            Log.Error($"[MilkCum] CumpilationIntegration.ApplyPatches failed (mod continues): {ex.Message}");
        }

        // 4) Compat（属性补丁 + 显式 Apply）
        ApplyNamespaceBounded(harmony, asmTypes,
            ns => ns == "MilkCum.Compat" || ns.StartsWith("MilkCum.Compat."));
        MenstruationCompat.ApplyPatches(harmony);
        VmeCompat.ApplyPatches(harmony);
        NiceHealthTabCompat.ApplyPatches(harmony);
        DurAftermathVisualsCompat.ApplyPatches(harmony);
        OnaholeCompat.ApplyPatches(harmony);
        RimworldAnimationsCompat.ApplyPatches(harmony);
        DubsBadHygieneCompat.ApplyToiletPlugPatches(harmony);
        RjwGenesCompat.ApplyPatches(harmony);
        SiblingGenesCompat.ApplyPatches(harmony);
        SexperienceCompat.ApplyPatches(harmony);
        GonadzCompat.ApplyPatches(harmony);
        MilkCum.UI.MiniXRayHudOverlay.ApplyPatches(harmony);
        // 5) RJW（含需挂的类型；统一用主 Harmony id）
        RjwPatchBootstrap.Apply(harmony, asmTypes);

        // 5b) KCD Piercings（收编 RJW KCD Piercings；命名空间 KCDsPiercings）
        ApplyNamespaceBounded(harmony, asmTypes, ns => ns == "KCDsPiercings" || ns.StartsWith("KCDsPiercings."));

        // 6) ACI（仅 Biotech）
        if (ModsConfig.BiotechActive)
            AciPatchBootstrap.Apply(harmony, asmTypes);

        // 7) 自检
        HarmonyPatchSelfCheck.RunAll(harmony);
    }

    public static Type[] GetAssemblyTypes(Assembly asm)
    {
        if (asm == null) return Array.Empty<Type>();
        try
        {
            return asm.GetTypes();
        }
        catch (ReflectionTypeLoadException rtle)
        {
            return rtle.Types ?? Array.Empty<Type>();
        }
    }

    /// <summary>仅对本程序集中匹配命名空间且带 [HarmonyPatch] 的类型做 PatchClassProcessor。</summary>
    public static void ApplyNamespaceBounded(Harmony harmony, Assembly asm, Func<string, bool> nsMatch, HashSet<Type> skip = null)
    {
        ApplyNamespaceBounded(harmony, GetAssemblyTypes(asm), nsMatch, skip);
    }

    /// <summary>复用已缓存的程序集类型数组，避免重复 GetTypes()。</summary>
    public static void ApplyNamespaceBounded(Harmony harmony, Type[] types, Func<string, bool> nsMatch, HashSet<Type> skip = null)
    {
        if (harmony == null || types == null || nsMatch == null) return;

        foreach (Type type in types)
        {
            if (type == null) continue;
            if (skip != null && skip.Contains(type)) continue;
            string ns = type.Namespace ?? "";
            if (!nsMatch(ns)) continue;

            bool hasHarmonyPatch;
            try
            {
                hasHarmonyPatch = type.GetCustomAttributes(typeof(HarmonyPatch), false).Length > 0;
            }
            catch (AmbiguousMatchException)
            {
                hasHarmonyPatch = true;
            }
            if (!hasHarmonyPatch) continue;

            try
            {
                new PatchClassProcessor(harmony, type).Patch();
            }
            catch (AmbiguousMatchException)
            {
                Log.Warning($"[MilkCum] Type {type.FullName} has multiple [HarmonyPatch] attributes; skipping auto patch for this type.");
            }
            catch (Exception ex)
            {
                Log.Error($"[MilkCum] Patch failed for {type.FullName}: {ex.Message}");
            }
        }
    }
}
