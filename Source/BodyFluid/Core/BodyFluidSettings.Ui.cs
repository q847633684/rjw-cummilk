using System.Collections.Generic;
using System.Linq;
using BodyFluid.UI;
using RimWorld;
using UnityEngine;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Core;

internal partial class BodyFluidSettings : ModSettings
{
    /// <summary>0=主乳池 1=种族与基因 2=多体液 3=乳胶与装备 4=同胞与血统 5=外部联动。</summary>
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
        BodyFluid.ACI.Systems.Ideology.PreceptVisibilityManager.Refresh();
    }

    void RefreshAciPreceptsIfLeaving()
    {
        bool showingAci = mainTabIndex == 4 && subTabIndex == 1 && ModsConfig.BiotechActive;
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
        Widgets.LabelFit(titleRect, "BodyFluid.SettingsSubtitle".Translate());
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
            case 0: // 主乳池：基础与乳池 | 健康与模型 | 哺乳总览/殖民者/动物/机械体
                switch (subTabIndex)
                {
                    case 0:
                        advancedSettings.DrawGeneralPage(contentRect);
                        break;
                    case 1:
                        advancedSettings.DrawHealthPage(contentRect);
                        break;
                    default:
                        breastfeedSettings ??= new Widget_BreastfeedSettings(humanlikeBreastfeed, animalBreastfeed, mechanoidBreastfeed);
                        if (subTabIndex == 2)
                            breastfeedSettings.DrawOverview(contentRect);
                        else
                            breastfeedSettings.DrawTab(contentRect, subTabIndex - 3);
                        break;
                }
                break;
            case 1: // 种族与基因：挤奶表 | 乳汁标签 | 种族覆盖 | 基因产奶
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
                    case 3:
                        genes ??= new List<Gene_MilkTypeData>();
                        geneSetting ??= new Widget_GeneSetting(genes);
                        advancedSettings.DrawGenesPage(contentRect, geneSetting);
                        break;
                }
                break;
            case 2: // 多体液：体液与配方 | 精液膨胀 (Cumpilation)
                if (subTabIndex == 1)
                {
                    cumpilationSettings ??= new Widget_CumpilationSettings();
                    cumpilationSettings.Draw(contentRect);
                }
                else
                {
                    advancedSettings.DrawFluidsPage(contentRect);
                }
                break;
            case 3: // 乳胶与装备
                advancedSettings.DrawLatexAndGearPage(contentRect);
                break;
            case 4: // 同胞与血统：羁绊与双修 | 血统/ACI (仅 Biotech)
                if (subTabIndex == 1 && ModsConfig.BiotechActive)
                {
                    aciSettingsVisible = true;
                    BodyFluid.ACI.Core.Mod.ACIMod.Settings.DoWindowContents(contentRect);
                }
                else
                {
                    advancedSettings.DrawBondPage(contentRect);
                }
                break;
            case 5: // 外部联动
                advancedSettings.DrawModsPage(contentRect);
                break;
        }
        EndSettingsEditCheck();
    }

    private static List<SettingsTabSpec> BuildMainTabSpecs()
    {
        // OptionsInterface 在 1.7 可能缺失 → BadTex 红叉；多路径回退
        SettingsTabIcons.Lactation ??= SettingsUi.Icon("UI/Icons/Options/OptionsGeneral", "UI/Icons/Options/OptionsGameplay");
        SettingsTabIcons.Races ??= SettingsUi.Icon("UI/Icons/Options/OptionsGameplay", "UI/Icons/Options/OptionsGeneral");
        SettingsTabIcons.Fluids ??= SettingsUi.Icon("UI/Icons/Medical/HealthTab", "UI/Icons/Options/OptionsGameplay");
        SettingsTabIcons.Latex ??= SettingsUi.Icon("UI/Icons/Options/OptionsGraphics", "UI/Icons/Options/OptionsGameplay");
        SettingsTabIcons.Bond ??= SettingsUi.Icon("UI/Icons/Options/OptionsAccessibility", "UI/Icons/Options/OptionsAudio", "UI/Icons/Medical/HealthTab");
        SettingsTabIcons.Integrations ??= SettingsUi.Icon("UI/Icons/Options/OptionsDev", "UI/Icons/Options/OptionsGeneral");
        return new List<SettingsTabSpec>
        {
            new("BodyFluid.Tab.Lactation".Translate(), SettingsTabIcons.Lactation),
            new("BodyFluid.Tab.RacesAndGenes".Translate(), SettingsTabIcons.Races),
            new("BodyFluid.Tab.Fluids".Translate(), SettingsTabIcons.Fluids),
            new("BodyFluid.Tab.LatexAndGear".Translate(), SettingsTabIcons.Latex),
            new("BodyFluid.Tab.BondAndBloodline".Translate(), SettingsTabIcons.Bond),
            new("BodyFluid.Tab.Integrations".Translate(), SettingsTabIcons.Integrations)
        };
    }

    private List<string> GetChipLabels() => mainTabIndex switch
    {
        0 => new List<string>
        {
            "BodyFluid.SubTab.BasicsAndPool".Translate(),
            "BodyFluid.SubTab.HealthAndModels".Translate(),
            "BodyFluid.SubTab.BreastfeedOverview".Translate(),
            Lang.Colonist.CapitalizeFirst(),
            Lang.Animal.CapitalizeFirst(),
            Lang.Mechanoid.CapitalizeFirst()
        },
        1 => new List<string>
        {
            "BodyFluid.SubTab.Milk".Translate(),
            "BodyFluid.SubTab.MilkTags".Translate(),
            "BodyFluid.SubTab.RaceOverrides".Translate(),
            "BodyFluid.SubTab.Genes".Translate()
        },
        2 => new List<string>
        {
            "BodyFluid.SubTab.FluidsAndRecipes".Translate(),
            "BodyFluid.SubTab.Cumpilation".Translate()
        },
        4 => BondAndAciChips(),
        _ => new List<string>()
    };
    private static List<string> BondAndAciChips()
    {
        var chips = new List<string>
        {
            "BodyFluid.SubTab.BondAndTaiji".Translate()
        };
        if (ModsConfig.BiotechActive)
            chips.Add("BodyFluid.SubTab.Aci".Translate());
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


/// <summary>贴图字段放在带 StaticConstructorOnStartup 的类型上，避免 BodyFluidSettings 被警告必须在主线程加载资源。</summary>
[StaticConstructorOnStartup]
internal static class SettingsTabIcons
{
    static SettingsTabIcons() { }
    internal static Texture2D Lactation;
    internal static Texture2D Races;
    internal static Texture2D Fluids;
    internal static Texture2D Latex;
    internal static Texture2D Bond;
    internal static Texture2D Integrations;
}
