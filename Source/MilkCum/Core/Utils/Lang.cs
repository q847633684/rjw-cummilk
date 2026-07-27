using System;
using System.Linq;
using MilkCum.Core;
using MilkCum.Core.Settings;
using RimWorld;
using Verse;

namespace MilkCum.Core.Utils;
[StaticConstructorOnStartup]
public static class Lang
{
    static Lang() { LoadDefTranslations(); }
    public static void LoadDefTranslations()
    {
        try
        {
            LoadDefTranslationsImpl();
        }
        catch (Exception ex)
        {
            Verse.Log.Warning($"[MilkCum] LoadDefTranslations failed: {ex.Message}");
        }
    }
    private static void LoadDefTranslationsImpl()
    {
        if (MilkCumDefOf.EM_Lucilactin != null)
        {
            MilkCumDefOf.EM_Lucilactin.ingestible.ingestCommandString = Lang.Inject;
            MilkCumDefOf.EM_Lucilactin.ingestible.ingestReportString = Lang.Injecting;
            MilkCumDefOf.EM_Lucilactin.SetDefaultDesc(Lang.Join(Lang.Add, Lang.Lactating) + "(" + Lang.Permanent + ")");
        }
        if (MilkCumDefOf.EM_Prolactin != null)
        {
            MilkCumDefOf.EM_Prolactin.ingestible.ingestCommandString = Lang.Inject;
            MilkCumDefOf.EM_Prolactin.ingestible.ingestReportString = Lang.Injecting;
            MilkCumDefOf.EM_Prolactin.SetDefaultDesc(Lang.Join(Lang.Add, Lang.Lactating));
        }
        if (MilkCumDefOf.EM_ActiveSuckle != null)
            MilkCumDefOf.EM_ActiveSuckle.reportString = "EM.JobReportSuckleFrom".Translate();
        if (MilkCumDefOf.MC_SeekBoobfeed != null)
            MilkCumDefOf.MC_SeekBoobfeed.reportString = "EM.JobReportSeekBoobfeed".Translate();
        if (MilkCumDefOf.EM_ForcedBreastfeed != null)
            MilkCumDefOf.EM_ForcedBreastfeed.reportString = "EM.JobReportBreastfeed".Translate();

        if (HediffDefOf.Lactating != null)
            HediffDefOf.Lactating.SetDefaultDesc(HediffDefOf.Lactating.description.RemoveTailingLines(2)); // 删除原版怀孕率相关末两行；若当前语言有 DefInjected（Lactating.description）则不会覆盖，见 Languages/.../DefInjected/HediffDef
        if (MilkCumDefOf.Milk_Fullness != null)
            MilkCumDefOf.Milk_Fullness.SetDefaultLabel(Lang.MilkFullness);
        if (MilkCumDefOf.Milk_RemainingDays != null)
            MilkCumDefOf.Milk_RemainingDays.SetDefaultLabel("EM.PoolRemainingDays".Translate());
        if (MilkCumDefOf.Milk_Lactating != null)
            MilkCumDefOf.Milk_Lactating.SetDefaultLabel(Lang.Lactating);
        if (MilkCumDefOf.Milk_MilkType != null)
            MilkCumDefOf.Milk_MilkType.SetDefaultLabel(Lang.MilkType);
        if (MilkCumDefOf.Milk_MainButton != null)
            MilkCumDefOf.Milk_MainButton.SetDefaultLabel("Equal_Milking".Translate());

        if (MilkCumDefOf.EM_HumanMilk != null)
        {
            MilkCumDefOf.EM_HumanMilk.SetDefaultLabel(Lang.Join(Lang.Human, Lang.Milk));
            MilkCumDefOf.EM_HumanMilk.SetDefaultDesc(Lang.Join(Lang.Human, Lang.Milk) + "\n" + "Milk".DefDesc<ThingDef>().RemoveLeadingLines(1));
        }
        if (MilkCumDefOf.EM_MilkEntity != null)
        {
            MilkCumDefOf.EM_MilkEntity.SetDefaultLabel(Lang.Join(Lang.Milk, Lang.Entities));
            MilkCumDefOf.EM_MilkEntity.verb = Lang.Milk;
            MilkCumDefOf.EM_MilkEntity.gerund = Lang.Milking;
        }

        if (MilkCumDefOf.EM_Lactation_Enhanced != null)
        {
            MilkCumDefOf.EM_Lactation_Enhanced.SetDefaultLabel(Lang.Join(Lang.Enhanced, Lang.Lactating));
            MilkCumDefOf.EM_Lactation_Enhanced.labelShortAdj = MilkCumDefOf.EM_Lactation_Enhanced.label;
            MilkCumDefOf.EM_Lactation_Enhanced.SetDefaultDesc();
        }
        if (MilkCumDefOf.EM_Lactation_Poor != null)
        {
            MilkCumDefOf.EM_Lactation_Poor.SetDefaultLabel(Lang.Join(Lang.Poor, Lang.Lactating));
            MilkCumDefOf.EM_Lactation_Poor.labelShortAdj = MilkCumDefOf.EM_Lactation_Poor.label;
            MilkCumDefOf.EM_Lactation_Poor.SetDefaultDesc();
        }
        if (MilkCumDefOf.EM_Permanent_Lactation != null)
        {
            MilkCumDefOf.EM_Permanent_Lactation.SetDefaultLabel(Lang.Join(Lang.Permanent, Lang.Lactating));
            MilkCumDefOf.EM_Permanent_Lactation.labelShortAdj = MilkCumDefOf.EM_Permanent_Lactation.label;
            MilkCumDefOf.EM_Permanent_Lactation.SetDefaultDesc();
        }
        if (MilkCumDefOf.EM_MilkingPump != null)
        {
            MilkCumDefOf.EM_MilkingPump.SetDefaultLabel(Lang.Join(Lang.Milking.CapitalizeFirst(), Lang.Pump));
            MilkCumDefOf.EM_MilkingPump.SetDefaultDesc(Lang.DesignatedFor.Replace("{0}", Lang.Join(Lang.Milking, $"({Lang.Self})")));
        }
        if (MilkCumDefOf.EM_MilkingElectric != null)
        {
            MilkCumDefOf.EM_MilkingElectric.SetDefaultLabel(Lang.Join(Lang.Electric, Lang.Milking, Lang.Pump));
            MilkCumDefOf.EM_MilkingElectric.SetDefaultDesc(Lang.DesignatedFor.Replace("{0}", Lang.Join(Lang.Milking, $"({Lang.Self})")));
        }

        if (MilkCumDefOf.EM_PenisMilkingApparel != null)
        {
            MilkCumDefOf.EM_PenisMilkingApparel.SetDefaultLabel("阴茎挤奶束带");
            MilkCumDefOf.EM_PenisMilkingApparel.SetDefaultDesc("固定在阴茎上的束带。佩戴时按与电挤奶泵相同的基准流速（可调挤奶总时长与电泵采集速度）从精池持续排出体液；关闭虚拟精池时单日总排出量仍按阴茎容量封顶。性需求约每游戏小时在精池有存量时略微满足。");
        }
        if (MilkCumDefOf.EM_BreastMilkingApparel != null)
        {
            MilkCumDefOf.EM_BreastMilkingApparel.SetDefaultLabel("乳房挤奶束带");
            MilkCumDefOf.EM_BreastMilkingApparel.SetDefaultDesc("固定在乳房上的束带。泌乳时按本模组乳池逻辑周期性排出奶（与手挤/挤奶机共用池与奶瓶规则）。");
        }
        if (MilkCumDefOf.EM_Hediff_PenisMilkingApparel != null)
        {
            MilkCumDefOf.EM_Hediff_PenisMilkingApparel.SetDefaultLabel("阴茎挤奶（穿戴）");
            MilkCumDefOf.EM_Hediff_PenisMilkingApparel.SetDefaultDesc("佩戴阴茎挤奶束带，持续刺激使人难以集中精神。");
        }
        if (MilkCumDefOf.EM_Hediff_BreastMilkingApparel != null)
        {
            MilkCumDefOf.EM_Hediff_BreastMilkingApparel.SetDefaultLabel("乳房挤奶（穿戴）");
            MilkCumDefOf.EM_Hediff_BreastMilkingApparel.SetDefaultDesc("佩戴乳房挤奶束带，持续刺激使人难以集中精神。");
        }
    }
    public static DefInjectionPackage.DefInjection DefInjectionFor(this Def def, string field)
    {
        if (def == null || LanguageDatabase.activeLanguage?.defInjections == null) return null;
        try
        {
            Type defType = def.GetType();
            if (defType.ContainsGenericParameters) return null;
            foreach (DefInjectionPackage pkg in LanguageDatabase.activeLanguage.defInjections)
            {
                Type pkgType = pkg?.defType;
                if (pkgType == null || pkgType.ContainsGenericParameters) continue;
                try
                {
                    if (pkgType != defType && !pkgType.IsAssignableFrom(defType)) continue;
                }
                catch (ArgumentException) { continue; }
                if (pkg.injections.TryGetValue(def.defName + "." + field, out DefInjectionPackage.DefInjection defInjection))
                    return defInjection;
            }
        }
        catch (ArgumentException) { /* e.g. Invalid generic arguments when comparing/inspecting types */ }
        return null;
    }
    public static void SetDefaultLabel(this Def def, string label = null)
    {
        if (DefInjectionFor(def, "label") != null) { return; }
        if (label == null) { label = def.defName; }
        def.label = label;
    }
    public static void SetDefaultDesc(this Def def, string desc = null)
    {
        if (DefInjectionFor(def, "description") != null) { return; }
        if (desc == null) { desc = def.label; }
        def.description = desc;
    }
    // Static official translations
    public static string Add => "Add".Translate();
    public static string Adult => "Adult".Translate();
    public static string Advanced => "Advanced".Translate();
    public static string All => "All".Translate();
    public static string Allow => "CommandAllow".Translate();
    public static string Always => "ShowWeapons_Always".Translate();
    public static string Animal => "Animal".Translate();
    public static string AnimalFemaleAdult => "AnimalFemaleAdult".Translate();
    public static string Assign => "BuildingAssign".Translate();
    public static string AutofeedSetting => "AutofeedSectionHeader".Translate();
    public static string Baby => "Baby".Translate();
    public static string Buildings => "Buildings".Translate();
    public static string Cancel => "Cancel".Translate();
    public static string Child => "Child".Translate();
    public static string Choose => "WorldChooseButton".Translate();
    public static string ClickToEdit => "ClickToEdit".Translate();
    public static string ClickToSelect => "ModClickToSelect".Translate();
    public static string Colonist => "Colonist".Translate();
    public static string Confirm => "Confirm".Translate();
    public static string Days => "Days".Translate();
    public static string Default => "Default".Translate();
    public static string Delete => "Delete".Translate();
    public static string DesignatedFor => "DesignatedFor".Translate();
    public static string DevelopmentMode => "DevelopmentMode".Translate();
    public static string Disable => "Disable".Translate();
    public static string Edit => "Edit".Translate();
    public static string Efficiency => "Efficiency".Translate();
    public static string Energy = "MechEnergy".Translate();
    public static string Enhanced => "Enhanced".Translate();
    public static string Entities => "EntitiesSection".Translate();
    public static string Fed => "HungerLevel_Fed".Translate();
    public static string Forbid => "CommandForbid".Translate();
    public static string Forced => "ApparelForcedLower".Translate();
    public static string Gene => "Gene".Translate();
    public static string Genes => "Genes".Translate();
    public static string Human => "TargetHuman".Translate();
    public static string HungerRate => "HungerRate".Translate();
    public static string Hungry => "HungerLevel_Hungry".Translate();
    public static string Item => "ItemsTab".Translate();
    public static string MarketValue => "MarketValue".Translate();
    public static string Mechanoid => "Mechanoid".Translate();
    public static string Menu => "Menu".Translate();
    public static string MilkType => "Stat_Animal_MilkType".Translate();
    public static string MilkTypeDesc => "Stat_Animal_MilkTypeDesc".Translate();
    public static string MilkAmount => "Stat_Animal_MilkAmount".Translate();
    public static string MilkFullness => "MilkFullness".Translate();
    public static string Misc => "MiscRecordsCategory".Translate();
    public static string Nutrition => "Nutrition".Translate();
    public static string Off => "Off".Translate();
    public static string Overseer => "Overseer".Translate();
    public static string Pain => "Pain".Translate();
    public static string Pawn => "PawnsTabShort".Translate();
    public static string Permanent => "Permanent".Translate();
    public static string Poor => "Poor".Translate();
    public static string Prisoner => "Prisoner".Translate();
    public static string ProductWasted => "TextMote_ProductWasted".Translate();
    public static string Race => "Race".Translate();
    public static string Rename => "Rename".Translate();
    public static string Reset => "ResetBinding".Translate();
    public static string ResetAll => "ResetAll".Translate();
    public static string Self => "TargetSelf".Translate();
    public static string ShowAnimalNames => "ShowAnimalNames".Translate();
    public static string Storage => "TabStorage".Translate();
    public static string Slave => "Slave".Translate();
    public static string Starving => "HungerLevel_Starving".Translate();
    public static string Time => "TimeRecordsCategory".Translate();
    public static string UrgentlyHungry => "HungerLevel_UrgentlyHungry".Translate();
    public static string Unassign => "BuildingUnassign".Translate();
    // Translation From Defs
    public static string Age => DefDatabase<PawnColumnDef>.GetNamed("Age").label;
    public static string Breastfeed => DefDatabase<WorkGiverDef>.GetNamedSilentFail("BreastfeedBaby").verb.CapitalizeFirst();
    public static string Container => SameWordsIn("EmptyWasteContainer".DefLabel<WorkGiverDef>(), "ContainedGenepacksDesc".Translate());
    public static string Electric => SameWordsIn("ElectricStove".DefLabel<ThingDef>(), "ElectricSmithy".DefLabel<ThingDef>());
    public static string Lactating => HediffDefOf.Lactating.label.CapitalizeFirst();
    public static string Milk => "Milk".DefLabel<ThingDef>().CapitalizeFirst();
    public static string Milking => DefDatabase<WorkGiverDef>.GetNamed("Milk").gerund.CapitalizeFirst();
    public static string Inject => DefDatabase<ThingDef>.GetNamed("GoJuice").ingestible.ingestCommandString;
    public static string Injecting => DefDatabase<ThingDef>.GetNamed("GoJuice").ingestible.ingestReportString;
    public static string Pump = SameWordsIn("PollutionPump".DefLabel<ThingDef>(), "MoisturePump".DefLabel<ThingDef>());
    public static string StatFactor = "StatFactor".DefLabel<ScenPartDef>();

