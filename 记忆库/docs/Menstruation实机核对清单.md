# Menstruation 实机核对清单

- **date**: 2026-07-15  
- **status**: 待实机  
- **相关**：`SyncBaseFullness`、`TryBridgeExternalWrites`、`ModIntegrationGates.RjwMenstruationPackActive`

## 静态结论（已做）

桥接逻辑自洽：本 mod 向基类 `fullness` 写归一化值供外部读取；外部改写经 epsilon 检测吸收。月经 Gizmo 显示条件与本 mod 字段无直接因果证据。

## 实机步骤

1. 仅 RJW + RJW Menstruation（± Fluids），确认月经系统 Gizmo/面板正常。  
2. 再加本 mod（列表中本 mod 在月经 mod **之上**，满足对方 loadAfter）。  
3. 选有乳房且泌乳的殖民者：看月经 Gizmo 是否仍出现；看奶条/满度是否与双池一致。  
4. 可选：DevMode 开 `logRjwCouplingFallback` / 外部桥接日志，挤奶前后对比 fullness。  
5. 记录：版本号、是否复现「不显示月经」、是否与其它身体 mod 同开。

结果写入 `记忆库/docs/报错修复记录.md` 或本文件「实机结果」节。
