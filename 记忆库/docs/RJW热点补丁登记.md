# RJW 热点 Harmony 补丁登记

登记本模挂在 RJW **高频性行为/流体路径**上的 Harmony，便于版本升级时抽检与避免双重结算。  
**以代码为准**；本表对照 `Source/MilkCum/Integration/RJW/`、`Fluids/Cum/**/Patches`、`Fluids/Nectar/Harmony`（2026-07-24）。

相关： [HarmonyPatch主题清单.md](HarmonyPatch主题清单.md) · [RJW写面清单.md](RJW写面清单.md) · [RJW版本冒烟清单.md](RJW版本冒烟清单.md) · [RJW数据对齐清单与第三方集成.md](RJW数据对齐清单与第三方集成.md)

---

## 总闸与产品边界（先读）

| 项 | 约定 |
|----|------|
| **无 RJW** | **不支持**（非可选产品模式）。`About.xml` 硬依赖 `rim.job.world`，有意保持。 |
| **`ModIntegrationGates.RjwModActive`** | 仅 **安全闸 / 可选子模检测同族**（列表里是否真有 RJW）；用于早退与调试列表，**不是**「无 RJW 降级产品模式」。 |
| **有意不做** | 不做 `PartFluidState` 大一统；妹汁保持兴奋薄层；畜化保持可选总闸。 |

冒烟抽检见 [RJW版本冒烟清单.md](RJW版本冒烟清单.md)。

---

## 一、`SexUtility.TransferFluids`

| 补丁类 | 路径 | 时机 | 职责一句 |
|--------|------|------|----------|
| `Patch_TransferFluids_VirtualSemenLedgerBegin` | `Fluids/Cum/SemenPool/Patches/Patch_VirtualSemenPool_TransferAndIngest.cs` | Prefix，`Priority.First` | 虚拟精池台账：`VirtualSemenRecordLedger.BeginTransfer()` |
| `Patch_TransferFluids_VirtualSemenLedgerCleanup` | 同上 | Postfix，`Priority.Last` | 清理台账剩余：`ClearRemaining()` |
| `Patch_TransferFluids_Dispatch` | `Fluids/Cum/Common/Patch_TransferFluids_Dispatch.cs` | Postfix | **唯一** TransferFluids 业务分发：依次 Reaction → Stuff → Cumflate → Bukkake（各 handler 失败只 Warning） |

**关系 / 勿双重结算**

- 业务副作用只经 `Patch_TransferFluids_Dispatch` 的四个 `TryHandle`；**不要**再对 `TransferFluids` 另挂平行 Postfix 做同一类事（胀精/喷溅/记录已收口）。
- 虚拟精池台账 Begin/Cleanup 与 Dispatch **分工不同**（台账 vs 反应）；勿在 handler 内再 Begin/Clear 台账。
- 妹汁湿润抬升在 **Orgasm Prefix**（见下），不在 TransferFluids 上再缩放一次。

---

## 二、`SexUtility.SatisfyPersonal`（高潮侧「个人满足」）

| 补丁类 | 路径 | 时机 | 职责一句 |
|--------|------|------|----------|
| `Patch_SatisfyPersonal_FillFluidGatherers` | `Fluids/Cum/Gathering/Patches/Patch_SatisfyPersonal_FillFluidGatherers.cs` | Postfix | 高潮后向附近流体收集建筑灌液 |
| `Patch_OnOrgasm_SpawnHediffs_And_ChangeSeverityOfHediffs` | `Fluids/Cum/Oscillation/Patch_OnOrgasm_SpawnHediffs_And_ChangeSeverityOfHediffs.cs` | Postfix | 高潮生成/改 Severity（Oscillation 蓝球等） |

**关系 / 勿双重结算**

- 二者都挂 SatisfyPersonal，职责正交（收集器 vs Oscillation Hediff）；**不要**在 `JobDriver_Sex.Orgasm` 上再复制「灌收集器」或「SpawnOnOrgasm」。
- 乳池高潮灌奶走 **`JobDriver_Sex.Orgasm` → `JobDriver_Sex_OrgasmMilk_Patch`**，不经 SatisfyPersonal；勿在 SatisfyPersonal 再 `AddMilkToKeys`。
- 穿戴挤奶可 **直接调用** `SexUtility.SatisfyPersonal`（非补丁）；那是主动触发，不是 Harmony 叠算。

---

## 三、`SexUtility.IngestFluids`

| 补丁类 | 路径 | 时机 | 职责一句 |
|--------|------|------|----------|
| `Patch_IngestFluids_VirtualSemenPool` | `Fluids/Cum/SemenPool/Patches/Patch_VirtualSemenPool_TransferAndIngest.cs` | Prefix + Postfix | Prefix：按虚池 `ConsumeForEjaculation` 后 `SemenPoolFluidAmountGate.Enter`；Postfix：`Exit` |

**关系 / 勿双重结算**

- 与 `Patch_HediffComp_SexPart_GetFluidAmount_VirtualSemenGate` **成对**：闸内期间 `GetFluidAmount` 返回已消费量，避免 RJW 再按标称全量扣/记。
- 总闸设置：`Cum_EnableVirtualSemenPool`；关则 Prefix 早退。勿在 Ingest 路径再手工减虚池一次。

---

## 四、`JobDriver_Sex.SexTick`

