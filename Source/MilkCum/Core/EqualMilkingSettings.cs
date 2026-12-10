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

internal class EqualMilkingSettings : ModSettings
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
	/// <summary>Gonadz 雌激素轻微调整流速（生殖内分泌；不含肚胀——肚≠乳）。</summary>
	public static bool enableGonadzEstrogenFlowBridge = true;
	public static bool enableSexperienceMilkingXp = true;
	public static bool enableQuirksLactationBridge = true;
	public static bool enableHotSpringHygieneBonus = true;
	// 乳腺炎/堵塞：卫生触发是否与 Dubs Bad Hygiene 联动（有 DBH 时用 Hygiene 需求，否则用房间清洁度）
	public static bool useDubsBadHygieneForMastitis = true;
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
	public static bool CumpilationLeak_EnableAutoDeflateBucket { get => Cumpilation.Leaking.Settings.EnableAutoDeflateBucket; set => Cumpilation.Leaking.Settings.EnableAutoDeflateBucket = value; }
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
	/// <summary>0=常规(默认) 1=按种族 2=哺乳 3=健康 4=联动。见 记忆库/要点.md。</summary>
	private int mainTabIndex = 0;
	private int subTabIndex = 0;
	private readonly QuickSearchWidget searchWidget = new();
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
		raceOverridesWidget?.CommitBuffers();
		advancedSettings?.CommitBuffers();
	}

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
		Scribe_Values.Look(ref enableGonadzEstrogenFlowBridge, "EM.EnableGonadzEstrogenFlowBridge", true);
		Scribe_Values.Look(ref enableSexperienceMilkingXp, "EM.EnableSexperienceMilkingXp", true);
		Scribe_Values.Look(ref enableQuirksLactationBridge, "EM.EnableQuirksLactationBridge", true);
		Scribe_Values.Look(ref enableHotSpringHygieneBonus, "EM.EnableHotSpringHygieneBonus", true);
		Scribe_Values.Look(ref useDubsBadHygieneForMastitis, "EM.UseDubsBadHygieneForMastitis", true);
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
		Scribe_Values.Look(ref Cumpilation.Leaking.Settings.EnableAutoDeflateBucket, "CumpilationLeak.EnableAutoDeflateBucket", false);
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

		// 顶栏：副标题（Tiny）+ 搜索；表格页搜索不生效但占位，避免切 Tab 时顶栏跳动
		float headerH = QuickSearchWidget.WidgetHeight;
		Rect headerRect = new(inRect.x, inRect.y, inRect.width, headerH);
		float searchW = Mathf.Min(220f, inRect.width * 0.34f);
		Rect searchRect = new(headerRect.xMax - searchW, headerRect.y, searchW, headerH);
		searchWidget.OnGUI(searchRect);
		Rect titleRect = new(headerRect.x, headerRect.y, headerRect.width - searchW - 8f, headerRect.height);
		GUI.color = new Color(0.65f, 0.65f, 0.65f);
		Text.Font = GameFont.Tiny;
		Widgets.LabelFit(titleRect, "EM.SettingsSubtitle".Translate());
		Text.Font = GameFont.Small;
		GUI.color = Color.white;

		// 图标主 Tab（先切 Tab，再决定本帧是否应用搜索）
		Rect tabsRect = new(inRect.x, inRect.y + headerH + 2f, inRect.width, SettingsUi.TabHeight + 2f);
		int prevTab = mainTabIndex;
		SettingsUi.DrawIconTabs(tabsRect, BuildMainTabSpecs(), ref mainTabIndex);
		if (mainTabIndex != prevTab)
		{
			CommitUiBuffers();
			subTabIndex = 0;
		}
		// 仅 Listing 页应用搜索；表格/哺乳忽略
		QuickSearchFilter filter = mainTabIndex is 0 or 3 or 4 ? searchWidget.filter : null;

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

		Rect body = new(inRect.x, contentTop, inRect.width, inRect.yMax - contentTop);
		Widgets.DrawMenuSection(body);
		Rect contentRect = body.ContractedBy(SettingsUi.PanePad);

		switch (mainTabIndex)
		{
			case 0: // 常规：RJW 式双栏整页滚动（预设/池 | 身份菜单）；自我挤奶/被喂食改在产奶表
				advancedSettings.DrawGeneralPage(contentRect, filter);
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
					case 3:
						cumpilationSettings ??= new Widget_CumpilationSettings();
						cumpilationSettings.Draw(contentRect);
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
				advancedSettings.DrawHealthPage(contentRect, filter);
				break;
			case 4: // 联动：双栏整页滚动（桥接/RJW | 基因/Dev）
				genes ??= new List<Gene_MilkTypeData>();
				geneSetting ??= new Widget_GeneSetting(genes);
				advancedSettings.DrawModsPage(contentRect, filter, geneSetting);
				break;
		}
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
			new("EM.Tab.General".Translate(), SettingsTabIcons.General),
			new("EM.Tab.Races".Translate(), SettingsTabIcons.Races),
			new("EM.Tab.Breastfeed".Translate(), SettingsTabIcons.Breastfeed),
			new("EM.Tab.HealthAndRisk".Translate(), SettingsTabIcons.Health),
			new("EM.Tab.IntegrationAndAdvanced".Translate(), SettingsTabIcons.Mods)
		};
	}

	private List<string> GetChipLabels() => mainTabIndex switch
	{
		1 => new List<string>
		{
			"EM.SubTab.Milk".Translate(),
			"EM.SubTab.MilkTags".Translate(),
			"EM.SubTab.RaceOverrides".Translate(),
			"EM.SubTab.Fluids".Translate()
		},
		2 => new List<string>
		{
			"EM.SubTab.BreastfeedOverview".Translate(),
			Lang.Colonist.CapitalizeFirst(),
			Lang.Animal.CapitalizeFirst(),
			Lang.Mechanoid.CapitalizeFirst()
		},
		_ => new List<string>()
	};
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
	internal void UpdateEqualMilkingSettings()
	{
		if (Current.Game != null && Find.Maps != null)
		{
			foreach (Pawn p in PawnsFinder.AllMaps)
			{
				if (p?.CompEquallyMilkable() is CompEquallyMilkable comp)
					comp.EnsureAllowedLists();
			}
		}
		EventHelper.TriggerSettingsChanged();
		pawnDefs ??= GetMilkablePawns();
		defaultMilkProducts ??= GetDefaultMilkProducts();
		HediffDefOf.Lactating.maxSeverity = 100f; // 允许 severity 自由叠加
		humanlikeBreastfeed ??= new HumanlikeBreastfeed();
		animalBreastfeed ??= new AnimalBreastfeed();
		mechanoidBreastfeed ??= new MechanoidBreastfeed();
		foreach (ThingDef pawnDef in pawnDefs)
		{
			UpdateEqualMilkableComp(pawnDef);
		}
		productDefs = GetProductDefs();
		foreach (ThingDef milkDef in productDefs)
		{
			AddOrSetShowProducerComp(milkDef);
		}
		// Recipe products from human milk (e.g. vanilla Milk) can show producer
		ThingDef vanillaMilk = DefDatabase<ThingDef>.GetNamedSilentFail("Milk");
		if (vanillaMilk != null)
			AddOrSetShowProducerComp(vanillaMilk);
		EnsureDefaultPawnTags();
		if (Current.Game != null && Find.Maps != null)
		{
			foreach (Pawn pawn in PawnsFinder.AllMaps)
				pawn.LactatingHediffWithComps()?.SetDirty();
		}
	}
	private void UpdateEqualMilkableComp(ThingDef pawnDef)
	{
		// 设计原则 3：不重复定义「种族是否产奶」底层规则；仅用 namesToProducts 与设置做开关，默认值来自 GetDefaultMilkProduct(Def)。
		CompProperties_Milkable compProperties = pawnDef.GetCompProperties<CompProperties_Milkable>();
		if (compProperties == null)
		{
			compProperties = new CompProperties_Milkable();
			pawnDef.comps.Add(compProperties);
		}
		if (!namesToProducts.ContainsKey(pawnDef.defName))
		{
			namesToProducts.Add(pawnDef.defName, GetDefaultMilkProduct(pawnDef));
		}
		compProperties.Set(namesToProducts[pawnDef.defName]);
	}

	/// <summary>设计原则 3/4：默认产奶开关与奶量来自 Def（Humanlike/体型），不手写底层规则；实际开关由 namesToProducts + 设置决定。</summary>
	internal static RaceMilkType GetDefaultMilkProduct(ThingDef def)
	{
		if (defaultMilkProducts == null)
			defaultMilkProducts = new Dictionary<ThingDef, RaceMilkType>();
		if (defaultMilkProducts.TryGetValue(def, out RaceMilkType stored))
			return stored.Clone();

		RaceMilkType milkProduct = new();
		if (def.race.Humanlike)
		{
			milkProduct.milkAmount = Mathf.Max(1, Mathf.FloorToInt(3f * def.race.baseBodySize / ThingDefOf.Human.race.baseBodySize));
			milkProduct.isMilkable = true;
			milkProduct.milkTypeDefName = EMDefOf.EM_HumanMilk.defName;
		}
		else
		{
			milkProduct.isMilkable = false;
			milkProduct.milkAmount = Mathf.Max(1, Mathf.FloorToInt(14f * def.race.baseBodySize / ThingDefOf.Cow.race.baseBodySize));
		}
		defaultMilkProducts[def] = milkProduct.Clone();
		return milkProduct;
	}
	private void AddOrSetShowProducerComp(ThingDef milkDef)
	{
		CompProperties_ShowProducer compProperties = milkDef.GetCompProperties<CompProperties_ShowProducer>();
		if (compProperties == null)
		{
			compProperties = new CompProperties_ShowProducer();
			milkDef.comps.Add(compProperties);
		}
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

	/// <summary>推荐预设：写实——一键打开四层模型（压力/喷乳反射/炎症/激素饱和/组织适应/奶质量/耐受动态）；卫星 Oscillation 仍关。</summary>
	public static void ApplyPresetRealistic(bool showMessage = true)
	{
		ApplyCommonPlaystyleDefaults();
		SetFourLayerEnabled(true);
		enableToleranceDynamic = true;
		rjwSexBoostLetdown = true;
		allowAnimalMastitis = false;
		aiPreferHighFullnessTargets = true;
		selectedPlaystylePreset = PlaystylePreset.Realistic;
		if (showMessage)
			Messages.Message("EM.PresetRealisticApplied".Translate(), MessageTypeDefOf.TaskCompletion, false);
	}

	/// <summary>推荐预设：牧场/工业——四层关闭；优先高满度挤奶、动物乳腺炎开；性爱→R 关；管道向玩法不强制开 Oscillation。</summary>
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

	/// <summary>难度：轻松——乳腺炎弱、四层关、优先挤满池。</summary>
	public static void ApplyPresetEasy()
	{
		ApplyPresetSimple(showMessage: false);
		allowMastitis = true;
		allowAnimalMastitis = false;
		mastitisBaseMtbDays = Mathf.Max(mastitisBaseMtbDays, 45f);
		overFullnessRiskMultiplier = 1.1f;
		hygieneRiskMultiplier = 1.1f;
		aiPreferHighFullnessTargets = true;
		Messages.Message("EM.PresetEasyApplied".Translate(), MessageTypeDefOf.TaskCompletion, false);
	}

	/// <summary>难度：标准——写实机制 + 标准风险（MTB=18，卫生/满池乘数 1.5）。</summary>
	public static void ApplyPresetStandard()
	{
		ApplyPresetRealistic(showMessage: false);
		allowMastitis = true;
		mastitisBaseMtbDays = 18f;
		overFullnessRiskMultiplier = 1.5f;
		hygieneRiskMultiplier = 1.5f;
		Messages.Message("EM.PresetStandardApplied".Translate(), MessageTypeDefOf.TaskCompletion, false);
	}

	/// <summary>难度：硬核——炎症开、短 MTB、动物也可炎、风险乘数高。</summary>
	public static void ApplyPresetHardcore()
	{
		ApplyPresetRealistic(showMessage: false);
		allowMastitis = true;
		allowAnimalMastitis = true;
		mastitisBaseMtbDays = 8f;
		overFullnessRiskMultiplier = 2.2f;
		hygieneRiskMultiplier = 2.2f;
		inflammationCrit = 0.55f;
		aiPreferHighFullnessTargets = true;
		Messages.Message("EM.PresetHardcoreApplied".Translate(), MessageTypeDefOf.TaskCompletion, false);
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
	#region Internal setting getters
	internal static bool IsMilkable(string name)
	{
		if (raceCannotLactate != null && raceCannotLactate.Contains(name))
			return false;
		if (raceCanAlwaysLactate != null && raceCanAlwaysLactate.Contains(name))
			return true;
		if (namesToProducts.ContainsKey(name))
		{
			return namesToProducts[name].isMilkable;
		}
		return false;
	}
	internal static bool IsMilkable(Pawn pawn)
	{
		return IsMilkable(pawn.def.defName);
	}
	/// <summary>这些产物默认在名字上标产主。已有存档里玩家关掉的标记不会被改回来。</summary>
	static readonly string[] DefaultTaggedProductDefs =
	{
		"Milk", "Cumpilation_Cum", "EM_HumanMilk", "EM_HumanMilkYogurt", "EM_HumanMilkCheese", "EM_HumanMilkMash"
	};

	internal static bool DefaultTagPawn(string defName)
	{
		if (string.IsNullOrEmpty(defName)) return false;
		for (int i = 0; i < DefaultTaggedProductDefs.Length; i++)
		{
			if (DefaultTaggedProductDefs[i] == defName) return true;
		}
		return false;
	}

	private static void EnsureDefaultPawnTags()
	{
		productsToTags ??= new Dictionary<string, MilkTag>();
		foreach (string defName in DefaultTaggedProductDefs)
		{
			if (DefDatabase<ThingDef>.GetNamedSilentFail(defName) == null) continue;
			if (!productsToTags.ContainsKey(defName))
				productsToTags.Add(defName, new MilkTag(defName, true, false));
		}
	}

	internal static bool HasPawnTag(Thing thing)
	{
		if (thing == null) { return false; }
		if (productsToTags == null) return false;
		if (productsToTags.ContainsKey(thing.def.defName))
		{
			MilkTag tag = productsToTags[thing.def.defName];
			if (tag.TagPawn && thing is ThingWithComps)
			{
				return true;
			}
		}
		return false;
	}
	internal static bool HasRaceTag(Thing thing)
	{
		if (thing == null) { return false; }
		if (productsToTags == null) return false;
		if (productsToTags.ContainsKey(thing.def.defName))
		{
			MilkTag tag = productsToTags[thing.def.defName];
			if (tag.TagRace && thing is ThingWithComps)
			{
				return true;
			}
		}
		return false;
	}
	internal static bool MilkTypeCanBreastfeed(Pawn mom)
	{
		ThingDef milkDef = mom.MilkDef();
		if (milkDef?.ingestible == null) { return false; }
		if (milkDef.IsNutritionGivingIngestible) { return true; }
		if (milkDef.ingestible.drugCategory == DrugCategory.None && milkDef.ingestible.outcomeDoers.NullOrEmpty()) { return false; }
		return true;
	}
	internal static bool CanBreastfeedEver(Pawn mom, Pawn baby)
	{
		if (mom == baby) { return false; }
		if (mom.RaceProps.Humanlike && humanlikeBreastfeed.AllowBreastfeeding)
		{
			if (baby.RaceProps.Humanlike && humanlikeBreastfeed.BreastfeedHumanlike)
			{
				return true;
			}
			if (baby.RaceProps.Animal && humanlikeBreastfeed.BreastfeedAnimal)
			{
				return true;
			}
			if (baby.RaceProps.IsMechanoid)
			{
				if (humanlikeBreastfeed.BreastfeedMechanoid) { return true; }
				if (MechanitorUtility.IsMechanitor(mom) && MechanitorUtility.GetOverseer(baby) == mom && humanlikeBreastfeed.OverseerBreastfeed) { return true; }
			}
			return false;
		}
		if (mom.RaceProps.Animal && animalBreastfeed.AllowBreastfeeding)
		{
			if (baby.RaceProps.Humanlike && animalBreastfeed.BreastfeedHumanlike)
			{
				return true;
			}
			if (baby.RaceProps.Animal && animalBreastfeed.BreastfeedAnimal)
			{
				return true;
			}
			if (baby.RaceProps.IsMechanoid && animalBreastfeed.BreastfeedMechanoid)
			{
				return true;
			}
			return false;
		}
		if (mom.RaceProps.IsMechanoid && mechanoidBreastfeed.AllowBreastfeeding)
		{
			if (baby.RaceProps.Humanlike && mechanoidBreastfeed.BreastfeedHumanlike)
			{
				return true;
			}
			if (baby.RaceProps.Animal && mechanoidBreastfeed.BreastfeedAnimal)
			{
				return true;
			}
			if (baby.RaceProps.IsMechanoid && mechanoidBreastfeed.BreastfeedMechanoid)
			{
				return true;
			}
			return false;
		}
		return false;
	}
	internal static List<Pawn> GetAutoBreastfeedablePawnsList(Pawn mom)
	{
		if (mom?.MilkTypeCanBreastfeed() != true) return new List<Pawn>();
		if (mom.MapHeld?.mapPawns == null) return new List<Pawn>();
		return mom.MapHeld.mapPawns.AllPawns.Where(baby => mom.AllowedToAutoBreastFeed(baby)).ToList();
	}
	internal static ThingDef GetMilkProductDef(Pawn pawn)
	{
		if (pawn == null) return null;
		// Anomaly：羁押实体产异形奶（有 Def 时）
		if (ModsConfig.AnomalyActive && pawn.IsEntity && EMDefOf.EM_AlienMilk != null)
			return EMDefOf.EM_AlienMilk;
		if (pawn.genes?.GenesListForReading.Where(x => x.Active && x.def.defName.StartsWith(Constants.MILK_TYPE_PREFIX)).FirstOrDefault()?.def is GeneDef geneDef)
		{
			ThingDef thingDef = DefDatabase<ThingDef>.GetNamedSilentFail(geneDef.defName.Replace(Constants.MILK_TYPE_PREFIX, ""));
			if (thingDef != null)
				return thingDef;
		}
		var xenoMilk = MilkCum.Milk.Helpers.RaceMilkDefaultsBootstrap.TryGetXenotypeMilk(pawn);
		if (xenoMilk != null) return xenoMilk;
		return namesToProducts.GetWithFallback(pawn.def.defName, new RaceMilkType()).MilkTypeDef;
	}

	/// <summary>供 VRE/虫女等启动时写入 defaultMilkProducts（仅当尚未有条目时）。</summary>
	public static void RegisterDefaultMilkProduct(ThingDef race, ThingDef milk)
	{
		if (race == null || milk == null) return;
		defaultMilkProducts ??= new Dictionary<ThingDef, RaceMilkType>();
		if (defaultMilkProducts.ContainsKey(race)) return;
		defaultMilkProducts[race] = new RaceMilkType
		{
			isMilkable = true,
			milkTypeDefName = milk.defName,
			milkAmount = Mathf.Max(1, Mathf.FloorToInt(3f * (race.race?.baseBodySize ?? 1f) / (ThingDefOf.Human.race?.baseBodySize ?? 1f)))
		};
	}
	internal static float GetMilkAmount(Pawn pawn)
	{
		return namesToProducts.GetWithFallback(pawn.def.defName, new RaceMilkType()).milkAmount;
	}
	/// <summary>当前催乳素耐受严重度 t ∈ [0,1]；完全由游戏内 Hediff/Comp 决定。</summary>
	/// <summary>3.3 动物差异化：种族对催乳药物进水倍率，未配置则 1。</summary>
	internal static float GetRaceDrugDeltaSMultiplier(Pawn pawn)
	{
		if (pawn?.def?.defName == null || raceDrugDeltaSMultiplierDefNames == null || raceDrugDeltaSMultiplierValues == null) return 1f;
		int i = raceDrugDeltaSMultiplierDefNames.IndexOf(pawn.def.defName);
		if (i < 0 || i >= raceDrugDeltaSMultiplierValues.Count) return 1f;
		return Mathf.Clamp(raceDrugDeltaSMultiplierValues[i], 0.1f, 3f);
	}

	internal static float GetProlactinTolerance(Pawn pawn)
		=> pawn?.health?.hediffSet?.GetFirstHediffOfDef(EMDefOf.EM_Prolactin_Tolerance)?.Severity ?? 0f;

	/// <summary>统一耐受系数：E_tol(t) = max(1 − t, 0.05)。启用耐受动态时由 comp 的 E 计算。</summary>
	internal static float GetProlactinToleranceFactor(Pawn pawn)
	{
		if (!allowToleranceAffectMilk) return 1f;
		if (enableToleranceDynamic && pawn != null)
		{
			var lactating = pawn.LactatingHediffWithComps();
			var comp = lactating?.TryGetComp<HediffComp_EqualMilkingLactating>();
			if (comp != null)
				return GetProlactinToleranceFactorFromE(comp.GetEffectiveToleranceE());
		}
		float t = GetProlactinTolerance(pawn);
		return GetProlactinToleranceFactor(t);
	}

	/// <summary>耐受动态：由 mod 维护的 E 得到 E_tol = [max(1−E, 0.05)]^exponent。</summary>
	internal static float GetProlactinToleranceFactorFromE(float E)
	{
		if (!allowToleranceAffectMilk) return 1f;
		float e = Mathf.Max(1f - Mathf.Clamp01(E), PoolModelConstants.EffectiveDrugFactorMin);
		return Mathf.Pow(e, Mathf.Clamp(toleranceFlowImpactExponent, 0.1f, 3f));
	}

	/// <summary>统一耐受系数（按严重度 t）：E_tol(t) = [max(1 − t, 0.05)]^exponent；allowToleranceAffectMilk 关闭时恒为 1。</summary>
	internal static float GetProlactinToleranceFactor(float toleranceSeverity)
	{
		if (!allowToleranceAffectMilk) return 1f;
		float e = Mathf.Max(1f - toleranceSeverity, PoolModelConstants.EffectiveDrugFactorMin);
		return Mathf.Pow(e, Mathf.Clamp(toleranceFlowImpactExponent, 0.1f, 3f));
	}

	#endregion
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

/// <summary>贴图字段放在带 StaticConstructorOnStartup 的类型上，避免 EqualMilkingSettings 被警告必须在主线程加载资源。</summary>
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