    public static string Label(this HungerCategory hungerCategory)
    {
        switch (hungerCategory)
        {
            case HungerCategory.Fed:
                return Fed;
            case HungerCategory.Hungry:
                return Hungry;
            case HungerCategory.UrgentlyHungry:
                return UrgentlyHungry;
            case HungerCategory.Starving:
                return Starving;
            default:
                return Fed;
        }
    }
    public static string GiveTo(string from, string to)
    {
        string translated = "GiveItemsTo".Translate();
        return translated.Replace("{0}", from).Replace("{1_nameDef}", to);
    }
    public static string DisplayText(this ThingDef def)
    {
        if (def == null) return "?";
        string label = def.label;
        if (string.IsNullOrEmpty(label))
            label = def.defName ?? "?";
        return label.CapitalizeFirst() + " (" + def.defName + ")";
    }
    public static string RemoveTailingLines(this string str, int lines)
    {
        string[] linesArray = str.Split('\n');
        string result = string.Join("\n", linesArray.Take(linesArray.Count() >= 2 ? linesArray.Count() - lines : 0));
        return result;
    }
    public static string RemoveLeadingLines(this string str, int lines)
    {
        string[] linesArray = str.Split('\n');
        string result = string.Join("\n", linesArray.Skip(lines));
        return result;
    }
    public static string DefLabel<T>(this string defName) where T : Def
    {
        return DefDatabase<T>.GetNamed(defName)?.label ?? defName.Translate();
    }
    public static string DefDesc<T>(this string defName) where T : Def
    {
        return DefDatabase<T>.GetNamed(defName)?.description ?? "";
    }
    public static string Join(params string[] strings)
    {
        string[] taggedStrings = strings.ToArray();
        taggedStrings[0] = taggedStrings[0].CapitalizeFirst();
        string space = SpaceString(taggedStrings);
        return string.Join(space, taggedStrings); ;
    }

