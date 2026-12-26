HEAD: 21a68ea2 | 更新时间: 2026-12-26 15:06

# 来自 Gemini 的工作同步单（`HEAD: 21a68ea2` · 批次 F–I 未提交改动已验证）

- **代码基准**：`main` @ `21a68ea2`（工作区未提交；以下批次 F–I 均已通过构建、单测、XML 与残留校验）
- **交付约定**：直接修改本地源码，**未生成 `.patch` 文件**；模组未发布，**不保留旧档兼容垫片**。
- **验证结果**：
  - `dotnet build Source\MilkCum\MilkCum.csproj -c 1.7 --no-restore`：**0 个警告 / 0 个错误**（产出 `Versions\1.7\Assemblies\MilkCum.dll`，RJW 1.6 程序集回退）
  - `dotnet test Source\MilkCum.Tests\MilkCum.Tests.csproj --no-restore`：**100 / 100 通过**（0 失败，0 跳过）
  - XML & Keyed：`XML=503/503 ERR=0 | ZH=1475 EN=1475 DIFF=0`
  - 废弃符号零残留：`AccessGatePart`、`FromLegacyPart`、`OptionalModuleHub`、`TickFromHediffApparel`、`TryMilkEthicsAwkward` 均为 **0 命中**（同时保持批次 D/E 旧符号 0 命中）

---

## 本轮已落地未提交（批次 F–I）

### 批次 F · `IsAdult()` 上游收口 + 婴儿亲喂（0–2 岁 Baby）拆解
- **`IsBabyForNursing()` 与全局成年线拆解**：
  - `Source/MilkCum/Milk/Helpers/PawnBodyUtilExtensions.cs`：新增 `IsBabyForNursing()`（人形严格 `DevelopmentalStage.Baby`，动物/机械体沿用 `<= Baby` 或 `<= BabyAge`）。
  - `Source/MilkCum/Milk/HarmonyPatches/Breastfeed.cs`、`ChildcareHelper.cs`、`JobGiver_MilkCumBreastfeed.cs`、`JobDriver_ForcedBreastfeed.cs`：拆分「婴儿亲喂 / 未满成年线拒绝（`BabyTooOld`）/ 成年互喂」三段；非婴儿目标走 `ForceWait` 不抱人不送婴儿床。
  - `MilkQualityFoodPreference.cs`、`MilkQualityHelper.cs`、`LactationPhysiologyHelper.cs`、`LactationSocialHelper.cs`、`Window_ProducerRestrictions.Table.cs`、`PawnMilkQueryExtensions.cs` 统一改用 `IsBabyForNursing()`。
  - 对齐 `AnimalBreastfeed.ExposeData` 默认 `BabyAge`（`1f` → `0.2f`）与 `Widget_BreastfeedSettings.cs` 机械体回退（`0f` → `99999f`）。
- **补齐 5 处 `IsAdult()` 遗漏门禁**：
  - 人形泌乳/挤奶入口（`CompMilkCumMilkable.cs`、`CompMilkCumMilkable.LactationMaintain.cs`、`Patch_ProlactinAddiction.cs`、`WorkGiver_MilkCumMilk.cs`、`JobGiver_MilkSelf.cs`）。
  - 主动吸奶（`JobGiver_ActiveSuckle.cs`）。
  - 乳胶池/床/灌注/导管对连（`WorkGiver_LatexFurniture.cs`、`Building_LatexPool.cs`、`Building_LatexBed.cs`、`FluidInfusionUtility.cs`、`CatheterLinkUtility.cs`）。
  - 生殖/体液升级手术（`AdultSurgeryAge.cs` 新增 4 项手术名及 `MilkCum_SurgeryUpgrade_*` 前缀，保留医疗例外）。
  - 确认雕塑舱 `Comp_BiosculpterPod_LactationBoostCycle.cs` 已用 `!occupant.IsAdult()`。
- **`IsAdult()` 上游收口（清理纯下游冗余）**：
  - 在 `Source/MilkCum/Core/MilkCumSettings.RaceMilk.cs` 的 `CanBreastfeedEver` 收口 `if (mom.RaceProps.Humanlike && !mom.IsAdult()) return false;`。
  - 删除 7 个文件共 13 处纯下游冗余调用（`JobGiver_MilkCumBreastfeed`、`JobGiver_ActiveSuckle`、`JobGiver_MilkSelf`、`JobDriver_ActiveSuckle`、`JobDriver_ForcedBreastfeed`、`ChildcareHelper`、`RJWLustIntegration`），现存 **26 行 / 27 次**（含补齐 `Cumpilation/Common/PartUtility.cs` 的 `using MilkCum.Milk.Helpers;`）。
  - `RJWLustIntegration` 仅保留 `baby.IsAdult()` 区分母婴亲喂与成年互喂，婴儿亲喂不涨性需求。

