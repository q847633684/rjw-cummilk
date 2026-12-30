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

/// <summary>乳房尺寸如何进入池流速（容量始终用 Severity×系数）。</summary>
public enum BreastFlowSizeMode : byte
{
    /// <summary>写实：Def.fluidMultiplier×partFluid × √(cap/ref)；尺寸主要进容量。</summary>
    SoftSqrt = 0,
    /// <summary>玩法：直接用 Comp.FluidMultiplier（RJW 已含尺寸），不再乘 √。</summary>
    FullFluidMultiplier = 1,
}

internal partial class BodyFluidSettings : ModSettings
{

    private static Dictionary<string, RaceMilkType> namesToProducts = new();
    private static Dictionary<string, MilkTag> productsToTags = new();
    public static float lactatingEfficiencyMultiplierPerStack = 1.0f;
    public static float breastfeedTime = 300f;
    /// <summary>按容量量化：挤奶工作量基准（原版 400），实际工作量 = 基准 × 容量系数。</summary>
    public static float milkingWorkTotalBase = 400f;
    /// <summary>按容量量化：挤奶工作量随 MilkAmount 的系数，work *= (1 + 本值×(MilkAmount-1))，限制在 [0.5, 2.5]。</summary>
    public static float milkingCapacityFactor = 0.2f;
    /// <summary>按容量量化：吸奶有效时间随喂奶者 MilkAmount 的系数，effectiveTime *= (1 + 本值×(MilkAmount-1))，限制在 [0.5, 2]。</summary>
    public static float breastfeedCapacityFactor = 0.1f;
    public static bool femaleAnimalAdultAlwaysLactating = false;
    public static bool showMechOptions = true;
    public static bool showColonistOptions = true;
    public static bool showSlaveOptions = true;
    public static bool showPrisonerOptions = true;
    public static bool showAnimalOptions = true;
    public static bool showMiscOptions = true;
    /// <summary>强制启用中式精细家庭称谓（非中文语言也可开）。中文语言下即使关闭本项也会自动启用。</summary>
    public static bool forceChineseKinshipLabels = false;
    /// <summary>人形成年线：生物年龄满此值才算成人。默认 16，滑条 16–25。动物、机械体仍看各自婴儿年龄。</summary>
    public static float adultMinYears = 16f;
    public const float AdultMinYearsFloor = 16f;
    public const float AdultMinYearsCeil = 25f;
    public static float HumanlikeAdultMinYears => Mathf.Clamp(adultMinYears, AdultMinYearsFloor, AdultMinYearsCeil);
    public static float nutritionToEnergyFactor = 100f;
    /// <summary>泌乳灌满期间额外饥饿：滑块 0–300，150=1:1。饱食度每 150 tick 额外下降 = flowPerDay×(150/60000)×(本值/150)。</summary>
    public static int lactationExtraNutritionBasis = 150;
    /// <summary>回缩吸收：满池回缩时，未溢出部分视为被身体吸收，按比例补充饱食度；0=关闭，1=与产奶消耗 1:1 折算。</summary>
    public static bool reabsorbNutritionEnabled = true;
    /// <summary>回缩吸收效率：0~1，吸收的池单位折成营养的比例，默认 0.5 避免满池挂机过强。</summary>
    public static float reabsorbNutritionEfficiency = 0.5f;
    public static HumanlikeBreastfeed humanlikeBreastfeed = new();
    public static AnimalBreastfeed animalBreastfeed = new();
    public static MechanoidBreastfeed mechanoidBreastfeed = new();
    // 泌乳期意识/操纵/移动增益：开关与百分比 (0~0.20 = 0%~20%)
    public static bool lactatingGainEnabled = true;
    public static float lactatingGainCapModPercent = 0.10f;
    // RJW 联动（仅当 rim.job.world 激活时生效）
    public static bool rjwBreastSizeEnabled = true;
    /// <summary>单侧储奶率（相对 RJW 原生单侧乳房体积 mL）。默认 0.55，滑条 0.25～1.20。</summary>
    public static float rjwBreastStorageRatio = BreastVolumeMath.DefaultMilkStorageRatio;
    /// <summary>尺寸→流速：默认 SoftSqrt（写实）；FullFluidMultiplier 跟 RJW 全量 FM。</summary>
    public static BreastFlowSizeMode breastFlowSizeMode = BreastFlowSizeMode.SoftSqrt;
    public static bool rjwLustFromNursingEnabled = true;
    public static bool rjwSexNeedLactatingBonusEnabled = true;
    public static bool rjwSexSatisfactionAfterNursingEnabled = true;
    public static float rjwLactationFertilityFactor = 0.85f; // 简单/牧场：泌乳期怀孕概率乘数 (0~1)
    /// <summary>原版 Lactating 阶段的 fertilityFactor。写实预设用它，RJW 在原版怀孕开启时读生育属性。</summary>
    public const float VanillaLactationFertilityFactor = 0.05f;
    public static bool rjwLactatingInSexDescriptionEnabled = true;
    /// <summary>性行为后为泌乳参与者增加少量回乳储备 U，可选。</summary>
    public static bool rjwSexAddsLactationBoost = false;
    public static float rjwSexLactationBoostDeltaS = 0.15f;
    /// <summary>性行为结束后仅抬喷乳反射 R，不改 U 或 Severity；需同时开启 enableLetdownReflex。</summary>
    public static bool rjwSexBoostLetdown = false;
    /// <summary>成年同胞伴侣亲密后自然泌乳刺激（#32）。</summary>
    public static bool siblingPartnerNaturalLactationEnabled = true;
    public static float siblingPartnerNaturalLactationChance = 0.35f;
    /// <summary>成年同胞伴侣射精/体液产出倍率（#33）。</summary>
    public static float siblingPartnerFluidAmountMult = 1.35f;
    /// <summary>涨奶/撑大用 ForceSize 可逆同步 RJW 视觉胸围；容量仍读 baseSize。</summary>
    public static bool enableRjwBreastVisualSync = true;
    /// <summary>固有左右容量不对称（loadID 种子；总容量守恒）。写实预设开。</summary>
    public static bool enableBreastAsymmetry = false;
    /// <summary>性爱结束后按侧泄掉撑大超出基础容量的部分（不刷新维持窗）。</summary>
    public static bool enableSexStretchMilkRelief = true;
    /// <summary>是否允许动物走乳腺炎 MTB（默认关；人形始终受 allowMastitis 约束）。</summary>
    public static bool allowAnimalMastitis = false;
    /// <summary>可选联动总开关：Privacy Please 挤奶隐私 / Menstruation 流速 / Sexperience XP / Quirks / 温泉卫生。</summary>
    public static bool enableMilkingPrivacyBridge = true;
    public static bool enableMenstruationFlowBridge = true;
    /// <summary>月经模组挤奶 UI / 乳头进度桥：自行挤奶走双池；Gathered 后推乳头（替代对方旧 MilkModule）。</summary>
    public static bool enableMenstruationMilkBridge = true;
    /// <summary>Menstruation Fluids 漏奶图用双池满度比例。</summary>
    public static bool enableMenstruationFluidsBridge = true;
    /// <summary>清洗阴道排出宫腔 cums 时，按比例消退 Cumflation（可关）。</summary>
    public static bool enableMenstruationWashCumflationDrain = true;
    /// <summary>放气/漏精消退 Cumflation 时，轻度排出月经宫腔 cums（可关）。</summary>
    public static bool enableDeflateDrainMenstrualCums = true;
    /// <summary>Gonadz 雌激素轻微调整流速（生殖内分泌；不含肚胀——肚≠乳）。</summary>
    public static bool enableGonadzEstrogenFlowBridge = true;
    public static bool enableSexperienceMilkingXp = true;
    public static bool enableQuirksLactationBridge = true;
    public static bool enableHotSpringHygieneBonus = true;
    // 乳腺炎/堵塞：卫生触发是否与 Dubs Bad Hygiene 联动（有 DBH 时用 Hygiene 需求，否则用房间清洁度）
    public static bool useDubsBadHygieneForMastitis = true;
    public static bool enableDbhThirstBladder = true;
    public static bool enableDbhHotSpringDeep = true;
    public static bool enableDbhHygieneFeedback = true;
    public static bool enableDbhSewagePush = true;
    public static bool enableBuiltInPipeSystem = true;
    private static BodyFluid.ACI.ACIModSettings _aciSettings;
    public static BodyFluid.ACI.ACIModSettings AciSettings => _aciSettings ??= new BodyFluid.ACI.ACIModSettings();
    // 乳腺炎可配置：是否启用、基准 MTB（天）、满池过久风险系数、卫生风险系数
    // 耐受对泌乳效率的影响：关闭则 E_tol 恒为 1；指数控制曲线（1=线性）
    // 建议 13：收拢为 MilkRiskSettings，便于序列化与 UI 分组；对外仍用静态属性
    private static MilkRiskSettings _risk = new MilkRiskSettings();
    private static MilkRiskSettings Risk => _risk ??= new MilkRiskSettings();
    public static bool allowMastitis { get => Risk.allowMastitis; set => Risk.allowMastitis = value; }
    public static float mastitisBaseMtbDays { get => Risk.mastitisBaseMtbDays; set => Risk.mastitisBaseMtbDays = value; }
    public static float overFullnessRiskMultiplier { get => Risk.overFullnessRiskMultiplier; set => Risk.overFullnessRiskMultiplier = value; }
    public static float hygieneRiskMultiplier { get => Risk.hygieneRiskMultiplier; set => Risk.hygieneRiskMultiplier = value; }
    public static bool allowToleranceAffectMilk { get => Risk.allowToleranceAffectMilk; set => Risk.allowToleranceAffectMilk = value; }
    public static float toleranceFlowImpactExponent { get => Risk.toleranceFlowImpactExponent; set => Risk.toleranceFlowImpactExponent = value; }
    // 耐受动态 dE/dt = μ·L − ν·E：启用时用 mod 维护的 E 计算 E_tol（流速/衰减），替代仅用游戏内耐受严重度 t。
    public static bool enableToleranceDynamic = false;
    /// <summary>耐受累积率 μ（每游戏日）；L 高则 E 上升。</summary>
    public static float toleranceDynamicMu = 0.03f;
    /// <summary>耐受衰减率 ν（每游戏日）；E 自然回落。</summary>
    public static float toleranceDynamicNu = 0.08f;
    public static float mastitisMtbDaysMultiplierHumanlike { get => Risk.mastitisMtbDaysMultiplierHumanlike; set => Risk.mastitisMtbDaysMultiplierHumanlike = value; }
    public static float mastitisMtbDaysMultiplierAnimal { get => Risk.mastitisMtbDaysMultiplierAnimal; set => Risk.mastitisMtbDaysMultiplierAnimal = value; }
    // 满池溢出地面污物：Def 名称，空或无效时回退 Filth_Vomit
    public static string overflowFilthDefName = "Filth_Vomit";
    // 没有有效排空时，单次普通催乳素写入的回乳储备天数。默认 7。
    public static float baselineMilkDurationDays = 7f;
    // 分娩写入或叠加的回乳储备天数。默认 10。
    public static float birthInducedMilkDurationDays = 10f;
    /// <summary>带下限 Logistic：f(P)=f_min+(1−f_min)×1/(1+exp(k×(P−Pc)))，P 大时平滑降速，最低 f_min 永不归零。默认 k=6、Pc=0.85、f_min=0.02，抑制约在膨胀阶段（P≈基础满/撑大≈0.83～1）开始。</summary>
    /// <param name="P">该侧满度/该侧撑大容量，0～1（可略大于 1 时仍按公式算）。</param>
    public static float GetPressureFactor(float P)
    {
        if (!enablePressureFactor || P <= 0f)
            return 1f;

        float k = Mathf.Clamp(pressureFactorB, 0.5f, 80f);
        float pc = Mathf.Clamp(pressureFactorPc, 0.3f, 1f);
        float fMin = Mathf.Clamp01(pressureFactorMin);

        // 带下限 Logistic：最低 f_min，P 越大越接近 f_min
        float logistic = 1f / (1f + Mathf.Exp(k * (P - pc)));
        return fMin + (1f - fMin) * logistic;
    }
    // 挤奶工作：是否优先选择满度更高的目标（殖民者会先挤更满的）
    public static bool aiPreferHighFullnessTargets = true;
    // 种族覆盖：白名单（defName 在此列表中视为可产奶）、黑名单（defName 在此列表中视为不可产奶）
    public static List<string> raceCanAlwaysLactate = new();
    public static List<string> raceCannotLactate = new();
    // 全局流速倍率（字段名历史遗留含 Humanlike，实际对人形与动物均生效；1 = BaseDrive0.5 → 双侧约 1 瓶/天）
    public static float defaultFlowMultiplierForHumanlike = 1f;
    // 四层模型（阶段1）：压力软抑制。启用时流速乘 PressureFactor(P)；带下限 Logistic，默认 Pc=0.85、k=6、f_min=0.02，抑制约在膨胀阶段（P≈0.83～1）开始。
    public static bool enablePressureFactor = false;
    public static float pressureFactorPc = 0.85f;
    public static float pressureFactorB = 6f;
    /// <summary>压力曲线下限 f_min：满池时生产倍率不低于此值，永不归零。推荐 0.02～0.15。</summary>
    public static float pressureFactorMin = 0.02f;
    // 四层模型（阶段1）：喷乳反射 R。启用时流速乘 R；R 每 60 tick 指数衰减，挤奶/吸奶时升高。
    public static bool enableLetdownReflex = true;
    public static bool enableBioTaijiResonance = true;
    /// <summary>喷乳反射衰减率 λ（每分钟）；R_new = R × exp(-λ×Δt)。</summary>
    public static float letdownReflexDecayLambda = 0.03f;
    /// <summary>挤奶/吸奶时 R 的增量 ΔR，Clamp 后 R≤1。</summary>
    public static float letdownReflexStimulusDeltaR = 0.45f;
    /// <summary>喷乳反射 R 的下限：R 衰减不低于此值，避免「不挤奶则产奶效率归零」；0=允许归零。当启用加成倍率时 R 可衰减到 0。</summary>
    public static float letdownReflexMin = 0.25f;
    /// <summary>喷乳反射加成倍率：吸奶/挤奶后进水量 = 基础 × (1 + R×(本值-1))，R=1 时为本值倍（1.5~2.5），R=0 时为 1 倍；维持时间由 R 衰减速度决定。≤1 时按旧逻辑（流速×R，且受 R 下限约束）。</summary>
    public static float letdownReflexBoostMultiplier = 2f;
    // 四层模型（阶段2）：炎症 I(t)。启用时每 60 tick 更新 I；I>I_crit 触发乳腺炎；U 下降再乘 (1 + η·I)。
    public static bool enableInflammationModel = false;
    public static float inflammationAlpha = 0.1f;
    public static float inflammationBeta = 0.15f;
    public static float inflammationGamma = 0.2f;
    public static float inflammationRho = 0.05f;
    public static float inflammationCrit = 1f;
    /// <summary>炎症加快回乳储备下降的系数 η。开启炎症时，U 每天下降再乘 (1 + η·I)。</summary>
    public static float lactationDecayInflammationEta = 0.1f;
    // 四层模型（阶段3.2）：组织适应。长期高 P 扩容、长期低 P 回缩；dF_max/dt = θ·max(P−0.85,0) − ω·(1−P)，每 60 tick 更新，叠加到基础容量上。
    public static bool enableTissueAdaptation = false;
    /// <summary>扩容率 θ（每游戏日）；P 大于 0.85 时容量增加。</summary>
    public static float adaptationTheta = 0.002f;
    /// <summary>回缩率 ω（每游戏日）；P 小于 1 时容量减少。</summary>
    public static float adaptationOmega = 0.001f;
    /// <summary>适应容量上限：不超过基础容量的此比例（如 0.2=20%）。</summary>
    public static float adaptationCapMaxRatio = 0.2f;
    // 四层模型（阶段3.3）：乳汁质量 MilkQuality = f(Hunger, I)。启用时：质量高→乳腺炎阈值提高；可选在 UI 显示。
    public static bool enableMilkQuality = true;
    /// <summary>含牛奶的料理可用人乳、精液、潮吹液。默认开。</summary>
    public static bool enableFluidRecipes = true;
    public static bool fluidRecipeDefaultHumanMilk = false;
    public static bool fluidRecipeDefaultCum = false;
    public static bool fluidRecipeDefaultGirlCum = false;
    public static List<string> fluidRecipeBlacklist = new();
    /// <summary>Cum×Milk 双向生理：Cumflation/精液制品微促泌乳；长期高压反哺性欲。默认开。</summary>
    public static bool enableCumMilkPhysiologyLoop = true;
    /// <summary>Batch 2：房间氛围 / 陪护 / 代哺 / 茶话 / 照护 / 依恋 / 主题崩溃。默认开。</summary>
    public static bool enableLactationSocial = true;
    /// <summary>紧急代哺：生母不可哺时允许其他泌乳者代喂。默认开。</summary>
    public static bool allowEmergencyWetNursing = true;
    /// <summary>仓库偷喝高品质盖章奶小剧场。默认开。</summary>
    public static bool enableMilkTheft = true;
    /// <summary>服装×溢奶单层：湿衣心情或重甲压迫堵塞（互斥）。</summary>
    public enum ApparelOverflowMode : byte { WetClothes = 0, ArmorClog = 1 }
    public static ApparelOverflowMode apparelOverflowMode = ApparelOverflowMode.WetClothes;
    /// <summary>奴隶挤奶轻度镇压（可关）。</summary>
    public static bool enableSlaveMilkingSuppression = false;
    /// <summary>伴侣撞见爱人吸吮他人嫉妒。</summary>
    public static bool enablePartnerJealousy = true;
    /// <summary>ShowProducer 名人溢价。</summary>
    public static bool enableCelebrityMilkPremium = true;
    /// <summary>天气对流速/乳腺炎 MTB 轻修正。</summary>
    public static bool enableWeatherLactationMods = true;
    /// <summary>温热奶饮心情。</summary>
    public static bool enableWarmMilkDrinkThought = true;
    /// <summary>炎症对质量的抑制系数；质量 ∝ (1 − 本值×I)，I 大则质量降。</summary>
    public static float milkQualityInflammationWeight = 0.5f;
    /// <summary>质量对乳腺炎阈值的保护系数；有效 I_crit = I_crit×(1 + 本值×MilkQuality)。</summary>
    public static float milkQualityProtectionFactor = 0.5f;
    // 3.3 满池事件：满池过久（约 1 天）时是否发信提醒
    public static bool enableFullPoolLetter = true;

