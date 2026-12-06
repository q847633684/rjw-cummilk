# DLC 批次：基因 / Ideology / Anomaly / Royalty

**标签**：#基因 #Ideology #Anomaly #Royalty #喷乳 #炎症

## 内容摘要

| 块 | 内容 |
|----|------|
| Biotech 基因 | 喷乳敏锐/迟钝（挤奶 ΔR）；炎症易感（对位抗炎）；胎生哺育/透支（分娩 L + 哺育灌池） |
| Ideology | 雕塑「泌乳调理」；戒律人奶饮膳必需/忌讳；角色乳母/挤奶师；仪式共沐哺乳（R buff） |
| Anomaly | 羁押实体 → `EM_AlienMilk`；长期胀满+未治乳腺炎 → `EM_WeirdMilkPressure` |
| Royalty | 许可 `EM_DairyDrop`；贵族饮食允许芝士/酸奶（已撤灵能→喷乳：轴不对） |

## 挂钩

- `AddLetdownReflexStimulus` / `ApplyLetdownStimulusToAllSides`
- `AddFromBirth` + `PoolModelBirthHelper` 灌池
- `IdeoIntegration.NotifyMilked` / `NotifyIngestedHumanMilkProduct`
- `GetMilkProductDef` 实体分支
- LoadFolders：`Mods/Ideology`、`Mods/Anomaly`、`Mods/Royalty`
