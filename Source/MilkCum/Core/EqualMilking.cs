using System;
using Verse;
using RimWorld;
using MilkCum.Milk.Helpers;
using MilkCum.Milk.HarmonyPatches;
using MilkCum.Milk.Jobs;
using MilkCum.Milk.Givers;
using MilkCum.Milk.Comps;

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

        PatchBootstrap.ApplyAll(EqualMilkingMod.Harmony);
        PackageIdAliasPatch.WarnIfRealCumpilationPresent();
    }

    public static void Init()
    {
        WarnIfMilkingDefsAlreadyOverridden();
        JobDefOf.Milk.driverClass = typeof(JobDriver_EquallyMilk);
        DefDatabase<WorkGiverDef>.GetNamed("Milk").giverClass = typeof(WorkGiver_EquallyMilk);
        if (EMDefOf.EM_MilkEntity != null)
            EMDefOf.EM_MilkEntity.giverClass = typeof(WorkGiver_EquallyMilkEntity);
        HediffDefOf.Lactating.hediffClass = typeof(HediffWithComps_EqualMilkingLactating);
        if (EMDefOf.EM_Prolactin_Tolerance != null)
            EMDefOf.EM_Prolactin_Tolerance.hediffClass = typeof(Hediff_ProlactinTolerance);
        if (EMDefOf.EM_LactatingGain != null)
            EMDefOf.EM_LactatingGain.hediffClass = typeof(Hediff_LactatingGain);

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

        Type lactatingClass = HediffDefOf.Lactating?.hediffClass;
        if (lactatingClass != null
            && lactatingClass != typeof(HediffWithComps)
            && lactatingClass != typeof(HediffWithComps_EqualMilkingLactating))
            Log.Warning($"[MilkCum] HediffDefOf.Lactating.hediffClass already set to {lactatingClass.FullName}; Equal Milking will overwrite it.");
    }
}