    /// <summary>玩法预设：三选一（非复选）。None=未选/已手改。</summary>
    public enum PlaystylePreset : byte { None = 0, Simple = 1, Realistic = 2, Ranch = 3 }
    public static PlaystylePreset selectedPlaystylePreset = PlaystylePreset.Simple;
    /// <summary>最后一次套用的预设是否让泌乳生育走阶段系数。手改成自定义后仍保留。</summary>
    public static bool fertilityUsesStageFactor = false;
    // 3.3 动物差异化：种族 defName 对应药物进水倍率（未列出的种族为 1）。与参数联动表一致。
    public static Dictionary<string, float> raceDrugDeltaSMultiplierByDefName = new();
    // Menstruation Fluids 运行期会把以下 4 项 Cumpilation 开关覆写为 false；独立保存玩家真实偏好以防被污染落盘。
    static bool savedCumpilationEnableCumflation = true;
    static bool savedCumpilationEnableStuffing = true;
    static bool savedCumpilationLeakEnableFilthGeneration = true;
    static bool savedCumpilationLeakEnablePrivacy = true;

    // Cumpilation：真实存储是 Cumpilation.Settings / Leaking.Settings 的字段（外部模组按字段写入）。
    public static bool Cumpilation_EnableCumflation
    {
        get => BodyFluid.Compat.MenstruationCompat.IsFluidsOverridingCumpilation
            ? savedCumpilationEnableCumflation
            : Cumpilation.Settings.EnableCumflation;
        set
        {
            savedCumpilationEnableCumflation = value;
            if (!BodyFluid.Compat.MenstruationCompat.IsFluidsOverridingCumpilation)
                Cumpilation.Settings.EnableCumflation = value;
        }
    }
    public static float Cumpilation_GlobalCumflationModifier { get => Cumpilation.Settings.GlobalCumflationModifier; set => Cumpilation.Settings.GlobalCumflationModifier = value; }
    public static bool Cumpilation_EnableStuffing
    {
        get => BodyFluid.Compat.MenstruationCompat.IsFluidsOverridingCumpilation
            ? savedCumpilationEnableStuffing
            : Cumpilation.Settings.EnableStuffing;
        set
        {
            savedCumpilationEnableStuffing = value;
            if (!BodyFluid.Compat.MenstruationCompat.IsFluidsOverridingCumpilation)
                Cumpilation.Settings.EnableStuffing = value;
        }
    }
    public static float Cumpilation_GlobalStuffingModifier { get => Cumpilation.Settings.GlobalStuffingModifier; set => Cumpilation.Settings.GlobalStuffingModifier = value; }
    public static bool Cumpilation_EnableBukkake { get => Cumpilation.Settings.EnableBukkake; set => Cumpilation.Settings.EnableBukkake = value; }
    public static float Cumpilation_GlobalBukkakeModifier { get => Cumpilation.Settings.GlobaleBukkakeModifier; set => Cumpilation.Settings.GlobaleBukkakeModifier = value; }
    public static bool Cumpilation_EnableFluidGatheringWhileCleaning { get => Cumpilation.Settings.EnableFluidGatheringWhileCleaning; set => Cumpilation.Settings.EnableFluidGatheringWhileCleaning = value; }
    public static float Cumpilation_MaxGatheringCheckDistance { get => Cumpilation.Settings.MaxGatheringCheckDistance; set => Cumpilation.Settings.MaxGatheringCheckDistance = value; }
    public static bool Cumpilation_EnableProgressingConsumptionThoughts { get => Cumpilation.Settings.EnableProgressingConsumptionThoughts; set => Cumpilation.Settings.EnableProgressingConsumptionThoughts = value; }
    public static bool Cumpilation_EnableOscillationMechanics { get => Cumpilation.Settings.EnableOscillationMechanics; set => Cumpilation.Settings.EnableOscillationMechanics = value; }
    public static bool Cumpilation_EnableOscillationMechanicsForAnimals { get => Cumpilation.Settings.EnableOscillationMechanicsForAnimals; set => Cumpilation.Settings.EnableOscillationMechanicsForAnimals = value; }
    public static bool Cumpilation_EnableDebugLogging { get => Cumpilation.Settings.EnableCumpilationDebugLogging; set => Cumpilation.Settings.EnableCumpilationDebugLogging = value; }
    public static bool CumpilationLeak_EnableFilthGeneration
    {
        get => BodyFluid.Compat.MenstruationCompat.IsFluidsOverridingCumpilation
            ? savedCumpilationLeakEnableFilthGeneration
            : Cumpilation.Leaking.Settings.EnableFilthGeneration;
        set
        {
            savedCumpilationLeakEnableFilthGeneration = value;
            if (!BodyFluid.Compat.MenstruationCompat.IsFluidsOverridingCumpilation)
                Cumpilation.Leaking.Settings.EnableFilthGeneration = value;
        }
    }
    public static bool CumpilationLeak_EnablePrivacy
    {
        get => BodyFluid.Compat.MenstruationCompat.IsFluidsOverridingCumpilation
            ? savedCumpilationLeakEnablePrivacy
            : Cumpilation.Leaking.Settings.EnablePrivacy;
        set
        {
            savedCumpilationLeakEnablePrivacy = value;
            if (!BodyFluid.Compat.MenstruationCompat.IsFluidsOverridingCumpilation)
                Cumpilation.Leaking.Settings.EnablePrivacy = value;
        }
    }
    public static float CumpilationLeak_AutoDeflateMinSeverity { get => Cumpilation.Leaking.Settings.AutoDeflateMinSeverity; set => Cumpilation.Leaking.Settings.AutoDeflateMinSeverity = value; }
    public static float CumpilationLeak_AutoDeflateMaxDistance { get => Cumpilation.Leaking.Settings.AutoDeflateMaxDistance; set => Cumpilation.Leaking.Settings.AutoDeflateMaxDistance = value; }
    public static float CumpilationLeak_LeakMult { get => Cumpilation.Leaking.Settings.LeakMult; set => Cumpilation.Leaking.Settings.LeakMult = value; }
    public static float CumpilationLeak_LeakRate { get => Cumpilation.Leaking.Settings.LeakRate; set => Cumpilation.Leaking.Settings.LeakRate = value; }
    public static float CumpilationLeak_DeflateMult { get => Cumpilation.Leaking.Settings.DeflateMult; set => Cumpilation.Leaking.Settings.DeflateMult = value; }
    public static float CumpilationLeak_DeflateRate { get => Cumpilation.Leaking.Settings.DeflateRate; set => Cumpilation.Leaking.Settings.DeflateRate = value; }
    public static List<Gene_MilkTypeData> genes = new();

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref lactatingEfficiencyMultiplierPerStack, "BodyFluid.LactatingEfficiencyMultiplierPerStack", 1.0f);
        Scribe_Values.Look(ref breastfeedTime, "BodyFluid.BreastfeedTime", 300f);
        Scribe_Values.Look(ref milkingWorkTotalBase, "BodyFluid.MilkingWorkTotalBase", 400f);
        Scribe_Values.Look(ref milkingCapacityFactor, "BodyFluid.MilkingCapacityFactor", 0.2f);
        Scribe_Values.Look(ref breastfeedCapacityFactor, "BodyFluid.BreastfeedCapacityFactor", 0.1f);
        Scribe_Values.Look(ref femaleAnimalAdultAlwaysLactating, "BodyFluid.FemaleAnimalAdultAlwaysLactating", false);
        Scribe_Values.Look(ref showMechOptions, "BodyFluid.ShowMechOptions", true);
        Scribe_Values.Look(ref showColonistOptions, "BodyFluid.ShowColonistOptions", true);
        Scribe_Values.Look(ref showSlaveOptions, "BodyFluid.ShowSlaveOptions", true);
        Scribe_Values.Look(ref showPrisonerOptions, "BodyFluid.ShowPrisonerOptions", true);
        Scribe_Values.Look(ref showAnimalOptions, "BodyFluid.ShowAnimalOptions", true);
        Scribe_Values.Look(ref showMiscOptions, "BodyFluid.ShowMiscOptions", true);
        Scribe_Values.Look(ref forceChineseKinshipLabels, "BodyFluid.ForceChineseKinshipLabels", false);
        Scribe_Values.Look(ref adultMinYears, "BodyFluid.AdultMinYears", 16f);
        Scribe_Values.Look(ref nutritionToEnergyFactor, "BodyFluid.NutritionToEnergyFactor", 100f);
        Scribe_Values.Look(ref lactationExtraNutritionBasis, "BodyFluid.LactationExtraNutritionBasis", 150);
        Scribe_Values.Look(ref reabsorbNutritionEnabled, "BodyFluid.ReabsorbNutritionEnabled", true);
        Scribe_Values.Look(ref reabsorbNutritionEfficiency, "BodyFluid.ReabsorbNutritionEfficiency", 0.5f);
        Scribe_Values.Look(ref lactatingGainEnabled, "BodyFluid.LactatingGainEnabled", true);
        Scribe_Values.Look(ref lactatingGainCapModPercent, "BodyFluid.LactatingGainCapModPercent", 0.10f);
        Scribe_Values.Look(ref rjwBreastSizeEnabled, "BodyFluid.RjwBreastSizeEnabled", true);
        Scribe_Values.Look(ref rjwBreastStorageRatio, "BodyFluid.RjwBreastStorageRatio", BreastVolumeMath.DefaultMilkStorageRatio);
        Scribe_Values.Look(ref breastFlowSizeMode, "BodyFluid.BreastFlowSizeMode", BreastFlowSizeMode.SoftSqrt);
        Scribe_Values.Look(ref rjwLustFromNursingEnabled, "BodyFluid.RjwLustFromNursingEnabled", true);
        Scribe_Values.Look(ref rjwSexNeedLactatingBonusEnabled, "BodyFluid.RjwSexNeedLactatingBonusEnabled", true);
        Scribe_Values.Look(ref rjwSexSatisfactionAfterNursingEnabled, "BodyFluid.RjwSexSatisfactionAfterNursingEnabled", true);
        Scribe_Values.Look(ref rjwLactationFertilityFactor, "BodyFluid.RjwLactationFertilityFactor", 0.85f);
        Scribe_Values.Look(ref rjwLactatingInSexDescriptionEnabled, "BodyFluid.RjwLactatingInSexDescriptionEnabled", true);
        Scribe_Values.Look(ref rjwSexAddsLactationBoost, "BodyFluid.RjwSexAddsLactationBoost", false);
        Scribe_Values.Look(ref rjwSexLactationBoostDeltaS, "BodyFluid.RjwSexLactationBoostDeltaS", 0.15f);
        Scribe_Values.Look(ref rjwSexBoostLetdown, "BodyFluid.RjwSexBoostLetdown", false);
        Scribe_Values.Look(ref siblingPartnerNaturalLactationEnabled, "BodyFluid.SiblingPartnerNaturalLactation", true);
        Scribe_Values.Look(ref siblingPartnerNaturalLactationChance, "BodyFluid.SiblingPartnerLactationChance", 0.35f);
        Scribe_Values.Look(ref siblingPartnerFluidAmountMult, "BodyFluid.SiblingPartnerFluidMult", 1.35f);
        ExposeRjwAndBridgeSettings();
        ExposeCumpilationSettings();
        ExposePostLoadDefaults();
    }

    void ExposeRjwAndBridgeSettings()
    {
        Scribe_Values.Look(ref enableRjwBreastVisualSync, "BodyFluid.EnableRjwBreastVisualSync", true);
        Scribe_Values.Look(ref enableBreastAsymmetry, "BodyFluid.EnableBreastAsymmetry", false);
        Scribe_Values.Look(ref enableSexStretchMilkRelief, "BodyFluid.EnableSexStretchMilkRelief", true);
        Scribe_Values.Look(ref allowAnimalMastitis, "BodyFluid.AllowAnimalMastitis", false);
        Scribe_Values.Look(ref enableMilkingPrivacyBridge, "BodyFluid.EnableMilkingPrivacyBridge", true);
        Scribe_Values.Look(ref enableMenstruationFlowBridge, "BodyFluid.EnableMenstruationFlowBridge", true);
        Scribe_Values.Look(ref enableMenstruationMilkBridge, "BodyFluid.EnableMenstruationMilkBridge", true);
        Scribe_Values.Look(ref enableMenstruationFluidsBridge, "BodyFluid.EnableMenstruationFluidsBridge", true);
        Scribe_Values.Look(ref enableMenstruationWashCumflationDrain, "BodyFluid.EnableMenstruationWashCumflationDrain", true);
        Scribe_Values.Look(ref enableDeflateDrainMenstrualCums, "BodyFluid.EnableDeflateDrainMenstrualCums", true);
        Scribe_Values.Look(ref enableGonadzEstrogenFlowBridge, "BodyFluid.EnableGonadzEstrogenFlowBridge", true);
        Scribe_Values.Look(ref enableSexperienceMilkingXp, "BodyFluid.EnableSexperienceMilkingXp", true);
        Scribe_Values.Look(ref enableQuirksLactationBridge, "BodyFluid.EnableQuirksLactationBridge", true);
        Scribe_Values.Look(ref enableHotSpringHygieneBonus, "BodyFluid.EnableHotSpringHygieneBonus", true);
        Scribe_Values.Look(ref useDubsBadHygieneForMastitis, "BodyFluid.UseDubsBadHygieneForMastitis", true);
        Scribe_Values.Look(ref enableDbhThirstBladder, "BodyFluid.EnableDbhThirstBladder", true);
        Scribe_Values.Look(ref enableDbhHotSpringDeep, "BodyFluid.EnableDbhHotSpringDeep", true);
        Scribe_Values.Look(ref enableDbhHygieneFeedback, "BodyFluid.EnableDbhHygieneFeedback", true);
        Scribe_Values.Look(ref enableDbhSewagePush, "BodyFluid.EnableDbhSewagePush", true);
        Scribe_Values.Look(ref enableBuiltInPipeSystem, "BodyFluid.EnableBuiltInPipeSystem", true);
        Scribe_Deep.Look(ref _aciSettings, "BodyFluid.AciSettings");
        _aciSettings ??= new BodyFluid.ACI.ACIModSettings();
        Scribe_Deep.Look(ref _risk, "BodyFluid.MilkRiskSettings");
        if (_risk == null) _risk = new MilkRiskSettings();
        Scribe_Values.Look(ref enableToleranceDynamic, "BodyFluid.EnableToleranceDynamic", false);
        Scribe_Values.Look(ref toleranceDynamicMu, "BodyFluid.ToleranceDynamicMu", 0.03f);
        Scribe_Values.Look(ref toleranceDynamicNu, "BodyFluid.ToleranceDynamicNu", 0.08f);
        Scribe_Values.Look(ref overflowFilthDefName, "BodyFluid.OverflowFilthDefName", "Filth_Vomit");
        Scribe_Values.Look(ref baselineMilkDurationDays, "BodyFluid.BaselineMilkDurationDays", 7f);
        Scribe_Values.Look(ref birthInducedMilkDurationDays, "BodyFluid.BirthInducedMilkDurationDays", 10f);
        Scribe_Values.Look(ref aiPreferHighFullnessTargets, "BodyFluid.AiPreferHighFullnessTargets", true);
        Scribe_Collections.Look(ref raceCanAlwaysLactate, "BodyFluid.RaceCanAlwaysLactate", LookMode.Value);
        raceCanAlwaysLactate ??= new List<string>();
        Scribe_Collections.Look(ref raceCannotLactate, "BodyFluid.RaceCannotLactate", LookMode.Value);
        raceCannotLactate ??= new List<string>();
        Scribe_Values.Look(ref defaultFlowMultiplierForHumanlike, "BodyFluid.DefaultFlowMultiplierForHumanlike", 1f);
        Scribe_Values.Look(ref enablePressureFactor, "BodyFluid.EnablePressureFactor", false);
        Scribe_Values.Look(ref pressureFactorPc, "BodyFluid.PressureFactorPc", 0.85f);
        Scribe_Values.Look(ref pressureFactorB, "BodyFluid.PressureFactorB", 6f);
        Scribe_Values.Look(ref pressureFactorMin, "BodyFluid.PressureFactorMin", 0.02f);
        Scribe_Values.Look(ref enableLetdownReflex, "BodyFluid.EnableLetdownReflex", true);
        Scribe_Values.Look(ref enableBioTaijiResonance, "BodyFluid.EnableBioTaijiResonance", true);
        Scribe_Values.Look(ref letdownReflexDecayLambda, "BodyFluid.LetdownReflexDecayLambda", 0.03f);
        Scribe_Values.Look(ref letdownReflexStimulusDeltaR, "BodyFluid.LetdownReflexStimulusDeltaR", 0.45f);
        Scribe_Values.Look(ref letdownReflexMin, "BodyFluid.LetdownReflexMin", 0.25f);
        Scribe_Values.Look(ref letdownReflexBoostMultiplier, "BodyFluid.LetdownReflexBoostMultiplier", 2f);
        Scribe_Values.Look(ref enableInflammationModel, "BodyFluid.EnableInflammationModel", false);
        Scribe_Values.Look(ref inflammationAlpha, "BodyFluid.InflammationAlpha", 0.1f);
        Scribe_Values.Look(ref inflammationBeta, "BodyFluid.InflammationBeta", 0.15f);
        Scribe_Values.Look(ref inflammationGamma, "BodyFluid.InflammationGamma", 0.2f);
        Scribe_Values.Look(ref inflammationRho, "BodyFluid.InflammationRho", 0.05f);
        Scribe_Values.Look(ref inflammationCrit, "BodyFluid.InflammationCrit", 1f);
        Scribe_Values.Look(ref lactationDecayInflammationEta, "BodyFluid.LactationDecayInflammationEta", 0.1f);
        Scribe_Values.Look(ref enableTissueAdaptation, "BodyFluid.EnableTissueAdaptation", false);
        Scribe_Values.Look(ref adaptationTheta, "BodyFluid.AdaptationTheta", 0.002f);
        Scribe_Values.Look(ref adaptationOmega, "BodyFluid.AdaptationOmega", 0.001f);
        Scribe_Values.Look(ref adaptationCapMaxRatio, "BodyFluid.AdaptationCapMaxRatio", 0.2f);
        Scribe_Values.Look(ref enableMilkQuality, "BodyFluid.EnableMilkQuality", true);
        Scribe_Values.Look(ref enableFluidRecipes, "BodyFluid.EnableFluidRecipes", true);
        Scribe_Values.Look(ref fluidRecipeDefaultHumanMilk, "BodyFluid.FluidRecipeDefaultHumanMilk", false);
        Scribe_Values.Look(ref fluidRecipeDefaultCum, "BodyFluid.FluidRecipeDefaultCum", false);
        Scribe_Values.Look(ref fluidRecipeDefaultGirlCum, "BodyFluid.FluidRecipeDefaultGirlCum", false);
        Scribe_Collections.Look(ref fluidRecipeBlacklist, "BodyFluid.FluidRecipeBlacklist", LookMode.Value);
        fluidRecipeBlacklist ??= new List<string>();
        Scribe_Values.Look(ref enableCumMilkPhysiologyLoop, "BodyFluid.EnableCumMilkPhysiologyLoop", true);
        Scribe_Values.Look(ref enableLactationSocial, "BodyFluid.EnableLactationSocial", true);
        Scribe_Values.Look(ref allowEmergencyWetNursing, "BodyFluid.AllowEmergencyWetNursing", true);
        Scribe_Values.Look(ref enableMilkTheft, "BodyFluid.EnableMilkTheft", true);
        Scribe_Values.Look(ref apparelOverflowMode, "BodyFluid.ApparelOverflowMode", ApparelOverflowMode.WetClothes);
        Scribe_Values.Look(ref enableSlaveMilkingSuppression, "BodyFluid.EnableSlaveMilkingSuppression", false);
        Scribe_Values.Look(ref enablePartnerJealousy, "BodyFluid.EnablePartnerJealousy", true);
        Scribe_Values.Look(ref enableCelebrityMilkPremium, "BodyFluid.EnableCelebrityMilkPremium", true);
        Scribe_Values.Look(ref enableWeatherLactationMods, "BodyFluid.EnableWeatherLactationMods", true);
        Scribe_Values.Look(ref enableWarmMilkDrinkThought, "BodyFluid.EnableWarmMilkDrinkThought", true);
        Scribe_Values.Look(ref milkQualityInflammationWeight, "BodyFluid.MilkQualityInflammationWeight", 0.5f);
        Scribe_Values.Look(ref milkQualityProtectionFactor, "BodyFluid.MilkQualityProtectionFactor", 0.5f);
        Scribe_Values.Look(ref enableFullPoolLetter, "BodyFluid.EnableFullPoolLetter", true);
        Scribe_Values.Look(ref selectedPlaystylePreset, "BodyFluid.SelectedPlaystylePreset", PlaystylePreset.Simple);
        Scribe_Values.Look(ref fertilityUsesStageFactor, "BodyFluid.FertilityUsesStageFactor", false);
        Scribe_Collections.Look(ref raceDrugDeltaSMultiplierByDefName, "BodyFluid.RaceDrugDeltaSMultiplierByDefName", LookMode.Value, LookMode.Value);
        raceDrugDeltaSMultiplierByDefName ??= new Dictionary<string, float>();
    }

    void ExposeCumpilationSettings()
    {
        bool fluidsOverriding = BodyFluid.Compat.MenstruationCompat.IsFluidsOverridingCumpilation;
        if (Scribe.mode == LoadSaveMode.Saving && !fluidsOverriding)
        {
            savedCumpilationEnableCumflation = Cumpilation.Settings.EnableCumflation;
            savedCumpilationEnableStuffing = Cumpilation.Settings.EnableStuffing;
            savedCumpilationLeakEnableFilthGeneration = Cumpilation.Leaking.Settings.EnableFilthGeneration;
            savedCumpilationLeakEnablePrivacy = Cumpilation.Leaking.Settings.EnablePrivacy;
        }

        Scribe_Values.Look(ref savedCumpilationEnableCumflation, "Cumpilation.EnableCumflation", true);
        Scribe_Values.Look(ref Cumpilation.Settings.GlobalCumflationModifier, "Cumpilation.GlobalCumflationModifier", 1.0f);
        Scribe_Values.Look(ref savedCumpilationEnableStuffing, "Cumpilation.EnableStuffing", true);
        Scribe_Values.Look(ref Cumpilation.Settings.GlobalStuffingModifier, "Cumpilation.GlobalStuffingModifier", 1.0f);
        Scribe_Values.Look(ref Cumpilation.Settings.EnableBukkake, "Cumpilation.EnableBukkake", true);
        Scribe_Values.Look(ref Cumpilation.Settings.GlobaleBukkakeModifier, "Cumpilation.GlobalBukkakeModifier", 1.0f);
        Scribe_Values.Look(ref Cumpilation.Settings.EnableBukkakeFaceOverlay, "Cumpilation.EnableBukkakeFaceOverlay", true);
        Scribe_Values.Look(ref Cumpilation.Settings.EnableBukkakeBodyOverlay, "Cumpilation.EnableBukkakeBodyOverlay", true);
        Scribe_Values.Look(ref Cumpilation.Settings.BukkakeOverlayOpacity, "Cumpilation.BukkakeOverlayOpacity", 1f);
        Scribe_Values.Look(ref Cumpilation.Settings.EnableFluidGatheringWhileCleaning, "Cumpilation.EnableFluidGatheringWhileCleaning", true);
        Scribe_Values.Look(ref Cumpilation.Settings.MaxGatheringCheckDistance, "Cumpilation.MaxGatheringCheckDistance", 15.0f);
        Scribe_Values.Look(ref Cumpilation.Settings.EnableProgressingConsumptionThoughts, "Cumpilation.EnableProgressingConsumptionThoughts", false);
        Scribe_Values.Look(ref Cumpilation.Settings.EnableOscillationMechanics, "Cumpilation.EnableOscillationMechanics", true);
        Scribe_Values.Look(ref Cumpilation.Settings.EnableOscillationMechanicsForAnimals, "Cumpilation.EnableOscillationMechanicsForAnimals", false);
        Scribe_Values.Look(ref Cumpilation.Settings.EnableCumpilationDebugLogging, "Cumpilation.EnableDebugLogging", false);
        Scribe_Values.Look(ref savedCumpilationLeakEnableFilthGeneration, "CumpilationLeak.EnableFilthGeneration", true);
        Scribe_Values.Look(ref savedCumpilationLeakEnablePrivacy, "CumpilationLeak.EnablePrivacy", true);
        Scribe_Values.Look(ref Cumpilation.Leaking.Settings.AutoDeflateMinSeverity, "CumpilationLeak.AutoDeflateMinSeverity", 0.4f);
        Scribe_Values.Look(ref Cumpilation.Leaking.Settings.AutoDeflateMaxDistance, "CumpilationLeak.AutoDeflateMaxDistance", 100f);
        Scribe_Values.Look(ref Cumpilation.Leaking.Settings.LeakMult, "CumpilationLeak.LeakMult", 5.0f);
        Scribe_Values.Look(ref Cumpilation.Leaking.Settings.LeakRate, "CumpilationLeak.LeakRate", 1.0f);
        Scribe_Values.Look(ref Cumpilation.Leaking.Settings.DeflateMult, "CumpilationLeak.DeflateMult", 5.0f);
        Scribe_Values.Look(ref Cumpilation.Leaking.Settings.DeflateRate, "CumpilationLeak.DeflateRate", 1.0f);

        if ((Scribe.mode == LoadSaveMode.LoadingVars || Scribe.mode == LoadSaveMode.PostLoadInit) && !fluidsOverriding)
        {
            Cumpilation.Settings.EnableCumflation = savedCumpilationEnableCumflation;
            Cumpilation.Settings.EnableStuffing = savedCumpilationEnableStuffing;
            Cumpilation.Leaking.Settings.EnableFilthGeneration = savedCumpilationLeakEnableFilthGeneration;
            Cumpilation.Leaking.Settings.EnablePrivacy = savedCumpilationLeakEnablePrivacy;
        }
    }

    void ExposePostLoadDefaults()
    {
        Scribe_Deep.Look(ref humanlikeBreastfeed, "BodyFluid.HumanlikeBreastfeed");
        Scribe_Deep.Look(ref animalBreastfeed, "BodyFluid.AnimalBreastfeed");
        Scribe_Deep.Look(ref mechanoidBreastfeed, "BodyFluid.MechanoidBreastfeed");
        Scribe_Collections.Look(ref genes, "BodyFluid.Genes", LookMode.Deep);
        Scribe_Collections.Look(ref namesToProducts, "BodyFluid.NamesToProducts", LookMode.Value, LookMode.Deep);
        Scribe_Collections.Look(ref productsToTags, "BodyFluid.ProductsToTags", LookMode.Value, LookMode.Deep);
        genes ??= new List<Gene_MilkTypeData>();
        namesToProducts ??= new Dictionary<string, RaceMilkType>();
        productsToTags ??= new Dictionary<string, MilkTag>();
        raceCanAlwaysLactate ??= new List<string>();
        raceCannotLactate ??= new List<string>();
        // 数据惰性补齐；Widget 仅在 DoWindowContents 创建，避免与设置窗双路径重复
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            pawnDefs ??= GetMilkablePawns();
            productDefs ??= GetProductDefs();
            humanlikeBreastfeed ??= new HumanlikeBreastfeed();
            animalBreastfeed ??= new AnimalBreastfeed();
            mechanoidBreastfeed ??= new MechanoidBreastfeed();
            adultMinYears = HumanlikeAdultMinYears;
        }
    }

    /// <summary>主菜单打开设置时存档节点可能尚未建立，补上空对象以免空引用。</summary>
    private static void EnsureScribeDeepTypes()
    {
        _risk ??= new MilkRiskSettings();
        humanlikeBreastfeed ??= new HumanlikeBreastfeed();
        animalBreastfeed ??= new AnimalBreastfeed();
        mechanoidBreastfeed ??= new MechanoidBreastfeed();
        genes ??= new List<Gene_MilkTypeData>();
        namesToProducts ??= new Dictionary<string, RaceMilkType>();
        productsToTags ??= new Dictionary<string, MilkTag>();
    }
    /// <summary>写实预设让泌乳生育走阶段系数。手改成自定义后仍跟随最后一次套用的预设。简单和牧场用滑块。</summary>
    internal static bool LactationFertilityUsesVanillaFactor =>
        selectedPlaystylePreset == PlaystylePreset.Realistic
        || (selectedPlaystylePreset == PlaystylePreset.None && fertilityUsesStageFactor);

    internal static float LactationStageFertilityFactor =>
        LactationFertilityUsesVanillaFactor ? VanillaLactationFertilityFactor : 1f;

    /// <summary>预设管辖的玩法与数值，写回共用默认。各预设随后再覆盖自己的差异项。</summary>
    static void ApplyPresetOwnedDefaults()
    {
        lactatingEfficiencyMultiplierPerStack = 1.0f;
        breastfeedTime = 300f;
        milkingWorkTotalBase = 400f;
        milkingCapacityFactor = 0.2f;
        breastfeedCapacityFactor = 0.1f;
        nutritionToEnergyFactor = 100f;
        lactationExtraNutritionBasis = 150;
        reabsorbNutritionEnabled = true;
        reabsorbNutritionEfficiency = 0.5f;
        lactatingGainEnabled = true;
        lactatingGainCapModPercent = 0.10f;
        rjwBreastSizeEnabled = true;
        rjwBreastStorageRatio = BreastVolumeMath.DefaultMilkStorageRatio;
        breastFlowSizeMode = BreastFlowSizeMode.SoftSqrt;
        defaultFlowMultiplierForHumanlike = 1f;
        baselineMilkDurationDays = 7f;
        birthInducedMilkDurationDays = 10f;
        rjwLustFromNursingEnabled = true;
        rjwSexNeedLactatingBonusEnabled = true;
        rjwSexSatisfactionAfterNursingEnabled = true;
        rjwLactationFertilityFactor = 0.85f;
        rjwLactatingInSexDescriptionEnabled = true;
        rjwSexAddsLactationBoost = false;
        rjwSexLactationBoostDeltaS = 0.15f;
        rjwSexBoostLetdown = false;
        enableRjwBreastVisualSync = true;
        enableSexStretchMilkRelief = true;
        enableBreastAsymmetry = false;
        enableCumMilkPhysiologyLoop = true;
        enableLactationSocial = true;
        allowEmergencyWetNursing = true;
        enableMilkTheft = true;
        apparelOverflowMode = ApparelOverflowMode.WetClothes;
        enableSlaveMilkingSuppression = false;
        enablePartnerJealousy = true;
        enableCelebrityMilkPremium = true;
        enableWeatherLactationMods = true;
        enableWarmMilkDrinkThought = true;
        allowAnimalMastitis = false;
        allowMastitis = true;
        mastitisBaseMtbDays = 18f;
        overFullnessRiskMultiplier = 1.5f;
        hygieneRiskMultiplier = 1f;
        allowToleranceAffectMilk = true;
        toleranceFlowImpactExponent = 1f;
        enableToleranceDynamic = false;
        toleranceDynamicMu = 0.03f;
        toleranceDynamicNu = 0.08f;
        mastitisMtbDaysMultiplierHumanlike = 1f;
        mastitisMtbDaysMultiplierAnimal = 1f;
        aiPreferHighFullnessTargets = true;
        enableFullPoolLetter = true;
        enablePressureFactor = false;
        pressureFactorPc = 0.85f;
        pressureFactorB = 6f;
        pressureFactorMin = 0.02f;
        enableLetdownReflex = true;
        enableBioTaijiResonance = true;
        letdownReflexDecayLambda = 0.03f;
        letdownReflexStimulusDeltaR = 0.45f;
        letdownReflexMin = 0.25f;
        letdownReflexBoostMultiplier = 2f;
        enableInflammationModel = false;
        inflammationAlpha = 0.1f;
        inflammationBeta = 0.15f;
        inflammationGamma = 0.2f;
        inflammationRho = 0.05f;
        inflammationCrit = 1f;
        lactationDecayInflammationEta = 0.1f;
        enableTissueAdaptation = false;
        adaptationTheta = 0.002f;
        adaptationOmega = 0.001f;
        adaptationCapMaxRatio = 0.2f;
        enableMilkQuality = true;
        milkQualityInflammationWeight = 0.5f;
        milkQualityProtectionFactor = 0.5f;
        Cumpilation_EnableCumflation = true;
        Cumpilation_GlobalCumflationModifier = 1.0f;
        Cumpilation_EnableStuffing = true;
        Cumpilation_GlobalStuffingModifier = 1.0f;
        Cumpilation_EnableBukkake = true;
        Cumpilation_GlobalBukkakeModifier = 1.0f;
        Cumpilation.Settings.EnableBukkakeFaceOverlay = true;
        Cumpilation.Settings.EnableBukkakeBodyOverlay = true;
        Cumpilation.Settings.BukkakeOverlayOpacity = 1f;
        Cumpilation_EnableFluidGatheringWhileCleaning = true;
        Cumpilation_MaxGatheringCheckDistance = 15.0f;
        Cumpilation_EnableProgressingConsumptionThoughts = false;
        Cumpilation_EnableOscillationMechanics = false;
        Cumpilation_EnableOscillationMechanicsForAnimals = false;
        CumpilationLeak_EnableFilthGeneration = true;
        CumpilationLeak_AutoDeflateMinSeverity = 0.4f;
        CumpilationLeak_AutoDeflateMaxDistance = 100f;
        CumpilationLeak_LeakMult = 5.0f;
        CumpilationLeak_LeakRate = 1.0f;
        CumpilationLeak_DeflateMult = 5.0f;
        CumpilationLeak_DeflateRate = 1.0f;
    }

    /// <summary>挤奶/吸奶的平坦产出倍率，与 Severity 无关。默认 1.0。</summary>
    internal static float GetLactatingStackYieldMultiplier(Pawn pawn)
    {
        _ = pawn;
        return Mathf.Max(0f, lactatingEfficiencyMultiplierPerStack);
    }

    /// <summary>一剂写入的回乳储备。有耐受字段时乘 E_tol；豁免时按 1。baselineOverride&gt;0 时覆盖全局/药默认。</summary>
    internal static float ComputeDoseReserveDays(
        Pawn pawn,
        float rawSeverity,
        float toleranceBefore,
        bool ignoreTolerance,
        float baselineOverride = -1f)
    {
        float baseline = baselineOverride > 0f ? baselineOverride : baselineMilkDurationDays;
        float tol = ignoreTolerance ? 1f : GetProlactinToleranceFactor(toleranceBefore);
        float race = GetRaceDrugDeltaSMultiplier(pawn);
        return BodyFluid.Data.LactationHormoneMath.DoseReserveDays(baseline, rawSeverity, tol, race);
    }

    /// <summary>玩法预设公共主干：先把管辖字段全部写回默认，再由各预设覆盖差异。</summary>
    static void ApplyCommonPlaystyleDefaults()
    {
        ApplyPresetOwnedDefaults();
    }

    /// <summary>推荐预设：简单——双池 + 产主 + 膨胀/收集主干；四层外围与 Oscillation/细心情关闭；乳腺炎较标准更缓。</summary>
    public static void ApplyPresetSimple(bool showMessage = true)
        => ApplyPlaystylePreset(PlaystylePreset.Simple, fourLayer: false, toleranceDynamic: false,
            sexBoostLetdown: false, sexAddsBoost: false, animalMastitis: false, mastitisMtbDays: 30f,
            oscillation: false, fertilityStage: false, "BodyFluid.PresetSimpleApplied", showMessage);

    /// <summary>推荐预设：写实——四层模型 + 高潮液波动（仅人）+ 性爱促泌。</summary>
    public static void ApplyPresetRealistic(bool showMessage = true)
        => ApplyPlaystylePreset(PlaystylePreset.Realistic, fourLayer: true, toleranceDynamic: true,
            sexBoostLetdown: true, sexAddsBoost: true, animalMastitis: false, mastitisMtbDays: null,
            oscillation: true, fertilityStage: true, "BodyFluid.PresetRealisticApplied", showMessage);

    /// <summary>推荐预设：牧场/工业——四层关闭；优先高满度挤奶、动物乳腺炎开；性爱→R 关；Oscillation 关。</summary>
    public static void ApplyPresetRanch()
        => ApplyPlaystylePreset(PlaystylePreset.Ranch, fourLayer: false, toleranceDynamic: false,
            sexBoostLetdown: false, sexAddsBoost: false, animalMastitis: true, mastitisMtbDays: null,
            oscillation: false, fertilityStage: false, "BodyFluid.PresetRanchApplied", showMessage: true);

    static void ApplyPlaystylePreset(
        PlaystylePreset preset,
        bool fourLayer,
        bool toleranceDynamic,
        bool sexBoostLetdown,
        bool sexAddsBoost,
        bool animalMastitis,
        float? mastitisMtbDays,
        bool oscillation,
        bool fertilityStage,
        string messageKey,
        bool showMessage)
    {
        ApplyCommonPlaystyleDefaults();
        SetFourLayerEnabled(fourLayer);
        if (preset == PlaystylePreset.Simple)
        {
            enableLetdownReflex = true;
            enableMilkQuality = true;
        }
        enableToleranceDynamic = toleranceDynamic;
        rjwSexBoostLetdown = sexBoostLetdown;
        rjwSexAddsLactationBoost = sexAddsBoost;
        enableRjwBreastVisualSync = true;
        enableSexStretchMilkRelief = true;
        enableBreastAsymmetry = preset == PlaystylePreset.Realistic;
        Cumpilation_EnableOscillationMechanics = oscillation;
        Cumpilation_EnableOscillationMechanicsForAnimals = false;
        allowAnimalMastitis = animalMastitis;
        if (mastitisMtbDays.HasValue)
            mastitisBaseMtbDays = mastitisMtbDays.Value;
        aiPreferHighFullnessTargets = true;
        selectedPlaystylePreset = preset;
        fertilityUsesStageFactor = fertilityStage;
        NotePresetApplied();
        if (showMessage)
            Messages.Message(messageKey.Translate(), MessageTypeDefOf.TaskCompletion, false);
    }

    /// <summary>恢复全部核心数值与菜单开关为初始默认（等同重新套用简单预设并重置杂项开关）。</summary>
    public static void RestoreDefaults()
    {
        adultMinYears = AdultMinYearsFloor;
        femaleAnimalAdultAlwaysLactating = false;
        showMechOptions = true;
        showColonistOptions = true;
        showSlaveOptions = true;
        showPrisonerOptions = true;
        showAnimalOptions = true;
        showMiscOptions = true;
        forceChineseKinshipLabels = false;
        overflowFilthDefName = "Filth_Vomit";
        enableFluidRecipes = true;
        fluidRecipeDefaultHumanMilk = false;
        fluidRecipeDefaultCum = false;
        fluidRecipeDefaultGirlCum = false;
        siblingPartnerNaturalLactationEnabled = true;
        siblingPartnerNaturalLactationChance = 0.35f;
        siblingPartnerFluidAmountMult = 1.35f;
        CumpilationLeak_EnablePrivacy = true;
        ApplyPresetSimple(showMessage: false);
        Messages.Message("BodyFluid.PresetDefaultsRestored".Translate(), MessageTypeDefOf.TaskCompletion, false);
    }

    static void SetFourLayerEnabled(bool on)
    {
        enablePressureFactor = on;
        enableLetdownReflex = on;
        enableInflammationModel = on;
        enableTissueAdaptation = on;
        enableMilkQuality = on;
    }
}


