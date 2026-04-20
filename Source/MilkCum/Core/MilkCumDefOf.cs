using RimWorld;
using Verse;

namespace MilkCum.Core;

/// <summary>本 mod 的 Def 统一由此类引用（EM = Equal Milking）。技能/文档中的 EMDefOf 即指此类。</summary>
[DefOf]
public static class MilkCumDefOf
{
    public static EffecterDef EM_Milk;
    public static ThingDef EM_Prolactin;
    public static ThingDef EM_Lucilactin;
    public static ThingDef EM_HumanMilk;
    public static ThingDef EM_HumanMilkPartial;
    public static ThingDef EM_MilkingPump;
    public static ThingDef EM_MilkingElectric;
    public static JobDef EM_InjectLactatingDrug;
    public static JobDef EM_ForcedBreastfeed;
    public static JobDef EM_ActiveSuckle;
    public static GeneDef EM_Lactation_Enhanced;
    public static GeneDef EM_Lactation_Poor;
    public static GeneDef EM_Permanent_Lactation;
    public static WorkGiverDef EM_MilkEntity;
    public static PawnTableDef Milk_PawnTable;
    public static PawnColumnDef Milk_MilkType;
    public static PawnColumnDef Milk_Lactating;
    public static PawnColumnDef Milk_Fullness;
    public static PawnColumnDef Milk_RemainingDays;
    public static MainButtonDef Milk_MainButton;

    // 成瘾系统新增定义
    public static ChemicalDef EM_Prolactin_Chemical;
    public static HediffDef EM_Prolactin_Tolerance;
    public static HediffDef EM_Prolactin_Addiction;
    public static NeedDef Chemical_EM_Prolactin_Chemical;
    public static ThoughtDef EM_Prolactin_Joy;
    public static HediffDef EM_Prolactin_High;
    public static ThoughtDef EM_Prolactin_HighThought;
    /// <summary>成瘾心情：ThoughtWorker_Hediff(hediff=EM_Prolactin_Addiction)，阶段 0=满足 +1、阶段 1=戒断 -12。</summary>
    public static ThoughtDef EM_ProlactinAddictionThought;
    public static ThoughtDef EM_HadSexWhileLactating;
    public static ThoughtDef EM_ForcedMilking;
    public static ThoughtDef EM_PartnerAteMyProduct;
    public static ThoughtDef EM_AllowedMilking;
    public static ThoughtDef EM_MilkPoolFull;
    public static ThoughtDef EM_LongTimeNotMilked;
    public static HediffDef EM_Mastitis;
    public static HediffDef EM_LactationalMilkStasis;
    public static HediffDef EM_BreastAbscess;
    public static ThoughtDef EM_Mastitis_Thought;
    public static HediffDef EM_BreastsEngorged;
    public static ThoughtDef EM_MilkOverflow;
    public static ThoughtDef EM_HighToleranceLowMilk;
    /// <summary>首次药物诱发泌乳成就类记忆。</summary>
    public static ThoughtDef EM_FirstLactationDrug;
    /// <summary>首次分娩泌乳成就类记忆。</summary>
    public static ThoughtDef EM_FirstLactationBirth;
    /// <summary>长期药物泌乳情境心情（药物诱发且持续约 15 天以上）。</summary>
    public static ThoughtDef EM_LongTermDrugLactation;
    /// <summary>3.1：被哺乳者获得「被某人哺乳」记忆，用于社交/关系。</summary>
    public static ThoughtDef EM_NursedBy;
    /// <summary>3.1：哺乳者获得「哺乳了某人」记忆，用于社交/关系。</summary>
    public static ThoughtDef EM_NursedSomeone;
    public static HediffDef EM_DrugLactationBurden;
    public static HediffDef EM_LactatingGain;
    public static HediffDef EM_AbsorptionDelay;

    // 管道系统（VE Framework 可选）：仅主 mod 可解析的 Def 类型；DesignatorDropdownGroupDef/PipeNetDef 在 PipeSystem 项目中用 GetNamed
    public static DesignationCategoryDef EM_PipeNetworks;
    public static ThingDef EM_MilkTap;
    public static ThingDef EM_HumanMilkTap;
    public static ThingDef EM_MilkPipe;
    public static ThingDef EM_UndergroundMilkPipe;
    public static ThingDef EM_MilkValve;
    public static ThingDef EM_MilkContainer;

    /// <summary>可穿戴阴茎挤奶装置（原 Milking Machine mod 迁入）。</summary>
    public static ThingDef EM_PenisMilkingApparel;
    /// <summary>可穿戴乳房挤奶装置。</summary>
    public static ThingDef EM_BreastMilkingApparel;
    public static HediffDef EM_Hediff_PenisMilkingApparel;
    public static HediffDef EM_Hediff_BreastMilkingApparel;
    /// <summary>RJW 性需求；用于穿戴式阴茎挤奶的刺激结算。</summary>
    public static NeedDef Sex;

