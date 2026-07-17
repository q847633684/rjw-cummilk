# ADR-005：瓶饮只记 Consumed，Provided 仅直接哺乳

- **status**: 已采纳  
- **date**: 2026-07-15  
- **tags**: #Ideo #History #人奶 #供给  

## Context

畜化 Ideology 有「人奶消费」与「人奶供给」两套 History。瓶饮走 `PostIngested` → `McHumanMilkIngestHistory`；直接哺乳完成另记 Consumed + `McHumanMilkProvisionHistory`。是否应在瓶饮时也给产主记 Provided，影响供给戒律满足难度。

## Options

1. **瓶饮也记 Provided**（产主 = CompShowProducer）：制品流通即可满足供给戒律。  
2. **仅直接哺乳记 Provided**（对齐 HC `ProvidedHumanProduce` / Boobfeed 意图）：瓶饮只拉满消费侧 Need / Consumed History。  
3. **设置开关**：双轨可选。

## Decision

采用 **选项 2**：瓶饮 / 制品进食 → 仅 **Consumed**（+ 人奶 Need）；**Provided** 仅 `ChildcareHelper` 哺乳完成时调用 `McHumanMilkProvisionHistory`。

## Consequences

- 供给戒律必须有人直接哺喂，不能靠囤瓶喂食绕过。  
- 与 HC 行为更接近；若日后要「制品供乳」戒律玩法，另开 ADR 再加瓶饮 Provided。  
- 代码锚点：`McHumanMilkIngestHistory.TryNotify`（无 Provision）、`McHumanMilkProvisionHistory.TryNotify`（仅哺乳）。

## Related

- [CattleConditioning子系统](../design/CattleConditioning子系统.md)  
- [双源功能缺口矩阵](../design/双源功能缺口矩阵.md)  
