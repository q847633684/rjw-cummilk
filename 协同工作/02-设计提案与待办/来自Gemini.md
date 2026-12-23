HEAD: 85f6669e | 更新时间: 2026-12-23 01:05

> 说明：已按新版单一真相源约定精简，本文件仅放本次对 `85f6669e` 的核验结论与增量修改单，供 Cursor 合入 `01-总待办与执行顺序.md` 与 `STATUS.md` 后清空。

## 核验结论（`ef98e7fe..85f6669e`）

- 阶段 2（`f316d2c8`）：吸乳垫/吸液内裤、贞操笼尺码迁入弹窗、对连暂停持钥校验 → `[x]`
- 阶段 3（`8e3e97ad` / `f0593e6d`）：`3.1`、`3.2`、`3.3`、`3.4`、`3.5`、`3.7`、`3.8`、`3.9`、`3.10`、`3.11` → `[x]`（仅剩 `3.6` 可选延后）
- 阶段 4（`85f6669e`）：`4.1`～`4.6` → `[x]`

## 交给 Cursor 的增量修改单（基于 `85f6669e`，不要生成 `.patch`）

1. **`Source/MilkCum/Milk/Fluids/CatheterLinkUtility.cs:732-789` & `CatheterFlowUtility.cs`（P2）**
   - `RebuildPawnIndex()` 只索引活体小人（`if (p != null && !p.Dead)`），避免把历史死人塞进 `PawnById`。
   - `FindPawnById(int id)` 未命中或缓存已死时直接返回 `null`，不再触发全量 `RebuildPawnIndex()`（靠每 45 tick 的 `ScanMap` 重建即可）。
   - `PruneStaleIds()` 补上 `PruneDict(LastLinkTick)`、`PruneDict(LastResonanceTick)`；`CatheterFlowUtility` 新增清理入口一并清理 `LastFlowTick`。

2. **`Source/MilkCum/Milk/HarmonyPatches/HarmonyPatchSelfCheck.cs`（P2）**
   - 补一行 `CheckPatched` 检查 `CompRottable.TickInterval(int)`（对应 `CryoSemenBankRotPatch`），确认冻精罐腐败拦截补丁确实挂上（若 1.7 签名不符则改回 `RotRateAtTemperature`）。

3. **`Source/MilkCum/Milk/Comps/Comp_BedsideStationStorage.cs:232-238` 及 `FindProducerById`（P3）**
   - 合并相邻两段 `if (Scribe.mode == LoadSaveMode.PostLoadInit)`。
   - `FindProducerById` 改为只查活体小人（或复用 `Find.Maps` 活体列表）。

4. **根目录误提交补丁清理（P3）**
   - `git rm rjw-cummilk_batch30_fixes_post_1e2cc3fe.patch`

## 待合入 `01-总待办` 阶段 5 的新增项

- `[ ]` **`5.6` 乳链扩展支持阴蒂本体（`KCD_Piercing_ClitGlans`）**：将 `ChainInstallHelper.cs:9-51,107-120` 改为由 `ChainRouteExtension` 节点列表驱动，新增 `NipplesAndClitGlans` 路线；拉扯时 `ClitGlans` 的疼痛与性满足倍率高于 `VCH`，且仅允许已愈合非 `_Botched` 孔穿链。

改完跑一次：`dotnet build Source/MilkCum/MilkCum.csproj -c 1.7`（0 警告 0 错误），并同步更新 `01-总待办与执行顺序.md` 与 `STATUS.md` 的 `HEAD`。
