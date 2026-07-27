# SeekBoobfeed 精简找奶（本 mod 自研）

- **type**: design  
- **date**: 2026-07-17  
- **tags**: #SeekBoobfeed #ActiveSuckle #NursingComfort #CattleConditioning  

## 相对 HC 的缺口（评估）

| HC 能力 | MilkCum 现状 | 本轮 |
|---------|--------------|------|
| Seek 找乳源 | `JobGiver_ActiveSuckle`（饥饿） | **新增** `JobGiver_SeekBoobfeed`（安抚 Need，默认关） |
| Suckle 结算 | `EM_ActiveSuckle` / ChildcareHelper | **复用**（`MC_SeekBoobfeed` → 同驱动） |
| Give / Force / Feed / Self 全套 ThinkTree | ForcedBreastfeed、BreastFeedAdult、MilkSelf、菜单 | **不移植**（已有路径足够） |
| 成人安抚 Need | `Need_MC_NursingComfort` + Ideo Desired | **挂钩**（总闸 + 畜化总闸） |

**硬约束**：禁止依赖 `Doop.HumanCattle`；`About.xml` 互斥不变；不抄 HC 整仓 ThinkTree。

## 行为

- **总闸**：`MilkCumSettings.seekBoobfeedEnabled`（默认 **false**，更安全）。
- **触发**：畜化系统开启且 `MC_Need_NursingComfort` 条 &lt; `OneDayThresholdPity`（0.86）。
- **选源**：殖民者地图上 `AllowedToAutoBreastFeed` + Lactating `CanActivate` + 可达，距离 ≤ 45。
- **Job**：`MC_SeekBoobfeed`（`JobDriver_SeekBoobfeed` : `JobDriver_ActiveSuckle`）。
- **饥饿找奶**：仍由 `JobGiver_ActiveSuckle` 负责（不因本开关关闭）。
- **安抚找奶**：仅本开关开启时由 Seek 负责（ActiveSuckle 不再跑安抚分支，避免默认开成人找奶）。

## 设置入口

泌乳 → 哺乳系统：勾选「SeekBoobfeed：安抚找乳源」。

## 相关

- [双源功能缺口矩阵](双源功能缺口矩阵.md)  
- [CattleConditioning子系统](CattleConditioning子系统.md)  
- [待办清单](../docs/待办清单.md)  

**最后与代码核对**：2026-07-17
