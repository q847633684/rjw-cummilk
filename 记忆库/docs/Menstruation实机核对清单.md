# Menstruation 实机核对清单

- **date**: 2026-07-15（清单）；2026-07-17（静态加固）
- **status**: 待实机（代码侧无法替代）
- **相关**：`SyncBaseFullness`、`TryBridgeExternalWrites`、`ModIntegrationGates.RjwMenstruationPackActive`、`StageInflowFactor`

## 静态结论（已做）

1. **满度桥接**：`SyncBaseFullness` / `TryBridgeExternalWrites` 自洽；月经 Gizmo 与本 mod `fullness` **无直接因果**。
2. **无抑制 Gizmo 的补丁**：本 mod 未挂 `Pawn.GetGizmos`、`ShouldShowWombGizmo`、`ShouldCycle`；不移除 `HediffComp_Menstruation`。
3. **进水深集成（2026-07-17）**：可见阶段名 → `StageInflowFactor`（与妹汁周期基线同源）；设置子闸默认关。

若实机仍「不显示」，优先查对方设置（Womb 图标/势力/征召/不育图标）与 `ShouldCycle`（周期禁用基因/Hediff），而非乳池同步。

## 实机步骤

1. 仅 RJW + RJW Menstruation（± Fluids），确认月经系统 Gizmo/面板正常。  
2. 再加本 mod（列表中本 mod 在月经 mod **之上**，满足对方 loadAfter）。  
3. 选有乳房且泌乳的殖民者：看月经 Gizmo 是否仍出现；看奶条/满度是否与双池一致。  
4. 可选：DevMode 开 `logRjwCouplingFallback` / 外部桥接日志；开「月经启发式进水」对照阶段与流速。  
5. 记录：版本号、是否复现「不显示月经」、是否与其它身体 mod 同开。

## 实机结果

（待填写）

| 日期 | 版本 | 结果 | 备注 |
|------|------|------|------|
| | | | |

结果亦可写入 `记忆库/docs/报错修复记录.md`。
