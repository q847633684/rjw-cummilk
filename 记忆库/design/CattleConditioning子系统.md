# CattleConditioning 子系统

- **type**: design  
- **date**: 2026-07-14  
- **tags**: #畜化 #CattleConditioning #Ideo  
- **路径**: `Source/MilkCum/CattleConditioning/`（约 39 个 `.cs`）

---

## 定位

在主泌乳系统之上的**第二玩法层**（移植自 Human Cattle 思路）：畜化 Hediff 严重度、意识形态需求/仪式、手挤 Job、机挤/手挤社交记忆。不替代双池进水，而是挂接「扣池后」与 Ideo。

**总闸**：`MilkCumSettings.cattleConditioningSystemEnabled`。

---

## 目录职责

| 子目录/文件 | 职责 |
|-------------|------|
| `CattleConditioningUtility` | 牛铃检测、挤奶扣池后 severity |
| `HediffComp_MC_*` | 日衰减、阶段限制 |
| `Jobs/JobDriver_MC_HandMilkHuman` | 人类手挤（乳池 + 社交） |
| `Needs/` | `Need_MC_HumanMilkProduct`、`Need_MC_NursingComfort` |
| `Ideo/` | Precept、仪式、ThoughtWorker、人奶需求 |
| `Harmony/` | 饥饿/生育/进食历史等 Patch |
| `McHandMilkingUtilities` | 手挤/机挤社交与历史钩子 |
| `RecipeWorker_MC_DecattleStabilize` | 去畜化稳定手术 |

与穿戴挤奶、Onahole 机挤的交叉：机挤社交经 `OnaholeMilkingCompat` → `McHandMilkingSocial`；穿戴采集路径可 `skipMilkingMoodMemories`。

---

## 与主泌乳边界

- **可读/可钩**：`CompEquallyMilkable` 扣池、产瓶、设置总闸。
- **不应**：重写 `UpdateMilkPools` / L 衰减公式。
- **心情**：可能与 `EM_AllowedMilking` 等叠加，见 [代码审阅-畜化调教-2026-07](代码审阅-畜化调教-2026-07.md)。

---

## 相关

- [系统结构总览](系统结构总览.md)
- [Source目录结构梳理](Source目录结构梳理.md)
- [Integrations索引](../docs/Integrations索引.md)（Onahole）

**最后与代码核对**：2026-07-14
