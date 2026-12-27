> **归档说明**：本文为历史只读快照，**严禁**当作活跃待办执行。现行真源见 `docs/PROGRESS.md`、`docs/reference/` 与根目录 `AGENTS.md`。

# 待办：奶表格并入 RJW 表格 + 体液权限弹窗升级 + 多液体灌入/导尿管/集液袋方案

> **状态**：历史方案。剩余项以 `01-总待办与执行顺序.md` 为准。

> 核验基准：GitHub `temp/local-20261221` @ **`b257d03d`**（2026-12-23 源码核验）  
> 唯一权威缺陷总清单：[rjw-cummilk 深度审阅总清单（b257d03d）](https://docs.google.com/document/d/1LCHlAFJ5qMYkX1en2ULQ20XJyz1x95D3heIGnHx49x8/edit)（注：`P0-1 ~ P0-3`、`P1-1 ~ P1-6`、`P2` 缺陷已全部收口到总清单）

## 源码核验总览（一眼看清剩余项）

### 一、未做项（代码未落地）

1. **`[未做]` 解锁即自主 AI · 导尿管部分**：`JobGiver_PumpAutonomy.cs` 目前仅覆盖乳泵与生殖器泵（未接入停泵、满度 `≥80%` 开泵、`≤10%` 关泵），**尚未实现**导尿管自主开阀排尿、极端憋胀自行脱下如厕、低挂满袋自主换新空袋、高挂不适（`≥80%`）自主关阀/取下自保。
2. **`[未做]` 互绑完全乳胶体互挂对方活性乳胶袋共鸣 `×2` & 跨房间微量饱腹缓冲**：`LatexDualResonanceHelper.cs` 未见 `SterileBag` / `HighInfuse` 分支（目前互绑对连走 `CatheterLinkUtility`）。

### 二、部分完成 / 待设计确认

1. **`[部分完成 · 总清单已追踪]` 阶段二核心已知缺陷**：`DrainCumflation` 回归死循环（总清单 `P0-1`）、便携泵满袋/异产主仍漏地与生殖器泵 `Filth_Dirt`（`P0-3`）、`plugWorn` 存档默认值（`P1-1`）、上锁导尿管 Gizmo `actor == target`（`P1-2`）、`AccessGate` 未恢复纳米泵模式（`P1-3`）、导尿管直连/流控耦合（`P1-4`）、精液产主盖章错误（`P1-5`）。
2. **`[部分完成]` 阶段二生理后果与体验细节**：`MilkCum_FluidWomb / MilkCum_MilkBladder / MilkCum_MilkStuffed` 与 `LikesCumflation / Masochist`、`IsInSemiAssimZone`（`0.30f~0.80f`）均已落地，完整游戏内验证与微调待实机测试。

---

## 三、已落地归档（均已核对 `b257d03d` 源码）

- `[已落地]` **主表格改造**：旧 `PawnTable_Main.cs` / `Milk_PawnTable.cs` / `MainButtons.xml` / `PawnTableDefs.xml` 已删除；`Integrations/RJW/Patches/RJW_PawnTableDefs.xml` 已接入 RJW 3 表。
- `[已落地]` **五锁对称（含后庭锁 / 尿道锁）**：`Comp_NanoBodysuit.cs:28-29,66-67,96-97`（`anusLocked` / `AnusLocked`、`urethraLocked` / `UrethraLocked`）及 `Comp_LockableApparel.cs:167-168,243-244`。
- `[已落地]` **三层权限拆分**：`MilkPermissionExtensions.cs:13-40`（`WantsSelfHand` / `WantsSelfMachine` / `CanSelfHand` / `CanSelfMachine`）。
- `[已落地]` **清理废弃 Keyed 提示**：4 个旧 `SealCumTip / SealCumChastityTip / AllowDeflateTip / AllowDeflateChastityTip` 已全部移除；EN / ZH Keyed 均为 1301 键对齐。
- `[已落地]` **删除旧便携泵内部储液槽**：`storedBySide` 在全仓 0 残留。
- `[已落地]` **防 AI 自动误穿导尿管与肛塞**：`LockableApparelPatches.cs:115-116`（覆盖 `rjwex.anal_plug_def` 与 `Comp_Catheter`）。
- `[已落地]` **三腔室灌注 Hediff**：`Defs/HediffDefs/Hediffs_FluidInfusion.xml` 已定义 `MilkCum_FluidWomb`、`MilkCum_MilkBladder`、`MilkCum_MilkStuffed`。
- `[已落地]` **癖好心情反转与半同化区间**：`FluidPhysiologyUtility.cs:67-69,188-216,279-287`（`LikesCumflation`、`Masochist`、`IsInSemiAssimZone`、`NeedsAssimResupply`）。
- `[已落地]` **无菌袋动态着色**：`Comp_SterileBag.cs:152`（`ApplyDrawColor`）。
- `[已落地]` **便携泵自主开关**：`JobGiver_PumpAutonomy.cs` 已实现乳泵（及纳米衣内置乳泵）未接入停泵、满度 `≥80%` 开泵、`≤10%` 关泵；生殖器泵未接入停泵。
- `[已落地]` **弹窗内非远程部位控制按钮**：实查 `b257d03d` 源码已统一经 `CatheterControlDispatch.TryApply` / `TryApplyPartControl`（`CatheterControlDispatch.cs:57-94`）分流：本人未锁/远程（产主全身远程或互绑伴侣局部完全同化）即时生效，其他非远程持钥人派发 `JobDriver_KeyholderAdjustGear.QueueAction`（走近读条 90 tick / 1.5s），且 `EmTransientCache.ClearAll()`（`:101`）已接上 `ClearTransientCaches()`。边界细节：`Cards.cs:1035` 的「自动对连开 / 已暂停」直接调 `SetAutoLinkPaused` 为唯一即时例外；`ApplyWearChange`（`Cards.cs:491-516, 629, 1250-1258`）未传 `part`，互绑局部同化不算远程。
