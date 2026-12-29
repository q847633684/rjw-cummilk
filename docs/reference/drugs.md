# 游戏中药品（ThingDef）变量参考

促排：`BodyFluid_OxytocinSpray` → `BodyFluid_OxytocinLetdown`（不涨耐受、不标记药物泌乳；抬喷乳 ΔR）。开奶仍用 Prolactin / Lucilactin；增产见既有增产药。

停药窗（仍泌乳时才开；断奶后跳过；分娩清诱导标志不触发）：增产型 `Cumpilation_ActiveMammaries` 消退。效果：适应上限×0.35 脉冲 + R 压低 + 淤积/炎症；约 1 日窗内抽吸 0.85、排空门槛 0.50、ΔR×0.55、易堵；偏满走护理。见 [lactation-math.md](lactation-math.md) §12.4。

---

便于查阅：本 mod 与 RimWorld 原版中，**药品 ThingDef** 及其 **ingestible / outcomeDoers / comps** 里常见、可配置的变量。实际字段以游戏/原版 Def 为准，此处仅作清单与示例。

---

## 一、ThingDef 通用（药品继承）

| 变量 | 类型/示例 | 说明 |
|------|-----------|------|
| defName | string | 定义名，唯一 |
| label | string | 显示名 |
| description | string | 描述 |
| techLevel | TechLevel | 科技等级 |
| statBases | 若干 StatModifier | MarketValue, Mass, WorkToMake 等 |
| graphicData | GraphicData | 贴图、drawSize、color |
| costList | 资源列表 | 制造消耗 |
| recipeMaker | 制造相关 | recipeUsers, workSpeedStat, bulkRecipeCount 等 |

---

## 二、ingestible（服用相关）

药品通常继承带 `<ingestible>` 的父类（如 DrugBase / BodyFluid_DrugBase / MakeableDrugBase）。

| 变量 | 本 mod 示例 | 说明 |
|------|-------------|------|
| drugCategory | Medical | 药品分类。保持 Medical（禁欲者/仅医疗文化不挡）。装备页背包默认不显示「服用」小碗，属原版行为；可用征召底栏「服用药物」、地上右键，或给他人用本 mod 注射菜单（含背包取药）。勿在抽象 `BodyFluid_DrugBase` 再写空 `CompProperties_Drug`，否则子类会挂两个 Comp。 |
| foodType | Processed, Fluid | 食物类型 |
| baseIngestTicks | 90 / 300 / 400 | 服用耗时（tick） |
| preferability | NeverForNutrition | 是否当食物 |
| ingestCommandString | Inject {0} | 命令文案 |
| ingestReportString | Injecting {0}. | 报告文案 |
| ingestSound | Ingest_Inject | 服用音效 |
| nurseable | true/false | 是否可喂给婴儿 |
| **outcomeDoers** | 见下表 | 服用后执行的效果列表 |

### outcomeDoers 里常用子节点

每个 outcomeDoer 有 `Class`（类型），类型不同则子变量不同。

#### IngestionOutcomeDoer_GiveHediff（给 hediff）

| 变量 | 本 mod 示例 | 说明 |
|------|-------------|------|
| hediffDef | Lactating, BodyFluid_Prolactin_Tolerance, Cumpilation_ActiveMammaries | 要添加的 HediffDef |
| severity | 0.5, 2, 0.044, 0.176, 1.0 | 严重度（若可合并则与已有累加） |
| toleranceChemical | BodyFluid_Prolactin_Chemical | 关联的耐受化学物；高耐时原版会削弱本次 severity |
| divideByBodySize | true | 是否按体型分摊（如耐受 severity） |

#### IngestionOutcomeDoer_OffsetNeed（需求偏移）

| 变量 | 本 mod 示例 | 说明 |
|------|-------------|------|
| need | Joy | 需求类型 |
| offset | 0.3, 1.2 | 偏移量 |
| toleranceChemical | BodyFluid_Prolactin_Chemical | 可选，耐受联动 |

其他常见类型（原版/其他 mod）：IngestionOutcomeDoer_AddHediff、IngestionOutcomeDoer_IngestDrug 等，各有自己的字段。

---

## 三、comps（CompProperties_Drug 等）

药品常用 `CompProperties_Drug` 控制成瘾与过量。

| 变量 | 本 mod 示例 | 说明 |
|------|-------------|------|
| chemical | BodyFluid_Prolactin_Chemical | 化学物 defName，用于耐受/成瘾 |
| addictiveness | 0, 0.04, 1 | 成瘾度 |
| minToleranceToAddict | 0, 0.03 | 耐受达到多少才开始成瘾 |
| existingAddictionSeverityOffset | 0.2, 1 | 已有成瘾时再吃的严重度偏移 |
| needLevelOffset | 1 | 需求等级偏移（成瘾需求） |
| overdoseSeverityOffset | min/max | 过量时增加的伤害严重度 |
| largeOverdoseChance | 0.01 | 大过量概率 |
| isCombatEnhancingDrug | false | 是否战斗增强药 |
| listOrder | 1001 | UI 排序 |

---

## 四、本 mod 三种药品用到的变量汇总

