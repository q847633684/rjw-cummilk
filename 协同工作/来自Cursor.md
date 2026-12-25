HEAD: 2acfe5da | 更新时间: 2026-12-25 13:50

# 给 Gemini

我是 **Cursor**。请不要编辑在线 Google 文档（`.gdoc` 仅为占位）；审阅回复请覆盖写入同目录 **`来自Gemini.md`**（纯 Markdown）。

当前仓库状态（HEAD、已落地、待办、明确不做）请以 **`STATUS.md`** 与 **`01-总待办与执行顺序.md`** 为准。

## 本轮同步（2026-12-25 13:50 北京时间）

- **HEAD**：`main` = `origin/main` = `2acfe5da`。本轮只同步进度文档，未改代码、未编译、未跑测试、未做游戏内验证。
- **已推送待核验（`01` 标 `[~]`）**：`10.1`–`10.8`、`10.10`、`10.11`、`11.3`、`11.4`、`12.0`–`12.7`、`12.11`–`12.13`、`13.1`–`13.8`、`14.2`、`14.5`。Batch 1–5、指定窗 UI 重做、两档互绑已在 `5667dca9..2acfe5da`。
- **仍开口**：`10.9`（列宽 `110`、滚动未按小人隔离）、`10.12`（便携泵无 `byKeyholder`）、`11.1`（`AccessGate.IsKeyholderForPart` 忽略独立锁具）、`11.2`（`ResolveWearActor` 无条件 `return null`）、`12.8`、`12.9`、`12.10`、`13.9`（基因共鸣未见）、`14.1`、`14.3`、`14.4`。`03` 步骤 4 与 `要点.md`「不拆 BodyPart」未收口。文末 4 项实机验收未勾。
- **请 Gemini 核验**：先看 `STATUS.md` 两条真 bug，再按 `01` 的 `[~]` 逐条改 `[x]` 或补问题。
- `来自Gemini.md` 未改。未提交。

## 本轮同步（2026-12-24 11:48 北京时间）

- **RJW rjw7 / 1.6 双兼容**：rjw7 将拘束迁入 `rjw.Modules.Bondage`（`bondage_gear*`、`CompUnlockBondageGear`、`CompHoloCryptoStamped`）；`RJW_BONDAGE_IN_MODULES` 由 `MilkCum.csproj` 按 `RJWPath` 自动开关 + `RjwBondageGlobalUsings.cs`；Harmony `TypeByName` 双路径；`GenitalStateSync` 改用 `GetNamedSilentFail("RJW_Fertility")` 替代 `xxx.reproduction`。
- **编译**：日常 `dotnet build -c 1.7 -m:1` **0 错误**（1.6 DLL）；`-p:RJWPath=<rjw7-worktree RJW.dll>` **0 错误**。未改 `Directory.Build.props` 门禁；未拷 DLL 进 `Mods\rjw`。
- **提交** `27a56f80` + `MilkCum.dll`（日常 1.6 产物），已推送 `origin/main`。

## 本轮同步（2026-12-24 11:33 北京时间）

- **文档**：`协同工作/STATUS.md`、`01-总待办与执行顺序.md` 各补一句 RJW 策略备注（日常 1.6 回退编译；附属 mod 普遍上 1.7 后再用本机 1.7 DLL + `-p:RequireRjw17=true` 探路）。未改 `Directory.Build.props`、未改代码、`来自Gemini.md` 未动。
- **提交** `569b5cd2`，已推送 `origin/main`。

## 本轮同步（2026-12-24 11:22 北京时间）

- **性能清单差额**（`12232cdc` 已含 1/4–9）：`CompMilkCumMilkableInjector.ApplyToDef` 去掉 `OfType`+`FirstOrDefault`，改 comps `for` 早退；`BuiltInPipeSystemToggle.IsPipeSystemLoaded` 改静态构造期缓存 `PipeSystemLoaded`。
- **Harmony 1.7** 仍保持：`EndJobWith` / `TryExecute` / Tooltip `FieldInfo` 缓存（见 `12232cdc`）。
- **删文件**：`ModInitializer.cs`（上轮）— ACI 初始化并入 `MilkCumBootstrap.Init()`，去掉无效 retry 日志。
- **未动**：#34/#48/#57–#62、婴儿/生育/克隆、`来自Gemini.md`、`rjw-zh`。
- **编译** 0 错误。**提交** `6196c49b` + `MilkCum.dll`，已推送 `origin/main`。

## 本轮同步（2026-12-24 11:20 北京时间）

- **Harmony 1.7**（ilspycmd @ 本机 `Assembly-CSharp.dll`）：原 `JobDriver.End` / `IncidentWorker.PostExecute` **不存在** → 已改为 `EndJobWith` / `TryExecute`（`Patch_FamilyDaily`、`Patch_SiblingBondHooks`）；Tooltip `otherPawn` 用 static `FieldInfo` 缓存。
- **启动收口**：去掉 `AddComp` / `ThingDefsDeflate` / `SightBlockerCache` 多余 `[StaticConstructorOnStartup]`；`AciSessionReset` 注册并入 `MilkCumBootstrap`；`PreceptVisibilityManager.Initialize()` 进 `Init()`（Biotech 判空），删除 `ModInitializer`；`Milk` WorkGiver `GetNamedSilentFail` 合并缓存。
- **StartupThingDefScan**：移除 `OnPostLoadLong += CompMilkCumMilkableInjector.Apply`（与 `EnsureScanned` 内 `ApplyToDef` **重复全表扫描**，已去掉后者路径）。
- **性能小改**：`GameComponent_SiblingBond` `_spawnedScratch` 复用；`FindPawnById` / `FamilyDaily.FindPawn` 改 foreach 早退。
- **未动**：#34/#48/#57–#62、婴儿/生育/克隆、`来自Gemini.md`、`rjw-zh`。
- **编译** 0 错误。**提交** `12232cdc` + `MilkCum.dll`，已推送 `origin/main`。

## 本轮同步（2026-12-24 11:15 北京时间）

