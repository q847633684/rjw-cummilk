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

internal partial class EqualMilkingSettings : ModSettings
{

    private static Dictionary<string, RaceMilkType> namesToProducts = new();
    private static Dictionary<string, MilkTag> productsToTags = new();
    public static float lactatingEfficiencyMultiplierPerStack = 1.25f;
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
    /// <summary>乳房容量系数：左右乳容量 = RJW Severity × 本系数，2=默认，与泌乳效率等可调项对应。</summary>
    public static float rjwBreastCapacityCoefficient = 2f;
    public static bool rjwLustFromNursingEnabled = true;
    public static bool rjwSexNeedLactatingBonusEnabled = true;
    public static bool rjwSexSatisfactionAfterNursingEnabled = true;
    public static float rjwLactationFertilityFactor = 0.85f; // 简单/牧场：泌乳期怀孕概率乘数 (0~1)
    /// <summary>原版 Lactating 阶段的 fertilityFactor。写实预设用它，RJW 在原版怀孕开启时读生育属性。</summary>
    public const float VanillaLactationFertilityFactor = 0.05f;
    public static bool rjwLactatingInSexDescriptionEnabled = true;
    /// <summary>3.2：性行为后为泌乳参与者增加少量池进水（ΔL），可选。慎用：会抬 L。</summary>
    public static bool rjwSexAddsLactationBoost = false;
    public static float rjwSexLactationBoostDeltaS = 0.15f;
    /// <summary>性行为结束后仅抬喷乳反射 R（不改 L）；需同时开启 enableLetdownReflex。</summary>
    public static bool rjwSexBoostLetdown = false;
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
    private static MilkCum.ACI.Core.Mod.ACIModSettings _aciSettings;
    public static MilkCum.ACI.Core.Mod.ACIModSettings AciSettings => _aciSettings ??= new MilkCum.ACI.Core.Mod.ACIModSettings();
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
    // 基准泌乳持续天数（药物诱发）：参与 L 衰减计算，单次剂量 L≈0.5 时剩余天数 ≈ 本值；默认约 5 日。
    public static float baselineMilkDurationDays = 5f;
    // 基准泌乳持续天数（出生诱发）：参与 L 衰减计算，单次剂量 L≈0.5 时剩余天数 ≈ 本值；默认 10，改为 15 可得约 15 日。
    public static float birthInducedMilkDurationDays = 10f;
    /// <summary>催乳素单剂在 XML 中对耐受 Hediff 的 Severity 增量（与 Lactating 同剂叠加一致，默认 0.044）；改 XML 时需同步。</summary>
    public static float ProlactinToleranceGainPerDose = 0.044f;

