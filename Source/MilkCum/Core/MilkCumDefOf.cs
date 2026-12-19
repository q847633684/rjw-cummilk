using RimWorld;
using Verse;
namespace MilkCum.Core;
[DefOf]
public static class MilkCumDefOf
{
    public static EffecterDef MilkCum_Milk;
    public static FleckDef MilkCum_MilkChestDrop;
    public static ThingDef MilkCum_Prolactin;
    public static ThingDef MilkCum_Lucilactin;
    public static ThingDef MilkCum_HumanMilk;
    public static ThingDef MilkCum_MilkingPump;
    public static ThingDef MilkCum_MilkingElectric;
    public static ThingDef MilkCum_AnimalMilkingStation;
    public static ThingDef MilkCum_PortableBreastPump;
    public static ThingDef MilkCum_NanoBodysuit;
    public static ThingDef MilkCum_LivingLatex;
    public static HediffDef MilkCum_LivingLatexState;
    public static HediffDef MilkCum_LivingLatexLineage_HumanMilk;
    public static HediffDef MilkCum_LivingLatexLineage_Cum;
    public static HediffDef MilkCum_LivingLatexLineage_GirlCum;
    public static RecipeDef MilkCum_SynthesizeLivingLatex_HumanMilk;
    public static RecipeDef MilkCum_SynthesizeLivingLatex_Cum;
    [MayRequire("rim.job.world")]
    public static RecipeDef MilkCum_SynthesizeLivingLatex_GirlCum;
    public static ThoughtDef MilkCum_LivingLatexStateThought;
    public static JobDef MilkCum_FieldRepairLivingLatex;
    public static ThingDef MilkCum_LivingLatexTube;
    public static ThingDef MilkCum_FluidFeedMachine;
    public static JobDef MilkCum_RefuelLivingLatexTube;
    public static JobDef MilkCum_EnterLivingLatexTube;
    public static JobDef MilkCum_CarryToLivingLatexTube;
    public static JobDef MilkCum_RefuelFluidFeedMachine;
    public static JobDef MilkCum_UseFluidFeedMachine;
    public static JobDef MilkCum_ForceFluidFeedMachine;
    public static HediffDef MilkCum_TubeStasis;
    public static HediffDef MilkCum_SlipperyLatexResidue;
    public static HediffDef MilkCum_LivingLatexRejection;
    public static ThoughtDef MilkCum_LivingLatexRejectionThought;
    public static HediffDef MilkCum_LatexAssimilationController;
    public static HediffDef MilkCum_LatexPart_Skin;
    public static HediffDef MilkCum_LatexPart_Arm;
    public static HediffDef MilkCum_LatexPart_Leg;
    public static HediffDef MilkCum_LatexPart_Eye;
    public static HediffDef MilkCum_LatexPart_Jaw;
    public static HediffDef MilkCum_LatexPart_Extremity;
    public static HediffDef MilkCum_LatexPart_Breasts;
    public static HediffDef MilkCum_LatexPart_Genitals;
    public static HediffDef MilkCum_LatexPart_Stomach;
    public static HediffDef MilkCum_LatexPart_Lung;
    public static HediffDef MilkCum_LatexPart_Kidney;
    public static HediffDef MilkCum_LatexPart_Liver;
    public static HediffDef MilkCum_LatexPart_Heart;
    public static HediffDef MilkCum_LatexPart_Spine;
    public static HediffDef MilkCum_LatexPart_MinorBone;
    public static HediffDef MilkCum_LatexPart_Brain;
    public static HediffDef MilkCum_LivingLatexEntity;
    public static HediffDef MilkCum_LatexResonanceWorkBuff;
    public static HediffDef MilkCum_RemoteLatexStandby;
    public static HediffDef MilkCum_LatexInfusion_HumanMilk;
    public static HediffDef MilkCum_LatexInfusion_Cum;
    public static HediffDef MilkCum_LatexInfusion_GirlCum;
    public static ThoughtDef MilkCum_LatexLayerRejection_Layer1;
    public static ThoughtDef MilkCum_LatexLayerRejection_Layer2;
    public static ThoughtDef MilkCum_LatexLayerRejection_Layer3;
    public static ThoughtDef MilkCum_LatexLayerRejection_Layer4;
    public static ThoughtDef MilkCum_LatexLayerRejection_Layer5;
    public static ThoughtDef MilkCum_LatexResonance_Mild;
    public static ThoughtDef MilkCum_LatexResonance_Strong;
    public static RecipeDef MilkCum_CleanseLatexAssimilation;
    public static ThingDef MilkCum_LatexBedSingle;
    public static ThingDef MilkCum_LatexBedDouble;
    public static ThingDef MilkCum_LatexRecreationPod;
    public static ThingDef MilkCum_LatexPool;
    public static ThingDef MilkCum_LatexHotTub;
    public static ThingDef MilkCum_LatexDisplayPod;
    public static JobDef MilkCum_EnterLatexRecPod;
    public static JobDef MilkCum_CarryToLatexRecPod;
    public static JobDef MilkCum_EnterLatexDisplayPod;
    public static JobDef MilkCum_CarryToLatexDisplayPod;
    public static JobDef MilkCum_RefuelLatexPool;
    public static JobDef MilkCum_SoakLatexPool;
    public static JobDef MilkCum_DipMoldLatexSuit;
    public static HediffDef MilkCum_LatexBedRested;
    public static HediffDef MilkCum_LatexBedMuggy;
    public static HediffDef MilkCum_LatexRecPodSoothe;
    public static HediffDef MilkCum_LatexRecPodResonance;
    public static HediffDef MilkCum_LatexGlossCoating;
    public static HediffDef MilkCum_LatexDisplayStasis;
    public static ThoughtDef MilkCum_LatexBedPreference;
    public static ThoughtDef MilkCum_LatexRecPodSootheThought;
    public static ThoughtDef MilkCum_LatexRecPodResonanceThought;
    public static ThoughtDef MilkCum_FluidFeedVoluntary;
    public static ThoughtDef MilkCum_FluidFeedForced;
    [MayRequire("rim.job.world")]
    public static ThingDef MilkCum_PortableCumPump;
    [MayRequire("rim.job.world")]
    public static ThingDef MilkCum_PortableVaginaPump;
    [MayRequire("rim.job.world")]
    public static HediffDef MilkCum_NeuralKeyring;
    [MayRequire("rim.job.world")]
    public static HediffDef MilkCum_NeuralKeyRejection;
    [MayRequire("rim.job.world")]
    public static HediffDef MilkCum_NeuralUnbindShock;
    [MayRequire("rim.job.world")]
    public static HediffDef MilkCum_LatexStripTrauma;
    public static ThingDef MilkCum_HumanMilkFilth;
    public static JobDef MilkCum_InjectLactatingDrug;
    public static JobDef MilkCum_ForcedBreastfeed;
    public static JobDef MilkCum_ActiveSuckle;
    public static JobDef MilkCum_ComfortLactatingPartner;
    public static JobDef MilkCum_PartnerEmptyAssist;
    public static JobDef MilkCum_BreastCare;
    public static JobDef MilkCum_StealMilk;
    public static JobDef MilkCum_TakeFromBedsideStation;
    public static JobDef MilkCum_EatFromBedsideStation;
    public static WorkGiverDef MilkCum_BreastCareWork;
    public static GeneDef MilkCum_Lactation_Enhanced;
    public static GeneDef MilkCum_Lactation_Poor;
    public static GeneDef MilkCum_Permanent_Lactation;
    public static GeneDef MilkCum_Mastitis_Resistant;
    public static GeneDef MilkCum_Mastitis_Prone;
    public static GeneDef MilkCum_Low_Prolactin_Tolerance;
    public static GeneDef MilkCum_Letdown_Keen;
    public static GeneDef MilkCum_Letdown_Dull;
    public static GeneDef MilkCum_BirthLactation_Nurturing;
    public static GeneDef MilkCum_BirthLactation_Depleted;
    public static HediffDef MilkCum_RitualLetdownBoost;
    public static HediffDef MilkCum_OxytocinLetdown;
    public static ThingDef MilkCum_OxytocinSpray;
    [MayRequireAnomaly]
    public static ThingDef MilkCum_AlienMilk;
    [MayRequireAnomaly]
    public static HediffDef MilkCum_WeirdMilkPressure;
    [MayRequireIdeology]
    public static ThoughtDef MilkCum_Ideo_MilkerDuty;
    [MayRequireIdeology]
    public static ThoughtDef MilkCum_Ideo_WetNurseDuty;
    [MayRequireIdeology]
    public static ThoughtDef MilkCum_Ideo_MilkDietRequired;
    [MayRequireIdeology]
    public static ThoughtDef MilkCum_Ideo_MilkDietForbidden;
    public static ThingDef MilkCum_MastitisSalve;
    public static RecipeDef MilkCum_TreatMastitis;
    public static RecipeDef MilkCum_PasteurizeHumanMilk;
    public static ThingDef MilkCum_FrozenBreastMilk;
    public static RecipeDef MilkCum_PackFrozenBreastMilk;
    public static RecipeDef MilkCum_ThawFrozenBreastMilk;
    [MayRequire("rim.job.world")]
    public static RecipeDef MilkCum_ImplantHolokeyInBrain;
    [MayRequire("rim.job.world")]
    public static RecipeDef MilkCum_ReviveNeuralRejection;
    [MayRequire("rim.job.world")]
    public static RecipeDef MilkCum_ForceRemoveLockedApparel;
    [MayRequire("rim.job.world")]
    public static JobDef MilkCum_CoopNeuralUnbind;
    [MayRequire("rim.job.world")]
    public static JobDef MilkCum_WaitCoopUnbind;
    public static ResearchProjectDef MilkCum_Research_BasicMilking;
    public static ResearchProjectDef MilkCum_Research_MilkPipelines;
    public static ResearchProjectDef MilkCum_Research_NanoBodysuit;
    public static WorkGiverDef MilkCum_MilkEntity;
    public static PawnTableDef Milk_PawnTable;
    public static PawnColumnDef Milk_MilkType;
    public static PawnColumnDef Milk_Lactating;
    public static PawnColumnDef Milk_Fullness;
    public static PawnColumnDef Milk_RemainingDays;
    public static PawnColumnDef Milk_EquivalentDose;
    public static PawnColumnDef Milk_CanBeFed;
    public static MainButtonDef Milk_MainButton;
    
