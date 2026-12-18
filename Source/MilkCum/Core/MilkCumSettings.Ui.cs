using System.Collections.Generic;
using System.Linq;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;
using MilkCum.UI;
using MilkCum.Milk.Data;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Core;

internal partial class MilkCumSettings : ModSettings
{
    /// <summary>0=常规(默认) 1=按种族 2=哺乳 3=健康 4=联动。见 记忆库/要点.md。</summary>
    private int mainTabIndex = 0;
    private int subTabIndex = 0;
    private bool aciSettingsVisible;
    public static IEnumerable<ThingDef> pawnDefs;
    public static IEnumerable<ThingDef> productDefs;
    public static Dictionary<ThingDef, RaceMilkType> defaultMilkProducts;
    private static Widget_MilkableTable milkableTable;
    private static Widget_MilkTagsTable milkTagsTable;
    private static Widget_AdvancedSettings advancedSettings;
    private static Widget_BreastfeedSettings breastfeedSettings;
    private static Widget_GeneSetting geneSetting;
    private static Widget_CumpilationSettings cumpilationSettings;
    private static Widget_RaceOverrides raceOverridesWidget;

    /// <summary>关闭设置窗时提交跨帧输入 buffer（种族名单等）。</summary>
    internal void CommitUiBuffers()
    {
        string before = CaptureSettingsFingerprint();
        raceOverridesWidget?.CommitBuffers();
        advancedSettings?.CommitBuffers();
        breastfeedSettings?.CommitBuffers();
        Widget_AdvancedSettings.CommitFluidRecipeBlacklist();
        MarkCustomIfBuffersChanged(before);
    }

    internal void RefreshAciPreceptsIfVisible()
    {
        if (!aciSettingsVisible)
            return;
        aciSettingsVisible = false;
        MilkCum.ACI.Systems.Ideology.PreceptVisibilityManager.Refresh();
    }

    void RefreshAciPreceptsIfLeaving()
    {
        bool showingAci = mainTabIndex == 4 && subTabIndex == 2 && ModsConfig.BiotechActive;
        if (aciSettingsVisible && !showingAci)
            RefreshAciPreceptsIfVisible();
    }

    public void DoWindowContents(Rect inRect)
    {
        EnsureScribeDeepTypes();
        if (Event.current.type == EventType.Layout)
            return;

        // 从主菜单打开设置时 PostLoadInit 未执行，需惰性初始化以免 NRE
        pawnDefs ??= GetMilkablePawns();
        defaultMilkProducts ??= GetDefaultMilkProducts();
        humanlikeBreastfeed ??= new HumanlikeBreastfeed();
        animalBreastfeed ??= new AnimalBreastfeed();
        mechanoidBreastfeed ??= new MechanoidBreastfeed();
        advancedSettings ??= new Widget_AdvancedSettings();
        BeginSettingsEditCheck();

        float headerH = 22f;
        Rect titleRect = new(inRect.x, inRect.y, inRect.width, headerH);
        GUI.color = new Color(0.65f, 0.65f, 0.65f);
        Text.Font = GameFont.Tiny;
        Widgets.LabelFit(titleRect, "MilkCum.SettingsSubtitle".Translate());
        Text.Font = GameFont.Small;
        GUI.color = Color.white;

        Rect tabsRect = new(inRect.x, inRect.y + headerH + 2f, inRect.width, SettingsUi.TabHeight + 2f);
        int prevTab = mainTabIndex;
        SettingsUi.DrawIconTabs(tabsRect, BuildMainTabSpecs(), ref mainTabIndex);
        if (mainTabIndex != prevTab)
        {
            CommitUiBuffers();
            subTabIndex = 0;
        }
        float contentTop = tabsRect.yMax + 3f;
        List<string> chips = GetChipLabels();
        if (chips.Count > 0)
        {
            if (subTabIndex >= chips.Count)
                subTabIndex = 0;
            float chipH = SettingsUi.ChipsHeight(chips, inRect.width);
            Rect chipRect = new(inRect.x, contentTop, inRect.width, chipH);
            int prevSub = subTabIndex;
            SettingsUi.DrawChips(chipRect, chips, ref subTabIndex);
            if (subTabIndex != prevSub)
                CommitUiBuffers();
            contentTop = chipRect.yMax + 3f;
        }
        RefreshAciPreceptsIfLeaving();

        Rect body = new(inRect.x, contentTop, inRect.width, inRect.yMax - contentTop);
        Widgets.DrawMenuSection(body);
        Rect contentRect = body.ContractedBy(SettingsUi.PanePad);

        switch (mainTabIndex)
        {
            case 0: // 常规：RJW 式双栏整页滚动（预设/池 | 身份菜单）；自我挤奶/被喂食改在产奶表
                advancedSettings.DrawGeneralPage(contentRect);
                break;
            case 1: // 按种族
                switch (subTabIndex)
                {
                    case 0:
                        milkableTable ??= new Widget_MilkableTable(namesToProducts);
                        milkableTable.Draw(contentRect);
                        break;
                    case 1:
                        milkTagsTable ??= new Widget_MilkTagsTable(namesToProducts, productsToTags);
                        milkTagsTable.Draw(contentRect);
                        break;
                    case 2:
                        raceOverridesWidget ??= new Widget_RaceOverrides();
                        raceOverridesWidget.Draw(contentRect);
                        break;
                }
                break;
            case 2: // 哺乳
                breastfeedSettings ??= new Widget_BreastfeedSettings(humanlikeBreastfeed, animalBreastfeed, mechanoidBreastfeed);
                if (subTabIndex == 0)
                    breastfeedSettings.DrawOverview(contentRect);
                else
                    breastfeedSettings.DrawTab(contentRect, subTabIndex - 1);
                break;
            case 3: // 健康：双栏整页滚动
                advancedSettings.DrawHealthPage(contentRect);
                break;
            case 4: // 联动：桥接 | 体液 | 血统/ACI
                if (subTabIndex == 1)
                {
                    cumpilationSettings ??= new Widget_CumpilationSettings();
                    cumpilationSettings.Draw(contentRect);
                    break;
                }
                if (subTabIndex == 2 && ModsConfig.BiotechActive)
                {
                    aciSettingsVisible = true;
                    MilkCum.ACI.Core.Mod.ACIMod.Settings.DoWindowContents(contentRect);
                    break;
                }
                genes ??= new List<Gene_MilkTypeData>();
                geneSetting ??= new Widget_GeneSetting(genes);
                advancedSettings.DrawModsPage(contentRect, geneSetting);
                break;
        }
        EndSettingsEditCheck();
    }