    /// <summary>药物泌乳衰减用有效 B_T：由 baselineMilkDurationDays 反推，使单次剂量（L≈0.5、E=1）时剩余天数 ≈ 基准天数。D=0.5/baseline ⇒ B_T_eff=1/(0.5/baseline−k×0.5)。</summary>
    public static float GetEffectiveBaseValueTForDecay()
    {
        float baseline = baselineMilkDurationDays;
        if (baseline <= 0f) return PoolModelConstants.BaseValueT;
        float denom = 0.5f / baseline - PoolModelConstants.NegativeFeedbackK * 0.5f;
        if (denom <= 0.01f) return 100f;
        return 1f / denom;
    }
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
    /// <summary>四层模型（阶段3）：有效驱动力 D_eff = L·H(L)。H(L)=1−exp(−a·L)；若 L_ref>0 则用参考值归一：D_eff = L·(1−e^{-aL})/(1−e^{-aL_ref})，尾期更平滑。</summary>
    public static float GetEffectiveDrive(float L)
    {
        if (!enableHormoneSaturation || L <= 0f) return L;
        float a = Mathf.Clamp(hormoneSaturationA, 0.1f, 3f);
        float H = 1f - Mathf.Exp(-a * L);
        float lRef = Mathf.Max(0f, hormoneSaturationLRef);
        if (lRef >= 0.01f)
        {
            float denom = 1f - Mathf.Exp(-a * lRef);
            if (denom >= 1E-6f)
                H /= denom;
        }
        return L * H;
    }
    // 挤奶工作：是否优先选择满度更高的目标（殖民者会先挤更满的）
    public static bool aiPreferHighFullnessTargets = true;
    // 种族覆盖：白名单（defName 在此列表中视为可产奶）、黑名单（defName 在此列表中视为不可产奶）
    public static List<string> raceCanAlwaysLactate = new();
    public static List<string> raceCannotLactate = new();
    // 全局流速倍率（字段名历史遗留含 Humanlike，实际对人形与动物均生效；2 = 单次剂量约 1 日灌满）
    public static float defaultFlowMultiplierForHumanlike = 2f;
    // 四层模型（阶段1）：压力软抑制。启用时流速乘 PressureFactor(P)；带下限 Logistic，默认 Pc=0.85、k=6、f_min=0.02，抑制约在膨胀阶段（P≈0.83～1）开始。
    public static bool enablePressureFactor = false;
    public static float pressureFactorPc = 0.85f;
    public static float pressureFactorB = 6f;
    /// <summary>压力曲线下限 f_min：满池时生产倍率不低于此值，永不归零。推荐 0.02～0.15。</summary>
    public static float pressureFactorMin = 0.02f;
    // 四层模型（阶段1）：喷乳反射 R。启用时流速乘 R；R 每 60 tick 指数衰减，挤奶/吸奶时升高。
    public static bool enableLetdownReflex = false;
    /// <summary>喷乳反射衰减率 λ（每分钟）；R_new = R × exp(-λ×Δt)。</summary>
    public static float letdownReflexDecayLambda = 0.03f;
    /// <summary>挤奶/吸奶时 R 的增量 ΔR，Clamp 后 R≤1。</summary>
    public static float letdownReflexStimulusDeltaR = 0.45f;
    /// <summary>喷乳反射 R 的下限：R 衰减不低于此值，避免「不挤奶则产奶效率归零」；0=允许归零。当启用加成倍率时 R 可衰减到 0。</summary>
    public static float letdownReflexMin = 0.25f;
    /// <summary>喷乳反射加成倍率：吸奶/挤奶后进水量 = 基础 × (1 + R×(本值-1))，R=1 时为本值倍（1.5~2.5），R=0 时为 1 倍；维持时间由 R 衰减速度决定。≤1 时按旧逻辑（流速×R，且受 R 下限约束）。</summary>
    public static float letdownReflexBoostMultiplier = 2f;
    // 四层模型（阶段2）：炎症 I(t)。启用时每 60 tick 更新 I；I>I_crit 触发乳腺炎；L 衰减加 η·I。
    public static bool enableInflammationModel = false;
    public static float inflammationAlpha = 0.1f;
    public static float inflammationBeta = 0.15f;
    public static float inflammationGamma = 0.2f;
    public static float inflammationRho = 0.05f;
    public static float inflammationCrit = 1f;
    /// <summary>炎症对 L 衰减的抑制因子 η：D += η·I。</summary>
    public static float lactationDecayInflammationEta = 0.1f;
    // 四层模型（阶段2）：挤奶/吸奶时 L 微幅刺激（带上限，防无限循环）。
    public static float milkingLStimulusPerEvent = 0.03f;
    public static float milkingLStimulusCapPerEvent = 0.05f;
    public static float milkingLStimulusCapPerDay = 0.2f;
    // 四层模型（阶段3）：激素饱和 H(L)=1−exp(−a·L)，D_eff=L·H(L)。启用时流速由 D_eff 驱动，低 L 低产、高 L 饱和。
    public static bool enableHormoneSaturation = false;
    /// <summary>H(L) 饱和系数 a；建议 0.5～1.5。</summary>
    public static float hormoneSaturationA = 1f;
    /// <summary>参考 L 归一：D_eff = L·(1−e^{-aL})/(1−e^{-aL_ref})，使尾期更平滑；≤0 时不归一。</summary>
    public static float hormoneSaturationLRef = 1f;
    // 四层模型（阶段3.2）：组织适应。长期高 P 扩容、长期低 P 回缩；dF_max/dt = θ·max(P−0.85,0) − ω·(1−P)，每 60 tick 更新，叠加到基础容量上。
    public static bool enableTissueAdaptation = false;
    /// <summary>扩容率 θ（每游戏日）；P 大于 0.85 时容量增加。</summary>
    public static float adaptationTheta = 0.002f;
    /// <summary>回缩率 ω（每游戏日）；P 小于 1 时容量减少。</summary>
    public static float adaptationOmega = 0.001f;
    /// <summary>适应容量上限：不超过基础容量的此比例（如 0.2=20%）。</summary>
    public static float adaptationCapMaxRatio = 0.2f;
    // 四层模型（阶段3.3）：乳汁质量 MilkQuality = f(Hunger, I)。启用时：质量高→乳腺炎阈值提高；可选在 UI 显示。
    public static bool enableMilkQuality = false;
    /// <summary>Cum×Milk 双向生理：Cumflation/精液制品微促泌乳；长期高压反哺性欲。默认开。</summary>
    public static bool enableCumMilkPhysiologyLoop = true;
    /// <summary>Batch 2：房间氛围 / 陪护 / 代哺 / 茶话 / 照护 / 依恋 / 主题崩溃。默认开。</summary>
    public static bool enableLactationSocial = true;
    /// <summary>紧急代哺：生母不可哺时允许其他泌乳者代喂。默认开。</summary>
    public static bool allowEmergencyWetNursing = true;
    /// <summary>仓库偷喝高品质盖章奶小剧场。默认开。</summary>
    public static bool enableMilkTheft = true;
    /// <summary>炎症对质量的抑制系数；质量 ∝ (1 − 本值×I)，I 大则质量降。</summary>
    public static float milkQualityInflammationWeight = 0.5f;
    /// <summary>质量对乳腺炎阈值的保护系数；有效 I_crit = I_crit×(1 + 本值×MilkQuality)。</summary>
    public static float milkQualityProtectionFactor = 0.5f;
    // 3.3 满池事件：满池过久（约 1 天）时是否发信提醒
    public static bool enableFullPoolLetter = true;

