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
    /// <summary>停泌乳药（Equal Milking Antilactin）：降低/清除 Lactating。</summary>
    public static ThingDef EM_Antilactin;
    public static ThingDef EM_HumanMilk;
    public static ThingDef EM_HumanMilkPartial;
    public static ThingDef EM_MilkingPump;
    public static ThingDef EM_MilkingElectric;
    public static JobDef EM_InjectLactatingDrug;
    public static JobDef EM_ForcedBreastfeed;
    public static JobDef EM_ActiveSuckle;
    /// <summary>SeekBoobfeed 找乳源 Job（默认关；同 ActiveSuckle 结算）。</summary>
    public static JobDef MC_SeekBoobfeed;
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
    /// <summary>妹汁性交干/湿心情（ADR-012；由 ThoughtWorker 驱动，DefOf 登记）。</summary>
    public static ThoughtDef EM_NectarComfort;
    /// <summary>摄取 GirlCum 记录型心情（ADR-012；ReactionUtility 按 recordDef 查找，DefOf 登记）。</summary>
    public static ThoughtDef Cumpilation_ConsumedGirlCum;
    /// <summary>妹汁收集物（ADR-013）。</summary>
    public static ThingDef Cumpilation_GirlCum;
    public static ThoughtDef EM_MilkSore;
    public static ThoughtDef EM_MilkSore_Masochist;
    public static HediffDef EM_Mastitis;
    public static HediffDef EM_LactationalMilkStasis;
    public static HediffDef EM_BreastAbscess;
    public static ThoughtDef EM_Mastitis_Thought;
    public static HediffDef EM_BreastsEngorged;
    /// <summary>产后初乳短窗（P2-1）。</summary>
    public static HediffDef EM_Colostrum;
    /// <summary>哺乳时被旁观成人注视（羞耻）。</summary>
    public static ThoughtDef EM_NursingObserved;
    /// <summary>哺乳时被旁观；厚颜/无所畏惧类可走另一阶段或 nullify。</summary>
    public static ThoughtDef EM_NursingObserved_Shameless;
    /// <summary>挤奶者：帮允许的人挤奶。</summary>
    public static ThoughtDef EM_DidAllowedMilking;
    /// <summary>挤奶者：在未允许情况下挤奶。</summary>
    public static ThoughtDef EM_DidForcedMilking;
    /// <summary>挤奶时被旁观成人注视（羞耻）。</summary>
    public static ThoughtDef EM_MilkingObserved;
    /// <summary>挤奶时被旁观（厚颜等）。</summary>
    public static ThoughtDef EM_MilkingObserved_Shameless;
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
    /// <summary>性交吸奶：吸吮方短记忆（节流；见 MilkingMoodHelper.TryApplySexSucklingMood）。</summary>
    public static ThoughtDef EM_SexSuckledBy;
    /// <summary>性交吸奶：哺方短记忆（节流）。</summary>
    public static ThoughtDef EM_SexNursedSomeone;
    public static HediffDef EM_DrugLactationBurden;
    public static HediffDef EM_LactatingGain;
    public static HediffDef EM_AbsorptionDelay;

    // 管道系统（VEF 可选）：ThingDef/DesignationCategory 可 DefOf；PipeNetDef/DesignatorDropdownGroupDef 在 PipeSystem 内 GetNamedSilentFail（缺 Def Warning 早退）
    [MayRequire("oskarpotocki.vanillafactionsexpanded.core")]
    public static DesignationCategoryDef EM_PipeNetworks;
    [MayRequire("oskarpotocki.vanillafactionsexpanded.core")]
    public static ThingDef EM_MilkTap;
    [MayRequire("oskarpotocki.vanillafactionsexpanded.core")]
    public static ThingDef EM_HumanMilkTap;
    [MayRequire("oskarpotocki.vanillafactionsexpanded.core")]
    public static ThingDef EM_MilkPipe;
    [MayRequire("oskarpotocki.vanillafactionsexpanded.core")]
    public static ThingDef EM_UndergroundMilkPipe;
    [MayRequire("oskarpotocki.vanillafactionsexpanded.core")]
    public static ThingDef EM_MilkValve;
    [MayRequire("oskarpotocki.vanillafactionsexpanded.core")]
    public static ThingDef EM_MilkContainer;

    /// <summary>可穿戴阴茎挤奶装置（原 Milking Machine mod 迁入）。</summary>
    public static ThingDef EM_PenisMilkingApparel;
    /// <summary>可穿戴乳房挤奶装置。</summary>
    public static ThingDef EM_BreastMilkingApparel;
    public static HediffDef EM_Hediff_PenisMilkingApparel;
    public static HediffDef EM_Hediff_BreastMilkingApparel;
    /// <summary>RJW 性需求；用于穿戴式阴茎挤奶的刺激结算。</summary>
    [MayRequire("rim.job.world")]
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
    [MayRequireIdeology]
    public static HediffDef MC_CattleBlessing;
    [MayRequireIdeology]
    public static PreceptDef MC_IdeoRole_CattleSpecialist;
    [MayRequireIdeology]
    public static PreceptDef MC_ExHumanCattleExalted;
    [MayRequireIdeology]
    public static ThoughtDef MC_ExHumanCattle_Expectation;
    [MayRequireIdeology]
    public static ThoughtDef MC_IsLactator;
    [MayRequireIdeology]
    public static ThoughtDef MC_Lactating_Unacceptable_Childbearer;
    [MayRequireIdeology]
    public static ThoughtDef MC_Lactating_Unacceptable_NotChildbearer;

    /// <summary>Ideology：人奶进食历史事件与心情；与 Mods/Ideology/Defs/MC_CattleIdeology_Consumption.xml 同步。</summary>
    [MayRequireIdeology]
    public static HistoryEventDef MC_HistoryConsumedHumanMilk;
    [MayRequireIdeology]
    public static HistoryEventDef MC_HistoryConsumedHumanMilkStrict;
    [MayRequireIdeology]
    public static ThoughtDef MC_ConsumedHumanMilk_Desired;
    [MayRequireIdeology]
    public static ThoughtDef MC_NoConsumedHumanMilk_Desired;
    [MayRequireIdeology]
    public static PreceptDef MC_HumanMilkConsumption_Desired;
    [MayRequireIdeology]
    public static PreceptDef MC_HumanMilkConsumption_DesiredStrict;

    /// <summary>Ideology：人乳供乳方历史与心情；与 Mods/Ideology/Defs/MC_CattleIdeology_Provision.xml 同步。</summary>
    [MayRequireIdeology]
    public static HistoryEventDef MC_HistoryProvidedHumanMilk;
    [MayRequireIdeology]
    public static HistoryEventDef MC_HistoryProvidedHumanMilkStrict;
    [MayRequireIdeology]
    public static ThoughtDef MC_ProvidedHumanMilkSocial_Respected;
    [MayRequireIdeology]
    public static ThoughtDef MC_ProvidedHumanMilk_Hated;
    [MayRequireIdeology]
    public static ThoughtDef MC_ProvidedHumanMilkSocial_Hated;
    [MayRequireIdeology]
    public static PreceptDef MC_HumanMilkProvision_Respected;
    [MayRequireIdeology]
    public static PreceptDef MC_HumanMilkProvision_RespectedStrict;

    /// <summary>未断奶哺乳不适；与 Mods/Ideology/Defs/MC_CattleIdeology_Consumption.xml 同步。</summary>
    [MayRequireIdeology]
    public static ThoughtDef MC_UnweanedNursingDiscomfort;
    /// <summary>未断奶状态（吸奶后挂上，约 10 日 SeverityPerDay 消退；对齐 HC Unweaned）。常驻 Def。</summary>
    public static HediffDef Unweaned;

    /// <summary>扩展哺乳历史；与 Mods/Ideology/Defs/MC_CattleIdeology_NursingHistory.xml 同步。</summary>
    [MayRequireIdeology]
    public static HistoryEventDef MC_HistoryProvidedHumanMilk_Animal;
    [MayRequireIdeology]
    public static HistoryEventDef MC_HistoryConsumedHumanMilk_NonHumanNursing;
    [MayRequireIdeology]
    public static HistoryEventDef MC_HistoryNursingComfortHuman;

    /// <summary>成人哺乳社交议题；与 Mods/Ideology/Defs/MC_CattleIdeology_AdultNursingSocial.xml 同步。</summary>
    [MayRequireIdeology]
    public static IssueDef MC_Issue_AdultNursingSocial;
    [MayRequireIdeology]
    public static PreceptDef MC_AdultNursingSocial_Positive;
    [MayRequireIdeology]
    public static PreceptDef MC_AdultNursingSocial_Negative;

    /// <summary>人奶摄入 / 哺乳安抚 Need（常驻 Defs/CattleConditioning/MC_CattleNeeds.xml）。</summary>
    public static NeedDef MC_Need_HumanMilkProduct;
    public static NeedDef MC_Need_NursingComfort;
    /// <summary>Ideology 哺乳安抚议题；与 Mods/Ideology/Defs 同步。</summary>
    [MayRequireIdeology]
    public static IssueDef MC_Issue_NursingComfort;
    [MayRequireIdeology]
    public static PreceptDef MC_NursingComfort_Desired;
    [MayRequireIdeology]
    public static ThoughtDef MC_NoNursingComfort_Desired;
    [MayRequireIdeology]
    public static ThoughtDef MC_ConsumedNursingComfort_Desired;
    [MayRequireIdeology]
    public static ThoughtDef MC_ConsumedNursingComfortSocial_Desired;

    /// <summary>跨物种哺乳议题；与 Mods/Ideology/Defs/MC_CattleIdeology_NursingMilkSource.xml 同步。</summary>
    [MayRequireIdeology]
    public static IssueDef MC_Issue_NursingMilkSource;
    [MayRequireIdeology]
    public static PreceptDef MC_NursingMilkSource_HumansOnly;
    [MayRequireIdeology]
    public static PreceptDef MC_NursingMilkSource_Any;
    [MayRequireIdeology]
    public static ThoughtDef MC_NursedFromNonHuman_Disapproved;
    [MayRequireIdeology]
    public static ThoughtDef MC_ProvidedHumanMilkToAnimal_Disapproved;
}