    // 成瘾系统新增定义
    public static ChemicalDef MilkCum_Prolactin_Chemical;
    public static HediffDef MilkCum_Prolactin_Tolerance;
    public static HediffDef MilkCum_Prolactin_Addiction;
    public static NeedDef Chemical_MilkCum_Prolactin_Chemical;
    public static ThoughtDef MilkCum_Prolactin_Joy;
    public static HediffDef MilkCum_Prolactin_High;
    public static HediffDef MilkCum_PlugEngorged;
    public static HediffDef MilkCum_NanoSuitWrapped;
    public static HediffDef MilkCum_NanoHoodMouth;
    public static HediffDef MilkCum_NanoHoodEars;
    public static ThoughtDef MilkCum_Prolactin_HighThought;
    public static ThoughtDef MilkCum_HadSexWhileLactating;
    public static ThoughtDef MilkCum_ForcedMilking;
    public static ThoughtDef MilkCum_PartnerAteMyProduct;
    public static ThoughtDef MilkCum_StrangerAteMyProduct;
    public static ThoughtDef MilkCum_AteStrangersMilk;
    public static ThoughtDef MilkCum_AllowedMilking;
    public static ThoughtDef MilkCum_AddictionState;
    public static ThoughtDef MilkCum_MilkPoolFull;
    public static ThoughtDef MilkCum_LongTimeNotMilked;
    public static HediffDef MilkCum_Mastitis;
    public static ThoughtDef MilkCum_Mastitis_Thought;
    public static HediffDef MilkCum_BreastsEngorged;
    public static HediffDef MilkCum_BodyFluidFacade;
    public static ThingDef MilkCum_NursingPad;
    public static ThingDef MilkCum_AbsorbentUnderwear;
    public static ThingDef MilkCum_NippleRing;
    public static ThingDef MilkCum_NippleBarbell;
    public static ThingDef MilkCum_NippleClamp;
    public static ThingDef MilkCum_NipplePastie;
    public static ThingDef MilkCum_NippleVibrator;
    public static ThingDef MilkCum_LactationStimBra;
    public static ThingDef MilkCum_DonorInseminationSyringe;
    /// <summary>健康页左乳状态（非 SexPart）。</summary>
    public static HediffDef MilkCum_BreastSideLeft;
    /// <summary>健康页右乳状态（非 SexPart）。</summary>
    public static HediffDef MilkCum_BreastSideRight;
    public static ThoughtDef MilkCum_MilkOverflow;
    public static ThoughtDef MilkCum_HighToleranceLowMilk;
    public static ThoughtDef MilkCum_TreatedAsMilkLivestock;
    public static ThoughtDef MilkCum_ExclusiveNursingBond;
    public static ThoughtDef MilkCum_PoorMilkIngested;
    public static ThoughtDef MilkCum_GoodMilkIngested;
    /// <summary>首次药物诱发泌乳成就类记忆。</summary>
    public static ThoughtDef MilkCum_FirstLactationDrug;
    /// <summary>首次分娩泌乳成就类记忆。</summary>
    public static ThoughtDef MilkCum_FirstLactationBirth;
    /// <summary>长期药物泌乳情境心情（药物诱发且持续约 15 天以上）。</summary>
    public static ThoughtDef MilkCum_LongTermDrugLactation;
    /// <summary>3.1：被哺乳者获得「被某人哺乳」记忆，用于社交/关系。</summary>
    public static ThoughtDef MilkCum_NursedBy;
    /// <summary>3.1：哺乳者获得「哺乳了某人」记忆，用于社交/关系。</summary>
    public static ThoughtDef MilkCum_NursedSomeone;
    public static HediffDef MilkCum_DrugLactationBurden;
    public static HediffDef MilkCum_LactatingGain;
    public static HediffDef MilkCum_AbsorptionDelay;
    /// <summary>初乳免疫：婴儿/幼童饮用或亲喂初乳后约 3 日，ImmunityGainSpeed ×1.1。</summary>
    public static HediffDef MilkCum_ColostrumImmunity;
    public static ThoughtDef MilkCum_CozyNursingAmbience;
    public static ThoughtDef MilkCum_IndustrialMilkingShame;
    public static ThoughtDef MilkCum_PartnerComfortedNursing;
    public static ThoughtDef MilkCum_PartnerEmptyAssistBond;
    public static ThoughtDef MilkCum_DairyWetNurseGuilt;
    public static ThoughtDef MilkCum_ColonyBabyFedByDairy;
    public static ThoughtDef MilkCum_EmergencyWetNurse;
    public static ThoughtDef MilkCum_MomTeaChat;
    public static ThoughtDef MilkCum_BreastCareRelief;
    public static ThoughtDef MilkCum_BreastCarePartner;
    public static ThoughtDef MilkCum_NursingAttachment;
    public static ThoughtDef MilkCum_RecoveringFromLactationDistress;
    public static ThoughtDef MilkCum_MilkFlavorFamiliar;
    public static ThoughtDef MilkCum_MilkFlavorUnfamiliar;
    public static ThoughtDef MilkCum_MilkTheftThrill;
    public static ThoughtDef MilkCum_UncontrolledVentShame;
    public static ThoughtDef MilkCum_KinshipMilkAwkward;
    public static ThoughtDef MilkCum_WetNurseBond;
    public static ThoughtDef MilkCum_MilkSiblingBond;
    public static ThoughtDef MilkCum_PhytokinDairyRefresh;
    public static ThoughtDef MilkCum_AlienDairyEerie;
    public static ThoughtDef MilkCum_FungoidFlavorSipped;
    public static ThoughtDef MilkCum_KeyholderExclusiveRelief;
    public static ThoughtDef MilkCum_LockedEngorgedRestless;
    public static ThoughtDef MilkCum_LockedBraVentMuffled;
    public static ThoughtDef MilkCum_LockedLeakPublicShame;
    public static MentalStateDef MilkCum_LactationDistress;
    public static MentalStateDef MilkCum_UncontrolledVent;
    public static MentalStateDef MilkCum_RefuseMilking;

    // 管道系统（VE Framework 可选）；未装 VEF 时 Def 不加载，须 MayRequire 避免启动红字
    [MayRequire("oskarpotocki.vanillafactionsexpanded.core")]
    public static DesignationCategoryDef MilkCum_PipeNetworks;
    [MayRequire("oskarpotocki.vanillafactionsexpanded.core")]
    public static ThingDef MilkCum_MilkTap;
    [MayRequire("oskarpotocki.vanillafactionsexpanded.core")]
    public static ThingDef MilkCum_MilkPipe;
    [MayRequire("oskarpotocki.vanillafactionsexpanded.core")]
    public static ThingDef MilkCum_UndergroundMilkPipe;
    [MayRequire("oskarpotocki.vanillafactionsexpanded.core")]
    public static ThingDef MilkCum_MilkValve;
    [MayRequire("oskarpotocki.vanillafactionsexpanded.core")]
    public static ThingDef MilkCum_MilkContainer;
}
