# 参数—影响—建议联动表

设置项改行为时以本表为准。公式见 [lactation-math.md](lactation-math.md)。

---

## 一、泌乳池与流速

| 参数 | 影响逻辑 | 建议联动 |
|------|----------|----------|
| baselineMilkDurationDays | 没有有效排空时，单次普通催乳素写入的回乳储备天数。**默认 7**。规律排空时不按此天数结束。U 管停止排空后的剩余储备，Severity 管产量 | 与 birthInducedMilkDurationDays、激素层状态机 |
| defaultFlowMultiplierForHumanlike | 流速倍率（flowPerDay 乘数）；**默认 1**（BaseDrive 0.5 → 双侧约 1 瓶/天）；同时影响灌满期营养/能量消耗。在「基础设置 → 乳房与池」调整 | 与 baselineMilkDurationDays、双池流速、乳房容量模拟计算、种族覆盖 |
| lactatingGainEnabled / CapModPercent | 总开关 + 缺药扩展时的增益回退；实际幅度优先 `BodyFluidLactatingDrugExtension.lactatingGainCapModPercent`（Prolactin 0.05 / Lucilactin 0.15）。负担仍随药物泌乳按药标记挂 | ApplyDrugInducedLactationEffects / Hediff_LactatingGain |
| （环境流速，非设置项） | `GetEffectiveEnvironmentFlowMultiplier`：退奶平均值×应激×Cum/泵×产后曲线×昼夜×失血×口渴；进水/悬停/额外饥饿同调。各侧再乘该侧退奶比例 | 与 enableCumMilkPhysiologyLoop、DBH 口渴、weaningFactor |
| birthInducedMilkDurationDays | 分娩诱发泌乳的参考持续天数（B_T_分娩）；仅作参考展示 | 与 baselineMilkDurationDays、池模型说明 |
| lactatingEfficiencyMultiplierPerStack | 挤奶与吸奶的平坦产出倍率，**默认 1.0**。不再按 Severity 层数叠乘。产量由 `yieldMult(Severity)` 决定 | Gathered 的件数、GreedyConsume 返回的营养 |

---

## 二、RJW 乳房与容量

| 参数 | 影响逻辑 | 建议联动 |
|------|----------|----------|
| rjwBreastSizeEnabled | 总开关：开=用 RJW 原生 `PartSizeCalculator.Internal.TryGetBreastSize` 单侧体积（mL）× `rjwBreastStorageRatio` 算容量与流速；关=有 hediff 仍建池，每对 0.5+0.5、流速与 MilkAmount 均 ×1 | 与 GetBreastPoolEntries、BreastVolumeMath、MilkAmount 补丁 |
| rjwBreastStorageRatio | 单侧储奶率：单侧奶池容量 = RJW 原生单侧乳房体积 (mL) × 本比例（默认 **0.55**，滑块 `25%–120%`，单侧超 `2500 mL` 软收敛，上限 `5000 mL`）；双侧总容量 = 左单侧 + 右单侧。1 瓶 = `500 mL` | 与 GetBreastCapacityFactors、maxFullness、LactationFoodMaxBonus |
| breastFlowSizeMode | 尺寸→流速：`SoftSqrt`（默认，写实 √）或 `FullFluidMultiplier`（玩法，完整 FM 且不乘 √）；仅 `rjwBreastSizeEnabled` 开时生效 | 与 GetBreastPoolEntries、MilkAmount 补丁；FM 钳 0～3（0=无流体） |
| enableRjwBreastVisualSync | 涨奶物理反推 ForceSize 视觉：`restingVolMl + avgSideMilkMl` 经 `TryInvertBreastVolume` 反推罩杯与 Severity；关开关或断奶则 `UnforceSize`；同时驱动阴茎/阴道/肛门可逆孔道 `ForceSize` | 与 RJWBreastVisualSync、RJWOrificeVisualSync、UpdateMilkPools |
| enableBreastAsymmetry | 左右固有容量不对称：仅在开启 `rjwBreastSizeEnabled` 时生效；左权重∈[0.85,1.15]（hediff `loadID` 种子，`loadID < 0` 时用 `StableSeed`），右=2−左，总容量守恒；关尺寸时保持每对 0.5+0.5。写实预设开，简单/牧场关 | 与 FillBreastPoolEntries、BreastAsymmetryMath、健康页侧状态 |
| enableSexStretchMilkRelief | 性爱后按侧泄撑大余量；`countAsEmptying=false`；恋乳 quirk 略满足 Need_Sex | 与 RJWSexAndFertility.TrySexStretchRelief |

