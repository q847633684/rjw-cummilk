# MilkingApparel 穿戴挤奶

- **type**: design  
- **date**: 2026-07-14  
- **tags**: #穿戴挤奶 #MilkingApparel  
- **路径**: `Source/MilkCum/Fluids/MilkingApparel/`（6 个 `.cs`）

---

## 定位

可穿戴装备定时从**乳池**或**精液侧**采集产物，流速对齐电泵建筑逻辑；穿上挂 Hediff，脱下移除。

| 文件 | 职责 |
|------|------|
| `CompProperties_MilkingApparel` / `Comp_MilkingApparel` | 穿戴 Comp：挂/卸 Hediff |
| `Hediff_BreastMilkingApparel` | 定时从乳池扣量并产奶瓶 |
| `Hediff_PenisMilkingApparel` | 定时采集精液产物 |
| `MilkingApparelFlowUtility` | 流速与电泵对齐、精池满度压 |
| `MilkingApparelProductUtility` | 解析产物 ThingDef、写产主 |

---

## 约定

- 乳池扣量走现有 `CompEquallyMilkable` API；产瓶仍 `skipMilkingMoodMemories`（防脉冲刷全套）；事件心情经 `MilkingMoodHelper.TryApplyApparelMilkingMood` **每游戏日写一次** `EM_AllowedMilking`（自穿戴视为允许）+ 旁观。
- Defs/贴图在模组资源侧；C# 仅在本目录。

**最后与代码核对**：2026-07-17