### 批次 G · 死代码、孤立定义与 S16 旧分流清理（含纠正 `25a9c980` 报告误报）
- **纠正误报**：`Defs/ThoughtDefs/ThoughtDefs_SiblingBond.xml` 中的 `MilkCum_SiblingSelfAcceptance`、`MilkCum_SiblingPartnerMutual`、`MilkCum_SiblingColonyWhisper` 均挂有 `ThoughtWorker` `<workerClass>` 正在工作，**保留 3 个 XML ThoughtDef**，仅删除 `MilkCumDefOf.cs` 内未引用的字段。
- **删除死文件**：`Source/MilkCum/Milk/Helpers/OptionalModuleHub.cs`。
- **删除未引用 DefOf 与孤立 XML**：`MilkCumDefOf.cs` 移除 `Milk_ProducerRestrictions`、`MilkCum_CryoSemenBank` 及上述 3 个 `MilkCum_Sibling*` 字段（保留建筑/列/Thought XML）；删除孤立 `MilkCum_RecoveringFromLactationDistress`（`Defs/ThoughtDefs.xml` + 简中 `MilkCum_LactationSocial.xml`）。
- **删除 51 个 0 引用静态方法/空壳**：覆盖 A/B 组、6 个纯空壳（含 `RelationSyncGuard.RunGuarded`/`_syncDepth`/`InSync`、`EventHelper.ReloadHandler`/`OnDefsReloaded`/`TriggerDefsReloaded`）及 3 个 UI 工具。
- **删除旧转发、S16 旧分流与修正过时注释**：
  - `ChildcareHelper.cs` 改调 `EvaluateKinshipFluidEthics` 并删除 `LactationSocialHelper.TryMilkEthicsAwkward`。
  - 删除 `CompHediffApparel.cs` 的回退调用及 `VibratorPhysiologyMaintainHelper.cs` 的 `TickFromHediffApparel`、`TickGenitalMaintainLegacy`（保留仍在用的 `CowpersFloor`）。
  - 修正 2 处过时注释：`MilkCumSettings.cs:44`（默认 16，滑条 16–25）、`CompProperties_ShowProducer.cs:53`（后奶满额守恒营养与满足心情）。

### 批次 H · 7 个半成品小玩法上线生效（均不破坏乳池营养 1:1）
1. `NotifyOutsiderMeddle`：外人越界插手同胞性交互被拦时触发伴侣守护嫉妒（`Patch_SiblingBondHooks.BlockOutsiderSex`）。
2. `NoteForcedBypass`：医疗/喂食应急绕过同胞排他完成时写入「别无选择」记忆（`Patch_SiblingBondHooks.JobEnded`）。
3. `CoSleepRestMultiplier`：`Need_Rest.TickResting` Prefix 挂入同胞同床 `×1.05` 休息恢复（`Patch_SiblingBondExpansion.cs`）。
4. `SexFluidAmountMultiplier` 与 `GetSemenOutputMultiplier`：挂入 `CumflationUtility.cs`、`GatheringUtility.cs` 与 `Comp_PortableCumPump.cs`。
5. `UnbreakableKeepsLock`：`Recipe_ForceRemoveLockedApparel` 强拆面对「不可破坏」基因时额外再掷一次 `CheckSurgeryFail`（不软锁）。
6. `OrgasmRushDrainFactor`：挂入 `JobDriver_MilkCumMilk.cs` 与 `ChildcareHelper.SuckleFromLactatingPawn`（仅加速排空，仍严格 1:1 扣池）。

### 批次 I · `AccessGatePart` 全仓 12 文件迁移到 `[Flags] UnifiedBodyPort`
- 统一改用位与判断（兼容单侧与聚合掩码），删除 `AccessGatePart` 枚举与 `BodyPortResolver.FromLegacyPart`。
- 覆盖文件：`AccessGate.cs`、`BodyPortResolver.cs`、`HediffComp_LatexAssimilation.cs`、`FluidInfusionUtility.cs`、`BioTaijiResonanceSystem.cs`、`JobGiver_AskKeyholderUnlockPump.cs`、`WorkGiver_MilkCumMilk.cs`、`BreastFullWalkHelper.cs`、`BreastPoolExtensions.cs`、`MenuHelper.cs`、`FluidAccessSnapshot.cs`、`Window_ProducerRestrictions.cs`。

---

## 历史批次摘要（已合入 `cfb75e05`..`21a68ea2`）
- **批次 A–E**：RJW 原生乳房 mL + 物理涨奶 + 8 项参数扩展；阴茎/阴道/肛门/膀胱原生参数化 + 可逆孔道 `ForceSize`；剩余 RJW/原版参数接入；旧档垫片与死代码清理；普通动物分轨回原版 `CompMilkable`、乳池唯一主库 + `Charge` 单向镜像 + 单轨扣粮、胃容量迁至 `StatDefOf.MaxNutrition`、耐受恢复天数改 XML。

---

## 待进游戏实机抽查
- 成年线滑条设为 16 或 25 时：0–2 岁婴儿仍可正常亲喂、3 岁～`< adultMinYears` 不可亲喂也不进入成人互喂/挤奶/主动吸奶；婴儿亲喂不涨 RJW 性需求。
- 同胞同床共眠休息恢复 `×1.05`；外人插手同胞性交互被拦时伴侣触发守护嫉妒；医疗/喂食应急绕过完成写入「别无选择」记忆。
- 拥有 `Unbreakable` 基因的角色强拆锁具手术难度提高（仍可重试不软锁）；`OrgasmRush` 基因挤奶/吸奶排空速度提升且仍严格 1:1 扣池。
- 普通奶牛/牦牛（未挂 `Lactating`）按各自 `milkIntervalDays` 正常产奶与被挤奶；AA/A 小胸达 45% 后触发 `CanActivate`。
- 角色信息卡 `MaxNutrition` 正确显示胃容量扩容；催乳素耐受 Hediff 提示显示原版恢复天数且无报错。
- 奶牛/人形 `ForceSize` 物理涨奶与吸阴泵任意可收集 `comp.Fluid` 抽液正常；全部 6 款 S16 震动器经新版 `Comp_VibratorPhysiology` 正常运行。