---

## 三、乳腺炎与风险（MilkRiskSettings）

| 参数 | 影响逻辑 | 建议联动 |
|------|----------|----------|
| allowMastitis | 是否启用乳腺炎/堵塞判定；关闭则 TryTriggerMastitis 不触发 | 与 Dubs Bad Hygiene、卫生/满池逻辑 |
| mastitisBaseMtbDays | 乳腺炎基准 MTB（天）；越大越不易发生 | 与 overFullnessRiskMultiplier、hygieneRiskMultiplier、营养缓解 |
| overFullnessRiskMultiplier | 长时间满池时 MTB 除数；越大风险越高 | 与 ticksFullPool 阈值、溢出处理 |
| hygieneRiskMultiplier | 卫生差时 MTB 除数；与 DBH hygiene 或房间清洁度联动 | 与 useDubsBadHygieneForMastitis |
| mastitisMtbDaysMultiplierHumanlike | 人形小人的 MTB 乘数；>1 降低乳腺炎频率 | 与 mastitisBaseMtbDays |
| mastitisMtbDaysMultiplierAnimal | 动物的 MTB 乘数；当前仅人形触发乳腺炎时可作预留 | 与 allowMastitis、种族逻辑 |

---

## 四、耐受与泌乳效率

| 参数 | 影响逻辑 | 建议联动 |
|------|----------|----------|
| allowToleranceAffectMilk | 是否让催乳素耐受影响泌乳；关闭则 E_tol = 1 | 与 BodyFluid_Prolactin_Tolerance、GetProlactinToleranceFactor |
| toleranceFlowImpactExponent | E_tol(t) = [max(1−t, 0.05)]^exponent；1=线性，&lt;1 更平滑 | 与耐受 Hediff 严重度、流速/剩余天数 |

---

## 五、溢出与 AI

| 参数 | 影响逻辑 | 建议联动 |
|------|----------|----------|
| overflowFilthDefName | 满池溢出时生成的地面污物 Def 名称 | 与流体/污物 mod、翻译 |
| aiPreferHighFullnessTargets | 挤奶/吸奶 job 是否优先满度更高的目标 | 与 WorkGiver、PotentialWorkThingsGlobal 排序 |
| enableBuiltInPipeSystem | 关则隐藏内置奶管建造栏、停断管警报，并停止动物挤奶站入管。人形挤奶泵和床边站本来就不进管 | 与 PipeSystem、动物挤奶站 |

---

## 六、种族与兼容

| 参数 | 影响逻辑 | 建议联动 |
|------|----------|----------|
| raceCanAlwaysLactate | 视为可产奶的种族 defName 白名单（逗号分隔） | 与 IsMilkable、GetMilkProductDef |
| raceCannotLactate | 视为不可产奶的种族 defName 黑名单 | 与 raceCanAlwaysLactate、RJW/种族 mod |
| femaleAnimalAdultAlwaysLactating | 雌性成年动物是否默认视为可泌乳 | 与动物挤奶、奶制品来源 |

---

## 七、默认值参考（与规格对齐）