    private static List<SettingsTabSpec> BuildMainTabSpecs()
    {
        // OptionsInterface 在 1.7 可能缺失 → BadTex 红叉；多路径回退
        SettingsTabIcons.General ??= SettingsUi.Icon("UI/Icons/Options/OptionsGeneral", "UI/Icons/Options/OptionsGameplay");
        SettingsTabIcons.Races ??= SettingsUi.Icon("UI/Icons/Options/OptionsGameplay", "UI/Icons/Options/OptionsGeneral");
        SettingsTabIcons.Breastfeed ??= SettingsUi.Icon(
            "UI/Icons/Options/OptionsAccessibility",
            "UI/Icons/Options/OptionsGraphics",
            "UI/Icons/Options/OptionsAudio",
            "UI/Icons/Medical/HealthTab");
        SettingsTabIcons.Health ??= SettingsUi.Icon("UI/Icons/Medical/HealthTab", "UI/Icons/Options/OptionsGameplay");
        SettingsTabIcons.Mods ??= SettingsUi.Icon("UI/Icons/Options/OptionsDev", "UI/Icons/Options/OptionsGeneral");
        return new List<SettingsTabSpec>
        {
            new("MilkCum.Tab.General".Translate(), SettingsTabIcons.General),
            new("MilkCum.Tab.Races".Translate(), SettingsTabIcons.Races),
            new("MilkCum.Tab.Breastfeed".Translate(), SettingsTabIcons.Breastfeed),
            new("MilkCum.Tab.HealthAndRisk".Translate(), SettingsTabIcons.Health),
            new("MilkCum.Tab.IntegrationAndAdvanced".Translate(), SettingsTabIcons.Mods)
        };
    }

    private List<string> GetChipLabels() => mainTabIndex switch
    {
        1 => new List<string>
        {
            "MilkCum.SubTab.Milk".Translate(),
            "MilkCum.SubTab.MilkTags".Translate(),
            "MilkCum.SubTab.RaceOverrides".Translate()
        },
        2 => new List<string>
        {
            "MilkCum.SubTab.BreastfeedOverview".Translate(),
            Lang.Colonist.CapitalizeFirst(),
            Lang.Animal.CapitalizeFirst(),
            Lang.Mechanoid.CapitalizeFirst()
        },
        4 => BiotechAciChips(),

        _ => new List<string>()
    };
    private static List<string> BiotechAciChips()
    {
        var chips = new List<string>
        {
            "MilkCum.SubTab.Bridges".Translate(),
            "MilkCum.SubTab.Fluids".Translate()
        };
        if (ModsConfig.BiotechActive)
            chips.Add("MilkCum.SubTab.Aci".Translate());
        return chips;
    }

    private static IEnumerable<ThingDef> GetMilkablePawns()
    {
        IEnumerable<ThingDef> allDefs = DefDatabase<ThingDef>.AllDefs.Where(x => x.race != null && !x.IsCorpse)
            .OrderByDescending(def => def.race.Humanlike)
            .ThenByDescending(def => def.race.Animal)
            .ThenByDescending(def => def.race.IsMechanoid)
            .ThenBy(def => def.race.Insect)
            .ThenByDescending(def => def.modContentPack?.IsOfficialMod == true)
            .ThenBy(def => def.modContentPack?.Name ?? "")
            .ThenBy(def => def.defName);
        return allDefs;
    }
    private static IEnumerable<ThingDef> GetProductDefs()
    {
        return namesToProducts.Values.Where(product => product?.milkTypeDefName != null && DefDatabase<ThingDef>.GetNamedSilentFail(product.milkTypeDefName) != null)
                                    .Select(product => DefDatabase<ThingDef>.GetNamedSilentFail(product.milkTypeDefName)).Distinct();
    }
    private Dictionary<ThingDef, RaceMilkType> GetDefaultMilkProducts()
    {
        Dictionary<ThingDef, RaceMilkType> milkProducts = new();
        foreach (ThingDef def in pawnDefs)
        {
            RaceMilkType milkProduct = new();
            CompProperties_Milkable compMilkable = def.GetCompProperties<CompProperties_Milkable>();
            if (compMilkable?.milkDef != null)
            {
                milkProduct.milkTypeDefName = compMilkable.milkDef.defName;
                milkProduct.milkAmount = compMilkable.milkAmount;
                milkProduct.isMilkable = true;
                milkProducts.Add(def, milkProduct);
            }
        }
        return milkProducts;
    }
}


/// <summary>贴图字段放在带 StaticConstructorOnStartup 的类型上，避免 MilkCumSettings 被警告必须在主线程加载资源。</summary>
[StaticConstructorOnStartup]
internal static class SettingsTabIcons
{
    static SettingsTabIcons() { }
    internal static Texture2D General;
    internal static Texture2D Races;
    internal static Texture2D Breastfeed;
    internal static Texture2D Health;
    internal static Texture2D Mods;
}
