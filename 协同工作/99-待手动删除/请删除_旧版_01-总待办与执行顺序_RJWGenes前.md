# 01 · rjw-cummilk 总待办与执行顺序（唯一总执行清单）

> **怎么用**：**从上到下直接照着做**，每个阶段是一个独立提交批次，方便回滚排查。  
> 核验基准：GitHub `temp/local-20261221` @ **`b257d03d`**（2026-12-23 去重合并）  
> 交付要求：直接修改本地源码，**不要生成 `.patch` 文件**；每阶段改完跑 `dotnet build Source/MilkCum/MilkCum.csproj -c 1.7`（`TreatWarningsAsErrors=true`）。  
> 权威审阅底稿（**严禁删除**）：[rjw-cummilk 深度审阅总清单（b257d03d）](https://docs.google.com/document/d/1LCHlAFJ5qMYkX1en2ULQ20XJyz1x95D3heIGnHx49x8/edit)  
> 总览计数：**7 个阶段，共 51 条去重任务**（已剔除重复项；`P1-2` 随阶段 2 绕开，`BondageGear_Base.xml:47` 归入阶段 4.1，「点击对方名直达弹窗」并入阶段 2.9）。

---

## 阶段 1 · 紧急 Bug 修复（最先做，独立提交 · 3 项）

- [ ] **1.1 `P0-1` `DrainCumflation` 归零与排空 Job 防死循环**
  - 位置：`CumflationUtility.cs:191-209`、`JobDriver_DeflateClean.cs:85-130`、`JobDriver_DeflateDirty.cs:53-64`、`JobDriver_DeflateBucket.cs:26-61`
  - 干什么：在 `RemoveHediff` 前加 `cumf.Severity = 0f;`；同时在 `DeflateClean.ShouldEnd()` 与 `DeflateDirty.ShouldEnd()` 补 `!(pawn.health?.hediffSet?.hediffs?.Contains(cumflationHediff) ?? false)`。
  - 验收：排空完成即结束 Job，无无限排污 / 无限刷瓶子死循环。

- [ ] **1.2 `P0-2` 注册活性乳胶衣原位升级接单校验补丁**
  - 位置：`Recipe_UpgradeWornLockedLatex.cs:74-79, 145-164`、`PatchBootstrap.cs:29-36`
  - 干什么：将 `Patch_Bill_PawnAllowedToStartAnew_WornLatexUpgrade` 移入 `MilkCum.Milk.HarmonyPatches` 或在 `PatchBootstrap` 显式注册，并纳入 `HarmonyPatchSelfCheck`。
  - 验收：非持钥医生无法接取升级配方，不白烧材料。

- [ ] **1.3 `P0-3` 便携泵满袋/异产主暂停失效与生殖器泵污渍错误**
  - 位置：`Comp_PortableBreastPump.cs:185-300, 395-436`、`PumpExternalConnection.cs`（`TryRouteFluid`）、`Comp_PortableGenitalPumpBase.cs:368-464`、`Comp_PortableVaginaPump.cs:68-93`
  - 干什么：未接袋时保留按对应体液污渍泄漏到身上/地面（不强加攒整瓶）；已接袋但满容或异产主拒收时必须暂停抽液/保留零头，严禁调用 `FlushRemainderOut`；修正生殖器泵误用 `ThingDefOf.Filth_Dirt` 及未连袋静默销毁整瓶的问题。
  - 验收：满袋/异产主不漏地；未连袋时生殖器泵刷正确体液污渍且不丢整瓶。

---

## 阶段 2 · 弹窗 UI 与底栏 Gizmo 精简（独立提交 · 13 项）

> 设计总原则：**按「当前选中对象」切分**——选中小人时穿戴状态与部位控制统一收进体液权限弹窗，底栏彻底只留跨对象指挥与弹窗入口；选中建筑或需由地面物体向小人发起交互的物品时，保留底栏 Gizmo。  
> **明确砍掉 / 不迁入弹窗**：穿衣/脱衣（原版+`LockableApparelPatches.cs:14-44`）、普通/单部位/多部位衣物装锁解锁（右键 `FloatMenuOptionProvider_LockableApparel.cs:40-272` + `LockableApparelPatches.cs:48-99`，**不建顶部多部位紧凑条 / 模块 C**）、活体乳胶现场修补（留右键 `FloatMenuOptionProvider_LivingLatex.cs:15-69` + 底栏 `Comp_LivingLatex.cs:488-517`）。

### 必删底栏 Gizmo（8 处）
- [ ] **2.1 删除独立导尿管阀门 Gizmo**（`Source/MilkCum/Milk/Fluids/Comp_Catheter.cs:96-119`，`CompGetWornGizmosExtra()`，顺带绕开总清单 `P1-2`）。
- [ ] **2.2 删除纳米衣内置导尿管阀门 Gizmo**（`Source/MilkCum/Milk/Comps/Comp_NanoBodysuit.cs:191-221`，`CompGetWornGizmosExtra()`，同上绕开 `P1-2`）。
- [ ] **2.3 删除穿戴态装锁/解锁底栏 Gizmo**（`Source/MilkCum/Milk/Comps/Comp_LockableApparel.cs:450-497`，整段 `CompGetWornGizmosExtra()`；保留右键菜单、钥匙劫持与弹窗活体衣区原有 `:583-606` 总锁解锁）。
- [ ] **2.4 删除贞操笼地面态尺码 Gizmo**（`Source/MilkCum/RJW/RjwEx/Hediff_ChastityCage.cs:67-74`，`Comp_ChastityCageSize.CompGetGizmosExtra()`）。
- [ ] **2.5 删除独立乳泵穿戴态开关 Gizmo**（`Source/MilkCum/Milk/Comps/Comp_PortableBreastPump.cs:498-505`）。
- [ ] **2.6 删除独立乳泵地面态开关 Gizmo**（`Source/MilkCum/Milk/Comps/Comp_PortableBreastPump.cs:507-513`）。
- [ ] **2.7 删除独立生殖器泵穿戴态开关 Gizmo**（`Source/MilkCum/Milk/Comps/Comp_PortableGenitalPumpBase.cs:515-524`）。
- [ ] **2.8 删除独立生殖器泵地面态开关 Gizmo**（`Source/MilkCum/Milk/Comps/Comp_PortableGenitalPumpBase.cs:526-532`）。

### 弹窗精简与迁入（3 项）
- [ ] **2.9 无菌袋独立成顶部平级小卡 + 膀胱/尿道卡三态去向标签**
  - 干什么：未挂时顶部占 1 行（`未挂无菌袋 + 挂载`）；已挂时集中显示容量、混装液种、产主、**全局唯一高挂/低挂切换**、卸下；无输入源时显示只读提示 **`当前无输入源`**。去掉膀胱/尿道卡重复高/低挂按钮，改为三态只读去向标签：`输出 → 无菌袋`（点击定位高亮顶部无菌袋卡）、`对连中 → 对方名`（点击直达对方体液权限弹窗，已合并互绑提案项）、`输出 → 漏地`。单部位设备标 `[活体衣内置]` vs `[独立设备]`；活体衣未穿收起为一行。
  - 验收：全局仅 1 个高/低挂按钮；三态点击跳转均正常。
- [ ] **2.10 吸乳垫 / 吸液内裤更换迁入弹窗 + 删底栏**
  - 位置：`Source/MilkCum/Milk/Comps/Comp_ApparelFluidAbsorb.cs:45-62`
  - 干什么：迁入对应乳房卡 / 私处卡（`Props.genitalFluids == true`），`FillRatio >= 0.75f` 高亮可用，点击清零 `stored = 0f` 并调 `RealisticOverflowWetHelper.OnPadSwap`；删除底栏 `CompGetWornGizmosExtra()`。
- [ ] **2.11 贞操笼尺码切换迁入私处卡 + 删穿戴态底栏**
  - 位置：`Source/MilkCum/RJW/RjwEx/Hediff_ChastityCage.cs:76-111`、`Items_Bondage_ChastityCage.xml:44-58`（`blocks_penis = true`）
  - 干什么：迁入私处卡，**严格校验 `hasPenis && wearingCage`** 才显示；已锁且 `!AnyAccessibleKey(ap)` 时禁用并提示 `MilkCum.ChastityCage.NeedKey`；删除底栏穿戴态入口。

### 顺手核实项（2 项）
- [ ] **2.12 核实 `ApplyWearChange` 未传 `part` 参数**（`Window_ProducerRestrictions.Cards.cs:491-516, 629, 1250-1258`）：确认是有意仅限产主全身远程，还是补传 `part` 允许互绑伴侣局部同化远程改。
- [ ] **2.13 核实互绑「自动对连开 / 已暂停」未走鉴权**（`Window_ProducerRestrictions.Cards.cs:1035`）：直接调 `SetAutoLinkPaused`，确认是否需补 `CatheterControlDispatch` 权限校验。

> **阶段 2 必留清单**：地面物品仅留 `CompJewelryInstall.cs:31-52`；活体乳胶修补 `Comp_LivingLatex.cs:488-517` + 右键；跨对象/小人注入 3 处（`NeuralKeyring.cs:139-158`、`LatexAssimilationSystem.RemoteControl.cs:37-61`、`CompMilkCumMilkable.Gizmos.cs:11-34`）；全部 8 个建筑 + `Comp_BedsideStationStorage.cs:251-264`。  
> **阶段 2 特殊角色验收**：实测 **囚犯、奴隶、倒地小人** 均可通过 RJW 顶栏或右键菜单顺畅打开弹窗并改参。

---

## 阶段 3 · 核心 P1 / P2 缺陷修复（独立提交 · 12 项）

- [ ] **3.1 `P1-1` `Comp_NanoBodysuit.plugWorn` 读档自动重插**
  - 位置：`Comp_NanoBodysuit.cs:51-52, 113-117`
  - 干什么：移除 `plugWornSaved` 及其 `PostLoadInit` 旧档回退逻辑，保留 `Scribe_Values.Look(ref plugWorn, "MilkCum.NanoPlugWorn", false, forceSave: true)`。
- [ ] **3.2 `P1-3` `AccessGate.TryPrepare` / `Restore` 永久关闭纳米内置泵**
  - 位置：`AccessGate.cs:675-703, 907-910`、`Comp_NanoBodysuit.cs:340-349`
  - 干什么：在快照中保存并恢复 `BreastPumpMode` / `GenitalPumpMode`，清理 `AccessGate.cs:678` 死分支。
- [ ] **3.3 `P1-4` 导尿管直连 / 流控耦合 defects（4 合 1）**
  - 位置：`CatheterLinkUtility.cs:27-38, 218-239, 509-532, 650-724`、`CatheterFlowUtility.cs:90-107`、`Comp_NanoBodysuit.cs:144-157`、`Comp_Catheter.cs:86-94`
  - 干什么：手动关阀同步暂停自动直连；无 DBH / 空膀胱时不产尿；统一单入口按 tick 去重防双倍 Tick；定期清理静态字典中的无效 Pawn ID 并避免循环内线性全图遍历。
- [ ] **3.4 `P1-5` 精液排出/泄漏路径产主盖章错误（5 处）**
  - 位置：`HediffComp_LeakCum.cs:106`、`JobDriver_OverflowingCumflation.cs:79`、`JobDriver_DeflateDirty.cs:95`、`JobDriver_DeflateBucket.cs:48`、`Comp_PortableVaginaPump.cs:92`
  - 干什么：`chosenFluid?.pawn` 有效时用之，缺失来源记录时直接传 `null`，不回退成被内射者 `pawn`。
- [ ] **3.5 `P1-6` `b257d03d` 复核新发现（4 合 1）**
  - 位置：`SemenInjectionHelper.cs:30-37`（补 `> 1.01f` 溢出队列与 `NotifyExternalInflation`）、`JobDriver_OverflowingCumflation.cs:25`（调试日志改只读 `TryGetCumflationHediff`）、`FuckMachineTankInject.cs:251-252`（补 `Mathf.Min(1.05f, ...)` 封顶）、`FluidInfusionUtility.cs:154` vs `:168-190`（明确 `RouteCumToWomb` 是否受孕并统一注释与实现）。
- [ ] **3.6 `P2` 主 `Defs/` 裸跨模组 `ApparelLayerDef` 补 `MayRequire="rim.job.world"`**
  - 位置：`MilkCum_Apparel_PortablePumps.xml`、`MilkCum_Apparel_SterileBag.xml`、`MilkCum_Apparel_LivingLatex.xml`（50+ 处 `S16_Underwear`）。
- [ ] **3.7 `P2` `Comp_NanoBodysuit.CompInspectStringExtra` 单锁空行**
  - 位置：`Comp_NanoBodysuit.cs:170-176`（补肛门/尿道锁定文案或收敛外层条件）。
- [ ] **3.8 `P2` `Comp_BedsideStationStorage` 零头产主互相覆盖**
  - 位置：`Comp_BedsideStationStorage.cs:42-43, 104-117`（改为按 `(kind, producerId)` 分桶）。
- [ ] **3.9 `P2` `LatexDualResonanceHelper` 冷却外无条件存营养**
  - 位置：`LatexDualResonanceHelper.cs:215-246`（仅在 `TriggerSexBurstForOne` 返回 `true` 时执行 `DepositFluidNutrition`）。
- [ ] **3.10 `P2` `JobDriver_KeyholderAdjustGear` 未启动即取消泄漏闭包**
  - 位置：`JobDriver_KeyholderAdjustGear.cs`（入队/切档时定期清理失效 `loadID`）。
- [ ] **3.11 `P2` `JobDriver_DeflateBucket` 中断丢小数残留**
  - 位置：`JobDriver_DeflateBucket.cs:44-60`（补 `AddFinishAction` 兜底）。
- [ ] **3.12 `P2` 本地构建环境备注**
  - 说明：本地缺 RJW 1.7 DLL（回退 1.6），`MilkCum.sln` 需 `-m:1` 串行编译避免 `MSB5021`。

---

## 阶段 4 · 去重复造轮子与原版接入（按性价比 · 6 项）

- [ ] **4.1 移除 RJW 原生拘束衣基类叠挂的 `CompProperties_LockableApparel`**
  - 位置：`Integrations/RJW/Defs/ThingDefs/BondageGear_Base.xml:47`（先核实无非 RJW 自研装备误继承该基类后直接删除）。
- [ ] **4.2 冷冻精子库保鲜改为 Hook `CompRottable.RotRateAtTemperature`**
  - 位置：`Source/MilkCum/Milk/Buildings/Building_CryoSemenBank.cs:34-54`（Postfix 返回 `0f` 或抽离 `IsInActiveCryoBank`，去掉 `TickRare` 格内物品倒扣 `RotProgress`）。
- [ ] **4.3 缩窄全图无差别遍历**
  - 位置：`FluidProducerUtility.cs:140,214`（`AllThings` → `ThingsOfDef` / `ThingsInGroup` / `GenClosest.ClosestThingReachable`）；`NeuralKeyring.cs:248,266,281,291`、`FloatMenuOptionProvider_LockableApparel.cs:110`（`AllPawnsSpawned` → `FreeColonistsAndPrisonersSpawned` 等对应子集）。
- [ ] **4.4 三座流体建筑抽取共享基类或 `Comp_ProducerFluidTank`**
  - 位置：`Building_FluidFeedMachine.cs:71,76,102,405-409`、`Building_LatexPool.cs:58,63,82,380-384`、`Building_LivingLatexTube.cs:77,82,120,661-665`、`WorkGiver_LatexFacilities.cs:11-60`（统一 `stored*` / `allowAutoRefuel` / `ExposeData` / Gizmo / `AcceptsFluidThing`，**保留按产主/血统过滤，不强套原版 `CompRefuelable`**）。
- [ ] **4.5 统一 `IsPowered` 扩展方法（含 `breakdownComp`）**
  - 位置：`Building_CryoSemenBank.cs:18`、`Building_FluidFeedMachine.cs:82`、`Building_LatexBed.cs:43`、`Building_LatexOccupantPod.cs:24`、`Core/Building_Milking.cs:52-53`。
- [ ] **4.6 对齐 / 抽离「通电保鲜 + 断电 3 天余冷」同构逻辑**
  - 位置：`Comp_BedsideStationStorage.cs:14-19,38-41`、`Building_CryoSemenBank.cs:13-19,37-41`。

> **明确不动清单（防误拆）**：设施联动（已复用原版 `CompAffectedByFacilities.LinkedFacilitiesListForReading`）、`Comp_BedsideStationStorage` 与 `Building_LatexOccupantPod` 的 `ThingOwner<Thing>` 容器、14 处 `HediffComp_*` 的 `CompPostTickInterval`、自定义 `Alert`、`JobGiver_StealMilk.cs:45`（已用 `FoodSourceNotPlantOrTree`）。

---

## 阶段 5 · 玩法扩展未做项（按需做 · 5 项）

- [ ] **5.1 细半透明贴地弧线软管视觉渲染**（`CatheterLinkUtility.cs` 及 `Source/MilkCum/Milk/` 下新增贴地软管绘制）。
- [ ] **5.2 同房对连协同工作效率加成 & 工作选址偏好靠近伴侣**（`CatheterLinkUtility.cs` 接入 `WorkSpeed`、`Source/MilkCum/Milk/Givers/` 接入 `res.IsMutual` / 对连伴侣选址偏好）。
- [ ] **5.3 双人真空束缚模式（`vacuumRestraintMode`）休眠闭环联动**（`CatheterLinkUtility.cs`）。
- [ ] **5.4 互绑完全乳胶体互挂对方活性乳胶袋共鸣 `×2` & 跨房间微量饱腹缓冲**（`LatexDualResonanceHelper.cs` 新增 `SterileBag` / `HighInfuse` 分支）。
- [ ] **5.5 解锁即自主 AI · 导尿管部分**（`JobGiver_PumpAutonomy.cs` 补导尿管自主开阀排尿、极端憋胀自行脱下如厕、低挂满袋自主换空袋、高挂不适 `≥80%` 自主关阀/取下自保）。

---

## 阶段 6 · 可选低优重构与清理（10 项）

- [ ] **6.1 `LatexApparelVisualCache.cs:105-106`**：先设计贴图生命周期（防 `GraphicDatabase` 指向已销毁贴图/读档泄漏），再补 `ClearTransientCaches()` 并接入 `EmTransientCache.ClearAll()`。
- [ ] **6.2 `GenRecipe.MakeRecipeProducts`（3 处归口）**：`LivingLatexRecipePatches.cs:438`、`RecipeProductProducerPatch.cs:16`、`Recipe_DonorSyringe_CopyDonor.cs:195`。
- [ ] **6.3 翻译硬拼接改 XML `{0}` 占位符**（延后，约 26 处 / 11 文件，如 `Widget_CumpilationSettings.cs`）。
- [ ] **6.4 可选模块抽象合并**：亲属吸引/偏好（4 文件）、放气清洁/排污（5 文件）、体液增减状态组件（3 文件）；流体容器 3 建筑已在 `4.4`。
- [ ] **6.5 超长单方法（`>=150` 行）拆解**：`Window_ProducerRestrictions.cs:DoWindowContents()`、`JobDriver_MilkCumMilk.cs:MakeNewToils()`、`CompMilkCumMilkable.Pool.cs:UpdateMilkPools()`、`MilkCumSettings.cs:ExposeData()`。
- [ ] **6.6 集中缓存高频查找**：逐步收口分散的 `DefDatabase.GetNamedSilentFail`、`AccessTools.TypeByName` / `Method` 与 `ContentFinder<Texture2D>.Get`。
- [ ] **6.7 代码卫生**：`CatheterLinkUtility.cs:418`、`LatexAssimilationHelper.cs:195`、`JobDriver_UseLatexFacility.cs:288` 空 `catch {}` 补 `Log.WarningOnce`；合并 `Comp_BedsideStationStorage.cs:215-225` 相邻 `PostLoadInit`；逐步将 25 个旧命名空间文件统一为 file-scoped namespace。
- [ ] **6.8 删除误提交补丁**：仓库根目录 `rjw-cummilk_batch30_fixes_post_1e2cc3fe.patch`，并在 `.gitignore` 加入 `*.patch`。
- [ ] **6.9 清理旧版空目录**：`Versions/Integrations/RJW/Assemblies`、`Versions/Release/Assemblies`。
- [ ] **6.10 清理参考目录 `其他模组/`**（`RFD 1.0.7 A`、`rjw-shiny-expansion-main`）：资源迁移完毕后移出主仓或加入 `.gitignore`。

---

## 阶段 7 · 美术资源待办（2 项）

- [ ] **7.1 补绘 4 件自定义透明底物品图标**：`MilkCum_Catheter`、`MilkCum_NursingPad`、`MilkCum_AbsorbentUnderwear`、`MilkCum_SterileBag`。
- [ ] **7.2 清理底图杂线**：`Textures/Things/Building/LivingLatexTube/SpermTube_Empty.png` 底部杂黑弧线。

---

## 统一编译与总验收

```bash
dotnet build Source/MilkCum/MilkCum.csproj -c 1.7
```
（启用 `TreatWarningsAsErrors=true`；如编整个 `.sln` 请加 `-m:1` 串行编译。）

- [ ] 直接修改本地源码，**未生成 `.patch` 文件**。
- [ ] 编译零警告、零错误，且未改动 `rjw-cummilk 深度审阅总清单（b257d03d）`。
- [ ] 每完成一个独立阶段，已单独提交便于回滚排查。
- [ ] 阶段 2 完成后已实测 **囚犯、奴隶、倒地小人** 三类角色均可通过 RJW 顶栏或右键菜单正常打开弹窗并改参。
