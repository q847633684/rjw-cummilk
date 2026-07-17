# [design] 双池结构与 PoolIndex、选侧规则

- **type**: design  
- **date**: 2026-07-15  
- **tags**: #双池 #PoolIndex #选侧 #GetBreastPoolEntries #DrainForConsume #拟真  
- **related_docs**: [泌乳系统逻辑图](../docs/泌乳系统逻辑图.md) 文首；[ADR-007](../decisions/ADR-007-可选拟真分侧与乳组.md)；[流体与分侧架构](流体与分侧架构-方案整理.md)  
- **最后与代码核对**: 2026-07-15

## Context

RJW 无真实左右乳房 BodyPart；多乳 = 同 Chest 多条 Hediff。需要「乳组」与可选「虚拟左右」两层，避免多乳叙事加倍。

## Conclusion

- **组层**：每条可泌乳 RJW 乳房 Hediff → 一个乳组；稳定基键 = 部位路径 + `#listIndex`（防同 Chest 碰撞）。  
- **分侧（可选拟真）**：`breastVirtualSideSplitEnabled`（默认 true）。  
  - 开且（单组 **或** `breastVirtualSideSplitMultiPair`）→ `_L/_R`，各侧容量=基容，流速=该 Hediff 倍率。  
  - 否则 → 单键基键，容量/流速 = 原两侧之和（×2）。  
- **进水**：60 tick 按侧/按条 `SingleBreastTickGrowth`。  
- **取奶**：全局单 key 满度降序；平局先左（ADR-003）。  
- **呈现**：悬停标明虚拟分侧或乳组单池；健康树仍无左右叶。  
- **迁移**：键变时 `MigrateBreastFullnessForNewEntryKeys` 守恒重分。

## Related files

- `RjwBreastPoolEconomy.BuildBreastPoolEntriesFromSideRows` / `ShouldSplitVirtualSidesForPawn`  
- 设置：`MilkCumSettings.breastVirtualSideSplit*`  
- 悬停：`BreastPoolTooltipHelper`
