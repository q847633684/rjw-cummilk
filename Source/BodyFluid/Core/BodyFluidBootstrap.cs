using System;
using Verse;
using RimWorld;
using BodyFluid.ACI.Core.Mod;
using BodyFluid.ACI.Systems.Ideology;
using BodyFluid.UI;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Core;

[StaticConstructorOnStartup]
public static class BodyFluidBootstrap
{
    static BodyFluidBootstrap()
    {
        LongEventHandler.QueueLongEvent(() => { EventHelper.TriggerPostLoadLong(); }, "BodyFluid_LongEvent", false, null);

        EventHelper.OnPostLoadLong += BodyFluidMod.Settings.UpdateBodyFluidSettings;
        EventHelper.OnPostNewGame += BodyFluidMod.Settings.UpdateBodyFluidSettings;
        EventHelper.OnPostLoadGame += BodyFluidMod.Settings.UpdateBodyFluidSettings;
        EventHelper.OnSettingsChanged += ReloadImpliedGenes;
        EventHelper.OnSettingsChanged += FluidRecipeExtender.ApplyDefaultFilters;
        EventHelper.OnPostLoadLong += Init;
        EventHelper.OnPostNewGame += AciSessionReset.Reset;
        EventHelper.OnPostLoadGame += AciSessionReset.Reset;

        using (StartupProfiler.Scope(nameof(PatchBootstrap)))
            PatchBootstrap.ApplyAll(BodyFluidMod.Harmony);
        Patch_PackageIdAlias.WarnIfRealCumpilationPresent();
    }

    public static void Init()
    {
        using (StartupProfiler.Scope(nameof(Lang.LoadDefTranslations)))
            Lang.LoadDefTranslations();
        StartupProfiler.LogSummaryOnce();
        WorkGiverDef milkWorkGiver = MilkWorkGiverDef;
        WarnIfMilkingDefsAlreadyOverridden(milkWorkGiver);
        JobDefOf.Milk.driverClass = typeof(JobDriver_BodyFluidMilk);
        if (milkWorkGiver != null)
            milkWorkGiver.giverClass = typeof(WorkGiver_BodyFluidMilk);
        if (BodyFluidDefOf.BodyFluid_MilkEntity != null)
            BodyFluidDefOf.BodyFluid_MilkEntity.giverClass = typeof(WorkGiver_BodyFluidMilkEntity);
        HediffDefOf.Lactating.hediffClass = typeof(HediffWithComps_BodyFluidLactating);
        if (BodyFluidDefOf.BodyFluid_LactatingGain != null)
            BodyFluidDefOf.BodyFluid_LactatingGain.hediffClass = typeof(Hediff_LactatingGain);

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
        if (BodyFluidSettings.genes == null) return;
        BodyFluidSettings.genes.RemoveWhere(x => x?.ThingDef == null);
        foreach (Gene_MilkTypeData geneData in BodyFluidSettings.genes)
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
        if (milkDriver != null && milkDriver != typeof(JobDriver_Milk) && milkDriver != typeof(JobDriver_BodyFluidMilk))
            Log.Warning($"[BodyFluid] JobDefOf.Milk.driverClass already set to {milkDriver.FullName}; BodyFluid will overwrite it. Load order / conflicting milking mods may cause unpredictable behavior.");

        Type milkGiverClass = milkGiver?.giverClass;
        if (milkGiverClass != null && milkGiverClass != typeof(WorkGiver_Milk) && milkGiverClass != typeof(WorkGiver_BodyFluidMilk))
            Log.Warning($"[BodyFluid] WorkGiverDef Milk.giverClass already set to {milkGiverClass.FullName}; BodyFluid will overwrite it.");

        Type lactatingClass = HediffDefOf.Lactating?.hediffClass;
        if (lactatingClass != null
            && lactatingClass != typeof(HediffWithComps)
            && lactatingClass != typeof(HediffWithComps_BodyFluidLactating))
            Log.Warning($"[BodyFluid] HediffDefOf.Lactating.hediffClass already set to {lactatingClass.FullName}; BodyFluid will overwrite it.");
    }
}
