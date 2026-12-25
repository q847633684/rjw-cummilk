HEAD: cfb75e05 | 更新时间: 2026-12-26 01:13

# 来自 Gemini 的工作同步单（`HEAD: cfb75e05` · 5 批未提交重构已验证）

- **代码基准**：`main` @ `cfb75e05`（工作区未提交；以下 5 批重构均已通过构建、单测、XML 与 Keyed 校验）
- **交付约定**：直接修改本地源码，**未生成 `.patch` 文件**；模组未发布，**不保留旧档兼容垫片**。
- **验证结果**：
  - `dotnet build Source\MilkCum\MilkCum.csproj -c 1.7 --no-restore`：**0 个警告 / 0 个错误**（产出 `Versions\1.7\Assemblies\MilkCum.dll`，RJW 1.6 程序集回退）
  - `dotnet test Source\MilkCum.Tests\MilkCum.Tests.csproj --no-restore`：**100 / 100 通过**
  - XML & Keyed：`XML=249 ERR=0 | ZH=1344 EN=1344 ZHDUP=0 ENDUP=0 DIFF=0`
  - 废弃符号零残留：`TickIndependentCharge`、`pendingAddedNutritionCredit`、`TransferChargeToBreastPools`、`DrainChargeNutrition`、`Hediff_ProlactinTolerance`、`DeepReservePoolEq`、`overflowCapturedBuffer`、`HasMechBreastTrait`、`HydraulicOverflowCaptureFraction`、`ComputeUterusCapacityMl` 等在 `Source/` 下均为 **0 命中**。

---

## 本轮已落地未提交的 5 批重构

### 批次 A · RJW 原生乳房 mL + 物理涨奶 + 8 项原生参数扩展
- 新增 `Source/MilkCum/Milk/Data/BreastVolumeMath.cs` + `Source/MilkCum.Tests/BreastVolumeMathTests.cs`。
- `MilkCumSettings.rjwBreastCapacityCoefficient` 替换为 `rjwBreastStorageRatio`（默认 `0.55`，范围 `25%–120%`，单侧超 `2500 mL` 软收敛、上限 `5000 mL`），同步更新 `Widget_AdvancedSettings.cs`、`MilkCumSettings.Fingerprint.cs` 与中英 Keyed。
- `BreastPoolExtensions.cs` 改为直接读取 RJW `PartSizeCalculator.Internal.TryGetBreastSize` 单侧体积（mL，不微调平胸曲线，仅防负数）× `rjwBreastStorageRatio`；接入 `partEfficiency`、RJW 年龄曲线（高科技义体胸 / `Ageless` / 胸部乳胶同化 ≥80% 免疫）、异体移植 3 天磨合与原主种族奶种、`comp.Fluid`、`DiscoverBreasts` / `AreBreastsHiddenByRjwPrivacy`、`HasNanoBreastSupport`。
- `RJWBreastTypeProfile.cs` 严格继承 RJW 原生 `CanRjwBreastLactate`（`Breasts`/`Udders` + `CanLactate` + `fluidMultiplier > 0` + `Fluid != null`），动态解析 `addedPartProps`（`solid && !betterThanNatural` 排除）与 `partTags`（`Resizable` / `STDImmune`）。
- `RJWBreastVisualSync.cs` 改为物理体积反推 `PartSizeCalculator.Inversion.TryInvertBreastVolume` → 可逆 `ForceSize`（empty/wean → `UnforceSize`）。
- 同步更新 `CompMilkCumMilkable.cs`、`HediffComp_MilkCumLactating.cs`、`BreastFullWalkHelper.cs`、`UiFlowLayout.cs`、`FluidAccessSnapshot.cs`、`Window_ProducerRestrictions.ControlTab.cs`、`BreastPoolTooltipHelper.cs`（全 `mL` / 罩杯 / 重量 `g`/`kg` 展示）。

### 批次 B · RJW 阴茎 / 阴道 / 肛门 / 膀胱原生参数化 + 可逆孔道 `ForceSize`
- 新增 `Source/MilkCum/Milk/Data/RjwOrificeMath.cs` + `Source/MilkCum.Tests/RjwOrificeMathTests.cs`、`Source/MilkCum/RJW/RJWSexPartExtensions.cs`、`Source/MilkCum/RJW/RJWOrificeVisualSync.cs`（`CompMilkCumMilkable.cs` 持久化 `visualForcedOrificeIds`）。
- 接入 `FluidInfusionUtility.cs`（动态子宫 / 直肠 / 膀胱 mL 容量、漏液倍率、`DiscoverGenitals` / `DiscoverAnus`、`RJWOrificeVisualSync.Sync`）、`HediffComp_FluidInfusion.cs`、`FluidPhysiologyUtility.cs`、`GenitalStateSync.cs`、`Comp_PortableCumPump.cs`、`Comp_PortableVaginaPump.cs`（兼容任意可收集 `comp.Fluid`）、`Comp_PortableGenitalPumpBase.cs`、`Comp_NanoBodysuit.cs`。

