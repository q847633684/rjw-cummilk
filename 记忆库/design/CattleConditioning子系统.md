# CattleConditioning 子系统

- **type**: design  
- **date**: 2026-07-15  
- **tags**: #畜化 #CattleConditioning #Ideo  
- **路径**: `Source/MilkCum/CattleConditioning/`（约 40 个 `.cs`）

---

## 定位

在主泌乳系统之上的**第二玩法层**（移植自 Human Cattle 思路）：畜化 Hediff 严重度、意识形态需求/仪式、手挤 Job、机挤/手挤社交记忆。不替代双池进水，而是挂接「扣池后」与 Ideo。

**总闸**：`MilkCumSettings.cattleConditioningSystemEnabled`。

---

## 目录职责

| 子目录/文件 | 职责 |
|-------------|------|
| `CattleConditioningUtility` | 牛铃；扣池后经 `MC_MilkingSeverityUtility` 推畜化 |
| `HediffComp_MC_*` | 日衰减、阶段限制 |
| `Jobs/JobDriver_MC_HandMilkHuman` | 人类手挤（乳池 + 社交） |
| `Needs/` | `Need_MC_HumanMilkProduct`、`Need_MC_NursingComfort` |
| `Ideo/` | Precept、仪式、ThoughtWorker、人奶需求；角色/PreceptComp 均早退总闸 |
| `Harmony/` | 饥饿/生育/进食历史等 Patch（专员饥饿乘算总闸关→1）；`Patch_ThoughtUtility_MC_DisableAtHediffStage` 读 Extension |
| `MC_DisableAtHediffStageThoughtInjector` | 启动时向 289 个 ThoughtDef 注入 `MC_DisableAtHediffStage`（hediff=`MC_CattleConditioning`，`minStageIndex=6`）；替代已删的巨型 XML `Patches/MC_Cattle_ThoughtDefPatches.xml`；幂等；原 XML 无 mayRequire，故始终注入，运行时仍受总闸 |
| `McHandMilkingUtilities` | 手挤/机挤社交与历史钩子 |
| `RecipeWorker_MC_DecattleStabilize` | 去畜化稳定手术 |

与穿戴挤奶、Onahole 机挤的交叉：扣池成功后均 `NotifyPoolDrained`；机挤社交经 `OnaholeMilkingCompat` → `McHandMilkingSocial`；穿戴采集 `skipMilkingMoodMemories`。

---

## 与主泌乳边界

- **可读/可钩**：`CompEquallyMilkable` 扣池、产瓶、设置总闸。
- **不应**：重写 `UpdateMilkPools` / L 衰减公式。
- **挤奶不推 Lactating Severity**：有意架构差；Ideo 仪式资格读 **L**（`CurrentLactationAmount`），药/进水仍管 Lactating。
- **畜化 bump**：`NotifyPoolDrained` → `IncreaseSeverity(cattle, lactating, bump)`（祝福/专员/阶段门控生效）。
- **心情双轨**：畜化手/机挤 `skipMilkingMoodMemories: true`，跳过 `EM_Allowed/ForcedMilking`，改写 `MC_*History` + Ideo PreceptComp 或无 Ideo / **无监听戒律** 时多阶段 `MC_*MilkedMemory`；挤奶者与旁观仍走 `MilkingMoodHelper`（见 [挤奶吸奶心情矩阵](挤奶吸奶心情矩阵.md)）。
- **History**：瓶饮只 Consumed（见 [ADR-005](../decisions/ADR-005-瓶饮Consumed与哺乳Provided.md)）；Provided / 安抚仅直接哺乳。
- **成人安抚 Need**：须 `NursingComfort_Desired` + `AdultNursingSocial_Positive`；安抚条低时由 **`JobGiver_SeekBoobfeed`**（`seekBoobfeedEnabled`，默认关）找乳源；饥饿找奶仍走 `JobGiver_ActiveSuckle`。
- **Placation / Moody**：`HediffComp_MC_CattleMoodFactorTracker` → 进水 conditions×心情。Placation 仪式永久；满畜化挤奶有概率 Moody（设置 `cattleConditioningMoodyChance`）。康复仪式 / 去畜化手术 / biosculpter de-cattle 均 `ClearPlacation`。
- **Captives / NotMilked / Rearing**：见 `Mods/Ideology/Defs/MC_CattleIdeology_Captives.xml`、`…_Placation.xml`、Provision 挂 NotMilked。NotMilked：满池 + 距上次挤 ≥3 日（对齐 HC leeway）。

---

## 相关

- [系统结构总览](系统结构总览.md)
- [Source目录结构梳理](Source目录结构梳理.md)
- [双源功能缺口矩阵](双源功能缺口矩阵.md)
- [Integrations索引](../docs/Integrations索引.md)（Onahole）

**最后与代码核对**：2026-07-24（ThoughtDef Extension 改由 C# 注入）