| 参数 | 默认值 | 说明 |
|------|--------|------|
| baselineMilkDurationDays | 7 | 无有效排空时，单次普通催乳素写入的回乳储备天数 |
| defaultFlowMultiplierForHumanlike | 1 | 流速倍率（双侧约 1 瓶/天） |
| birthInducedMilkDurationDays | 10 | 分娩泌乳参考持续时间（B_T_分娩） |
| allowMastitis | true | 是否启用乳腺炎 |
| mastitisBaseMtbDays | 30 | 乳腺炎基准 MTB（天）；默认简单为 30；写实和牧场套用时写回 18；高级滑块 0.2～60 |
| overFullnessRiskMultiplier | 1.5 | 满池过久风险系数 |
| hygieneRiskMultiplier | 1 | 卫生风险系数；写实/玩法重置档=1 |
| mastitisMtbDaysMultiplierHumanlike | 1 | 人形 MTB 乘数 |
| mastitisMtbDaysMultiplierAnimal | 1 | 动物 MTB 乘数 |
| allowToleranceAffectMilk | true | 耐受是否影响泌乳 |
| toleranceFlowImpactExponent | 1 | 耐受影响指数（线性） |
| defaultFlowMultiplierForHumanlike | 1 | 人形流速倍率 |
| rjwBreastSizeEnabled | true | 用 RJW 原生单侧体积 mL 算容量/流速（无旧虚拟 +0.15） |
| rjwBreastStorageRatio | 0.55 | 单侧储奶率（滑块 25%–120%，软收敛上限 5000 mL） |
| breastFlowSizeMode | SoftSqrt | 尺寸→流速；FullFluidMultiplier = 完整 FM |
| enableRjwBreastVisualSync | true | 涨奶可逆 ForceSize 视觉同步 |
| enableBreastAsymmetry | false（写实预设 true） | 左右容量不对称；仅开启 RJW 乳房尺寸时拆分 |
| enableSexStretchMilkRelief | true | 性爱按侧泄撑大余量 |
| rjwLactationFertilityFactor | 0.85 | 简单、牧场的 RJW 生育滑块。写实不用它。阶段系数、维持窗口和 0.05 下限的完整应用规则见 [vanilla-rjw-owned.md](vanilla-rjw-owned.md) 的 FertilityFactor 行 |
| aiPreferHighFullnessTargets | true | 优先高满度目标 |
| overflowFilthDefName | Filth_Vomit | 溢出污物 Def |
| forceChineseKinshipLabels | false | 强制中式精细家庭称谓；简繁中文语言下即使关闭也会自动启用。只改社交卡/指定窗 UI 文案，不改 PawnRelationDef |
| adultMinYears | 16 | 人形成年线，范围 16～25。哺乳、挤奶、爱语、世界生成恋人、同床 lovin、原版恋爱、RJW 人形性行为、原版取卵、节育环、胚胎植入都读它。奶质禁劣质和初乳免疫只看原版婴儿阶段。催乳药、吸奶泵、Onahole 挤奶不读它。原版恋爱硬门槛、成功率下限和社交卡「尝试恋爱」按钮都改读这条线。成功率仍按原版爬两年，起点改成这条线，满线当天系数为 0，满线后两年到 1。不再先卡 16。原版取卵、节育环、胚胎植入的年龄判断直接读滑动条，原版不再另判一次 16。其它生育手术、成人手术、假阳具工位、乳胶舱床池、导管对连、湿衣和体液动画、同胞羁绊、成人向想法、穿孔、美容手术、雕塑舱周期、仅成年服装与穿衣菜单、共床睡觉、求婚婚礼、泻精、软管喂食不读它。仅成年服装仍按原版发育阶段。动物和机械体仍用婴儿年龄。不归预设管 |
| enableCumMilkPhysiologyLoop | true | Cum×Milk：Cumflation/Cumstuffed 微促流速与喷乳；高压池降低 Need_Sex（发情；仍受 rjwLustFromNursingEnabled）。见 [lactation-math.md](lactation-math.md) §12.14 |
| enableLactationSocial | true | Batch 2 社交/氛围总开关。见 [lactation-math.md](lactation-math.md) §12.15 |
| allowEmergencyWetNursing | true | 紧急代哺；依赖 enableLactationSocial |
| enableMilkTheft | true | 仓库偷喝高品质盖章奶；依赖 enableLactationSocial |
| apparelOverflowMode | WetClothes | 服装×溢奶单层：湿衣心情 **或** 重甲堵塞，互斥 |
| enableSlaveMilkingSuppression | false | 奴隶挤奶轻度抬 Suppression；可关 |
| enablePartnerJealousy | true | 伴侣目击爱人吸吮他人成人 |
| enableCelebrityMilkPremium | true | ShowProducer 名人市价溢价 |
| enableWeatherLactationMods | true | 寒流/热浪轻修正流速与炎 MTB |
| enableWarmMilkDrinkThought | true | 非冷藏盖章奶温热饮用心情 |
| enableFluidRecipes | true | 含牛奶的料理可改用人乳、精液、妹汁；关掉后这些体液不再进入料理选料 |
| fluidRecipeDefaultHumanMilk / Cum / GirlCum | false | 只影响新建工单是否默认勾选对应体液，不改已保存工单 |
| fluidRecipeBlacklist | 空 | 这些 `RecipeDef.defName` 不使用人乳、精液、妹汁；扫描仍扩展，选料时拦住 |
| enableMenstruationWashCumflationDrain | true | 清洗阴道 CumOut(portion) 后按 portion 消退 Cumflation Severity（非精确体积换算）；联动页可关 |
| enableDeflateDrainMenstrualCums | true | 放气/漏精每降一点 Cumflation Severity 时轻度 `CumOut(null, portion)` 排宫腔 cums；联动页可关 |

以上参数均可通过 Mod 设置保存。默认值写在各设置字段上。
