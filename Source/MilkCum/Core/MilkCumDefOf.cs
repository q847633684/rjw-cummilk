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
    public static ThingDef MilkCum_NanoSuit;
    public static ThingDef MilkCum_LivingLatex;
    public static HediffDef MilkCum_LivingLatexState;
    public static HediffDef MilkCum_LivingLatexLineage_HumanMilk;
    public static HediffDef MilkCum_LivingLatexLineage_Cum;
    public static HediffDef MilkCum_LivingLatexLineage_GirlCum;
    public static RecipeDef MilkCum_SynthesizeLivingLatex_HumanMilk;
    public static RecipeDef MilkCum_SynthesizeLivingLatex_Cum;
    [MayRequire("rim.job.world")]
    public static RecipeDef MilkCum_SynthesizeLivingLatex_GirlCum;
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
    public static HediffDef MilkCum_LatexInfusion_HumanMilk;
    public static HediffDef MilkCum_LatexInfusion_Cum;
    public static HediffDef MilkCum_LatexInfusion_GirlCum;
    /// <summary>Batch 4A：累计吸收 10 mL 精液/潮吹液触发的 12h/+15% 活性催化剂 Buff。</summary>
    public static HediffDef MilkCum_FluidCatalystBuff;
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
    public static HediffDef MilkCum_Hediff_LatexVacuumBed;
    public static HediffDef MilkCum_LatexStageResonance;
    public static HediffDef MilkCum_LatexMutualAfterglow;
    public static HediffDef MilkCum_LatexRecPodSoothe;
    public static HediffDef MilkCum_LatexRecPodResonance;
    public static HediffDef MilkCum_LatexGlossCoating;
    public static HediffDef MilkCum_LatexDisplayStasis;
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
    public static JobDef MilkCum_SemiAssimAttachSterileBag;
    public static JobDef MilkCum_BreastCare;
    public static JobDef MilkCum_StealMilk;
    public static JobDef MilkCum_TakeFromBedsideStation;
    public static JobDef MilkCum_EatFromBedsideStation;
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
    public static RecipeDef MilkCum_PasteurizeHumanMilk;
    public static ThingDef MilkCum_FrozenBreastMilk;
    public static RecipeDef MilkCum_PackFrozenBreastMilk;
    [MayRequire("rim.job.world")]
    public static JobDef MilkCum_CoopNeuralUnbind;
    [MayRequire("rim.job.world")]
    public static JobDef MilkCum_WaitCoopUnbind;
    [MayRequire("rim.job.world")]
    public static JobDef MilkCum_InstallHololock;
    public static JobDef MilkCum_KeyholderAdjustGear;
    public static WorkGiverDef MilkCum_MilkEntity;
    public static PawnColumnDef Milk_Fullness;
    public static PawnColumnDef Milk_ProducerRestrictions;
    // 成瘾系统新增定义
    public static HediffDef MilkCum_Prolactin_Tolerance;
    public static ThoughtDef MilkCum_Prolactin_Joy;
    public static HediffDef MilkCum_Prolactin_High;
    public static HediffDef MilkCum_PlugEngorged;
    public static HediffDef MilkCum_FluidWomb;
    public static HediffDef MilkCum_MilkBladder;
    public static HediffDef MilkCum_MilkStuffed;
    public static ThingDef MilkCum_Catheter;
    public static ThingDef MilkCum_SterileBag;
    public static HediffDef MilkCum_NanoSuitWrapped;
    public static ApparelLayerDef MilkCum_UrethralInsertable;
    public static MilkCum.Milk.Defs.LatexAssimilationCostDef MilkCum_DefaultLatexAssimilationCosts;
    public static HediffDef MilkCum_NanoHoodMouth;
    public static HediffDef MilkCum_NanoHoodEars;
    public static ThoughtDef MilkCum_HadSexWhileLactating;
    public static ThoughtDef MilkCum_ForcedMilking;
    public static ThoughtDef MilkCum_PartnerAteMyProduct;
    public static ThoughtDef MilkCum_StrangerAteMyProduct;
    public static ThoughtDef MilkCum_AteStrangersMilk;
    public static ThoughtDef MilkCum_StrangerAteMyFluid;
    public static ThoughtDef MilkCum_AteStrangersFluid;
    public static ThoughtDef MilkCum_ArmorEngorgeDiscomfort;
    public static ThoughtDef MilkCum_MessyOverflowJoy;
    public static ThoughtDef MilkCum_BreederFluidComfort;
    public static ThoughtDef MilkCum_WetClothesShame;
    public static ThoughtDef MilkCum_WetClothesExhibition;
    public static ThoughtDef MilkCum_PartnerJealousSuckle;
    public static ThoughtDef MilkCum_WarmMilkDrink;
    public static ThoughtDef MilkCum_BondageFullExtract;
    public static ThoughtDef MilkCum_RoyalFineDairy;
    public static ThoughtDef MilkCum_AllowedMilking;
    public static HediffDef MilkCum_Mastitis;
    public static HediffDef MilkCum_BreastsEngorged;
    public static HediffDef MilkCum_BodyFluidFacade;
    public static ThingDef MilkCum_NursingPad;
    public static ThingDef MilkCum_AbsorbentUnderwear;
    public static ThingDef MilkCum_DonorInseminationSyringe;
    public static ThingDef MilkCum_FrozenSemenStraw;
    public static ThingDef MilkCum_SemenInjectionSyringe;
    public static RecipeDef MilkCum_MakeFrozenSemenStraw;
    public static RecipeDef MilkCum_MakeSemenInjectionSyringe_Fresh;
    public static RecipeDef MilkCum_MakeSemenInjectionSyringe_Frozen;
    public static RecipeDef MilkCum_MakeDonorSyringe;
    public static RecipeDef MilkCum_MakeDonorSyringeFromStraw;
    public static RecipeDef MilkCum_BottleHumanMilkToVanillaMilk;
    public static ThingDef MilkCum_CryoSemenBank;
    /// <summary>健康页左乳状态（非 SexPart）。</summary>
    public static HediffDef MilkCum_BreastSideLeft;
    /// <summary>健康页右乳状态（非 SexPart）。</summary>
    public static HediffDef MilkCum_BreastSideRight;
    /// <summary>03 真实左右乳与左右乳头叶节点（直挂 RJW Chest 下，复用 ChestBPG）。</summary>
    [MayRequire("rim.job.world")]
    public static BodyPartDef MilkCum_LeftBreast;
    [MayRequire("rim.job.world")]
    public static BodyPartDef MilkCum_RightBreast;
    [MayRequire("rim.job.world")]
    public static BodyPartDef MilkCum_LeftNipple;
    [MayRequire("rim.job.world")]
    public static BodyPartDef MilkCum_RightNipple;
    /// <summary>04 通用真实腔室叶节点（仅人形 Human：Pelvis → Bladder，Anus → Rectum）。</summary>
    [MayRequire("rim.job.world")]
    public static BodyPartDef MilkCum_Bladder;
    [MayRequire("rim.job.world")]
    public static BodyPartDef MilkCum_Rectum;
    /// <summary>健康页四分私处状态（非 SexPart）：睾丸 / 阴茎状态 / 外阴 / 阴道。</summary>
    public static HediffDef MilkCum_GenitalTestes;
    public static HediffDef MilkCum_GenitalPenisState;
    public static HediffDef MilkCum_GenitalVulva;
    public static HediffDef MilkCum_GenitalVagina;
    public static ThoughtDef MilkCum_MilkOverflow;
    public static ThoughtDef MilkCum_TreatedAsMilkLivestock;
    public static ThoughtDef MilkCum_ExclusiveNursingBond;
    public static ThoughtDef MilkCum_PoorMilkIngested;
    public static ThoughtDef MilkCum_GoodMilkIngested;
    /// <summary>首次药物诱发泌乳成就类记忆。</summary>
    public static ThoughtDef MilkCum_FirstLactationDrug;
    /// <summary>首次分娩泌乳成就类记忆。</summary>
    public static ThoughtDef MilkCum_FirstLactationBirth;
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
    public static ThoughtDef MilkCum_MilkFlavorFamiliar;
    public static ThoughtDef MilkCum_MilkFlavorUnfamiliar;
    public static ThoughtDef MilkCum_GirlCumScentComfort;
    public static ThoughtDef MilkCum_GirlCumScentAwkward;
    public static ThoughtDef MilkCum_GirlCumScentComfortMild;
    public static HediffDef Cumpilation_ActiveMammaries;
    public static HediffDef Cumpilation_ActiveCowpersGland;
    public static HediffDef MilkCum_Lubricated;
    public static ThoughtDef MilkCum_MilkTheftThrill;
    public static ThoughtDef MilkCum_UncontrolledVentShame;
        public static ThoughtDef MilkCum_FluidFullnessDiscomfort;
        public static ThoughtDef MilkCum_FluidUrineShame;
        public static ThoughtDef MilkCum_EnjoysFluidFullness;
        public static ThoughtDef MilkCum_MasochistFluidExcitement;
        public static ThoughtDef MilkCum_FluidInfusionIrritation;
        public static ThoughtDef MilkCum_CatheterHygieneDiscomfort;
        public static ThoughtDef MilkCum_CatheterLinkCompanionship;
        public static ThoughtDef MilkCum_CatheterLinkMissPartner;
    public static HediffDef MilkCum_CatheterLinkQualityBuff;
    public static ThoughtDef MilkCum_KinshipMilkAwkward;
    public static ThoughtDef MilkCum_PhytokinDairyRefresh;
    public static ThoughtDef MilkCum_AlienDairyEerie;
    public static ThoughtDef MilkCum_FungoidFlavorSipped;
    public static ThoughtDef MilkCum_KeyholderExclusiveRelief;
    public static ThoughtDef MilkCum_LockedEngorgedRestless;
    public static ThoughtDef MilkCum_LockedBraVentMuffled;
    public static ThoughtDef MilkCum_LockedLeakPublicShame;
    public static ThoughtDef MilkCum_SiblingUnspokenBond;
    public static ThoughtDef MilkCum_SiblingPublicAwkward;
    public static ThoughtDef MilkCum_SiblingFamiliarTaste;
    public static ThoughtDef MilkCum_SiblingSharedVintage;
    public static ThoughtDef MilkCum_SiblingEntrusted;
    /// <summary>双池玩法 1：后奶高脂满足记忆。</summary>
    public static ThoughtDef MilkCum_HindmilkSatisfied;
    /// <summary>双池玩法 5：母性应激喷乳记忆。</summary>
    public static ThoughtDef MilkCum_MaternalEmergencyLetdown;
    public static ThoughtDef MilkCum_SiblingReunion;
    public static ThoughtDef MilkCum_SiblingCrisisCare;
    public static ThoughtDef MilkCum_SiblingIntimateAfterglow;
    public static ThoughtDef MilkCum_SiblingMilestoneYear;
    public static ThoughtDef MilkCum_SiblingMilestoneKey;
    public static ThoughtDef MilkCum_SiblingPairedLatex;
    public static ThoughtDef MilkCum_SiblingEmotionShare;
    public static ThoughtDef MilkCum_SiblingEmotionBuffer;
    public static ThoughtDef MilkCum_SiblingForcedNecessity;
    public static HediffDef MilkCum_SiblingCoSleepEase;
    public static HediffDef MilkCum_SiblingAfterglowBed;
    public static HediffDef MilkCum_SiblingBattleBuddy;
    public static HediffDef MilkCum_SiblingRushRescue;
    public static HediffDef MilkCum_TwinContractMark;
    public static HediffDef MilkCum_TwinBondEmpathy;
    public static HediffDef MilkCum_TwinNearDeathAnguish;
    public static ThoughtDef MilkCum_SiblingSelfAcceptance;
    public static ThoughtDef MilkCum_SiblingPartnerMutual;
    public static ThoughtDef MilkCum_SiblingColonyWhisper;
    public static ThoughtDef MilkCum_SiblingMemorialGrief;
    public static ThoughtDef MilkCum_SiblingMealFavor;
    public static ThoughtDef MilkCum_SiblingMealTogether;
    public static ThoughtDef MilkCum_SiblingArtBond;
    public static ThoughtDef MilkCum_SiblingPartnerLeaving;
    public static ThoughtDef MilkCum_SiblingSharedFacilityIrritant;
    public static HediffDef MilkCum_SiblingSeparationRestless;
    public static HediffDef MilkCum_SiblingTraitEcho;
    public static HediffDef MilkCum_SiblingIdeoBedroom;
    public static HediffDef MilkCum_SiblingCoWorkMirror;
    public static HediffDef MilkCum_SiblingRescueDrive;
    public static ThoughtDef MilkCum_SiblingNightTalk;
    public static ThoughtDef MilkCum_SiblingGuardJealousy;
    public static HediffDef MilkCum_YinYang_Equilibrium;
    public static HediffDef MilkCum_YinYang_YangOverload;
    public static HediffDef MilkCum_YinYang_YinStasis;
    public static HediffDef MilkCum_YinYang_ResonanceOverload;
    public static HediffDef MilkCum_BioTaiji_Tier;
    public static ThoughtDef MilkCum_SiblingPartnerFluidComfort;
    public static ThoughtDef MilkCum_SiblingOutsiderFluidAversion;
    public static JobDef MilkCum_AskKeyholderUnlockPump;
    public static ThoughtDef MilkCum_AskUnlockRejected;
    public static ConceptDef MilkCum_Concept_FluidAccess;
    public static ConceptDef MilkCum_Concept_MutualLock;
    public static ConceptDef MilkCum_Concept_LatexAssimilation;
    public static ConceptDef MilkCum_Concept_BioTaiji;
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