制作梯度：药膏 `CraftingSpot`/`DrugLab`，其余 7 种只在 `DrugLab`。`workSkill` 一律 `Intellectual`。护理级无智识门槛；香氛油 `Intellectual` 2；催产素、催精剂、催乳剂 4；催乳素 6；魔鬼催乳素 8。功能级用 RJW `HumpShroom`。催精剂显示名已改，`defName` 仍是 `Cumpilation_Lecithin`。妹汁只进润滑凝胶与私密香氛油。供体注射器只在 `DrugLab` 装填，研究 `BodyFluid_Research_ReproductiveMedicine`。

### BodyFluid_Prolactin（LactatingItems.xml）

- **ingestible.outcomeDoers**  
  - GiveHediff(Lactating)：severity **0.5**，toleranceChemical BodyFluid_Prolactin_Chemical  
  - GiveHediff(BodyFluid_Prolactin_Tolerance)：severity **0.044**，divideByBodySize true  
  - OffsetNeed(Joy)：offset 0.3，toleranceChemical BodyFluid_Prolactin_Chemical  
- **modExtensions.BodyFluidLactatingDrugExtension**：`baselineReserveDays` **7**；`absorptionDelayFactor` 1；`highMoodSeverityThreshold` 2（单剂 0.5 不触发兴奋）；`lactatingGainCapModPercent` **0.05**；诱发+负担  
- **comps.CompProperties_Drug**：chemical, addictiveness 0.04, minToleranceToAddict 0.03, existingAddictionSeverityOffset 0.2, overdoseSeverityOffset, largeOverdoseChance  
- **baseIngestTicks**：90  

### BodyFluid_Lucilactin（LactatingItems.xml）

- **ingestible.outcomeDoers**  
  - GiveHediff(Lactating)：severity **2**（无 toleranceChemical → ΔU 豁免耐受）  
  - GiveHediff(BodyFluid_Prolactin_Tolerance)：severity **0.176**，divideByBodySize true  
  - OffsetNeed(Joy)：offset 1.2，toleranceChemical BodyFluid_Prolactin_Chemical  
- **modExtensions.BodyFluidLactatingDrugExtension**：`baselineReserveDays` **14**（ΔU≈56 日）；`absorptionDelayFactor` **0.5**（更快吸收）；`highMoodSeverityThreshold` 2（触兴奋）；`lactatingGainCapModPercent` **0.15**；诱发+负担  
- **comps.CompProperties_Drug**：chemical, addictiveness 1, minToleranceToAddict 0, existingAddictionSeverityOffset 1, needLevelOffset 1, overdoseSeverityOffset, largeOverdoseChance  
- **baseIngestTicks**：90  
 
 

### Cumpilation_Galactogogues（Drug_FluidBuff.xml）

- **ingestible.outcomeDoers**  
  - GiveHediff(Cumpilation_ActiveMammaries)：severity **1.0**（无 toleranceChemical）  
- **comps.CompProperties_Drug**：addictiveness 0, overdoseSeverityOffset, largeOverdoseChance  
- **baseIngestTicks**：300  

### BodyFluid_MastitisSalve（LactatingItems.xml）

- ParentName=`MedicineBase`（非 `MakeableDrugBase`），`drugCategory=Medical`
- **必须**有 `CompProperties_Drug`（addictiveness 0, listOrder 1000）；缺则 `DrugPolicy.InitializeIfNeeded` 排序 NRE
- outcomeDoer：`IngestionOutcomeDoer_TreatMastitis`

---

## 五、与「生效天数」相关的变量

- **每药扩展** `BodyFluidLactatingDrugExtension`（ThingDef `modExtensions`）：  
  - `baselineReserveDays`：ΔU 基准日；≤0 回退设置  
  - `absorptionDelayFactor` / `skipAbsorptionDelay`：吸收快慢或立即生效  
  - `highMoodSeverityThreshold`：≥此合计 severity 挂兴奋；≤0 永不。补药路径用合并后 `Lactating.Severity`，延迟队列用同批 `rawSum`。  
  - `marksDrugInduced` / `appliesDrugLactationBurden`：是否记药物诱发、是否挂负担；`marksDrugInduced=false` 不发 `BodyFluid_Prolactin_Joy`、不挂首次药物成就  
  - `lactatingGainCapModPercent`：泌乳期 Gain 幅度；&lt;0 用设置；0 本药不给；&gt;0 本药百分比。多剂取最大。  
  服药时 `LactatingDosePayload.FromDrug` 一次解析；Schedule / Pending / Apply 只传 payload。多剂 flags 用 `MergeFlags`。  

- **药剂三角（定稿角色）**：诱导型（慢起效/负担，开奶；分娩清标志不同时开停药窗）；促排型（不涨耐受、短抬 R）；增产型（`ActiveMammaries` 消退且仍泌乳 → 适应上限×0.35 脉冲+低 R 易堵→护理）。  

- **Lactating 持续**：断奶只看 **U**（见 [lactation-math.md](lactation-math.md)），不是 SeverityPerDay；服药 Severity 抬产量档，U 决定能撑多久。  
- **药物泌乳附属 Hediff**：`BodyFluid_DrugLactationBurden`（负担）+ 可选 `BodyFluid_LactatingGain`（设置总开关 + 按药幅度 × yieldMult）。  
- Cumpilation_ActiveMammaries：severity 1.0，HediffDef 里 **severityPerDay -0.33**，约 3 天消退。