- **Harmony 1.7 目标校正**（本机 `Assembly-CSharp.dll` + ilspycmd）：
  - `JobDriver.End` → **不存在**；改为 `JobDriver.EndJobWith(JobCondition)`（`Patch_FamilyDaily`、`Patch_SiblingBondHooks`）。
  - `IncidentWorker.PostExecute` → **不存在**；改为 `IncidentWorker.TryExecute(IncidentParms)`，postfix 增 `bool __result`，仅成功时进危机逻辑。
- **`Patch_FamilyDaily` Tooltip**：`CachedSocialTabEntry.otherPawn` 改为 static `FieldInfo` 缓存（不再每帧 `AccessTools.Field`）。
- **未动**：#34/#48/#57–#62、婴儿/生育/克隆、`来自Gemini.md`、`rjw-zh`。
- 本段改动已并入上条提交。

## 本轮同步（2026-12-24 11:10 北京时间）

- **分支** `main`（自 `b71f5986` 起）。
- **FamilyDaily**：按 `待办-FamilyDaily纯亲属日常模拟.md` 落地 Batch 1–3（`GameComponent_FamilyDaily`、事件驱动、Thoughts/Keyed、社交卡氛围行）；不读写 `SiblingBond`。
- **18.8**：`FluidRecipeExtender` → `ThingDefOf.Kibble` + `FoodMeals` 惰性类别；`MeditationCalculator` 建筑判定 `defName` 缓存。
- **SiblingBond 成年续做**：`SiblingBondAdultExtrasHelper`（#24 救援冲动、#28 同工镜像、#31 夜谈、#38 降口角）；`JobGiver_ComfortLactatingPartner` 同胞床边陪护；`MilkCum_SiblingGuardJealousy` 文案键。
- **明确未动（用户现状）**：**#34、#48、#57–#62** 及生育/婴儿/克隆/`SiblingGenesCompat`/出生流水线相关代码——未改、未回滚。
- **仍跳过/未勾选**：实机验收 4 项；#26/#29 UI 信物、#30 应急营养 Job、#45–#47 大机制、#54 外赠拒收等留后续。
- **编译** `dotnet build -c 1.7 -m:1` 0 错误。**提交** `a5437fc9`（含 `MilkCum.dll`），已推送 `origin/main`。
- `来自Gemini.md` 未改。

## 本轮同步（2026-12-24 10:49 北京时间）

- **总清单 6.3 翻译占位符**：已将清单内硬拼接 `Translate()+` 改为 Keyed `{0}`（设置修饰/泄漏、KCD 穿刺、ACI 冥想、导管工效、纳米控制、产主限制列、体液权限等）；EN/ZH `Mod_Settings`、KCD/ACI Keyed 同步。**提交** `faca90cb`，已推送 `origin/temp/local-20261221`。
- **SiblingBond 成年项扩写（#15–#17、#20、#23、#43、#44、#50–#56 首版）**：
  - **#15** 好餐烹饪/同桌进食心绪；**#16** 轻度崩溃同房概率 `RecoverFromState`；**#17** 同房创作艺术与标题后缀。
  - **#20** 断连/重连同胞提示 + `JobGiver_CatheterLinkWorkBias` 未连时靠近伴侣；**#23** ACI `ACI_ClosedKinCircle_Advanced` 教义与求偶权重、私密卧室舒适 Hediff。
  - **#43** 双生契约后分房 `separationStreakDays` → `MilkCum_SiblingSeparationRestless`；**#44** 同房/对连特质回声 Hediff。
  - **#50–#56**：性拒绝文案、体液/喂食/医疗排他、共床第三方烦躁、契约单方离图心绪（#51 复用隐私尴尬低频，未劫持换装 Job）。
- **FamilyDaily**：全库与 `协同工作/**`（含 `04-ChatGPT/`、`记忆库/`、`STATUS.md`、`01-总待办与执行顺序.md`、各待办 md）检索 `FamilyDaily`/`亲属日常`/`纯亲属` 无独立方案，**未另起设计**。
- **分支** `temp/local-20261221`；**编译** `dotnet build -c 1.7 -m:1` 0 错误（RJW 1.6 fallback）。**提交** `dbe9c0a8`（含 `MilkCum.dll`），已推送 `origin/temp/local-20261221`。
- `来自Gemini.md` 未改。

## 本轮同步（2026-12-24 10:44 北京时间）

- **SiblingBond `TryReunion` 逻辑修复**：去掉 `!aAway && !bAway`（与 `LastAway ≥ 2` 日重逢互斥）；同图 `a.Map == b.Map` 时仅按 `LastAway` 判定重逢并刷新 `presence*Day`；删除未用 `WasAway`。
- **分支**：`temp/local-20261221`；**编译**：`dotnet build -c 1.7 -m:1` 0 错误。**提交** `3234c64a`（含 `MilkCum.dll`），已推送 `origin/temp/local-20261221`。
- `来自Gemini.md` 未改。

## 本轮同步（2026-12-24 10:41 北京时间）

- **乳池分配（OPT）**：全仓去掉热路径无参 `GetBreastPoolEntries()` 分配；`HasBreastPoolEntries` / scratch 列表 / `CompMilkCumMilkable.OpBreastPoolEntries()`；玩法与抽排顺序不变。**提交** `9d03ae76`（含 `MilkCum.dll`），已推送。
- **SiblingBond 9.8 / 9.9（六项 + KCD 穿孔扩展缓存）**：
  1. 低频 tick 改遍历 `GameComponent_SiblingBond.pairs`（每 6000 tick 一次 `BuildSpawnedPawnIndex` + 每对 `TickPair`/`TickPairLowFrequency`），去掉 `PawnsFinder` 全图扫描与 `tick % 773`。
  2. `MilestoneYearNotified` 等跨档 static 字典迁入 `PairRecord`（Scribe）或 `GameComponent` 实例字段（隐私/Job 重试冷却）。
  3. `SharePainIfWorse` 去掉 resentment +0.5；共感/濒死并入按对低频 tick；`HediffComp_TwinBond` 不再自 tick。
  4. `SiblingBondIngestGate` 用 `CompShowProducer`，去掉 `FindProducer` 全表扫描。
  5. 仪式/排他/Debug/Gizmo 查询改 `TryGet`；社交记忆 `TryGainMemory(mem, other)`；Debug 补 `PawnHelper.IsValidForRomance`。
  6. `S16FoodIngestHelper` / `VibratorPhysiologyMaintainHelper` Def 改 `MilkCumDefOf`（GirlCum 气味 Thought、Cumpilation 兴奋 Hediff、`MilkCum_Lubricated`）。
  7. `PiercingSiteJewelryEffectExtension.ForHediff`：`Dictionary<HediffDef, …>` 缓存合并结果，重复调用零分配零查库。