    private static string SpaceString(string[] taggedStrings)
    {
        return taggedStrings.Any(s => s.Any(c => IsCJKCharacter(c))) ? "" : " ";
    }
    public static string SameWordsIn(string s1, string s2)
    {
        string result = string.Empty;
        s1 = s1.ToLower().Replace(".", "").Replace(",", "");
        s2 = s2.ToLower().Replace(".", "").Replace(",", "");
        if (s1.Any(c => IsCJKCharacter(c)) || s2.Any(c => IsCJKCharacter(c)))
        {
            int index1 = -1;
            int index2 = -1;
            foreach (char c in s1)
            {
                if (s2.IndexOf(c) != -1)
                {
                    index1 = s1.IndexOf(c);
                    index2 = s2.IndexOf(c);
                    break;
                }
            }
            if (index1 == -1 || index2 == -1)
            {
                return result;
            }
            while (index1 < s1.Length && index2 < s2.Length && s1[index1] == s2[index2])
            {
                result += s1[index1];
                index1++;
                index2++;
            }
            return result;

        }
        string[] words1 = s1.Split(' ');
        string[] words2 = s2.Split(' ');
        string[] sameWords = words1.Intersect(words2).ToArray();
        result = string.Join(" ", sameWords);
        return result;
    }
    private static bool IsCJKCharacter(char c)
    {
        // Check if the character is within the CJK (Chinese, Japanese, Korean) Unicode ranges
        return (c >= 0x4E00 && c <= 0x9FFF) || // CJK Unified Ideographs
               (c >= 0x3400 && c <= 0x4DBF) || // CJK Unified Ideographs Extension A
               (c >= 0x20000 && c <= 0x2A6DF) || // CJK Unified Ideographs Extension B
               (c >= 0x2A700 && c <= 0x2B73F) || // CJK Unified Ideographs Extension C
               (c >= 0x2B740 && c <= 0x2B81F) || // CJK Unified Ideographs Extension D
               (c >= 0x2B820 && c <= 0x2CEAF) || // CJK Unified Ideographs Extension E
               (c >= 0xF900 && c <= 0xFAFF) ||   // CJK Compatibility Ideographs
               (c >= 0x2F800 && c <= 0x2FA1F);   // CJK Compatibility Ideographs Supplement
    }
}