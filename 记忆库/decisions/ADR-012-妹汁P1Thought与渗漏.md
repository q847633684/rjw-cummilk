# ADR-012：妹汁 P1 — Thought、渗漏、摄取心情

- **status**: 已采纳  
- **date**: 2026-07-17  
- **tags**: #妹汁 #Nectar #Thought #渗漏  
- **前置**：[ADR-011](ADR-011-妹汁兴奋薄层P0.md)

## Context

P0 已有 `wetness01` 与 RJW GirlCum 产液缩放。P1 补「日常可见差异」：性交时干/湿心情、高湿低频渗漏 filth、GirlCum 摄取 Thought（对齐 Cum 反应表）。

## Decision

| 项 | 约定 |
|----|------|
| 心情 | `ThoughtWorker_NectarComfort`：仅人型 + 有 GirlCum + **正在性交**；湿润&lt;干阈值→轻微不适；≥湿阈值→轻微舒适 |
| 渗漏 | `CompNectarThinLayer` 内 hash 间隔检查；湿润≥门槛时概率产 `GirlCum.filth`，并微量扣湿润；可关 |
| 摄取 | 新增 `Cumpilation_ConsumedGirlCum`（`Thought_Recordbased` + `Cumpilation_NumOfConsumedGirlCum`），走现有 Reaction 链 |
| 不做 | 月经深联动、收集缓冲、大池、E_tol |

## Consequences

- 设置新增 `Nectar_EnableThoughts` / `Nectar_EnableSeepage` 及阈值/间隔/概率。  
- Def：`EM_NectarComfort`、`Cumpilation_ConsumedGirlCum`；中英 DefInjected。  
- P2：见 [ADR-013](ADR-013-妹汁P2缓冲与月经基线.md)。
