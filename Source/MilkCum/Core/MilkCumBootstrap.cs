using System;
using Verse;
using RimWorld;
using MilkCum.Milk.Data;
using MilkCum.Milk.Helpers;
using MilkCum.Milk.HarmonyPatches;
using MilkCum.Milk.Jobs;
using MilkCum.Milk.Givers;
using MilkCum.Milk.Comps;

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

        using (StartupProfiler.Scope(nameof(PatchBootstrap)))
            PatchBootstrap.ApplyAll(MilkCumMod.Harmony);
        PackageIdAliasPatch.WarnIfRealCumpilationPresent();
    }

    public static void Init()
    {
        using (StartupProfiler.Scope(nameof(Lang.LoadDefTranslations)))
            Lang.LoadDefTranslations();
        StartupProfiler.LogSummaryOnce();
        WarnIfMilkingDefsAlreadyOverridden();
        JobDefOf.Milk.driverClass = typeof(JobDriver_MilkCumMilk);
        var milkWorkGiver = DefDatabase<WorkGiverDef>.GetNamedSilentFail("Milk");
        if (milkWorkGiver != null)
            milkWorkGiver.giverClass = typeof(WorkGiver_MilkCumMilk);
        if (MilkCumDefOf.MilkCum_MilkEntity != null)
            MilkCumDefOf.MilkCum_MilkEntity.giverClass = typeof(WorkGiver_MilkCumMilkEntity);
        HediffDefOf.Lactating.hediffClass = typeof(HediffWithComps_MilkCumLactating);
        if (MilkCumDefOf.MilkCum_Prolactin_Tolerance != null)
            MilkCumDefOf.MilkCum_Prolactin_Tolerance.hediffClass = typeof(Hediff_ProlactinTolerance);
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

    /// <summary>启动覆写前检测其它模组是否已改过挤奶/泌乳 Def，便于排查共存冲突（仍继续覆写为本模类型）。</summary>
    private static void WarnIfMilkingDefsAlreadyOverridden()
    {
        Type milkDriver = JobDefOf.Milk?.driverClass;
        if (milkDriver != null && milkDriver != typeof(JobDriver_Milk) && milkDriver != typeof(JobDriver_MilkCumMilk))
            Log.Warning($"[MilkCum] JobDefOf.Milk.driverClass already set to {milkDriver.FullName}; MilkCum will overwrite it. Load order / conflicting milking mods may cause unpredictable behavior.");

        WorkGiverDef milkGiver = DefDatabase<WorkGiverDef>.GetNamedSilentFail("Milk");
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
