using RimWorld;
using Verse;
namespace MilkCum.Core;
[DefOf]
public static class EMDefOf
{
    public static EffecterDef EM_Milk;
    public static ThingDef EM_Prolactin;
    public static ThingDef EM_Lucilactin;
    public static ThingDef EM_HumanMilk;
    public static ThingDef EM_MilkingPump;
    public static ThingDef EM_MilkingElectric;
    public static ThingDef EM_PortableBreastPump;
    [MayRequire("rim.job.world")]
    public static ThingDef EM_PortableCumPump;
    [MayRequire("rim.job.world")]
    public static ThingDef EM_PortableVaginaPump;
    [MayRequire("rim.job.world")]
    public static ThingDef EM_LockedPortableBreastPump;
    [MayRequire("rim.job.world")]
    public static ThingDef EM_LockedPortableCumPump;
    [MayRequire("rim.job.world")]
    public static ThingDef EM_LockedPortableVaginaPump;
    public static ThingDef EM_HumanMilkFilth;
    public static JobDef EM_InjectLactatingDrug;
    public static JobDef EM_ForcedBreastfeed;
    public static JobDef EM_ActiveSuckle;
    public static JobDef EM_ComfortLactatingPartner;
    public static JobDef EM_BreastCare;
    public static JobDef EM_StealMilk;
    public static JobDef EM_TakeFromBedsideStation;
    public static JobDef EM_EatFromBedsideStation;
    public static WorkGiverDef EM_BreastCareWork;
    public static GeneDef EM_Lactation_Enhanced;
    public static GeneDef EM_Lactation_Poor;
    public static GeneDef EM_Permanent_Lactation;
    public static GeneDef EM_Mastitis_Resistant;
    public static GeneDef EM_Mastitis_Prone;
    public static GeneDef EM_Low_Prolactin_Tolerance;
    public static GeneDef EM_Letdown_Keen;
    public static GeneDef EM_Letdown_Dull;
    public static GeneDef EM_BirthLactation_Nurturing;
    public static GeneDef EM_BirthLactation_Depleted;
    public static HediffDef EM_RitualLetdownBoost;
    [MayRequireAnomaly]
    public static ThingDef EM_AlienMilk;
    [MayRequireAnomaly]
    public static HediffDef EM_WeirdMilkPressure;
    [MayRequireIdeology]
    public static ThoughtDef EM_Ideo_MilkerDuty;
    [MayRequireIdeology]
    public static ThoughtDef EM_Ideo_WetNurseDuty;
    [MayRequireIdeology]
    public static ThoughtDef EM_Ideo_MilkDietRequired;
    [MayRequireIdeology]
    public static ThoughtDef EM_Ideo_MilkDietForbidden;
    public static ThingDef EM_MastitisSalve;
    public static RecipeDef EM_TreatMastitis;
    public static RecipeDef EM_PasteurizeHumanMilk;
    public static ThingDef EM_FrozenBreastMilk;
    public static RecipeDef EM_PackFrozenBreastMilk;
    public static RecipeDef EM_ThawFrozenBreastMilk;
    public static ResearchProjectDef EM_Research_BasicMilking;
    public static ResearchProjectDef EM_Research_MilkingStation;
    public static ResearchProjectDef EM_Research_MilkPipelines;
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
    public static ThoughtDef EM_Prolactin_Withdrawal;
    public static HediffDef EM_Prolactin_High;
    public static ThoughtDef EM_Prolactin_HighThought;
    public static ThoughtDef EM_HadSexWhileLactating;
    public static ThoughtDef EM_ForcedMilking;
    public static ThoughtDef EM_PartnerAteMyProduct;
    public static ThoughtDef EM_StrangerAteMyProduct;
    public static ThoughtDef EM_AteStrangersMilk;
    public static ThoughtDef EM_AllowedMilking;
    public static ThoughtDef EM_AddictionSatisfied;
    public static ThoughtDef EM_MilkPoolFull;
    public static ThoughtDef EM_LongTimeNotMilked;
    public static HediffDef EM_Mastitis;
    public static ThoughtDef EM_Mastitis_Thought;
    public static HediffDef EM_BreastsEngorged;
    public static ThoughtDef EM_MilkOverflow;
    public static ThoughtDef EM_HighToleranceLowMilk;
    public static ThoughtDef EM_TreatedAsMilkLivestock;
    public static ThoughtDef EM_ExclusiveNursingBond;
    public static ThoughtDef EM_PoorMilkIngested;
    public static ThoughtDef EM_GoodMilkIngested;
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
    /// <summary>初乳免疫：婴儿/幼童饮用或亲喂初乳后约 3 日，ImmunityGainSpeed ×1.1。</summary>
    public static HediffDef EM_ColostrumImmunity;
    public static ThoughtDef EM_CozyNursingAmbience;
    public static ThoughtDef EM_IndustrialMilkingShame;
    public static ThoughtDef EM_PartnerComfortedNursing;
    public static ThoughtDef EM_EmergencyWetNurse;
    public static ThoughtDef EM_MomTeaChat;
    public static ThoughtDef EM_BreastCareRelief;
    public static ThoughtDef EM_BreastCarePartner;
    public static ThoughtDef EM_NursingAttachment;
    public static ThoughtDef EM_RecoveringFromLactationDistress;
    public static ThoughtDef EM_MilkFlavorFamiliar;
    public static ThoughtDef EM_MilkFlavorUnfamiliar;
    public static ThoughtDef EM_MilkTheftThrill;
    public static ThoughtDef EM_UncontrolledVentShame;
    public static ThoughtDef EM_KinshipMilkAwkward;
    public static ThoughtDef EM_WetNurseBond;
    public static ThoughtDef EM_MilkSiblingBond;
    public static ThoughtDef EM_PhytokinDairyRefresh;
    public static ThoughtDef EM_AlienDairyEerie;
    public static ThoughtDef EM_KeyholderExclusiveRelief;
    public static ThoughtDef EM_LockedEngorgedRestless;
    public static ThoughtDef EM_LockedBraVentMuffled;
    public static ThoughtDef EM_LockedLeakPublicShame;
    public static MentalStateDef EM_LactationDistress;
    public static MentalStateDef EM_UncontrolledVent;
    public static MentalStateDef EM_RefuseMilking;

    // EM_Defaults 不参与 DefOf 绑定，避免 Def 未加载时启动崩溃；使用处通过 GetNamedSilentFail 获取

    // 管道系统（VE Framework 可选）；未装 VEF 时 Def 不加载，须 MayRequire 避免启动红字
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
}