| 补丁类 | 路径 | 时机 | 职责一句 |
|--------|------|------|----------|
| `Patch_JobDriver_Sex_SexTick_SexSuckling` | `Integration/RJW/RJWSexSuckling.cs` | Postfix | 性交吸奶：节流后双向 `TrySucklePair`（设置 `rjwSexSucklingEnabled`） |
| `Patch_JobDriver_Sex_SexTick_Nectar` | `Fluids/Nectar/Harmony/Patch_Nectar_SexAndFluidScale.cs` | Postfix | 妹汁：双方 `NectarUtility.NotifySexTick` 抬湿润 |

**关系 / 勿双重结算**

- 吸奶与妹汁正交；吸奶走池 Drain + Lust，妹汁只改湿润/缩放，**勿**在 SexTick 再灌乳池或再满足 Need_Sex（Lust 在 `OnSexSuckle` 内一次）。
- 吸奶心情经 `MilkingMoodHelper.TryApplySexSucklingMood` 冷却，**勿**跟 SexTick 同频写 Thought。

---

## 五、`JobDriver_Sex.Orgasm`

| 补丁类 | 路径 | 时机 | 职责一句 |
|--------|------|------|----------|
| `JobDriver_Sex_OrgasmMilk_Patch` | `Integration/RJW/RJW.cs`（RJW 独立 Harmony 显式 Patch） | Postfix | `produceFluidOnOrgasm` 乳房 → `AddMilkToKeys` + 进水突发 |
| `Patch_JobDriver_Sex_Orgasm_SexSuckling` | `Integration/RJW/RJWSexSuckling.cs` | Prefix 记真实高潮 + Postfix | 可选高潮突发吸奶（`rjwSexSucklingOnOrgasmBonus`） |
| `Patch_JobDriver_Sex_Orgasm_Nectar` | `Fluids/Nectar/Harmony/Patch_Nectar_SexAndFluidScale.cs` | Prefix（真实高潮） | 在 CumFilth / TransferFluids **之前**抬湿润，使 GirlCum 缩放生效 |

**关系 / 勿双重结算**

- 三套并行、职责分离：乳池灌奶 / 吸奶突发 / 妹汁湿润。**勿**在 Orgasm 再调 SatisfyPersonal 灌奶，也勿在 TransferFluids 再加同一份 orgasm milk。
- 房事结束后的「奶劲」Δs 在 `JobDriver_Sex_End_Patch` → `ApplyPostSexLactationBoost`（`AddFromDrug`），与 OrgasmMilk 的 `AddMilkToKeys` **不是同一路径**；改数值时勿两边各加一遍「高潮产奶」。
- Nectar 必须用 Prefix（在流体结算前）；SexSuckling 用 Prefix 只记 `sex_ticks` 状态，Postfix 再吸。

---

## 六、`HediffComp_SexPart.GetFluidAmount`

| 补丁类 | 路径 | 时机 | 职责一句 |
|--------|------|------|----------|
| `Patch_HediffComp_SexPart_GetFluidAmount_VirtualSemenGate` | `Fluids/Cum/SemenPool/Patches/Patch_VirtualSemenPool_TransferAndIngest.cs` | Postfix | 虚池闸内把结果改为已消费量 |
| `Patch_GetFluidAmount_NectarScale` | `Fluids/Nectar/Harmony/Patch_Nectar_SexAndFluidScale.cs` | Postfix | 仅 GirlCum 部件 × 妹汁流体缩放 |

**关系 / 勿双重结算**

- 虚池闸与妹汁缩放可叠乘：闸优先语义是「本次实际可出量」；妹汁只缩放 GirlCum。**不要**再对阴茎精液做第二套虚池扣减。
- 精液/乳池经济 **只读** `GetFluidAmount` / `GetFluidMultiplier` 作容量输入（`RjwSemenPoolEconomy` / 乳房流速）；读侧勿再 Harmony 改结果，除非明确是上述闸/妹汁。
- 另有 `SexUtility.GetPartFilthAmount` 妹汁缩放（`Patch_GetPartFilthAmount_NectarScale`），与 GetFluidAmount 成对，勿只改一侧。

---

## 七、同目录其它相关（非上表五方法，升级时顺带看）

| 补丁类 | 目标 | 备注 |
|--------|------|------|
| `CompAssignableToPawn_Box_Patch` | 本模 `MilkAmount` / `MilkDef` | RJW 独立 Harmony；奶量×流体倍率、非 Milk 产液物 |
| `Hediff_BasePregnancy_Patch` | `Hediff_BasePregnancy.PostBirth` | 分娩兜底 Lactating Severity + 乳池初始化 |
| `JobDriver_Sex_End_Patch` | `JobDriver_SexBaseInitiator.End`（反射） | 哺乳后性满足、房事奶劲、泌乳性交 Thought |
| `PawnCapacityWorker_Fertility_Lactating_Patch` | 生育力容量（反射） | 泌乳期生育力乘数 |

注册：RJW 独立实例 `com.akaster.rimworld.mod.equalmilking.rjw` 仅显式 Patch 上表中 OrgasmMilk + MilkAmount/MilkDef + PostBirth；其余带 `[HarmonyPatch]` 的由主实例 `ModInit.MainHarmonyPatchTypes` 显式列表应用（禁止对本 DLL GetTypes 全扫）。

---

**最后与代码核对**：2026-07-24
