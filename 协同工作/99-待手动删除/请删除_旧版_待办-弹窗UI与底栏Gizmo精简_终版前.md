# 待办：弹窗 UI 与底栏 Gizmo 精简（瘦身定稿版）

> 核验基准：GitHub `temp/local-20261221` @ **`b257d03d`**（2026-12-22 定稿）  
> 设计总原则：**按「当前选中对象」切分**——选中小人时，穿戴状态与部位控制统一收进体液权限弹窗；选中建筑或需由地面物体向小人发起交互的物品时，保留底栏 Gizmo。  
> 权威缺陷总清单（**不要修改**）：[rjw-cummilk 深度审阅总清单（b257d03d）](https://docs.google.com/document/d/1LCHlAFJ5qMYkX1en2ULQ20XJyz1x95D3heIGnHx49x8/edit)  
> 交付要求：直接修改本地源码，**不要生成 `.patch` 文件**。

---

## 一、明确砍掉 / 不再迁入弹窗（已有原版 / RJW / 右键覆盖）

以下功能**不要**迁入 `Window_ProducerRestrictions*.cs`，也**不要**新建顶部「多部位装备 / 锁具紧凑条」或「模块 C」大杂烩：

1. **穿衣 / 脱衣**：原版服装栏与右键菜单已覆盖，`LockableApparelPatches.cs:14-44` 已接通 `IsLocked` / `has_lock`。弹窗**不做任何穿脱按钮**。
2. **普通 / 单部位 / 多部位衣物「装全息锁 + 解锁」**：右键菜单 `FloatMenuOptionProvider_LockableApparel.cs:40-272` 与 `CompUnlockBondageGear.DoEffect` 劫持（`LockableApparelPatches.cs:48-99`）已覆盖人物 / 尸体 / 地面 / 双人神经解绑全部场景。
   - **不再迁入弹窗**，**不建顶部多部位锁具紧凑条**。
   - 被锁器官卡内只留**只读锁定角标**（如 `被贞操裤锁定`），不画任何解锁/装锁按钮。
3. **活体乳胶现场修补**：已有 `FloatMenuOptionProvider_LivingLatex.cs:15-69`（右键地面乳胶）+ `Comp_LivingLatex.cs:488-517`（底栏 Gizmo），**不硬塞进体液权限弹窗**（保持现状）。

---

## 二、本次实际要删的底栏 Gizmo

### A. 必删（6 处）

| 处置 | 文件与行号 | 方法 / 类型 | Keyed 键名 | 说明 |
|---|---|---|---|---|
| **必删** | `Source/MilkCum/Milk/Fluids/Comp_Catheter.cs:96-119` | `CompGetWornGizmosExtra()`（`Command_Toggle`） | `MilkCum.CatheterValveOpenLabel` / `CatheterValveClosedLabel` / `CatheterValveDesc` | 独立导尿管阀门开关，与弹窗 100% 重复，删除顺带绕开总清单 `P1-2`（上锁后 `actor == target` 必拒）。 |
| **必删** | `Source/MilkCum/Milk/Comps/Comp_NanoBodysuit.cs:191-221` | `CompGetWornGizmosExtra()`（`Command_Toggle`） | `MilkCum.CatheterValveOpenLabel` / `CatheterValveClosedLabel` / `CatheterValveDesc` | 纳米衣内置导尿管阀门开关，同上。 |
| **必删** | `Source/MilkCum/Milk/Comps/Comp_LockableApparel.cs:450-497` | `CompGetWornGizmosExtra()`（整段装锁 / 解锁） | `MilkCum.Lock.InstallLockGizmo` / `UnlockGizmo` 及 `*Desc` | 删除整段穿戴态底栏装锁/解锁 Gizmo；保留右键菜单、钥匙劫持以及弹窗活体衣区原有 `:583-606` 总锁解锁。 |
| **必删** | `Source/MilkCum/RJW/RjwEx/Hediff_ChastityCage.cs:67-74` | `Comp_ChastityCageSize.CompGetGizmosExtra()` | `MilkCum.ChastityCage.SizeGizmo` / `SizeGizmoDesc` | 地面未穿戴态贞操笼尺码切换 Gizmo 一并删除；改为仅穿戴态且 `hasPenis && wearingCage` 时在私处卡切换。 |
| **必删** | `Source/MilkCum/Milk/Comps/Comp_PortableBreastPump.cs:507-513` | `CompGetGizmosExtra()`（地面态） | `MilkCum.PortablePumpOn` / `Off` / `ToggleDesc` | 地面未穿戴独立乳泵不会运行，统一等穿戴后在弹窗乳房卡开关。 |
| **必删** | `Source/MilkCum/Milk/Comps/Comp_PortableGenitalPumpBase.cs:526-532` | `CompGetGizmosExtra()`（地面态） | `{KeyPrefix}On` / `Off` / `ToggleDesc` | 地面未穿戴独立生殖器泵不会运行，统一等穿戴后在弹窗私处卡开关。 |

### B. 可选删（穿戴态泵开关）

| 处置 | 文件与行号 | 方法 / 类型 | Keyed 键名 | 说明 |
|---|---|---|---|---|
| **可选删** | `Source/MilkCum/Milk/Comps/Comp_PortableBreastPump.cs:498-505` 与 `Comp_PortableGenitalPumpBase.cs:515-524` | `CompGetWornGizmosExtra()`（`Command_Toggle`） | `MilkCum.PortablePumpOn` / `Off` / `ToggleDesc`、`{KeyPrefix}On` / `Off` / `ToggleDesc` | 穿戴态开关可选删除（弹窗已有对应乳房卡 / 私处卡开关）。 |

---

## 三、本次实际要做的弹窗精简与迁入（3 项）

1. **外挂容器 · 无菌袋（独立设备）独立成顶部平级小卡**
   - 未挂时：仅占一行（`未挂无菌袋 + 挂载`）。
   - 已挂时：集中显示容量、混装液种、产主、**全局唯一的高挂 / 低挂切换**、卸下。
   - **去掉**膀胱 / 尿道卡里重复的「高挂 / 低挂」切换按钮，统一改成只读去向标签（`输出 → 无菌袋` / `输出 → 漏地`），点击定位并高亮顶部无菌袋卡。
   - 下方器官卡内的单部位设备仍需清晰区分 `[活体衣内置]` vs `[独立设备]` 来源标签；活体乳胶紧身衣区未穿戴时收起为一行。

2. **吸乳垫 / 吸液内裤更换（迁入弹窗 + 删底栏）**
   - 原位置：`Source/MilkCum/Milk/Comps/Comp_ApparelFluidAbsorb.cs:45-62`（`MilkCum.AbsorbSwapUnderwear` / `AbsorbSwapPad` 及 `*Desc`）。
   - 目标位置：迁入对应乳房卡（吸乳垫）/ 私处卡（`Props.genitalFluids == true` 吸液内裤）。
   - 逻辑：`FillRatio >= 0.75f` 时高亮可用，点击清零 `stored = 0f` 并调用 `RealisticOverflowWetHelper.OnPadSwap(apparel.Wearer)`；同步删除底栏 `CompGetWornGizmosExtra()` 入口。

3. **贞操笼尺码切换（迁入私处卡 + 删全部底栏尺码 Gizmo）**
   - 原位置：`Source/MilkCum/RJW/RjwEx/Hediff_ChastityCage.cs:67-111`（地面态 `:67-74` 直接删除；穿戴态 `:76-86` 迁入弹窗后删除）。
   - 目标位置：迁入**私处卡**（`Integrations/RjwExBondage/Defs/ThingDefs/Bondage/Items_Bondage_ChastityCage.xml:44-58` 实证 `blocks_penis = true`、`GenitalsBPG`，只锁阴茎）。
   - **严格校验**：**必须同时校验 `hasPenis && wearingCage` 才显示**（原 Gizmo 未判 `hasPenis`）；已锁且 `!AnyAccessibleKey(ap)` 时禁用并提示 `MilkCum.ChastityCage.NeedKey`。

---

## 四、源头重叠清理项（单列提醒双重力核实）

- `Integrations/RJW/Defs/ThingDefs/BondageGear_Base.xml:47` 给 RJW 原生拘束衣基类叠挂了 `CompProperties_LockableApparel`，导致原生拘束衣背了两套锁逻辑。
- **操作前先核实**：若确认不需要给原生拘束衣再加动态全息锁，直接去掉该行；若仍需保留则维持现状并备注原因。

---

## 五、必须保留清单与 Bug 边界

### 必须保留原处
- **地面物品 Gizmo（仅 1 处）**：
  - `Source/MilkCum/KCD/CompJewelryInstall.cs:31-52`（穿刺饰品安装，物体对小人发起交互）。
- **活体乳胶现场修补**：`Comp_LivingLatex.cs:488-517` + `FloatMenuOptionProvider_LivingLatex.cs:15-69`（保持现状，不塞进弹窗）。
- **跨对象 / 小人注入 Gizmo（3 处）**：
  - `Source/MilkCum/RJW/NeuralKeyring.cs:139-158`
  - `Source/MilkCum/Milk/Comps/LatexAssimilationSystem.RemoteControl.cs:37-61`
  - `Source/MilkCum/Milk/Comps/CompMilkCumMilkable.Gizmos.cs:11-34`
- **全部 8 个建筑 + 床旁工作站储物 Gizmo**：
  - `Building_Milking.cs:123-175`、`Building_LatexBed.cs:69-84`、`Building_LatexDisplayPod.cs:186-201`、`Building_LatexRecreationPod.cs:203-235`、`Building_LatexPool.cs:333-386`、`Building_FluidFeedMachine.cs:398-440`、`Building_LivingLatexTube.cs:654-716`、`Building_FuckMachine.cs:176-250`、`Comp_BedsideStationStorage.cs:251-264`（全部吐出）。

### 权限分流与 Bug 边界（防误改）
- **`CatheterControlDispatch` 保持不变**：弹窗部位控制仍走 `TryApply` / `TryApplyPartControl`（`CatheterControlDispatch.cs:57-94`），本人未锁 / 远程即时生效，非远程持钥人走近 1.5s 读条。附注两个已知边界：`Window_ProducerRestrictions.Cards.cs:1035` 自动对连暂停直接调 `SetAutoLinkPaused`；`ApplyWearChange`（`Cards.cs:491-516, 629, 1250-1258`）未传 `part`。
- **总清单 `P1-2`**：随删除 `Comp_Catheter.cs:96-119` 与 `Comp_NanoBodysuit.cs:191-221` 底栏阀门 Gizmo 一并绕开。
- **总清单 `P0-3`（不在本次范围）**：便携泵 `CompTickRare` 满袋 / 异产主仍漏地、生殖器泵误用 `Filth_Dirt`，**不要误标为已修**。

---

## 六、验收自检清单

- [ ] 弹窗内无任何穿脱衣按钮、无普通/多部位衣物装锁解锁按钮、无活体乳胶现场修补按钮，且未新建「多部位紧凑条 / 模块 C」。
- [ ] 底栏已删除全部 6 处必删 Gizmo：`Comp_Catheter.cs:96-119`、`Comp_NanoBodysuit.cs:191-221`、`Comp_LockableApparel.cs:450-497`、`Hediff_ChastityCage.cs:67-74`、`Comp_PortableBreastPump.cs:507-513`、`Comp_PortableGenitalPumpBase.cs:526-532`；弹窗活体衣区原有 `:583-606` 总锁解锁正常。
- [ ] 未挂无菌袋时顶部占 1 行（`未挂无菌袋 + 挂载`）；已挂时全局只有 **1 个**高/低挂切换；膀胱/尿道卡仅留只读去向标签并可点击定位无菌袋卡。
- [ ] 吸乳垫 / 吸液内裤更换已迁入对应乳房卡 / 私处卡（`FillRatio >= 0.75f` 高亮），底栏对应 Gizmo 已删。
- [ ] 贞操笼尺码仅在穿戴态且 `hasPenis && wearingCage` 时于私处卡显示；地面态与无阴茎/未穿笼情况均不显示。
- [ ] 地面物品仅保留 `CompJewelryInstall.cs:31-52`，以及活体乳胶修补、神经密钥环、远程陈列舱、弹窗入口、全部 8 个建筑 + `Comp_BedsideStationStorage.cs:251-264` 均保留正常。
- [ ] 已核实 `Integrations/RJW/Defs/ThingDefs/BondageGear_Base.xml:47` 的 `CompProperties_LockableApparel` 是否移除并记录结论。
- [ ] `dotnet build Source/MilkCum/MilkCum.csproj -c 1.7`（`TreatWarningsAsErrors=true`）零警告、零错误，未生成 `.patch` 文件。
