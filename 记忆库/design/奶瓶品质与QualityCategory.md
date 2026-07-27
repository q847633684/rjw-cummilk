# 奶瓶品质与原版 QualityCategory

- **type**: design  
- **date**: 2026-07-17  
- **tags**: #品质 #QualityCategory #CompMilkQuality #CompQuality  

## 权威路径

- **内部 0..1**：`CompEquallyMilkable.GetMilkQualityForProducer` → `CompMilkQuality.quality`（不变）。
- **四层模型开关**：`enableMilkQuality`（默认关）控制炎症品质合流与市价因子显示。
- **原版对接（本轮）**：`mapBottleQualityToVanilla`（默认 **关**）→ 产瓶时若 Thing 有 `CompQuality` 则写入 Awful～Legendary。

## 映射表（内部 q ∈ [0,1]）

| 内部品质 q | QualityCategory |
|------------|-----------------|
| [0.00, 0.15) | Awful |
| [0.15, 0.30) | Poor |
| [0.30, 0.50) | Normal |
| [0.50, 0.70) | Good |
| [0.70, 0.85) | Excellent |
| [0.85, 0.95) | Masterwork |
| [0.95, 1.00] | Legendary |

实现：`MilkCum.Fluids.Shared.Utils.MilkQualityCategoryUtility`。

## Def

`EM_HumanMilk` / `EM_HumanMilkPartial` 带 `compClass=CompQuality`（RW 1.6 无 `CompProperties_Quality`；与 `CompMilkQuality` 并存）。开关关闭时不调用 `SetQuality`（保持 CompQuality 默认 Normal，市价乘数 ≈1，旧行为实质不变）。

## 设置入口

泌乳 → 导管与模型（四层开关旁）：「将瓶品质映射到原版 QualityCategory」。

## 相关

- [代码审阅-泌乳系统核心逻辑-2026-07](代码审阅-泌乳系统核心逻辑-2026-07.md)（品质双轨合流）  
- [待办清单](../docs/待办清单.md)  

**最后与代码核对**：2026-07-17