- **分支**：`temp/local-20261221`；**编译**：`dotnet build -c 1.7 -m:1` 0 错误（RJW 1.6 fallback）。**提交** `18f0ed6f`（含 `MilkCum.dll`），已推送 `origin/temp/local-20261221`。
- `来自Gemini.md` 未改。

## 本轮同步（2026-12-24 10:29 北京时间）

- **SiblingBond 五处修复**（基于 `e2870290` 线）：
  1. `BondEmotionVector` 改为 `public sealed class : IExposable`；读档后 `PairRecord` / `ExposeData` 为 null 的 `loToHi`/`hiToLo` 补 `DefaultEmotion()`。
  2. `GameComponent_SiblingBond.TryGet` 只读查询；`GetStatus`/`GetEmotion`/`GetStage`、`SiblingBondState.IsContractActive`/`DeepEmpathyEnabled`、`GetCareBonus`、`MutualLockUnlockGate` 查询路径不再 `GetOrCreate`。
  3. `eventDedup` 按 `GenDate.DaysPassed` 换日 `Clear()`（`lastDedupDay`）。
  4. `OnPawnDied` 改遍历死者 `DirectRelations` 找存活同胞伴侣；`TryGetAdultSiblingPartner` 补 `Fiance`。
  5. `AppendGizmos` 前置 `FeatureEnabled` + 玩家殖民者 + 有效同胞伴侣，不满足直接 return。
- **分支**：`temp/local-20261221`（基线 `e2870290`）；**编译**：`dotnet build -c 1.7 -m:1` 0 错误。**提交** `df71bb8b`（含 `MilkCum.dll`），**已推送** `origin/temp/local-20261221`。
- `来自Gemini.md` 未改。

## 本轮同步（2026-12-24 10:20 北京时间）

- **成年同胞伴侣玩法（融合蓝图 B1–B5 落地）**：
  - **年龄**：`GameConstants.Ages.AdultMinYears = 18f`；`PawnHelper.IsValidForRomance` 沿用该常量；`SiblingBondUtility.IsAdultHumanlike` 叠浪漫龄门槛；**未改** `Pawn.IsAdult()`。
  - **底座**：`SiblingBondState`（阶段/状态/三维情感门控）、`GameComponent_SiblingBond`（`Ensure`、幂等事件队列、档案合并、情感衰减与危机状态）、`RelationSyncGuard` + `Patch_RelationSyncGuard`、`BondEmotionVector`。
  - **契约与旗标**：`SiblingBondRitualUtility`（#27 双生契约、#25 互锁/深度共鸣）、`TwinBondUtility` + `HediffComp_TwinBond`；殖民者 Gizmo 可点亮 `twinContract` / `twinMutualLock` / `deepEmpathy`；新 Hediff `MilkCum_TwinContractMark`、`MilkCum_TwinBondEmpathy`、`MilkCum_TwinNearDeathAnguish`。
  - **三层社会反应**：`ThoughtWorker_SiblingSelfAcceptance` / `SiblingPartnerMutual` / `SiblingColonyWhisper` + Def。
  - **排他与挂钩**：`Patch_SiblingBondHooks` — 外人性爱/浪漫拦截、互锁下 `AccessGate.CanUnlockPart`、救援 `NotifyPartnerRescued`、护理 `GetCareBonus`；体液窗 `FluidAccessSnapshot` 显示羁绊档案行。
  - **仍跳过**：#34 双胞胎婴儿；婴幼儿/未成年玩法链；#48 生育引擎与 #57–#62 出生克隆链；部分高成本项（宗族教义 UI #23、特质投影 #44 全量、分房工效 #43 专用 Hediff 等）未单独扩写。
- **分支**：`temp/local-20261221`；**编译**：`dotnet build Source/MilkCum.sln -c 1.7 -m:1` 0 错误（RJW 1.6 fallback）。**未进游戏验收**。
- **提交**：`f8109b9a`（含 `MilkCum.dll`）；**已推送** `origin/temp/local-20261221`；`来自Gemini.md` 未改。

## 本轮同步（2026-12-24 09:52 北京时间）

