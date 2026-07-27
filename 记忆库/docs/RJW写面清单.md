# RJW 写面清单

本模对 **RJW / 原版 Lactating / 性需求** 的**写入点**（非只读）。维护或升级 RJW 时优先核对本表，避免多路径叠写。  
读侧边界见 [RJW数据对齐清单与第三方集成.md](RJW数据对齐清单与第三方集成.md)；热点 Harmony 见 [RJW热点补丁登记.md](RJW热点补丁登记.md)。

**最后与代码核对**：2026-07-24

---

## 总闸（写面共用）

| 闸 | 含义 |
|----|------|
| **产品** | 无 RJW = 不支持；About 硬依赖 `rim.job.world`（有意保持）。 |
| `ModIntegrationGates.RjwModActive` | 列表是否激活 RJW；多数 RJW 写路径早退。**不是**无 RJW 产品模式。 |
| 功能设置 | 如 `rjwSexAddsLactationBoost`、`rjwSexSucklingEnabled`、胸形/永久增大、虚精池、妹汁总闸等——见各行。 |

**有意保持**：不做 PartFluidState 大一统；妹汁薄层；畜化可选。

---

## 一、RJW 乳房 Severity（`HediffComp_SexPart.SetSeverity`）

| 位置 | 方法 / 触发 | 写什么 | 总闸 |
|------|-------------|--------|------|
| `Integration/RJW/RJWLactatingBreastSize.cs` | `RJWLactatingBreastSizeGameComponent` tick / 恢复 | 泌乳期临时抬乳房 Severity，离乳恢复基准；永久增大里程碑 `SetSeverity(base+delta)` | `RjwModActive`；永久增大另需 `rjwPermanentBreastGainFromLactationEnabled` |
| `Fluids/Lactation/Hediffs/HediffComp_EqualMilkingLactating.TickAndFlow.cs` | 里程碑消费后调用上表 Apply | 触发永久增益路径 | 同上 |

勿在其它地方再造一套「泌乳=永久改 Severity」；临时胀大与永久增益共用基准字典存档。

---

## 二、原版 / 本模 `Lactating` Severity

| 位置 | 方法 | 写什么 | 总闸 / 备注 |
|------|------|--------|-------------|
| `Integration/RJW/RJW.cs` | `Hediff_BasePregnancy_Patch.PostBirth_Postfix` | `lactating.Severity = Max(..., 0.9999f)` | 分娩兜底；可 `GetOrAddHediff` |
| `Fluids/Lactation/Helpers/MilkRelatedHealthHelper.cs` | 分娩/永久等辅助 | Severity 抬到 ~1 或加减炎症相关 | 原版 Lactating / 本模健康 |
| `Fluids/Lactation/Hediffs/HediffComp_EqualMilkingLactating.DrugAndSeverity.cs` | `AddFromDrug` / L↔Severity 同步 | `Parent.Severity` 加减（含封顶溢出转 Severity） | 水池权威路径 |
| `Fluids/Lactation/World/WorldComponent_MilkCumAbsorptionDelay.cs` | 延迟到期 → `AddFromDrug` | 同上 | 吸收延迟 |
| `Harmony/Lactation/MilkingPatch.Prolactin.cs` | 催乳药补丁 | `AddFromDrug(deltaS)` | 服药进水 |
| `Integration/RJW/RJWSexAndFertility.cs` | `ApplyPostSexLactationBoost` | `AddFromDrug(rjwSexLactationBoostDeltaS)` | `RjwModActive` + `rjwSexAddsLactationBoost` |
| `CattleConditioning/MC_MilkingSeverityUtility.cs` | 挤奶加 Severity（畜化/简阶） | Lactating Severity / Charge 反射 | `cattleConditioningSystemEnabled` 等畜化门控 |

畜化注释约定：**有意不**在畜化工具里普遍「推 Lactating Severity」替代 L 模型；仪式资格读 L。

---

## 三、RJW `Need_Sex`（`CurLevel`）

| 位置 | 方法 | 写什么 | 总闸 |
|------|------|--------|------|
| `Integration/RJW/RJWLustIntegration.cs` | `AddSexNeed` / `OnSuckle` / `OnSexSuckle` / `OnBreastfeedComplete` | `need.CurLevel = Clamp01(cur+amount)` | `RjwModActive`；性交吸奶**不**写 `LastNursedTick` |
| `Integration/RJW/RJWSexAndFertility.cs` | `GiveSexSatisfactionAfterNursing` | 经 `AddSexNeed` 额外满足 | `rjwSexSatisfactionAfterNursingEnabled` + 近期哺乳记录 |

勿在 SexTick 补丁里直接改 Need_Sex（已收口到 Lust）。

---

## 四、`partFluidMultiplier`（RJW 性器流体倍率）

| 位置 | 触发 | 写什么 | 备注 |
|------|------|--------|------|
| `Fluids/Cum/Common/HediffComps/HediffComp_FluidAmountChange.cs` | Comp 加减 | `partFluidMultiplier *=` / 还原 | 本模 Cum 子系统 Hediff |
| `Fluids/Cum/Common/HediffComps/HediffComp_ChangeFluidfactorBasedOnSeverity.cs` | 随 Severity | 乘/除上次倍率 | |
| `Fluids/Cum/Common/IngestionOutcomeDoers/IngestionOutcomeDoer_PermanentFluidAmountChange.cs` | 摄入结果 | 永久乘倍率 | |
| `Fluids/Cum/Fluids/Biosculptor/Comp_BiosculpterPod_*Fluid*Cycle.cs` | 生物雕刻周期 | 增大或重置为 Def 默认 | |

乳池流速**读** `GetFluidMultiplier()`，不在此表重复写；第三方改倍率会自然进进水。

---

## 五、乳池写入（本模状态，常由 RJW 事件触发）

| 位置 | 方法 | 写什么 | 与 RJW 关系 |
|------|------|--------|-------------|
| `JobDriver_Sex_OrgasmMilk_Patch` | `AddMilkToKeys` | 高潮产液灌池 | `produceFluidOnOrgasm`；`RjwModActive` |
| `RJWSexSuckling` / `ChildcareHelper.TrySuckleDuringSex` | Drain 池 | 性交吸奶扣池 | 设置总闸 |
| `RjwExtendedCouplings` | 进水乘子 / 分娩突发 | 改本模进水，不写 RJW Def | `rjwCoupling*` 设置 |
| `EqualMilkLactationApi` | 第三方设总量/排池 | 经 API | 要求 `RjwModActive` |

---

## 六、其它 RJW 相关 Severity（Cum / 妹汁周边）

| 位置 | 写什么 | 备注 |
|------|--------|------|
| Oscillation / Cumflation / Bukkake / Coverage | 各类胀精、覆盖、蓝球 Severity | 经 TransferFluids Dispatch 或 SatisfyPersonal |
| `MenstruationFluidsCompat` | 兼容充盈 Hediff `Severity = 0.01f` | MF 兼容，非整模月经 DLL 硬引用 |

月经**进水**只反射读阶段名（`RjwMenstruationCoreReflection`），**不**写对方 Comp；见 [design/RJW-Genes与月经深集成.md](../design/RJW-Genes与月经深集成.md)。

---

## 维护提示

1. 新增「改 RJW 乳房 Severity / Need_Sex / partFluidMultiplier」前，先查本表是否已有权威路径。  
2. 乳池与 Lactating Severity 以 `AddFromDrug` / L 同步为准；高潮灌池用 `AddMilkToKeys`，二者勿叠成双份「高潮奶」。  
3. 冒烟勾选见 [RJW版本冒烟清单.md](RJW版本冒烟清单.md)。