    /// <summary>玩法预设：三选一（非复选）。None=未选/已手改。</summary>
    public enum PlaystylePreset : byte { None = 0, Simple = 1, Realistic = 2, Ranch = 3 }
    public static PlaystylePreset selectedPlaystylePreset = PlaystylePreset.Simple;
    // 3.3 动物差异化：种族 defName 对应药物进水倍率（未列出的种族为 1）。与参数联动表一致。
    public static List<string> raceDrugDeltaSMultiplierDefNames = new();
    public static List<float> raceDrugDeltaSMultiplierValues = new();
    // Cumpilation：真实存储是 Cumpilation.Settings / Leaking.Settings 的字段（外部模组按字段写入）。
    public static bool Cumpilation_EnableCumflation { get => Cumpilation.Settings.EnableCumflation; set => Cumpilation.Settings.EnableCumflation = value; }
    public static float Cumpilation_GlobalCumflationModifier { get => Cumpilation.Settings.GlobalCumflationModifier; set => Cumpilation.Settings.GlobalCumflationModifier = value; }
    public static bool Cumpilation_EnableStuffing { get => Cumpilation.Settings.EnableStuffing; set => Cumpilation.Settings.EnableStuffing = value; }
    public static float Cumpilation_GlobalStuffingModifier { get => Cumpilation.Settings.GlobalStuffingModifier; set => Cumpilation.Settings.GlobalStuffingModifier = value; }
    public static bool Cumpilation_EnableBukkake { get => Cumpilation.Settings.EnableBukkake; set => Cumpilation.Settings.EnableBukkake = value; }
    public static float Cumpilation_GlobalBukkakeModifier { get => Cumpilation.Settings.GlobaleBukkakeModifier; set => Cumpilation.Settings.GlobaleBukkakeModifier = value; }
    public static bool Cumpilation_EnableFluidGatheringWhileCleaning { get => Cumpilation.Settings.EnableFluidGatheringWhileCleaning; set => Cumpilation.Settings.EnableFluidGatheringWhileCleaning = value; }
    public static float Cumpilation_MaxGatheringCheckDistance { get => Cumpilation.Settings.MaxGatheringCheckDistance; set => Cumpilation.Settings.MaxGatheringCheckDistance = value; }
    public static bool Cumpilation_EnableProgressingConsumptionThoughts { get => Cumpilation.Settings.EnableProgressingConsumptionThoughts; set => Cumpilation.Settings.EnableProgressingConsumptionThoughts = value; }
    public static bool Cumpilation_EnableOscillationMechanics { get => Cumpilation.Settings.EnableOscillationMechanics; set => Cumpilation.Settings.EnableOscillationMechanics = value; }
    public static bool Cumpilation_EnableOscillationMechanicsForAnimals { get => Cumpilation.Settings.EnableOscillationMechanicsForAnimals; set => Cumpilation.Settings.EnableOscillationMechanicsForAnimals = value; }
    public static bool Cumpilation_EnableDebugLogging { get => Cumpilation.Settings.EnableCumpilationDebugLogging; set => Cumpilation.Settings.EnableCumpilationDebugLogging = value; }
    public static bool CumpilationLeak_EnableFilthGeneration { get => Cumpilation.Leaking.Settings.EnableFilthGeneration; set => Cumpilation.Leaking.Settings.EnableFilthGeneration = value; }
    public static bool CumpilationLeak_EnableAutoDeflateClean { get => Cumpilation.Leaking.Settings.EnableAutoDeflateClean; set => Cumpilation.Leaking.Settings.EnableAutoDeflateClean = value; }
    public static bool CumpilationLeak_EnableAutoDeflateDirty { get => Cumpilation.Leaking.Settings.EnableAutoDeflateDirty; set => Cumpilation.Leaking.Settings.EnableAutoDeflateDirty = value; }
    public static bool CumpilationLeak_EnablePrivacy { get => Cumpilation.Leaking.Settings.EnablePrivacy; set => Cumpilation.Leaking.Settings.EnablePrivacy = value; }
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
        Scribe_Values.Look(ref lactatingEfficiencyMultiplierPerStack, "EM.LactatingEfficiencyMultiplierPerStack", 1.25f);
        Scribe_Values.Look(ref breastfeedTime, "EM.BreastfeedTime", 300f);
        Scribe_Values.Look(ref milkingWorkTotalBase, "EM.MilkingWorkTotalBase", 400f);
        Scribe_Values.Look(ref milkingCapacityFactor, "EM.MilkingCapacityFactor", 0.2f);
        Scribe_Values.Look(ref breastfeedCapacityFactor, "EM.BreastfeedCapacityFactor", 0.1f);
        Scribe_Values.Look(ref femaleAnimalAdultAlwaysLactating, "EM.FemaleAnimalAdultAlwaysLactating", false);
        Scribe_Values.Look(ref showMechOptions, "EM.ShowMechOptions", true);
        Scribe_Values.Look(ref showColonistOptions, "EM.ShowColonistOptions", true);
        Scribe_Values.Look(ref showSlaveOptions, "EM.ShowSlaveOptions", true);
        Scribe_Values.Look(ref showPrisonerOptions, "EM.ShowPrisonerOptions", true);
        Scribe_Values.Look(ref showAnimalOptions, "EM.ShowAnimalOptions", true);
        Scribe_Values.Look(ref showMiscOptions, "EM.ShowMiscOptions", true);
        Scribe_Values.Look(ref forceChineseKinshipLabels, "EM.ForceChineseKinshipLabels", false);
        Scribe_Values.Look(ref nutritionToEnergyFactor, "EM.NutritionToEnergyFactor", 100f);
        Scribe_Values.Look(ref lactationExtraNutritionBasis, "EM.LactationExtraNutritionFactor", 150);
        Scribe_Values.Look(ref reabsorbNutritionEnabled, "EM.ReabsorbNutritionEnabled", true);
        Scribe_Values.Look(ref reabsorbNutritionEfficiency, "EM.ReabsorbNutritionEfficiency", 0.5f);
        Scribe_Values.Look(ref lactatingGainEnabled, "EM.LactatingGainEnabled", true);
        Scribe_Values.Look(ref lactatingGainCapModPercent, "EM.LactatingGainCapModPercent", 0.10f);
        Scribe_Values.Look(ref rjwBreastSizeEnabled, "EM.RjwBreastSizeEnabled", true);
        Scribe_Values.Look(ref rjwBreastCapacityCoefficient, "EM.RjwBreastCapacityCoefficient", 2f);
        Scribe_Values.Look(ref rjwLustFromNursingEnabled, "EM.RjwLustFromNursingEnabled", true);
        Scribe_Values.Look(ref rjwSexNeedLactatingBonusEnabled, "EM.RjwSexNeedLactatingBonusEnabled", true);
        Scribe_Values.Look(ref rjwSexSatisfactionAfterNursingEnabled, "EM.RjwSexSatisfactionAfterNursingEnabled", true);
        Scribe_Values.Look(ref rjwLactationFertilityFactor, "EM.RjwLactationFertilityFactor", 0.85f);
        Scribe_Values.Look(ref rjwLactatingInSexDescriptionEnabled, "EM.RjwLactatingInSexDescriptionEnabled", true);
        Scribe_Values.Look(ref rjwSexAddsLactationBoost, "EM.RjwSexAddsLactationBoost", false);
        Scribe_Values.Look(ref rjwSexLactationBoostDeltaS, "EM.RjwSexLactationBoostDeltaS", 0.15f);
        Scribe_Values.Look(ref rjwSexBoostLetdown, "EM.RjwSexBoostLetdown", false);
        Scribe_Values.Look(ref allowAnimalMastitis, "EM.AllowAnimalMastitis", false);
        Scribe_Values.Look(ref enableMilkingPrivacyBridge, "EM.EnableMilkingPrivacyBridge", true);
        Scribe_Values.Look(ref enableMenstruationFlowBridge, "EM.EnableMenstruationFlowBridge", true);
        Scribe_Values.Look(ref enableMenstruationMilkBridge, "EM.EnableMenstruationMilkBridge", true);
        Scribe_Values.Look(ref enableMenstruationFluidsBridge, "EM.EnableMenstruationFluidsBridge", true);
        Scribe_Values.Look(ref enableMenstruationWashCumflationDrain, "EM.EnableMenstruationWashCumflationDrain", true);
        Scribe_Values.Look(ref enableDeflateDrainMenstrualCums, "EM.EnableDeflateDrainMenstrualCums", true);
        Scribe_Values.Look(ref enableGonadzEstrogenFlowBridge, "EM.EnableGonadzEstrogenFlowBridge", true);
        Scribe_Values.Look(ref enableSexperienceMilkingXp, "EM.EnableSexperienceMilkingXp", true);
        Scribe_Values.Look(ref enableQuirksLactationBridge, "EM.EnableQuirksLactationBridge", true);
        Scribe_Values.Look(ref enableHotSpringHygieneBonus, "EM.EnableHotSpringHygieneBonus", true);
        Scribe_Values.Look(ref useDubsBadHygieneForMastitis, "EM.UseDubsBadHygieneForMastitis", true);
        Scribe_Values.Look(ref enableDbhThirstBladder, "EM.EnableDbhThirstBladder", true);
        Scribe_Values.Look(ref enableDbhHotSpringDeep, "EM.EnableDbhHotSpringDeep", true);
        Scribe_Values.Look(ref enableDbhHygieneFeedback, "EM.EnableDbhHygieneFeedback", true);
        Scribe_Values.Look(ref enableDbhSewagePush, "EM.EnableDbhSewagePush", true);
        Scribe_Values.Look(ref enableBuiltInPipeSystem, "EM.EnableBuiltInPipeSystem", true);
        Scribe_Deep.Look(ref _aciSettings, "EM.AciSettings");
        _aciSettings ??= new MilkCum.ACI.Core.Mod.ACIModSettings();
        Scribe_Deep.Look(ref _risk, "EM.MilkRiskSettings");
        if (_risk == null) _risk = new MilkRiskSettings();
        Scribe_Values.Look(ref enableToleranceDynamic, "EM.EnableToleranceDynamic", false);
        Scribe_Values.Look(ref toleranceDynamicMu, "EM.ToleranceDynamicMu", 0.03f);
        Scribe_Values.Look(ref toleranceDynamicNu, "EM.ToleranceDynamicNu", 0.08f);
        Scribe_Values.Look(ref overflowFilthDefName, "EM.OverflowFilthDefName", "Filth_Vomit");
        Scribe_Values.Look(ref baselineMilkDurationDays, "EM.BaselineMilkDurationDays", 5f);
        Scribe_Values.Look(ref birthInducedMilkDurationDays, "EM.BirthInducedMilkDurationDays", 10f);
        Scribe_Values.Look(ref aiPreferHighFullnessTargets, "EM.AiPreferHighFullnessTargets", true);
        Scribe_Collections.Look(ref raceCanAlwaysLactate, "EM.RaceCanAlwaysLactate", LookMode.Value);
        Scribe_Collections.Look(ref raceCannotLactate, "EM.RaceCannotLactate", LookMode.Value);
        Scribe_Values.Look(ref defaultFlowMultiplierForHumanlike, "EM.DefaultFlowMultiplierForHumanlike", 2f);
        Scribe_Values.Look(ref enablePressureFactor, "EM.EnablePressureFactor", false);
        Scribe_Values.Look(ref pressureFactorPc, "EM.PressureFactorPc", 0.85f);
        Scribe_Values.Look(ref pressureFactorB, "EM.PressureFactorB", 6f);
        Scribe_Values.Look(ref pressureFactorMin, "EM.PressureFactorMin", 0.02f);
        Scribe_Values.Look(ref enableLetdownReflex, "EM.EnableLetdownReflex", false);
        Scribe_Values.Look(ref letdownReflexDecayLambda, "EM.LetdownReflexDecayLambda", 0.03f);
        Scribe_Values.Look(ref letdownReflexStimulusDeltaR, "EM.LetdownReflexStimulusDeltaR", 0.45f);
        Scribe_Values.Look(ref letdownReflexMin, "EM.LetdownReflexMin", 0.25f);
        Scribe_Values.Look(ref letdownReflexBoostMultiplier, "EM.LetdownReflexBoostMultiplier", 2f);
        Scribe_Values.Look(ref enableInflammationModel, "EM.EnableInflammationModel", false);
        Scribe_Values.Look(ref inflammationAlpha, "EM.InflammationAlpha", 0.1f);
        Scribe_Values.Look(ref inflammationBeta, "EM.InflammationBeta", 0.15f);
        Scribe_Values.Look(ref inflammationGamma, "EM.InflammationGamma", 0.2f);
        Scribe_Values.Look(ref inflammationRho, "EM.InflammationRho", 0.05f);
        Scribe_Values.Look(ref inflammationCrit, "EM.InflammationCrit", 1f);
        Scribe_Values.Look(ref lactationDecayInflammationEta, "EM.LactationDecayInflammationEta", 0.1f);
        Scribe_Values.Look(ref milkingLStimulusPerEvent, "EM.MilkingLStimulusPerEvent", 0.03f);
        Scribe_Values.Look(ref milkingLStimulusCapPerEvent, "EM.MilkingLStimulusCapPerEvent", 0.05f);
        Scribe_Values.Look(ref milkingLStimulusCapPerDay, "EM.MilkingLStimulusCapPerDay", 0.2f);
        Scribe_Values.Look(ref enableHormoneSaturation, "EM.EnableHormoneSaturation", false);
        Scribe_Values.Look(ref hormoneSaturationA, "EM.HormoneSaturationA", 1f);
        Scribe_Values.Look(ref hormoneSaturationLRef, "EM.HormoneSaturationLRef", 1f);
        Scribe_Values.Look(ref enableTissueAdaptation, "EM.EnableTissueAdaptation", false);
        Scribe_Values.Look(ref adaptationTheta, "EM.AdaptationTheta", 0.002f);
        Scribe_Values.Look(ref adaptationOmega, "EM.AdaptationOmega", 0.001f);
        Scribe_Values.Look(ref adaptationCapMaxRatio, "EM.AdaptationCapMaxRatio", 0.2f);
        Scribe_Values.Look(ref enableMilkQuality, "EM.EnableMilkQuality", false);
        Scribe_Values.Look(ref enableCumMilkPhysiologyLoop, "EM.EnableCumMilkPhysiologyLoop", true);
        Scribe_Values.Look(ref enableLactationSocial, "EM.EnableLactationSocial", true);
        Scribe_Values.Look(ref allowEmergencyWetNursing, "EM.AllowEmergencyWetNursing", true);
        Scribe_Values.Look(ref enableMilkTheft, "EM.EnableMilkTheft", true);
        Scribe_Values.Look(ref milkQualityInflammationWeight, "EM.MilkQualityInflammationWeight", 0.5f);
        Scribe_Values.Look(ref milkQualityProtectionFactor, "EM.MilkQualityProtectionFactor", 0.5f);
        Scribe_Values.Look(ref enableFullPoolLetter, "EM.EnableFullPoolLetter", true);
        Scribe_Values.Look(ref selectedPlaystylePreset, "EM.SelectedPlaystylePreset", PlaystylePreset.Simple);
        Scribe_Collections.Look(ref raceDrugDeltaSMultiplierDefNames, "EM.RaceDrugDeltaSMultiplierDefNames", LookMode.Value);
        Scribe_Collections.Look(ref raceDrugDeltaSMultiplierValues, "EM.RaceDrugDeltaSMultiplierValues", LookMode.Value);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            raceDrugDeltaSMultiplierDefNames ??= new List<string>();
            raceDrugDeltaSMultiplierValues ??= new List<float>();
        }
        Scribe_Values.Look(ref Cumpilation.Settings.EnableCumflation, "Cumpilation.EnableCumflation", true);
        Scribe_Values.Look(ref Cumpilation.Settings.GlobalCumflationModifier, "Cumpilation.GlobalCumflationModifier", 1.0f);
        Scribe_Values.Look(ref Cumpilation.Settings.EnableStuffing, "Cumpilation.EnableStuffing", true);
        Scribe_Values.Look(ref Cumpilation.Settings.GlobalStuffingModifier, "Cumpilation.GlobalStuffingModifier", 1.0f);
        Scribe_Values.Look(ref Cumpilation.Settings.EnableBukkake, "Cumpilation.EnableBukkake", true);
        Scribe_Values.Look(ref Cumpilation.Settings.GlobaleBukkakeModifier, "Cumpilation.GlobalBukkakeModifier", 1.0f);
        Scribe_Values.Look(ref Cumpilation.Settings.EnableFluidGatheringWhileCleaning, "Cumpilation.EnableFluidGatheringWhileCleaning", true);
        Scribe_Values.Look(ref Cumpilation.Settings.MaxGatheringCheckDistance, "Cumpilation.MaxGatheringCheckDistance", 15.0f);
        Scribe_Values.Look(ref Cumpilation.Settings.EnableProgressingConsumptionThoughts, "Cumpilation.EnableProgressingConsumptionThoughts", false);
        Scribe_Values.Look(ref Cumpilation.Settings.EnableOscillationMechanics, "Cumpilation.EnableOscillationMechanics", false);
        Scribe_Values.Look(ref Cumpilation.Settings.EnableOscillationMechanicsForAnimals, "Cumpilation.EnableOscillationMechanicsForAnimals", false);
        Scribe_Values.Look(ref Cumpilation.Settings.EnableCumpilationDebugLogging, "Cumpilation.EnableDebugLogging", false);
        Scribe_Values.Look(ref Cumpilation.Leaking.Settings.EnableFilthGeneration, "CumpilationLeak.EnableFilthGeneration", true);
        Scribe_Values.Look(ref Cumpilation.Leaking.Settings.EnableAutoDeflateClean, "CumpilationLeak.EnableAutoDeflateClean", false);
        Scribe_Values.Look(ref Cumpilation.Leaking.Settings.EnableAutoDeflateDirty, "CumpilationLeak.EnableAutoDeflateDirty", false);
        Scribe_Values.Look(ref Cumpilation.Leaking.Settings.EnablePrivacy, "CumpilationLeak.EnablePrivacy", true);
        Scribe_Values.Look(ref Cumpilation.Leaking.Settings.AutoDeflateMinSeverity, "CumpilationLeak.AutoDeflateMinSeverity", 0.4f);
        Scribe_Values.Look(ref Cumpilation.Leaking.Settings.AutoDeflateMaxDistance, "CumpilationLeak.AutoDeflateMaxDistance", 100f);
        Scribe_Values.Look(ref Cumpilation.Leaking.Settings.LeakMult, "CumpilationLeak.LeakMult", 5.0f);
        Scribe_Values.Look(ref Cumpilation.Leaking.Settings.LeakRate, "CumpilationLeak.LeakRate", 1.0f);
        Scribe_Values.Look(ref Cumpilation.Leaking.Settings.DeflateMult, "CumpilationLeak.DeflateMult", 5.0f);
        Scribe_Values.Look(ref Cumpilation.Leaking.Settings.DeflateRate, "CumpilationLeak.DeflateRate", 1.0f);
        Scribe_Deep.Look(ref humanlikeBreastfeed, "EM.HumanlikeBreastfeed");
        Scribe_Deep.Look(ref animalBreastfeed, "EM.AnimalBreastfeed");
        Scribe_Deep.Look(ref mechanoidBreastfeed, "EM.MechanoidBreastfeed");
        Scribe_Collections.Look(ref genes, "EM.Genes", LookMode.Deep);
        Scribe_Collections.Look(ref namesToProducts, "EM.NamesToProducts", LookMode.Value, LookMode.Deep);
        Scribe_Collections.Look(ref productsToTags, "EM.ProductsToTags", LookMode.Value, LookMode.Deep);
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
    /// <summary>建议 22：从 EqualMilkingDefaultsDef 加载关键默认值到当前设置；若 XML 未加载则使用内置默认值（其他 mod 可 patch GetBuiltinDefaults）。</summary>
    public static void ApplyDefaultsFromDef()
    {
        var def = DefDatabase<EqualMilkingDefaultsDef>.GetNamedSilentFail("EM_Defaults") ?? EqualMilkingDefaultsDef.GetBuiltinDefaults();
        if (def == null) return;
        baselineMilkDurationDays = def.baselineMilkDurationDays;
        birthInducedMilkDurationDays = def.birthInducedMilkDurationDays;
        allowMastitis = def.allowMastitis;
        mastitisBaseMtbDays = def.mastitisBaseMtbDays;
        overFullnessRiskMultiplier = def.overFullnessRiskMultiplier;
        hygieneRiskMultiplier = def.hygieneRiskMultiplier;
        allowToleranceAffectMilk = def.allowToleranceAffectMilk;
        toleranceFlowImpactExponent = def.toleranceFlowImpactExponent;
        overflowFilthDefName = def.overflowFilthDefName ?? "Filth_Vomit";
        aiPreferHighFullnessTargets = def.aiPreferHighFullnessTargets;
        defaultFlowMultiplierForHumanlike = def.defaultFlowMultiplierForHumanlike;
    }

    /// <summary>写实预设（标准、硬核也会把预设记成写实）：泌乳生育走原版 5%。简单和牧场用滑块。</summary>
    internal static bool LactationFertilityUsesVanillaFactor =>
        selectedPlaystylePreset == PlaystylePreset.Realistic;

    internal static float LactationStageFertilityFactor =>
        LactationFertilityUsesVanillaFactor ? VanillaLactationFertilityFactor : 1f;

    /// <summary>玩法预设共用的风险默认（与「标准」同档 MTB=18）。难度预设会在此之后再覆盖。</summary>
    static void ResetPlaystyleRiskDefaults()
    {
        allowMastitis = true;
        mastitisBaseMtbDays = 18f;
        overFullnessRiskMultiplier = 1.5f;
        hygieneRiskMultiplier = 1f;
        inflammationCrit = 1f;
    }

    /// <summary>挤奶/吸奶产出倍率。层数 = ceil(Lactating 严重度)，至少 1。默认 1.25 的一层就是 1.25 倍，不改灌池速度。</summary>
    internal static float GetLactatingStackYieldMultiplier(Pawn pawn)
    {
        float per = Mathf.Max(0f, lactatingEfficiencyMultiplierPerStack);
        if (per <= 0f) return 0f;
        float severity = pawn?.LactatingHediff()?.Severity ?? 1f;
        int stacks = Mathf.Clamp(Mathf.Max(1, Mathf.CeilToInt(severity - 0.0001f)), 1, 20);
        return Mathf.Pow(per, stacks);
    }

    /// <summary>玩法预设公共主干：风险默认 + 关 Oscillation/细心情 + 开膨胀/塞/射/清洗收集。</summary>
    static void ApplyCommonPlaystyleDefaults()
    {
        ResetPlaystyleRiskDefaults();
        Cumpilation_EnableOscillationMechanics = false;
        Cumpilation_EnableOscillationMechanicsForAnimals = false;
        Cumpilation_EnableProgressingConsumptionThoughts = false;
        Cumpilation_EnableCumflation = true;
        Cumpilation_EnableStuffing = true;
        Cumpilation_EnableBukkake = true;
        Cumpilation_EnableFluidGatheringWhileCleaning = true;
    }

    /// <summary>推荐预设：简单——双池 + 产主 + 膨胀/收集主干；四层外围与 Oscillation/细心情关闭；乳腺炎较标准更缓。</summary>
    public static void ApplyPresetSimple(bool showMessage = true)
    {
        ApplyCommonPlaystyleDefaults();
        SetFourLayerEnabled(false);
        enableToleranceDynamic = false;
        rjwSexBoostLetdown = false;
        rjwSexAddsLactationBoost = false;
        allowAnimalMastitis = false;
        mastitisBaseMtbDays = 30f;
        selectedPlaystylePreset = PlaystylePreset.Simple;
        if (showMessage)
            Messages.Message("EM.PresetSimpleApplied".Translate(), MessageTypeDefOf.TaskCompletion, false);
    }

    /// <summary>推荐预设：写实——四层模型 + 高潮液波动（仅人）+ 性爱促泌。</summary>
    public static void ApplyPresetRealistic(bool showMessage = true)
    {
        ApplyCommonPlaystyleDefaults();
        SetFourLayerEnabled(true);
        enableToleranceDynamic = true;
        rjwSexBoostLetdown = true;
        rjwSexAddsLactationBoost = true;
        Cumpilation_EnableOscillationMechanics = true;
        Cumpilation_EnableOscillationMechanicsForAnimals = false;
        allowAnimalMastitis = false;
        aiPreferHighFullnessTargets = true;
        selectedPlaystylePreset = PlaystylePreset.Realistic;
        if (showMessage)
            Messages.Message("EM.PresetRealisticApplied".Translate(), MessageTypeDefOf.TaskCompletion, false);
    }

    /// <summary>推荐预设：牧场/工业——四层关闭；优先高满度挤奶、动物乳腺炎开；性爱→R 关；Oscillation 关。</summary>
    public static void ApplyPresetRanch()
    {
        ApplyCommonPlaystyleDefaults();
        SetFourLayerEnabled(false);
        enableToleranceDynamic = false;
        rjwSexBoostLetdown = false;
        rjwSexAddsLactationBoost = false;
        allowAnimalMastitis = true;
        aiPreferHighFullnessTargets = true;
        selectedPlaystylePreset = PlaystylePreset.Ranch;
        Messages.Message("EM.PresetRanchApplied".Translate(), MessageTypeDefOf.TaskCompletion, false);
    }

    static void SetFourLayerEnabled(bool on)
    {
        enablePressureFactor = on;
        enableLetdownReflex = on;
        enableInflammationModel = on;
        enableHormoneSaturation = on;
        enableTissueAdaptation = on;
        enableMilkQuality = on;
    }
}


