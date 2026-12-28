using System;
using Verse;
using RimWorld;
using MilkCum.Milk.Data;
using MilkCum.Milk.Helpers;
using MilkCum.Milk.HarmonyPatches;
using MilkCum.Milk.Jobs;
using MilkCum.Milk.Givers;
using MilkCum.Milk.Comps;
using MilkCum.ACI.Core.Mod;
using MilkCum.ACI.Systems.Ideology;
using MilkCum.UI;

namespace MilkCum.Core;

[StaticConstructorOnStartup]
public static class MilkCumBootstrap
{
    static MilkCumBootstrap()
    {
        LongEventHandler.QueueLongEvent(() => { EventHelper.TriggerPostLoadLong(); }, "MilkCum_LongEvent", false, null);

        EventHelper.OnPostLoadLong += MilkCumMod.Settings.UpdateMilkCumSettings;
        EventHelper.OnPostNewGame += MilkCumMod.Settings.UpdateMilkCumSettings;
        EventHelper.OnPostLoadGame += MilkCumMod.Settings.UpdateMilkCumSettings;
        EventHelper.OnSettingsChanged += ReloadImpliedGenes;
        EventHelper.OnSettingsChanged += FluidRecipeExtender.ApplyDefaultFilters;
        EventHelper.OnPostLoadLong += Init;
        EventHelper.OnPostNewGame += AciSessionReset.Reset;
        EventHelper.OnPostLoadGame += AciSessionReset.Reset;
        EventHelper.OnPostNewGame += XRayV2Renderer.ClearTransientCaches;
        EventHelper.OnPostLoadGame += XRayV2Renderer.ClearTransientCaches;
        EventHelper.OnPostNewGame += AnatomyXRayCanvas.ClearTransientCaches;
        EventHelper.OnPostLoadGame += AnatomyXRayCanvas.ClearTransientCaches;

        using (StartupProfiler.Scope(nameof(PatchBootstrap)))
            PatchBootstrap.ApplyAll(MilkCumMod.Harmony);
        PackageIdAliasPatch.WarnIfRealCumpilationPresent();
    }

    public static void Init()
    {
        using (StartupProfiler.Scope(nameof(Lang.LoadDefTranslations)))
            Lang.LoadDefTranslations();
        StartupProfiler.LogSummaryOnce();
        WorkGiverDef milkWorkGiver = MilkWorkGiverDef;
        WarnIfMilkingDefsAlreadyOverridden(milkWorkGiver);
        JobDefOf.Milk.driverClass = typeof(JobDriver_MilkCumMilk);
        if (milkWorkGiver != null)
            milkWorkGiver.giverClass = typeof(WorkGiver_MilkCumMilk);
        if (MilkCumDefOf.MilkCum_MilkEntity != null)
            MilkCumDefOf.MilkCum_MilkEntity.giverClass = typeof(WorkGiver_MilkCumMilkEntity);
        HediffDefOf.Lactating.hediffClass = typeof(HediffWithComps_MilkCumLactating);
        if (MilkCumDefOf.MilkCum_LactatingGain != null)
            MilkCumDefOf.MilkCum_LactatingGain.hediffClass = typeof(Hediff_LactatingGain);

        if (DefDatabase<ThingDef>.GetNamedSilentFail("VCE_Cheese") is ThingDef cheese
            && DefDatabase<ThingDef>.GetNamedSilentFail("VCE_HumanMilkCheese") is ThingDef humanMilkCheese)
        {
            humanMilkCheese.label = Lang.Join(Lang.Human, Lang.Milk, cheese.label);
            humanMilkCheese.description = cheese.description;
        }
        RaceMilkDefaultsBootstrap.Apply();
        FluidRecipeExtender.ScanAndExtend();
        if (ModsConfig.BiotechActive)
            PreceptVisibilityManager.Initialize();
    }

    public static void ReloadImpliedGenes()
    {
        if (MilkCumSettings.genes == null) return;
        MilkCumSettings.genes.RemoveWhere(x => x?.ThingDef == null);
        foreach (Gene_MilkTypeData geneData in MilkCumSettings.genes)
        {
            if (geneData?.ThingDef != null)
                DefGenerator.AddImpliedDef(geneData.GenGeneDef(), true);
        }
    }

    static WorkGiverDef _milkWorkGiverDef;

    static WorkGiverDef MilkWorkGiverDef
        => _milkWorkGiverDef ??= DefDatabase<WorkGiverDef>.GetNamedSilentFail("Milk");

    /// <summary>启动覆写前检测其它模组是否已改过挤奶/泌乳 Def，便于排查共存冲突（仍继续覆写为本模类型）。</summary>
    private static void WarnIfMilkingDefsAlreadyOverridden(WorkGiverDef milkGiver)
    {
        Type milkDriver = JobDefOf.Milk?.driverClass;
        if (milkDriver != null && milkDriver != typeof(JobDriver_Milk) && milkDriver != typeof(JobDriver_MilkCumMilk))
            Log.Warning($"[MilkCum] JobDefOf.Milk.driverClass already set to {milkDriver.FullName}; MilkCum will overwrite it. Load order / conflicting milking mods may cause unpredictable behavior.");

        Type milkGiverClass = milkGiver?.giverClass;
        if (milkGiverClass != null && milkGiverClass != typeof(WorkGiver_Milk) && milkGiverClass != typeof(WorkGiver_MilkCumMilk))
            Log.Warning($"[MilkCum] WorkGiverDef Milk.giverClass already set to {milkGiverClass.FullName}; MilkCum will overwrite it.");

        Type lactatingClass = HediffDefOf.Lactating?.hediffClass;
        if (lactatingClass != null
            && lactatingClass != typeof(HediffWithComps)
            && lactatingClass != typeof(HediffWithComps_MilkCumLactating))
            Log.Warning($"[MilkCum] HediffDefOf.Lactating.hediffClass already set to {lactatingClass.FullName}; MilkCum will overwrite it.");
    }
}
