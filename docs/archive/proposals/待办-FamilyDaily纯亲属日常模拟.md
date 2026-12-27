> **归档说明**：本文为历史只读快照，**严禁**当作活跃待办执行。现行真源见 `docs/PROGRESS.md`、`docs/reference/` 与根目录 `AGENTS.md`。

# 待办 · FamilyDaily 纯亲属日常模拟（全年龄段非浪漫/非性）

> **状态**：历史方案。代码已在仓内。剩余项以 `01-总待办与执行顺序.md` 为准。

基线：`q847633684/rjw-cummilk` `origin/main`（`366112667`）
定位：挂载在 `MilkCum.ACI` 下的轻量日常家庭关系模拟扩展。**严格非浪漫、非性**，与成年 `SiblingBond` 子系统彻底数据隔离。

## 1. 硬边界与设计约束
- **全年龄段适用，100% 非浪漫、非性**：仅覆盖血缘/家庭成员之间的普通关心、相处、摩擦、共同经历记忆、分离与重聚。
- **彻底隔离**：不读写 `GameComponent_SiblingBond` 或 `SiblingBondState`，不触发恋爱关系同步，不依赖任何 RJW 成人互动。
- **无额外设置滑块**：复用现有 `ACI` 亲属与情绪体系，不做旧存档迁移。
- **性能红线**：严禁每 Tick 全图遍历 Pawn；优先事件驱动（Postfix 回调），必要时仅按 `records` 列表做低频更新（`O(活跃亲属对数)`）。

## 2. 目录与极简文件（4 个 C# 文件）
放置于 `Source/MilkCum/ACI/Systems/Relationships/FamilyDaily/`：
- `FamilyDailyRecord.cs`：单对亲属记录（`FirstPawnId` / `SecondPawnId` 按 `thingIDNumber` 升序、`pairKey`、`Warmth` 亲近 0–100、`Friction` 摩擦 0–100、`lastInteractTick`、`lastSeenSameMapDay`、最多 5 条 `SharedMemory` 精简记忆）。
- `GameComponent_FamilyDaily.cs`：随存档销毁/重建的 `GameComponent` 容器，维护 `List<FamilyDailyRecord>` + `Dictionary<long, FamilyDailyRecord>` 索引，并提供只读 `TryGet` 与按需 `GetOrCreate`（禁止查询路径写入）；清理已死亡且无记忆价值的旧记录。
- `FamilyDailyEventService.cs`：事件驱动入口，负责将日常交互、救治/探望、殖民地危机结束、分离/重聚转化为数值变化与记忆条目。
- `FamilyDailyThoughtHelper.cs`：映射原版 `Thought_Memory` 与轻量关系氛围文本（配合 `Defs/ThoughtDefs/Thoughts_FamilyDaily.xml` 与 EN/ZH Keyed）。

## 3. 核心机制（2 维度 + 5 类互动）
- **情感维度**：
  - `Warmth`（亲近度，0–100）：照顾、安慰、共同工作、共患难后上升。
  - `Friction`（摩擦度，0–100）：吵架、冷落、崩溃迁怒后上升；随时间与和好缓慢回落。
- **5 类互动**：
  1. **日常相处与默契**：同房工作/同桌吃饭/普通闲聊（`Pawn_InteractionsTracker` Postfix）小幅增加 `Warmth`；`Friction` 偏高时小概率触发小别扭并可自然和好。
  2. **生病/受伤照顾与担忧**：一方倒地、生病或处于崩溃边缘时，附近家人挂轻度担忧情绪；完成救治或探望后双方 `Warmth` 上升并记一条照顾记忆。
  3. **共同经历记忆（Shared Memories）**：袭击结束、火灾扑灭、饥荒缓解等危机节点，只记录同时在场且存活的家庭成员，每对最多保留最近 5 条，避免存档膨胀。
  4. **分离与重聚**：家人出远征、被俘或离图超过阈值天数后，留守家人挂轻度“想念家人”；重聚同图见面时清掉思念并给一次正向重聚情绪。
  5. **关系氛围简短反馈**：在关系 Tooltip / Social 栏追加一行简短氛围文字（如“彼此牵挂”“最近有点闹别扭”“共患难的家人”），不做大型多 Tab 窗口。

## 4. 实施批次
1. **Batch 1（骨架与存档）**：新建 `FamilyDailyRecord.cs`、`GameComponent_FamilyDaily.cs`（含 `Scribe` 存读档、只读 `TryGet`、`thingIDNumber` 升序 `pairKey`）。
2. **Batch 2（事件与 Thought）**：接通日常交互、救治探望、危机共同记忆、分离/重聚 4 个事件入口；补充 `Thoughts_FamilyDaily.xml` 及中英文 Keyed。
3. **Batch 3（展示与联动）**：在社交/Tooltip 显示一行氛围文本，确认不与现有 `ThoughtWorker_FamilyRelationship` 重复叠加过高心情。
