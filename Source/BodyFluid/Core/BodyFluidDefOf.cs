using RimWorld;
using Verse;
namespace BodyFluid.Core;
[DefOf]
public static class BodyFluidDefOf
{
    public static EffecterDef BodyFluid_Milk;
    public static FleckDef BodyFluid_MilkChestDrop;
    public static ThingDef BodyFluid_Prolactin;
    public static ThingDef BodyFluid_Lucilactin;
    public static ThingDef BodyFluid_HumanMilk;
    public static ThingDef BodyFluid_MilkingPump;
    public static ThingDef BodyFluid_MilkingElectric;
    public static ThingDef BodyFluid_AnimalMilkingStation;
    public static ThingDef BodyFluid_PortableBreastPump;
    public static ThingDef BodyFluid_NanoBodysuit;
    public static ThingDef BodyFluid_NanoSuit;
    public static ThingDef BodyFluid_LivingLatex;
    public static HediffDef BodyFluid_LivingLatexState;
    public static HediffDef BodyFluid_LivingLatexLineage_HumanMilk;
    public static HediffDef BodyFluid_LivingLatexLineage_Cum;
    public static HediffDef BodyFluid_LivingLatexLineage_GirlCum;
    public static RecipeDef BodyFluid_SynthesizeLivingLatex_HumanMilk;
    public static RecipeDef BodyFluid_SynthesizeLivingLatex_Cum;
    [MayRequire("rim.job.world")]
    public static RecipeDef BodyFluid_SynthesizeLivingLatex_GirlCum;
    public static JobDef BodyFluid_FieldRepairLivingLatex;
    public static ThingDef BodyFluid_LivingLatexTube;
    public static ThingDef BodyFluid_FluidFeedMachine;
    public static JobDef BodyFluid_RefuelLivingLatexTube;
    public static JobDef BodyFluid_EnterLivingLatexTube;
    public static JobDef BodyFluid_CarryToLivingLatexTube;
    public static JobDef BodyFluid_RefuelFluidFeedMachine;
    public static JobDef BodyFluid_UseFluidFeedMachine;
    public static JobDef BodyFluid_ForceFluidFeedMachine;
    public static HediffDef BodyFluid_TubeStasis;
    public static HediffDef BodyFluid_SlipperyLatexResidue;
    public static HediffDef BodyFluid_LivingLatexRejection;
    public static ThoughtDef BodyFluid_LivingLatexRejectionThought;
    public static HediffDef BodyFluid_LatexAssimilationController;
    public static HediffDef BodyFluid_LatexPart_Skin;
    public static HediffDef BodyFluid_LatexPart_Arm;
    public static HediffDef BodyFluid_LatexPart_Leg;
    public static HediffDef BodyFluid_LatexPart_Eye;
    public static HediffDef BodyFluid_LatexPart_Jaw;
    public static HediffDef BodyFluid_LatexPart_Extremity;
    public static HediffDef BodyFluid_LatexPart_Breasts;
    public static HediffDef BodyFluid_LatexPart_Genitals;
    public static HediffDef BodyFluid_LatexPart_Stomach;
    public static HediffDef BodyFluid_LatexPart_Lung;
    public static HediffDef BodyFluid_LatexPart_Kidney;
    public static HediffDef BodyFluid_LatexPart_Liver;
    public static HediffDef BodyFluid_LatexPart_Heart;
    public static HediffDef BodyFluid_LatexPart_Spine;
    public static HediffDef BodyFluid_LatexPart_MinorBone;
    public static HediffDef BodyFluid_LatexPart_Brain;
    public static HediffDef BodyFluid_LivingLatexEntity;
    public static HediffDef BodyFluid_LatexInfusion_HumanMilk;
    public static HediffDef BodyFluid_LatexInfusion_Cum;
    public static HediffDef BodyFluid_LatexInfusion_GirlCum;
    /// <summary>Batch 4A：累计吸收 10 mL 精液/潮吹液触发的 12h/+15% 活性催化剂 Buff。</summary>
    public static HediffDef BodyFluid_FluidCatalystBuff;
    public static ThingDef BodyFluid_LatexRecreationPod;
    public static ThingDef BodyFluid_LatexPool;
    public static ThingDef BodyFluid_LatexHotTub;
    public static ThingDef BodyFluid_LatexDisplayPod;
    public static JobDef BodyFluid_EnterLatexRecPod;
    public static JobDef BodyFluid_CarryToLatexRecPod;
    public static JobDef BodyFluid_EnterLatexDisplayPod;
    public static JobDef BodyFluid_CarryToLatexDisplayPod;
    public static JobDef BodyFluid_RefuelLatexPool;
    public static JobDef BodyFluid_SoakLatexPool;
    public static JobDef BodyFluid_DipMoldLatexSuit;
    public static HediffDef BodyFluid_LatexBedRested;
    public static HediffDef BodyFluid_LatexBedMuggy;
    public static HediffDef BodyFluid_Hediff_LatexVacuumBed;
    public static HediffDef BodyFluid_LatexStageResonance;
    public static HediffDef BodyFluid_LatexMutualAfterglow;
    public static HediffDef BodyFluid_LatexRecPodSoothe;
    public static HediffDef BodyFluid_LatexRecPodResonance;
    public static HediffDef BodyFluid_LatexGlossCoating;
    public static HediffDef BodyFluid_LatexDisplayStasis;
    public static ThoughtDef BodyFluid_FluidFeedVoluntary;
    public static ThoughtDef BodyFluid_FluidFeedForced;
    [MayRequire("rim.job.world")]
    public static ThingDef BodyFluid_PortableCumPump;
    [MayRequire("rim.job.world")]
    public static ThingDef BodyFluid_PortableVaginaPump;
    [MayRequire("rim.job.world")]
    public static HediffDef BodyFluid_NeuralKeyring;
    [MayRequire("rim.job.world")]
    public static HediffDef BodyFluid_NeuralKeyRejection;
    [MayRequire("rim.job.world")]
    public static HediffDef BodyFluid_NeuralUnbindShock;
    [MayRequire("rim.job.world")]
    public static HediffDef BodyFluid_LatexStripTrauma;
    public static ThingDef BodyFluid_HumanMilkFilth;
    public static JobDef BodyFluid_InjectLactatingDrug;
    public static JobDef BodyFluid_ForcedBreastfeed;
    public static JobDef BodyFluid_ActiveSuckle;
    public static JobDef BodyFluid_ComfortLactatingPartner;
    public static JobDef BodyFluid_PartnerEmptyAssist;
    public static JobDef BodyFluid_SemiAssimAttachSterileBag;
    public static JobDef BodyFluid_BreastCare;
    public static JobDef BodyFluid_StealMilk;
    public static JobDef BodyFluid_TakeFromBedsideStation;
    public static JobDef BodyFluid_EatFromBedsideStation;
    public static GeneDef BodyFluid_Lactation_Enhanced;
    public static GeneDef BodyFluid_Lactation_Poor;
    public static GeneDef BodyFluid_Permanent_Lactation;
    public static GeneDef BodyFluid_Mastitis_Resistant;
    public static GeneDef BodyFluid_Mastitis_Prone;
    public static GeneDef BodyFluid_Low_Prolactin_Tolerance;
    public static GeneDef BodyFluid_Letdown_Keen;
    public static GeneDef BodyFluid_Letdown_Dull;
    public static GeneDef BodyFluid_BirthLactation_Nurturing;
    public static GeneDef BodyFluid_BirthLactation_Depleted;
    public static HediffDef BodyFluid_RitualLetdownBoost;
    public static HediffDef BodyFluid_OxytocinLetdown;
    [MayRequireAnomaly]
    public static ThingDef BodyFluid_AlienMilk;
    [MayRequireAnomaly]
    public static HediffDef BodyFluid_WeirdMilkPressure;
    [MayRequireIdeology]
    public static ThoughtDef BodyFluid_Ideo_MilkerDuty;
    [MayRequireIdeology]
    public static ThoughtDef BodyFluid_Ideo_WetNurseDuty;
    [MayRequireIdeology]
    public static ThoughtDef BodyFluid_Ideo_MilkDietRequired;
    [MayRequireIdeology]
    public static ThoughtDef BodyFluid_Ideo_MilkDietForbidden;
    public static RecipeDef BodyFluid_PasteurizeHumanMilk;
    public static ThingDef BodyFluid_FrozenBreastMilk;
    public static RecipeDef BodyFluid_PackFrozenBreastMilk;
    [MayRequire("rim.job.world")]
    public static JobDef BodyFluid_CoopNeuralUnbind;
    [MayRequire("rim.job.world")]
    public static JobDef BodyFluid_WaitCoopUnbind;
    [MayRequire("rim.job.world")]
    public static JobDef BodyFluid_InstallHololock;
    public static JobDef BodyFluid_KeyholderAdjustGear;
    public static WorkGiverDef BodyFluid_MilkEntity;
    public static PawnColumnDef BodyFluid_MilkFullness;
    // 成瘾系统新增定义
    public static HediffDef BodyFluid_Prolactin_Tolerance;
    public static ThoughtDef BodyFluid_Prolactin_Joy;
    public static HediffDef BodyFluid_Prolactin_High;
    public static HediffDef BodyFluid_PlugEngorged;
    public static HediffDef BodyFluid_FluidWomb;
    public static HediffDef BodyFluid_MilkBladder;
    public static HediffDef BodyFluid_MilkStuffed;
    public static ThingDef BodyFluid_Catheter;
    public static ThingDef BodyFluid_SterileBag;
    public static HediffDef BodyFluid_NanoSuitWrapped;
    public static ApparelLayerDef BodyFluid_UrethralInsertable;
    public static BodyFluid.Lactation.LatexAssimilationCostDef BodyFluid_DefaultLatexAssimilationCosts;
    public static HediffDef BodyFluid_NanoHoodMouth;
    public static HediffDef BodyFluid_NanoHoodEars;
    public static ThoughtDef BodyFluid_HadSexWhileLactating;
    public static ThoughtDef BodyFluid_ForcedMilking;
    public static ThoughtDef BodyFluid_PartnerAteMyProduct;
    public static ThoughtDef BodyFluid_StrangerAteMyProduct;
    public static ThoughtDef BodyFluid_AteStrangersMilk;
    public static ThoughtDef BodyFluid_StrangerAteMyFluid;
    public static ThoughtDef BodyFluid_AteStrangersFluid;
    public static ThoughtDef BodyFluid_ArmorEngorgeDiscomfort;
    public static ThoughtDef BodyFluid_MessyOverflowJoy;
    public static ThoughtDef BodyFluid_BreederFluidComfort;
    public static ThoughtDef BodyFluid_WetClothesShame;
    public static ThoughtDef BodyFluid_WetClothesExhibition;
    public static ThoughtDef BodyFluid_PartnerJealousSuckle;
    public static ThoughtDef BodyFluid_WarmMilkDrink;
    public static ThoughtDef BodyFluid_BondageFullExtract;
    public static ThoughtDef BodyFluid_RoyalFineDairy;
    public static ThoughtDef BodyFluid_AllowedMilking;
    public static HediffDef BodyFluid_Mastitis;
    public static HediffDef BodyFluid_BreastsEngorged;
    public static HediffDef BodyFluid_BodyFluidFacade;
    public static ThingDef BodyFluid_NursingPad;
    public static ThingDef BodyFluid_AbsorbentUnderwear;
    public static ThingDef BodyFluid_DonorInseminationSyringe;
    public static ThingDef BodyFluid_FrozenSemenStraw;
    public static ThingDef BodyFluid_SemenInjectionSyringe;
    public static RecipeDef BodyFluid_MakeFrozenSemenStraw;
    public static RecipeDef BodyFluid_MakeSemenInjectionSyringe_Fresh;
    public static RecipeDef BodyFluid_MakeSemenInjectionSyringe_Frozen;
    public static RecipeDef BodyFluid_MakeDonorSyringe;
    public static RecipeDef BodyFluid_MakeDonorSyringeFromStraw;
    public static RecipeDef BodyFluid_BottleHumanMilkToVanillaMilk;
    /// <summary>健康页左乳状态（非 SexPart）。</summary>
    public static HediffDef BodyFluid_BreastSideLeft;
    /// <summary>健康页右乳状态（非 SexPart）。</summary>
    public static HediffDef BodyFluid_BreastSideRight;
    /// <summary>03 真实左右乳与左右乳头叶节点（直挂 RJW Chest 下，复用 ChestBPG）。</summary>
    [MayRequire("rim.job.world")]
    public static BodyPartDef BodyFluid_LeftBreast;
    [MayRequire("rim.job.world")]
    public static BodyPartDef BodyFluid_RightBreast;
    [MayRequire("rim.job.world")]
    public static BodyPartDef BodyFluid_LeftNipple;
    [MayRequire("rim.job.world")]
    public static BodyPartDef BodyFluid_RightNipple;
    /// <summary>04 通用真实腔室叶节点（仅人形 Human：Pelvis → Bladder，Anus → Rectum）。</summary>
    [MayRequire("rim.job.world")]
    public static BodyPartDef BodyFluid_Bladder;
    [MayRequire("rim.job.world")]
    public static BodyPartDef BodyFluid_Rectum;
    /// <summary>健康页四分私处状态（非 SexPart）：睾丸 / 阴茎状态 / 外阴 / 阴道。</summary>
    public static HediffDef BodyFluid_GenitalTestes;
    public static HediffDef BodyFluid_GenitalPenisState;
    public static HediffDef BodyFluid_GenitalVulva;
    public static HediffDef BodyFluid_GenitalVagina;
    public static ThoughtDef BodyFluid_MilkOverflow;
    public static ThoughtDef BodyFluid_TreatedAsMilkLivestock;
    public static ThoughtDef BodyFluid_ExclusiveNursingBond;
    public static ThoughtDef BodyFluid_PoorMilkIngested;
    public static ThoughtDef BodyFluid_GoodMilkIngested;
    /// <summary>首次药物诱发泌乳成就类记忆。</summary>
    public static ThoughtDef BodyFluid_FirstLactationDrug;
    /// <summary>首次分娩泌乳成就类记忆。</summary>
    public static ThoughtDef BodyFluid_FirstLactationBirth;
    /// <summary>3.1：被哺乳者获得「被某人哺乳」记忆，用于社交/关系。</summary>
    public static ThoughtDef BodyFluid_NursedBy;
    /// <summary>3.1：哺乳者获得「哺乳了某人」记忆，用于社交/关系。</summary>
    public static ThoughtDef BodyFluid_NursedSomeone;
    public static HediffDef BodyFluid_DrugLactationBurden;
    public static HediffDef BodyFluid_LactatingGain;
    public static HediffDef BodyFluid_AbsorptionDelay;
    /// <summary>初乳免疫：婴儿/幼童饮用或亲喂初乳后约 3 日，ImmunityGainSpeed ×1.1。</summary>
    public static HediffDef BodyFluid_ColostrumImmunity;
    public static ThoughtDef BodyFluid_CozyNursingAmbience;
    public static ThoughtDef BodyFluid_IndustrialMilkingShame;
    public static ThoughtDef BodyFluid_PartnerComfortedNursing;
    public static ThoughtDef BodyFluid_PartnerEmptyAssistBond;
    public static ThoughtDef BodyFluid_DairyWetNurseGuilt;
    public static ThoughtDef BodyFluid_ColonyBabyFedByDairy;
    public static ThoughtDef BodyFluid_EmergencyWetNurse;
    public static ThoughtDef BodyFluid_MomTeaChat;
    public static ThoughtDef BodyFluid_BreastCareRelief;
    public static ThoughtDef BodyFluid_BreastCarePartner;
    public static ThoughtDef BodyFluid_NursingAttachment;
    public static ThoughtDef BodyFluid_MilkFlavorFamiliar;
    public static ThoughtDef BodyFluid_MilkFlavorUnfamiliar;
    [MayRequire("rim.job.world")]
    public static ThoughtDef BodyFluid_GirlCumScentComfort;
    [MayRequire("rim.job.world")]
    public static ThoughtDef BodyFluid_GirlCumScentAwkward;
    [MayRequire("rim.job.world")]
    public static ThoughtDef BodyFluid_GirlCumScentComfortMild;
    public static HediffDef Cumpilation_ActiveMammaries;
    public static HediffDef Cumpilation_ActiveCowpersGland;
    [MayRequire("rim.job.world")]
    public static HediffDef BodyFluid_Lubricated;
    public static ThoughtDef BodyFluid_MilkTheftThrill;
    public static ThoughtDef BodyFluid_UncontrolledVentShame;
        public static ThoughtDef BodyFluid_FluidFullnessDiscomfort;
        public static ThoughtDef BodyFluid_FluidUrineShame;
        public static ThoughtDef BodyFluid_EnjoysFluidFullness;
        public static ThoughtDef BodyFluid_MasochistFluidExcitement;
        public static ThoughtDef BodyFluid_FluidInfusionIrritation;
        public static ThoughtDef BodyFluid_CatheterHygieneDiscomfort;
        public static ThoughtDef BodyFluid_CatheterLinkCompanionship;
        public static ThoughtDef BodyFluid_CatheterLinkMissPartner;
    public static HediffDef BodyFluid_CatheterLinkQualityBuff;
    public static ThoughtDef BodyFluid_KinshipMilkAwkward;
    public static ThoughtDef BodyFluid_PhytokinDairyRefresh;
    public static ThoughtDef BodyFluid_AlienDairyEerie;
    public static ThoughtDef BodyFluid_FungoidFlavorSipped;
    public static ThoughtDef BodyFluid_KeyholderExclusiveRelief;
    public static ThoughtDef BodyFluid_LockedEngorgedRestless;
    public static ThoughtDef BodyFluid_LockedBraVentMuffled;
    public static ThoughtDef BodyFluid_LockedLeakPublicShame;
    public static ThoughtDef BodyFluid_SiblingUnspokenBond;
    public static ThoughtDef BodyFluid_SiblingPublicAwkward;
    public static ThoughtDef BodyFluid_SiblingFamiliarTaste;
    public static ThoughtDef BodyFluid_SiblingSharedVintage;
    public static ThoughtDef BodyFluid_SiblingEntrusted;
    /// <summary>双池玩法 1：后奶高脂满足记忆。</summary>
    public static ThoughtDef BodyFluid_HindmilkSatisfied;
    /// <summary>双池玩法 5：母性应激喷乳记忆。</summary>
    public static ThoughtDef BodyFluid_MaternalEmergencyLetdown;
    /// <summary>Option B：乳头缺失憋胀与再生舒畅。</summary>
    public static ThoughtDef BodyFluid_NippleRegrownRelief;
    public static ThoughtDef BodyFluid_SiblingReunion;
    public static ThoughtDef BodyFluid_SiblingCrisisCare;
    public static ThoughtDef BodyFluid_SiblingIntimateAfterglow;
    public static ThoughtDef BodyFluid_SiblingMilestoneYear;
    public static ThoughtDef BodyFluid_SiblingMilestoneKey;
    public static ThoughtDef BodyFluid_SiblingPairedLatex;
    public static ThoughtDef BodyFluid_SiblingEmotionShare;
    public static ThoughtDef BodyFluid_SiblingEmotionBuffer;
    public static ThoughtDef BodyFluid_SiblingForcedNecessity;
    public static HediffDef BodyFluid_SiblingCoSleepEase;
    public static HediffDef BodyFluid_SiblingAfterglowBed;
    public static HediffDef BodyFluid_SiblingBattleBuddy;
    public static HediffDef BodyFluid_SiblingRushRescue;
    public static HediffDef BodyFluid_TwinContractMark;
    public static HediffDef BodyFluid_TwinBondEmpathy;
    public static HediffDef BodyFluid_TwinNearDeathAnguish;
    public static ThoughtDef BodyFluid_SiblingMemorialGrief;
    public static ThoughtDef BodyFluid_SiblingMealFavor;
    public static ThoughtDef BodyFluid_SiblingMealTogether;
    public static ThoughtDef BodyFluid_SiblingArtBond;
    public static ThoughtDef BodyFluid_SiblingPartnerLeaving;
    public static ThoughtDef BodyFluid_SiblingSharedFacilityIrritant;
    public static HediffDef BodyFluid_SiblingSeparationRestless;
    public static HediffDef BodyFluid_SiblingTraitEcho;
    public static HediffDef BodyFluid_SiblingIdeoBedroom;
    public static HediffDef BodyFluid_SiblingCoWorkMirror;
    public static HediffDef BodyFluid_SiblingRescueDrive;
    public static ThoughtDef BodyFluid_SiblingNightTalk;
    public static ThoughtDef BodyFluid_SiblingGuardJealousy;
    public static HediffDef BodyFluid_YinYang_Equilibrium;
    public static HediffDef BodyFluid_YinYang_YangOverload;
    public static HediffDef BodyFluid_YinYang_YinStasis;
    public static HediffDef BodyFluid_YinYang_ResonanceOverload;
    public static HediffDef BodyFluid_BioTaiji_Tier;
    public static ThoughtDef BodyFluid_SiblingPartnerFluidComfort;
    public static ThoughtDef BodyFluid_SiblingOutsiderFluidAversion;
    public static JobDef BodyFluid_AskKeyholderUnlockPump;
    public static ThoughtDef BodyFluid_AskUnlockRejected;
    public static ConceptDef BodyFluid_Concept_FluidAccess;
    public static ConceptDef BodyFluid_Concept_MutualLock;
    public static ConceptDef BodyFluid_Concept_LatexAssimilation;
    public static ConceptDef BodyFluid_Concept_BioTaiji;
    public static MentalStateDef BodyFluid_LactationDistress;
    public static MentalStateDef BodyFluid_UncontrolledVent;
    public static MentalStateDef BodyFluid_RefuseMilking;

    // 管道系统（VE Framework 可选）；未装 VEF 时 Def 不加载，须 MayRequire 避免启动红字
    [MayRequire("oskarpotocki.vanillafactionsexpanded.core")]
    public static DesignationCategoryDef BodyFluid_PipeNetworks;
    [MayRequire("oskarpotocki.vanillafactionsexpanded.core")]
    public static ThingDef BodyFluid_MilkTap;
    [MayRequire("oskarpotocki.vanillafactionsexpanded.core")]
    public static ThingDef BodyFluid_MilkPipe;
    [MayRequire("oskarpotocki.vanillafactionsexpanded.core")]
    public static ThingDef BodyFluid_UndergroundMilkPipe;
    [MayRequire("oskarpotocki.vanillafactionsexpanded.core")]
    public static ThingDef BodyFluid_MilkValve;
    [MayRequire("oskarpotocki.vanillafactionsexpanded.core")]
    public static ThingDef BodyFluid_MilkContainer;
}