/// <summary>建议 13：乳腺炎/风险与耐受相关设置分组，便于序列化与 UI。</summary>
public class MilkRiskSettings : IExposable
{
    public bool allowMastitis = true;
    public float mastitisBaseMtbDays = 18f;
    public float overFullnessRiskMultiplier = 1.5f;
    public float hygieneRiskMultiplier = 1f;
    public bool allowToleranceAffectMilk = true;
    public float toleranceFlowImpactExponent = 1f;
    /// <summary>建议 8：人形/动物乳腺炎 MTB 乘数，便于区分平衡。</summary>
    public float mastitisMtbDaysMultiplierHumanlike = 1f;
    public float mastitisMtbDaysMultiplierAnimal = 1f;

    public void ExposeData()
    {
        Scribe_Values.Look(ref allowMastitis, "EM.AllowMastitis", true);
        Scribe_Values.Look(ref mastitisBaseMtbDays, "EM.MastitisBaseMtbDays", 18f);
        Scribe_Values.Look(ref overFullnessRiskMultiplier, "EM.OverFullnessRiskMultiplier", 1.5f);
        Scribe_Values.Look(ref hygieneRiskMultiplier, "EM.HygieneRiskMultiplier", 1f);
        Scribe_Values.Look(ref allowToleranceAffectMilk, "EM.AllowToleranceAffectMilk", true);
        Scribe_Values.Look(ref toleranceFlowImpactExponent, "EM.ToleranceFlowImpactExponent", 1f);
        Scribe_Values.Look(ref mastitisMtbDaysMultiplierHumanlike, "EM.MastitisMtbDaysMultiplierHumanlike", 1f);
        Scribe_Values.Look(ref mastitisMtbDaysMultiplierAnimal, "EM.MastitisMtbDaysMultiplierAnimal", 1f);
    }
}