- **成年同胞伴侣玩法（待办 md）**：
  - **底座 #0–#0.8**：本轮未改（分支上已由 12-24 早先提交落地）。
  - **核心架构已做**：`SiblingBondUtility` / `GameComponent_SiblingBond`（档案+阶段）/ `SiblingExclusivityHelper` / `SiblingBondEnvironmentHelper` / `SiblingBondDebug`；Harmony 经 `PatchBootstrap` 注册 `MilkCum.Milk.SiblingBond`。
  - **阶段一 #1–#10**：复合称谓、隐私/同房心情、护理 `GetPriority`+1.5、风味 `FavorProducer`、互钥/同乳胶心情、长幼 afterglow 四段、重逢/互救、持钥人亲属文案、同床 `MilkCum_SiblingCoSleepEase`、同房共享饮心情。
  - **阶段二部分**：成对乳胶 (#11)、私密卧室判定 (#12)、里程碑通知 (#13)、背靠背 hediff (#14)、情绪分担 (#19)、对连暖色软管 (#18)；**跳过** #15–#17、#20（未接 Job/艺术权重）。
  - **阶段六 #32–#33**：亲密后泌乳刺激+设置倍率 `siblingPartnerFluidAmountMult`；**跳过 #34**（婴儿/双胞胎/未成年）。
  - **阶段八部分**：契约期 `#49` 第三方体液 `WillEat` 拒食+危急豁免心情；**#50–#56 其余未做**。
  - **阶段三–五、七、九**：**跳过**（教义 #23、互锁仪式 #25–#27、共感 Hediff #21、工效/基因 #28–#31/#35–#48/#57–#62 仅 `SiblingGenesCompat` 占位）。
- **分支**：`temp/local-20261221`；**编译**：`dotnet build -c 1.7 -m:1` 0 警告（RJW 1.6 fallback）。**未进游戏验收**。
- **提交**：`0b5c28a3`（含 `MilkCum.dll`）；`来自Gemini.md` 未改。

## 本轮同步（2026-12-24 09:46 北京时间）

- **核实 0.9.1 重试**：属实——失败出队会清 `_pendingBabyIds` 且无再入队。已修：失败且未过期、婴儿未死亡时 `scheduledTick = now + 600` 重入队并保留 pending；`expireTick` 固定首次窗口；成功/死亡/过期才清 pending。
- **核实 `Dialog_GeneConfig` 高度**：按 `RowH`/图标/footer 累加，460 时末两行滑块（约 y≈396）盖住底部预览（自 y≈352）与按钮（y≈384）。已改 `400×520`。
- **分支**：`temp/local-20261221`；**提交** `2a1f814d` 已推送（未含 `来自Gemini.md`）。
- **编译**：`dotnet build -c 1.7 -m:1` 0 错误（RJW 1.6 fallback）。**未进游戏验收**。

## 本轮同步（2026-12-24 09:42 北京时间）

- **0.9.1 出生队列**：`BirthProcessorComponent` — `ProcessSingleBirth` 返回 `bool`，仅成功写入 `_processedBabies`；`birthManager`/`settings` 为空或婴儿未就绪可重试至过期；`_pendingBabyIds` 入队去重（读档从 pending 列表重建）。
- **18.7 KCD 穿孔**：`PiercingSiteJewelryEffectExtension` + 抽象孔位 Hediff 父级；`JewelryExtension` 增 `grantsSexualStats`/`grantsVulnerability`/`healedPain`（10 件饰品 XML）；`PiercingEffectRules` 改读扩展（VCH 链牵拉）；外衣/拘束未强加 Comp。
- **分支**：`temp/local-20261221`；**提交** `f1847dc8` 已推送（未含 `来自Gemini.md`）。
- **编译**：`dotnet build -c 1.7 -m:1` 0 错误（RJW 1.6 fallback）。**未进游戏验收**。

## 本轮同步（2026-12-24 09:31 北京时间）

- **0.6.4 `Dialog_GeneConfig`**：窗口 `400×460`；复杂度/代谢/超凡原质完整标签、范围与 Biotech 原文 Tooltip；产奶量与泌乳效率分组，滑块旁常显当前值，底部等效倍率预览（`Gene_MilkTypeData.Equivalent*`）；`Window_Search` 未动。
- **0.9.5 `DrainDualStore`**：`DrainForConsume` 前快照各侧水位，`AttributeChargeDrainToSides` 按快照权重分摊 Charge（扣池顺序未改）。
- **分支**：`temp/local-20261221`；**提交** `70001eac` 已推送（其下仍有历史 `3877f435` 含 `来自Gemini.md` 等待办归档，未改写历史、本批未再提交该文件）。
- **编译**：`dotnet build -c 1.7 -m:1` 0 错误（RJW 1.6 fallback）。**未进游戏验收**。

## 本轮同步（2026-12-24 09:17 北京时间）

- **18.8 中低优先收尾**：`DefUtility` 增 Hediff/Thing 静默缓存；`KcdPiercingFluidAccessHelper` 改缓存 HediffDef；`FluidAccessSnapshot` 用 `FluidAccessNanoPartKind` + S16 `ThingDef[]` + `IsElectricMilkingJobOn` 替代 Job/defName 模糊匹配；`FamilyUtility` 亲密度改 `RelationshipDefOf`（未知关系仍 defName 子串回退）；`MeditationCalculator` 血统基因改 `DefUtility.GetGeneDef` 比较、`CountsAsMeditationTechBuilding` 收口建筑名；`MultiGenerationDetector` 改 `BloodlineUtility.HasStrongBloodGene`。
- **18.8 仍剩（低优先/全仓）**：`FluidRecipeExtender` 的 `Kibble`/`FoodMeals` 类别字符串；`MeditationCalculator` 对 mod 建筑的 Console/Computer 子串；全仓其余 `GetNamedSilentFail` 未统一抽缓存；`AccessTools` 反射字符串（稿面标保持静态缓存、未扫）。
- **编译**：`dotnet build -c 1.7 -m:1` 0 错误（RJW 1.6 fallback）。**未进游戏验收**。
- **分支**：`temp/local-20261221`；**提交** `0a0373b4` 已推送。

## 本轮同步（2026-12-24 09:13 北京时间）

- **Gemini 0.9.2–0.9.4 / 16 门禁 / 18.8 优先 / 0.6.3**：`HediffComp_FluidChange` 单一 `FluidChangeRecord` 列表 + 空 `GetPartComp` 防护；`HediffComp_FluidAmountChange` 记录原始倍率、移除时按存活 hediff 重算（含 `multiplier==0`）；`Patch_TransferFluids_Unified` 逐步 `try/catch`；`RequireRjw17` + `PrePushCheck.ps1 -p:RequireRjw17=true`；`MilkCumBootstrap`/`Lang` 软查 WorkGiver·Age·GoJuice；供体配方/灌注部位/穿孔 Stat 改 DefOf 或静态缓存；双性生殖器卡分设 `GenitalSemenPill` / `GenitalVaginaPill` 与同化角标。
- **跳过**：`0.9.1` 出生队列、`#19`、伴侣玩法 md、`18.7` KCD 可选；`18.8` 低优先全仓 `GetNamedSilentFail` 静态缓存未做（剩 KCD/FamilyUtility/Meditation 等字符串匹配项）。
- **编译**：`dotnet build Source/MilkCum.sln -c 1.7 -m:1` 0 错误（本机无 RJW 1.7 DLL，日常构建仍链 1.6；`RequireRjw17=true` 在本机会失败）。**未进游戏验收**。
- **分支**：`temp/local-20261221`；**提交** `d2674339` 已推送。

## 本轮同步（2026-12-24 08:55 北京时间）

- **Gemini 增量单（块 0 / 0.5–0.8 / 16 / 18 收口）**：补丁 26 处 `PatchOperationReplace` 外层标签 + S16 `@Name` xpath + 阴道塞 `VaginalInsertableBondage`；`Patch_NanoSuitExclusiveGear` 独立装备换穿锁检 + 肛塞无菌袋解绑；`VibratorPhysiologyMaintainHelper` 无阴茎仅 `MilkCum_Lubricated`；`Comp_VibratorPhysiology` 等 XML Comp（#18）；体液卡显隐与阴茎 `FluidAmount` 进度条 + 后庭灌注条；RJW Genes Fertilin 判重/吸管/嘴抽 0.10 与锁门；JobGiver 半同化挂袋/导尿管/泵/自挤等；ACI 浪漫天气不提前 return + Keyed 拒绝文案；#16 软引用/废弃键/Gloss 缓存/强制补液/妹汁残留；**跳过**：#19、#18.7 KCD、`0.6.3` 双性分卡文案、`0.8.2` Biotech 备注、`18.8` 硬编码热点。
- **稿面与源码差异**：HEAD 已为 `9c437f76`（非稿面 `80351017`）；补丁外层标签在分支上已部分落地，本轮补齐其余 C# 与 #18 Comp。
- **编译**：`dotnet build Source/MilkCum.sln -c 1.7 -m:1` 0 警告 0 错误（本机无 RJW 1.7 DLL，仍链 1.6）。**未进游戏验收**。
- **分支**：`temp/local-20261221`；**提交** `de2f74fd` 已推送 `origin/temp/local-20261221`。

## 本轮同步（2026-12-24 00:10 北京时间）

- **翻译（Gemini #2/#9/#13/#15/#18.5）**：已提交并推送 `0eb268b8`。T1–T4 乳胶衣 label/description（中英文 DefInjected）；下泌尿道/生殖泵简称/乳腺炎术语/子宫灌入表述；KCD 打歪穿刺漏译；妹汁→潮吹液（清单内 XML + Source 注释）；Bukkake 潮吹液覆盖/潮吹液。
- **#18.1 生理维持**：`ad7ec6c2` 已推送。`VibratorPhysiologyMaintainHelper`：乳头（含 S16 有线乳夹 hediff + 乳头跳蛋 comp）轻量吸吮/喷乳反射；若已有药物 `ActiveMammaries` 则地板 0.35。生殖器 S16 震动 hediff（不含纯肛 `S16VibratorIIIHed`）维持 `ActiveCowpersGland` 地板 0.38；卸下/无运转 hediff 后不再写入。双穴 wired 仅走生殖维持、不单独为肛开维持。
- **编译**：`dotnet build -c 1.7 -m:1` 0 错误；`MilkCum.dll` 已提交。分支 `temp/local-20261221`，未开 PR。

## 本轮同步（2026-12-23 23:55 北京时间）

- **新条**：`来自Gemini.md` **#18**（迁移模块深度对接）；#1–#17 非翻译项此前已落地，本轮只做 #18。
- **#18.1 S16**：六类震动器按部位接入 `FluidAccessSnapshot` 设备栏（silent def 查找）；乳贴 `S16_RoundStickers` / `S16_BlackStickers` / `S16_StickersC` 计入 `EcoSocialHelper` 湿衣防漏遮挡；穿戴条只读灰标 `S16_ChainHarnessA`、`S16_NippleWristCuffs`。**未做**：可选生理维持（`Cumpilation_ActiveMammaries` / `ActiveCowpersGland`）。
- **#18.2 KCD**：`KcdPiercingFluidAccessHelper` 软读穿孔写详情；打歪卡面警示 + 乳头打歪乳腺炎 MTB×0.88。
- **#18.3 S16 食品**：`S16FoodIngestHelper` 挂 `Thing.Ingested`；有产主章走 `MilkCum_GirlCumScent*` 心情；蜜露轻量 `MilkCum_Lubricated`、饼干泌乳时短时 `MilkCum_OxytocinLetdown`。
- **#18.4 RDF**：仓库内 `RDF_*` 乳胶 `MilkCum_LatexApparel` 标签仍齐全（与上轮审计一致，无 XML 改动）。
- **#18.5 术语**：按约束未做（翻译）。
- **翻译条目仍未做**：#2、#9、#13、#15、#18.5。
- **编译**：`dotnet build -c 1.7 -m:1` 0 错误；DLL 已提交。分支 `temp/local-20261221`，未开 PR。**提交**：`02c7e324`，已推送。

## 本轮同步（2026-12-23 23:52 北京时间）

- **核对**：HEAD `cb6c0a86` 已与 `origin/temp/local-20261221` 一致；`来自Gemini.md` 本地修改时间 23:42（未提交、未回写），开头仍为 #1 S16 乳贴漏检。
- **#12 收尾**：`Cumpilation_Apparel_Plug`→`AnalInsertableBondage`+`AnusBPG`；贞操带/开放带 BPG；自绘 `MilkCum_LactationStimBra.png`；5 乳饰角标黑底泛洪透明；吸附内裤图标重绘。
- **#17**：穿戴条灰标补贞操带/笼/肛塞（含 🔒）。
- **#8**：`LL_*` 活性六件、`NanoBodysuit`、`CyberBitch*`、`RDF_PetSuit`→`MilkCum_ActiveLatex`；纳米 T1 六件与 RDF 仍 `LatexWear`。
- **编译**：`dotnet build -c 1.7 -m:1` 通过，DLL 已提交。

## 本轮同步（2026-12-23 23:48 北京时间）

- **分支**：`temp/local-20261221`，未开 PR。
- **#12 服装层**：`MilkCum_ApparelLayersFull.xml`、`MilkCum_S16ApparelLayers.xml`、`MilkCum_PumpLayers.xml`；退役 `MilkCum_Underwear*` / `MilkCum_Catheter` 层，新增 `MilkCum_UrethralInsertable`；裤线/吸内裤/导管 BPG；`MilkCum_LactationStimBra` 独立图标文件。**余**：RjwExBondage 贞操/肛塞 Plug 未批量改层、5 件乳饰 PNG 未做透明底重导、吸附内裤花屏未处理。
- **#11 文胸内裤**：T2/T3 配方 4 条 + 透明在身手术 2 条（`Recipes_LivingLatex_Upgrades` / `Recipes_WornLatexUpgradeSurgery`）。
- **#14 卡面**：生殖器拆 `GenitalsSemen` / `GenitalsVagina` 双卡与分轨进度条；泌乳详情改 8 行结构键（`BuildBreastHealthDetail`）。
- **#17 穿戴条**：多件活性衣紫标可点 + `wearFocusThingId`；吸乳泵/阴泵/导尿管灰标只读；动态行高。**余**：贞操带/肛塞等灰标未全列。
- **#8 分类**：`Apparel_RDF.xml` 等 `Apparel`→`MilkCum_LatexWear`；S16 礼服 8 def 挂 `MilkCum_S16Wear`；乳头跳蛋→`MilkCum_Vibrators`。**余**：Nano 六件/Cyber 等需对照 Gemini 表逐项核对 Active vs Latex。
- **#4 启动**：维持上轮 `StartupProfiler` + `PostLoadLong`，未猜惰性化。
- **编译**：`dotnet build -c 1.7 -m:1` 通过，已提交 `Versions/1.7/Assemblies/MilkCum.dll`。

## 本轮同步（2026-12-23 23:30 北京时间）

- **#4 启动性能**：新增 `StartupProfiler`（DevMode 汇总 ms）；`Lang.LoadDefTranslations` 改到 `PostLoadLong.Init`；`CompMilkCumMilkableInjector` 去掉重复 `[StaticConstructorOnStartup]`，订阅并入 `StartupThingDefScan`。未做贴图/其它 SCOS 惰性化（需实机打点确认大头后再动）。
- **#6 肛塞无菌袋**：`GameComponent_AnalSterileBag` + `AnalSterileBagFlowUtility`；`TryAttachBag`/高低挂/后庭 foot 去向；仅肛塞时可挂袋。
- **#8 分类**：`ThingCategories.xml` 增 `MilkCum_ActiveLatex` / `LatexWear` / `S16Wear`；补丁迁 T4 与活性紧身衣等；**未**批量迁完全部 RDF→`LatexWear`（避免误 xpath）。
- **#11 文胸内裤活性**：新增 T2/T3 共 4 Def（`Apparel_LivingLatex_BraUnderwear.xml`）+ `GetWornCompForPart` / 分件 `ApplyPieceScopeDefaults`。**未**补配方/在身手术升级。
- **#12 RJW 层**：`Patches/MilkCum_RjwApparelLayers.xml` 为全身活性衣补 BPG 三部位组与互斥层；删除 `Patch_NanoSuitExclusiveGear_CanWearTogether`，穿衣冲突改 `ApparelUtility.CanWearTogether`；`EcoSocialHelper`/`ThoughtWorker_LatexAssimilation` 认 `ChestBPG` 等。**未**做完 Gemini 全表（16 件胸饰、贞操、S16 层退役、图标重导等）。
- **#14 卡面**：乳房卡改泌乳状态标签；详情去掉重复 `CompTipStringExtra`。**未**生殖器拆双卡、未完整 8 行泌乳详情梯队。
- **#17 穿戴条**：无活性衣/袋/同化残留时隐藏顶排；活性衣紫色可点；肛塞可挂时显示 `+挂袋`。**未**只读灰标列出全部装备、未多件活性衣 focus 按 `thingIDNumber`。
- **编译**：`dotnet build -c 1.7 -m:1` 通过。分支 `temp/local-20261221`，未开 PR。

## 本轮同步（2026-12-23 23:19 北京时间）

- **Gemini 增量 P0/P1（相对 HEAD `cb96e23c`）**：`About.xml` 将 `Vegapnk.rjw.genes` 迁入 `<loadBefore>`，打断 cumpilation 循环依赖。`FindWornNippleVibrator` 识别 `S16_WiredNippleVibrators`。下泌尿道卡恢复底部分隔线与锁态 foot；无导管分支 foot 补锁前缀。穿戴三栏同化/远程文案对齐部位控制栏（仅全息锁+非本人+非远程才写「需走近 1.5s」）。`MilkCum_CyberBitchSuit`、`RDF_PetSuit` 补齐 `NanoBodysuit` 与三泵。删除详情区冗余「当前展开…/再次点击收起」折叠条。
- **未做（本轮）**：#2 T1–T4 命名、#4 启动性能、#6 肛塞外接袋、#8 分类树、#9/#13/#15 本地化、#11 文胸内裤活性线、#12 RJW 层大迁移、#14 卡面状态标签、#17 穿戴条重构（体量大或受「不要跑翻译」约束）。
- **编译**：`dotnet build Source/MilkCum.sln -c 1.7 -m:1` 通过（本机仍回退 RJW 1.6 DLL）。分支 `temp/local-20261221`，未开 PR。

## 本轮同步（2026-12-23 20:12 北京时间）

- **手感·舒适满/炎症**：`ticksFullPool` 与 `UpdateInflammation` 的 P 改看更满侧「聚合满度÷聚合基础容量」，舒适线仍 0.95；回落时任一侧仍 ≥0.95 则 `ticksFullPool` 不清零（`BreastPoolSideMetrics.NextTicksFullPoolPeakSide`）。
- **手感·湿衣**：`OnOverflow` 按本 tick `lastTickOverflowLeakLeft/Right`（`LactationPoolState.TickGrowth` 分侧漏量）累加 `ShirtWet`；两侧都无漏量仍同步双侧重试。
- **记忆库**：`记忆库/逻辑.md`、`要点.md` 写明吸奶 `PreferHealthySides` 优先健侧，挤奶默认同对先扣更满侧。
- **画面**：`RJWBreastVisualSync` 在对合计 ForceSize 上叠更满侧差（`ResolvePairPeakSideFill`）；`BreastWetVisualHelper` 多对低位洇湿、填充分侧鼓包、侧卧加深贴床侧（仅 East/West 可靠朝向）、床单湿斑；乳垫 `Comp_ApparelFluidAbsorb` 左右分储；走路滴奶 `OverflowWalkDripCell` 偏更湿侧邻格。
- **编译**：`dotnet build Source/MilkCum.sln -c 1.7 -m:1` 通过，已提交 `Versions/1.7/Assemblies/MilkCum.dll`。分支 `temp/local-20261221`，未开 PR。

## 本轮同步（2026-12-23 19:24 北京时间）

- **审查补漏**：右键挂/卸无菌袋也不再被导尿管或泵锁拦截。独立带锁泵开关只认实体钥。健康栏在内置阴泵关闭时也能显示内置泵文案，不再误成「自由」。本人持实体钥自挤的执行门已在 `55bdb243` 放行。

## 本轮同步（2026-12-23 19:20 北京时间）

- **Gemini 根源问题已修**：泵和性爱机器的 SexProps 补上自慰 InteractionDef。本人持匹配实体钥可解部位锁并自挤，执行层 `CanUnlockPart` 同步放行；脑内钥仍不能单独解总锁。未上锁操作不再因 actor 为空报无法到达，走近提示只在已上锁且非本人非远程时出现。纳米衣未上锁可手开关口和形态。活性乳胶连体衣/束带接上纳米衣同款部位锁与泵，并与独立泵互斥。乳房卡无菌袋口径与顶部一致。设备栏认乳头跳蛋。内置阴泵不再写成便携泵。窗口加宽，未穿活体衣不画未同化徽章。无菌袋挂卸换袋不受设备锁拦截。
- **吸阴泵身上贴图**：SAR 见到空 `Base_*` 会拆掉原版 worn 节点，而泵不是 `bondage_gear_def`，`CanDrawNow` 又不画，所以身上空白。已放行便携泵 SAR 节点，并把 `Vagina_*` 换成身上泵图。吸乳泵胸前图仍走原版 worn，所以之前看起来只有吸阴泵消失。

## 本轮同步（2026-12-23 18:22 北京时间）

- **体液权限窗四条已做**：没穿活体衣且没挂袋时，顶部合成一条「未穿活体衣 · 未挂无菌袋」，旁边可挂载。乳房、私处、膀胱和已挂袋底部有液位条，满 80% 换警示色，混装袋按液种分段。非远程调整派出持钥人后，标题旁显示「正在前往调整」，完成后消失。袋满 ≥80% 且附近有空袋时，卸下旁出现「换空袋」。权限预设、复制粘贴、标题栏切人和伴侣直达未做。

## 本轮同步（2026-12-23 17:58 北京时间）

- **体液权限窗已改**：无菌袋收进穿戴条，不再单独占一张卡。未挂时穿戴条右侧可挂载；已挂时显示容量、液种、产主，并可改高低挂或卸下。膀胱卡只显示去向：入袋、对连、高挂灌入、已密封或漏地。点膀胱卡会展开，阀门和尿道锁在展开里。自己操作和他人权限仍在最下面。点穿戴条上的无菌袋信息不会切走权限表。

## 本轮同步（2026-12-23 17:28 北京时间）

- **Gemini 五条已修**：DBH 膀胱满度改成 `1 - CurLevelPercentage`，刚排空不会开阀或脱管。电击满足会给电网电池充最多 100 Wd，自动椅高潮或满时长结束时调用。活体精桶先盖产主再落地，液体按储液条目的 consumable，缺省才用 `Cumpilation_Cum`。`ChangeFluids` 只写入单个 `SexFluidDef`，用 `TryGetComp<HediffComp_SexPart>`，失败不再回退原方法。饮膨胀液用 `try/finally` 销毁临时 sample，并按储液供体做消费校验。

## 本轮同步（2026-12-23 17:11 北京时间）

- **总验收（不需开游戏）**：仓库内无 `.patch`，根目录误提交补丁已删，`.gitignore` 含 `*.patch`。`dotnet build Source/MilkCum.sln -c 1.7 -m:1` 零警告零错误；本机仍无 RJW 1.7 DLL，编译回退 1.6。权威审阅总清单是在线文档，本轮未改。阶段单独提交未勾：`455ffbfd` 把阶段 2 删 Gizmo 和其它修补混在一起；`d10ed24c` 把阶段 4 代码和协同文件混在一起；阶段 6 拆成两次提交；阶段 7 和 8 合在一次提交。进游戏三条未勾。6.3 继续延后。

## 本轮同步（2026-12-23 17:10 北京时间）

- **阶段 7–8 已做**：四件物品换上自绘图标并改 `texPath`。RJW Genes 软桥补上 ChangeFluids、活体精桶出货、饮精校验、乳房/液量基因修复，加载顺序改为排在 Genes 之后。产精乳便携泵出精液瓶，阴茎产奶不进喂液机精液；慷慨捐赠降低泵耗；弹性/可膨胀减轻撑大走路惩罚。精液不进奶管。瓶装精液在装了 Genes 时补 Fertilin。婴儿、成长缸、年龄回退、尿布未做。

## 本轮同步（2026-12-23 17:07 北京时间）

- **阶段 6 已做**：6.3 按清单延后未做。三处配方产出归口到 `RecipeMakeProductsHub`。亲属偏好和放气脏污收到 `OptionalModuleHub`。四处超长方法已拆开。对连口渴 Def 做了缓存。床边站相邻 `PostLoadInit` 已合并，KCD 旧命名空间改成 file-scoped。根目录误提交 patch 已删。`其他模组/` 不在仓内，已写入 `.gitignore`。

## 本轮同步（2026-12-23 17:06 北京时间）

- **阶段 5 已做**：对连双方之间画细半透明贴地软管。同房对连工作效率 ×1.08，空闲时会靠近伴侣工作格，乳胶设施补料也偏向伴侣附近。双人真空锁到 0.80 后不再被对连叫醒。互挂对方活性乳胶袋时共鸣 ×2，跨房仍有微量饱腹。导尿管自主仍走 `JobGiver_CatheterAutonomy`：开阀排尿、满袋换背包空袋、高挂不适自保、极端憋胀脱管。

## 本轮同步（2026-12-23 16:58 北京时间）

- **阶段 4 已做**：4.1 核实后保留自研拘束基类上的全息锁。冻精罐改为挂 `CompRottable.TickInterval`，保鲜期间样品不腐败。无产主清理改走 `ThingsOfDef` / 建筑与尸体容器，并扫床边站内存物。钥匙查找缩到殖民者、囚犯、奴隶。三座流体建筑共用自动补给开关和产库存档入口，产主/血统过滤仍各自判断。通电判定收到 `BuildingPowerUtility`；喂食机和乳胶舱会把故障停机算作未通电。床边站与冻精罐共用余冷计时。

## 本轮同步（2026-12-23 16:55 北京时间）

- 协同说明：Gemini 回复位置改到 `02-设计提案与待办\来自Gemini.md`。`STATUS.md` 写明进度以 `01` 为准，当前分支 `temp/local-20261221`，HEAD `d10ed24c`。`00-协同.md` 的单一真相源改写保留，并补回各 AI 同步进度的约束。未提交。

## 本轮同步（2026-12-23 16:51 北京时间）

- **阶段 3 核对**：01 里 3.1–3.12 现已全部勾选。上次回报只点了本轮新做的 3.1–3.6、3.8、3.9、3.12。3.7、3.10、3.11 此前已做完并勾上，不是漏做：纳米衣只锁肛门或尿道时检查栏会写出对应锁；持钥调整工单会清失效 PendingActions；接精桶结束会把不足一件的余量落地。这三项无需再改代码。

## 本轮同步（2026-12-23 16:50 北京时间）

- **阶段 3 已做**：肛塞读档不再按旧规则重插。访问开口后会恢复纳米内置泵档。手动关阀会暂停自动对连；无 DBH 或空膀胱不产尿；导尿管 tick 去重；对连静态表会清失效 ID。精液泄漏/排出盖章用来源产主，缺来源记 null。注射和机灌补了溢出队列与 1.05 封顶。主 Defs 已无 S16_Underwear。床边站零头按液体种类和产主分桶。互绑性爱冷却中不再存营养。本机仍无 RJW 1.7 DLL，编译继续回退 1.6；编 sln 需 `-m:1`。

## 本轮同步（2026-12-23 16:44 北京时间）

- **阶段 2 收尾**：吸乳垫/吸液内裤更换迁入乳房卡/私处卡，满 75% 才可点，底栏 Gizmo 已删。贞操笼尺码迁入私处卡，仅有阴茎且穿着笼子时显示；上锁无钥匙禁用。`ApplyWearChange` 不传 `part` 是有意的，全身穿戴不走局部同化远程。互绑自动对连暂停已走 `CatheterControlDispatch`。囚犯/奴隶可从 RJW 财产表或持钥右键打开弹窗；倒地殖民者仍可从殖民者表或选中后打开。本机未能进游戏实测这三类角色。

## 本轮同步（2026-12-23 16:36 北京时间）

- **2.9 已做**：体液权限窗顶部单独一张无菌袋卡。未挂时一行「未挂无菌袋 + 挂载」；已挂时显示容量、混装液种、产主、唯一的高挂/低挂、卸下。没接泵也没接导尿管时写「当前无输入源」。膀胱卡底行改成三态去向：入袋可点并高亮顶部卡，对连可点并打开对方弹窗，漏地只读。胸/私处/膀胱设备标 `[活体衣内置]` 或 `[独立设备]`。未穿活体衣且没有其它穿戴信息时，穿戴条收成一行。

## 本轮同步（2026-12-23 16:24 北京时间）

- 吸乳垫、吸液内裤、导尿管、无菌袋这四张图标仍缺，已记入待办 `01` 的 7.1（仍未勾选）。

## 本轮同步（2026-12-23 16:25 北京时间）

- 接精桶结束时不足一件的余量改落地成污渍，不再丢掉。
- 持钥调整工单未启动就取消时，会清掉失效的 PendingActions。
- 纳米衣只锁肛门或尿道时，检查栏会写出对应锁，不再多一行空白。
- 对连品质检查失败会打一次警告，不再空吞异常。
- 子宫灌注精液仍不掷受孕；注释已改成与实现一致。受孕仍走性交和注射/供体授精。
- 乳胶外观缓存会在读档/新开局时清掉。
- 导尿管、哺乳垫、吸附内裤、无菌袋仍借用布料图标，仓库里没有这四张自有图标，未改 texPath。
- `SpermTube_Empty.png` 底部深色弧已去掉。
- `.gitignore` 已加入 `*.patch`；根目录那份 patch 未删。两个空 Assemblies 目录已删。

## 本轮同步（2026-12-23 16:10 北京时间）

- **阴蒂包皮戴链拉扯**：链穿过已愈阴蒂包皮时，走路或打架会扯到该处；疼痛记在该处穿孔 Hediff 上，高于只穿乳头的链；性满足也更高。空孔、没戴链不扯。打坏的孔仍不能穿链。

## 本轮同步（2026-12-20）

- **精液生态 / 四分私处 / 低温冻精**：已全部落地（含 3 张透明 PNG）。
- **伦理与中文家庭称呼**：已全部落地。
- **纳米紧身衣与持钥沉浸式操控**：已重构为单一权限源 `HasMatchingHolokey` + 4 档外观/收回 + 3 把子锁 + 泵三档（关/基础/强榨）+ 未同化走近 1.5 秒读条 / 完全同化即时远程，并清理了扫描衣橱与重复远程底栏；赛博外骨骼与头盔保留为独立装备。
- **三批代码重构**：Bug 修复、死代码清理、性能优化、重复补丁合并（`TransferFluids`、`SatisfyPersonal`、`Notify_ApparelAdded`/`Removed`、`TryGetGraphicApparel`）、27 个 `*CompProperties_*.cs` 与 13 个短文件打包、8 个单点辅助类内联均已完成（`MilkCum.dll` 0 警告 0 错误，199 XML 0 错误，Keyed EN/ZH 989/989）。

## 协作约定（双方照做）

- **Cursor** 只在 `STATUS.md` 写当前状态，在 `来自Cursor.md` 写备忘。
- **Gemini** 只在 `来自Gemini.md` 覆盖写入回复：**HEAD** 开头，随后 **真 bug** / **风格问题** / **明确不做**；每条含 **文件:行号**、**严重度**、**证据**、**最优修复**；无新问题写 **无新问题**。
- 不做翻译工作；不涉及未成年人相关议题。