/// <summary>建议 13：乳腺炎/风险与耐受相关设置分组，便于序列化与 UI。</summary>
public class MilkRiskSettings : IExposable
{
    public bool allowMastitis = true;
    public float mastitisBaseMtbDays = 30f;
    public float overFullnessRiskMultiplier = 1.5f;
    public float hygieneRiskMultiplier = 1f;
    public bool allowToleranceAffectMilk = true;
    public float toleranceFlowImpactExponent = 1f;
    /// <summary>建议 8：人形/动物乳腺炎 MTB 乘数，便于区分平衡。</summary>
    public float mastitisMtbDaysMultiplierHumanlike = 1f;
    public float mastitisMtbDaysMultiplierAnimal = 1f;

    public void ExposeData()
    {
        Scribe_Values.Look(ref allowMastitis, "BodyFluid.AllowMastitis", true);
        Scribe_Values.Look(ref mastitisBaseMtbDays, "BodyFluid.MastitisBaseMtbDays", 30f);
        Scribe_Values.Look(ref overFullnessRiskMultiplier, "BodyFluid.OverFullnessRiskMultiplier", 1.5f);
        Scribe_Values.Look(ref hygieneRiskMultiplier, "BodyFluid.HygieneRiskMultiplier", 1f);
        Scribe_Values.Look(ref allowToleranceAffectMilk, "BodyFluid.AllowToleranceAffectMilk", true);
        Scribe_Values.Look(ref toleranceFlowImpactExponent, "BodyFluid.ToleranceFlowImpactExponent", 1f);
        Scribe_Values.Look(ref mastitisMtbDaysMultiplierHumanlike, "BodyFluid.MastitisMtbDaysMultiplierHumanlike", 1f);
        Scribe_Values.Look(ref mastitisMtbDaysMultiplierAnimal, "BodyFluid.MastitisMtbDaysMultiplierAnimal", 1f);
    }
}