### 批次 C · 剩余 RJW 与原版原生参数接入
- `RjwOrificeMath.cs` & `RJWSexPartExtensions.cs` 扩展：`SexFluidDef`（污物 / 反射读颜色 / 止渴 / 任意孔摄入 / `ingestionDoers`）、`PawnData`（`isDemon` / `isSlime` / `raceSexDrive` / `Comfort`/`Service`/`Breeding` 指定徽章，不动 RJW 硬编码 false 的 `Milking`）、`xxx.feelingBroken`、`Need_Sex`、`FertilityToggle` 3 态切换、`Multiple` / `Prehensile` / `Glowing` / `Loose`、缓存版 `GetMetabolismLevel` 与 `BloodFiltration` 缩放。
- 联动接入 `FluidInfusionUtility.cs`、`FluidPhysiologyUtility.cs`、`CatheterFlowUtility.cs`、`LactationPhysiologyHelper.cs`、`RJWSexAndFertility.cs`、`Comp_PortableGenitalPumpBase.cs`、`HediffComp_LatexAssimilation.cs`、`BioTaijiResonanceSystem.cs`、`FluidAccessSnapshot.cs`、`ControlTab.cs`。

### 批次 D · 旧档垫片与死代码彻底清理
- 删除 `Source/MilkCum/RJW/RJWLactatingBreastSize.cs`、`GetLactatingBreastSeverityVirtual`、`LactationPhysiologyMath.BreastVisualSeverityDelta`、`BreastTraitAggregateMath.ExpectedVisualDeltaAtStretchCap` 及 2 个废弃单测。
- 清理 9 处残留：`overflowCapturedBuffer` 字段与序列化、不可达的 `HasMechBreastTrait()` / `IsMechHighYield()` 与 `HydraulicOverflowCaptureFraction()` / `TryEmitLowQualityOverflowMilk()`、`RJWBreastTypeProfile` 中的 `HydraulicBreasts` / `MechBreasts` 名字黑名单、`AnatomyRoutingMath.RectumComfortMl` / `ComputeUterusCapacityMl`（及 `AnatomyAndSideDrainTests` 3 行旧断言）、`Constants.ReferenceBreastSeverityForFlow`、`FluidInfusionUtility.GetLatexPartSeverity`、`FluidPhysiologyUtility.ApplyFertilitySuppression` 空桩、`Comp_PortableVaginaPump.lastCumflationWearerId`。
- 将最后 2 处硬编码 `ThingDefOf.Filth_Dirt`（`AnalSterileBagFlowUtility.cs:58`、`CatheterFlowUtility.cs:123`）改为 `RJWSexPartExtensions.ResolveLeakFilthDef(...)`。

### 批次 E · 原版轨道 4 项收口重构
1. **普通动物分轨回原版 `CompMilkable`**：`CompMilkCumMilkable.UseVanillaAnimalTrack`（非人形、非 Anomaly 实体、未挂 `Lactating`）保留各自 `milkIntervalDays`、`CurLifeStage.milkable`、`milkFemaleOnly`、基类 `CompTick`/`Active`/`Fullness`/`ActiveAndFull` 与原版 `Gathered`；两条轨共同拦 `Dead` 与 `IsShambler`；`PawnBodyUtilExtensions.Set` / `MilkCumSettings.RaceMilk.cs` / `CompMilkCumMilkableInjector.cs` 不再强覆盖非人形的间隔与母畜开关；`WorkGiver_MilkCumMilk.cs` 与 `JobDriver_MilkCumMilk.cs` 加普通动物快路径（免锁门，工时 `400f`）。
2. **乳池唯一主库 + `Charge` 单向只读镜像 + 单轨扣粮**：删除 `TickIndependentCharge`、`pendingAddedNutritionCredit`、`TransferChargeToBreastPools`、`DrainChargeNutrition`、`SetChargeFromPool` 及 UI 深层储备进度条；`LactatingAddedNutrition.ComputeEffective` 对乳池角色返回 `0f`；`SyncChargeFromPool` 单向覆写 `Charge = Clamp(poolNutrition, 0, fullChargeAmount)`；`CanActivate` 使用 `DualMilkStoreMath.ComputeDynamicSuckleMinNutrition`（小胸按满池 45% 启动，最低 `0.04`）。
3. **胃容量迁至 `StatDefOf.MaxNutrition`**：新增 `Source/MilkCum/Milk/Comps/StatPart_LactationMaxNutrition.cs` 与 `Patches/StatPart_LactationMaxNutrition.xml`，移除 `Need_Food.MaxLevel` Postfix 与 `HarmonyPatchSelfCheck` 对应项（保留饥饿阈值防倒挂与连吃补丁）。
4. **耐受恢复天数改 XML**：`Defs/HediffDefs.xml` 中 `MilkCum_Prolactin_Tolerance` 增加 `<showDaysToRecover>true</showDaysToRecover>`，移除 `MilkCumBootstrap.cs` 里的 `hediffClass` 覆写并删除 `Source/MilkCum/Milk/Comps/Hediff_ProlactinTolerance.cs`。

---

## 待进游戏实机抽查

- 普通奶牛/牦牛（未挂 `Lactating`）按各自 `milkIntervalDays` 正常产奶与被挤奶（不再被改写成 1 天或因缺 `Lactating` 停产）。
- AA/A 小胸角色在乳池达 45% 后可正常触发 `CanActivate` 亲喂；大胸维持原版 `0.248`。
- 角色信息卡 `MaxNutrition`（最大营养）正确显示「泌乳胃容量扩容: +X」，饱食度悬停仅剩单轨乳池净扣/回吸收。
- 催乳素耐受 Hediff 提示正常显示原版恢复天数且无报错。
- 奶牛/人形 `ForceSize` 物理涨奶与吸阴泵任意可收集 `comp.Fluid` 抽液正常。