    /// <summary>泌乳池进水倍率；基础 1，Hediff statOffsets 累加（Petification pet_cow 等第三方联动）。</summary>
    public static StatDef EM_Milk_Amount_Factor;

    /// <summary>可选「畜化调教」第二系统（与 Human Cattle mod 无关；勿与其同开）。</summary>
    public static HediffDef MC_CattleConditioning;
    public static HediffDef MC_Lacton_Tolerance;
    public static ThingDef MC_MilkLily;
    public static ThingDef MC_Lacton;
    public static ThingDef MC_CowBell;

    /// <summary>畜化手挤 Job（乳池结算 + MC 社交 Def）；需与 Defs/MC_HandMilking.xml 同步。</summary>
    public static JobDef MC_HandMilkHuman;
    public static InteractionDef MC_Interaction_HandMilked;
    public static HistoryEventDef MC_HandMilkedHistory;
    public static ThoughtDef MC_HandMilkedMemory;
    public static InteractionDef MC_Interaction_MachineMilked;
    public static HistoryEventDef MC_MachineMilkedHistory;
    public static ThoughtDef MC_MachineMilkedMemory;

    /// <summary>Ideology 子包：畜化仪式 / Meme；与 Mods/Ideology/Defs 中 defName 一致。</summary>
    public static HediffDef MC_CattleBlessing;
    public static PreceptDef MC_IdeoRole_CattleSpecialist;
    public static PreceptDef MC_ExHumanCattleExalted;
    public static ThoughtDef MC_ExHumanCattle_Expectation;
    public static ThoughtDef MC_IsLactator;
    public static ThoughtDef MC_Lactating_Unacceptable_Childbearer;
    public static ThoughtDef MC_Lactating_Unacceptable_NotChildbearer;

    /// <summary>Ideology：人奶进食历史事件与心情；与 Mods/Ideology/Defs/MC_CattleIdeology_Consumption.xml 同步。</summary>
    public static HistoryEventDef MC_HistoryConsumedHumanMilk;
    public static HistoryEventDef MC_HistoryConsumedHumanMilkStrict;
    public static ThoughtDef MC_ConsumedHumanMilk_Desired;
    public static ThoughtDef MC_NoConsumedHumanMilk_Desired;
    public static PreceptDef MC_HumanMilkConsumption_Desired;
    public static PreceptDef MC_HumanMilkConsumption_DesiredStrict;

    /// <summary>Ideology：人乳供乳方历史与心情；与 Mods/Ideology/Defs/MC_CattleIdeology_Provision.xml 同步。</summary>
    public static HistoryEventDef MC_HistoryProvidedHumanMilk;
    public static HistoryEventDef MC_HistoryProvidedHumanMilkStrict;
    public static ThoughtDef MC_ProvidedHumanMilkSocial_Respected;
    public static ThoughtDef MC_ProvidedHumanMilk_Hated;
    public static ThoughtDef MC_ProvidedHumanMilkSocial_Hated;

    /// <summary>未断奶哺乳不适；与 Mods/Ideology/Defs/MC_CattleIdeology_Consumption.xml 同步。</summary>
    public static ThoughtDef MC_UnweanedNursingDiscomfort;

    /// <summary>扩展哺乳历史；与 Mods/Ideology/Defs/MC_CattleIdeology_NursingHistory.xml 同步。</summary>
    public static HistoryEventDef MC_HistoryProvidedHumanMilk_Animal;
    public static HistoryEventDef MC_HistoryConsumedHumanMilk_NonHumanNursing;
    public static HistoryEventDef MC_HistoryNursingComfortHuman;

    /// <summary>成人哺乳社交议题；与 Mods/Ideology/Defs/MC_CattleIdeology_AdultNursingSocial.xml 同步。</summary>
    public static IssueDef MC_Issue_AdultNursingSocial;
    public static PreceptDef MC_AdultNursingSocial_Positive;
    public static PreceptDef MC_AdultNursingSocial_Negative;

    /// <summary>Ideology 需求条与哺乳安抚议题；与 Mods/Ideology/Defs/MC_CattleIdeology_Needs.xml 等同步。</summary>
    public static NeedDef MC_Need_HumanMilkProduct;
    public static NeedDef MC_Need_NursingComfort;
    public static IssueDef MC_Issue_NursingComfort;
    public static PreceptDef MC_NursingComfort_Desired;
    public static ThoughtDef MC_NoNursingComfort_Desired;
    public static ThoughtDef MC_ConsumedNursingComfort_Desired;
    public static ThoughtDef MC_ConsumedNursingComfortSocial_Desired;

    /// <summary>跨物种哺乳议题；与 Mods/Ideology/Defs/MC_CattleIdeology_NursingMilkSource.xml 同步。</summary>
    public static IssueDef MC_Issue_NursingMilkSource;
    public static PreceptDef MC_NursingMilkSource_HumansOnly;
    public static PreceptDef MC_NursingMilkSource_Any;
    public static ThoughtDef MC_NursedFromNonHuman_Disapproved;
    public static ThoughtDef MC_ProvidedHumanMilkToAnimal_Disapproved;
}
