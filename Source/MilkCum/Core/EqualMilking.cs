using System;
using System.Reflection;
using HarmonyLib;
using Verse;
using RimWorld;
using MilkCum.Milk.Helpers;
using MilkCum.Milk.HarmonyPatches;
using MilkCum.Milk.Jobs;
using MilkCum.Milk.Givers;
using MilkCum.Milk.Comps;
using MilkCum.Compat;

namespace MilkCum.Core;

[StaticConstructorOnStartup]
public static class EqualMilking
{
    static EqualMilking()
    {
        LongEventHandler.QueueLongEvent(() => { EventHelper.TriggerPostLoadLong(); }, "EqualMilking_LongEvent", false, null);

        EventHelper.OnPostLoadLong += EqualMilkingMod.Settings.UpdateEqualMilkingSettings;
        EventHelper.OnPostNewGame += EqualMilkingMod.Settings.UpdateEqualMilkingSettings;
        EventHelper.OnPostLoadGame += EqualMilkingMod.Settings.UpdateEqualMilkingSettings;
        EventHelper.OnSettingsChanged += GeneHelper.ReloadImpliedGenes;
        EventHelper.OnPostLoadLong += Init;
        // Patch vanilla：逐类 Patch，由 PatchClassProcessor 处理所有带 [HarmonyPatch] 的类
        Harmony harmony = EqualMilkingMod.Harmony;
        Assembly asm = typeof(EqualMilking).Assembly;
        Type[] types;
        try
        {
            types = asm.GetTypes();
        }
        catch (ReflectionTypeLoadException rtle)
        {
            types = rtle.Types ?? Array.Empty<Type>();
        }
        foreach (Type type in types)
        {
            if (type == null) continue;
            // RJW 有独立 ApplyPatches；Compat 里带 [HarmonyPatch] 的（如 VanillaChildcareCompat）走这里，
            // VmeCompat / MenstruationCompat 无类级属性，靠 StaticConstructor 或下方 ApplyPatches 自挂
            string ns = type.Namespace ?? "";
            if (ns == "MilkCum.RJW" || ns.StartsWith("MilkCum.RJW."))
                continue;
            // ACI C# 编进主 DLL，但 XML 仅 Biotech 加载；无 Biotech 时跳过 ACI / RJW 血统补丁
            if (!ModsConfig.BiotechActive
                && (ns == "ACI" || ns.StartsWith("ACI.") || ns == "RimJobWorld_Integration" || ns.StartsWith("RimJobWorld_Integration.")))
                continue;
            // CompMilkable_Patch 改为手动 Apply（避免 Active 继承导致 PatchAll 目标 null）
            if (type == typeof(CompMilkable_Patch))
                continue;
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
                Log.Warning($"[MilkCum] Type {type.FullName} has multiple [HarmonyPatch] attributes; PatchClassProcessor does not support that. Skipping auto patch for this type.");
            }
            catch (Exception ex)
            {
                Log.Error($"[MilkCum] Patch failed for {type.FullName}: {ex.Message}");
            }
        }
        CompMilkable_Patch.ApplyPatches(EqualMilkingMod.Harmony);
        JobDriver_Ingest_MilkProductCheck.ApplyOptionalPatches(EqualMilkingMod.Harmony);
        ProlactinAddictionPatch.ApplyIfPossible(EqualMilkingMod.Harmony);
        try
        {
            CumpilationIntegration.ApplyPatches(EqualMilkingMod.Harmony);
        }
        catch (Exception ex)
        {
            Log.Error($"[MilkCum] CumpilationIntegration.ApplyPatches failed (mod continues): {ex.Message}");
        }
        MenstruationCompat.ApplyPatches(EqualMilkingMod.Harmony);
        PackageIdAliasPatch.WarnIfRealCumpilationPresent();
        HarmonyPatchSelfCheck.RunCore(EqualMilkingMod.Harmony);
    }
    public static void Init()
    {
        WarnIfMilkingDefsAlreadyOverridden();
        JobDefOf.Milk.driverClass = typeof(JobDriver_EquallyMilk);
        DefDatabase<WorkGiverDef>.GetNamed("Milk").giverClass = typeof(WorkGiver_EquallyMilk);
        if (EMDefOf.EM_MilkEntity != null)
            EMDefOf.EM_MilkEntity.giverClass = typeof(WorkGiver_EquallyMilkEntity);
        HediffDefOf.Lactating.hediffClass = typeof(HediffWithComps_EqualMilkingLactating);
        // 确保耐受/增益等 Def 的 hediffClass 在运行时被正确设置，避免 Def 加载时类型未解析导致 MakeHediff 时 type 为 null（ArgumentNullException: type）
        if (EMDefOf.EM_Prolactin_Tolerance != null)
            EMDefOf.EM_Prolactin_Tolerance.hediffClass = typeof(Hediff_ProlactinTolerance);
        if (EMDefOf.EM_LactatingGain != null)
            EMDefOf.EM_LactatingGain.hediffClass = typeof(Hediff_LactatingGain);
        // 不再设置 displayAllByDefault：否则打开物品/Def 信息卡（泌乳素、人奶、精液等）时会因该分类下部分 StatWorker 仅支持 Pawn 导致 ShouldShowFor(req) NRE
        // StatCategoryDefOf.AnimalProductivity.displayAllByDefault = true;

        // label auto translations
        if (DefDatabase<ThingDef>.GetNamedSilentFail("VCE_Cheese") is ThingDef cheese
            && DefDatabase<ThingDef>.GetNamedSilentFail("VCE_HumanMilkCheese") is ThingDef humanMilkCheese)
        {
            humanMilkCheese.label = Lang.Join(Lang.Human, Lang.Milk, cheese.label);
            humanMilkCheese.description = cheese.description;
        }
        RaceMilkDefaultsBootstrap.Apply();
    }

    /// <summary>启动覆写前检测其它模组是否已改过挤奶/泌乳 Def，便于排查共存冲突（仍继续覆写为本模类型）。</summary>
    private static void WarnIfMilkingDefsAlreadyOverridden()
    {
        Type milkDriver = JobDefOf.Milk?.driverClass;
        if (milkDriver != null && milkDriver != typeof(JobDriver_Milk) && milkDriver != typeof(JobDriver_EquallyMilk))
            Log.Warning($"[MilkCum] JobDefOf.Milk.driverClass already set to {milkDriver.FullName}; Equal Milking will overwrite it. Load order / conflicting milking mods may cause unpredictable behavior.");

        WorkGiverDef milkGiver = DefDatabase<WorkGiverDef>.GetNamedSilentFail("Milk");
        Type milkGiverClass = milkGiver?.giverClass;
        if (milkGiverClass != null && milkGiverClass != typeof(WorkGiver_Milk) && milkGiverClass != typeof(WorkGiver_EquallyMilk))
            Log.Warning($"[MilkCum] WorkGiverDef Milk.giverClass already set to {milkGiverClass.FullName}; Equal Milking will overwrite it.");

        // 原版 Lactating 多为 HediffWithComps + HediffComp_Lactating；无公开 Hediff_Lactating 类型名可引用
        Type lactatingClass = HediffDefOf.Lactating?.hediffClass;
        if (lactatingClass != null
            && lactatingClass != typeof(HediffWithComps)
            && lactatingClass != typeof(HediffWithComps_EqualMilkingLactating))
            Log.Warning($"[MilkCum] HediffDefOf.Lactating.hediffClass already set to {lactatingClass.FullName}; Equal Milking will overwrite it.");
    }
}
