HEAD: ab59335c (2026-12-23 核验通过，origin/temp/local-20261221)

> 说明：本稿严格遵循 `00-协同.md` / `00-怎么读.md` 约定，并已对照 `01-总待办与执行顺序.md` 勾选进度与最新提交 `ab59335c`。
> - **已核验修复（移出待修）**：`1.1` P0-1（`967681b5`，`DrainCumflation` 置 `0f` + `JobDriver_DeflateClean.ShouldEnd` 补 `Contains`）、`1.2` P0-2（`967681b5`，`PatchBootstrap` 显式注册 + `HarmonyPatchSelfCheck` 自检）、`1.3` P0-3（`3a9e18db`，`IsConnectedBagBlocked` + `pendingMilk`/`pendingFluid` 重试 + 生殖器泵改 `fluid?.filth ?? ThingDefOf.Filth_Vomit`）。
> - **待推送核验**：`01-总待办与执行顺序.md` 中 `2.1`～`2.8`（含绕开 `P1-2`）已标 `[x]`，但远端 `ab59335c` 尚未见对应提交，推测仍在本地。

## 真 bug

- `Source/MilkCum/Milk/Comps/Comp_NanoBodysuit.cs:51-52,113-117` | **P1（待办 3.1 / P1-1）** | **证据**：`Scribe_Values.Look(ref plugWorn, "MilkCum.NanoPlugWorn", false)` 在 `false` 时省略 XML 节点，读档 `PostLoadInit` 误判为旧档（`!plugWornSaved`）而强行插回已拔出肛塞，且违背不做旧档兼容原则。 | **最优修复**：移除 `plugWornSaved` 及 `PostLoadInit` 旧档回退逻辑，保留 `Scribe_Values.Look(ref plugWorn, "MilkCum.NanoPlugWorn", false, forceSave: true)`。
- `Source/MilkCum/Milk/Helpers/AccessGate.cs:675-703,907-910`（联动 `Comp_NanoBodysuit.cs:340-349`） | **P1（待办 3.2 / P1-3）** | **证据**：`TryPrepare` 调 `nano.SetOpening(..., true, byKeyholder: true)` 会顺带将 `breastPumpMode`/`genitalPumpMode` 置 `Off`，`Restore` 未保存并恢复泵模式；`AccessGate.cs:678` 的 `else if` 仅 `nano == null` 可达，属死分支。 | **最优修复**：状态快照保存并恢复 `BreastPumpMode`/`GenitalPumpMode`，清理 L678 死分支。
- `Source/MilkCum/Milk/Fluids/CatheterLinkUtility.cs:27-38,218-239,509-532,650-724`、`CatheterFlowUtility.cs:90-107`、`Comp_NanoBodysuit.cs:144-157`、`Comp_Catheter.cs:86-94` | **P1（待办 3.3 / P1-4）** | **证据**：手动关阀后 `ScanMap` 每 45 tick 强制 `PrepareForLink` 重开阀断袋；未校验 DBH/膀胱充盈度即凭空产尿；内置导尿管与独立 `Comp_Catheter` 并存时双倍 Tick；5 个静态字典不清理销毁 Pawn ID 且 `FindPawnById` 循环内线性全图遍历。 | **最优修复**：手动关阀同步暂停自动直连；无 DBH/空膀胱不产尿；统一单入口按 tick 去重；定期清理无效 Pawn ID。
- `Source/MilkCum/Cumpilation/Leaking/Comps/HediffComp_LeakCum.cs:106`、`JobDriver_OverflowingCumflation.cs:79`、`JobDriver_DeflateDirty.cs:95`、`JobDriver_DeflateBucket.cs:48`、`Comp_PortableVaginaPump.cs:92` | **P1（待办 3.4 / P1-5）** | **证据**：5 处均已按权重抽出 `chosenFluid`，但给 `CumProducerForNextSpawn` 赋了宿主而非实际供精者。 | **最优修复**：`chosenFluid?.pawn` 为有效产主时用之，缺失来源记录时直接传 `null`，不回退成被内射者 `pawn`（宁可无产主，绝不张冠李戴）。
- `Source/MilkCum/Milk/Helpers/SemenInjectionHelper.cs:30-37` | **P1（待办 3.5 / P1-6）** | **证据**：注射精液将 `cumf.Severity` 最高加至 `1.05f`，但漏调 `TryQueueOverflowingCumflation(recipient)` 与 `RjwGenesCompat.NotifyExternalInflation(recipient)`。 | **最优修复**：在 `Severity` 累加后补齐 `if (cumf.Severity > 1.01f) CumflationUtility.TryQueueOverflowingCumflation(recipient);` 与 `MilkCum.Compat.RjwGenesCompat.NotifyExternalInflation(recipient);`。
- `Source/MilkCum/Cumpilation/Cumflation/JobDriver_OverflowingCumflation.cs:25` | **P1（待办 3.5 / P1-6）** | **证据**：调试日志仍调 `GetOrCreateCumflationHediff(pawn)`（同文件 L46/60/67 已改只读），异常启动或读档膨胀已消失时会凭空创建 0 严重度 Hediff。 | **最优修复**：改为只读 `CumflationUtility.TryGetCumflationHediff(pawn)` 并判空。
- `Source/MilkCum/RJW/FuckMachine/FuckMachineTankInject.cs:251-252` | **P1（待办 3.5 / P1-6）** | **证据**：`ApplyCumflation` 直接 `hed.Severity += sev;` 无上限封顶（对比 `FluidInfusionUtility.cs:180` 与 `SemenInjectionHelper.cs:33` 均封顶 `1.05f`）。 | **最优修复**：改为 `hed.Severity = Mathf.Min(1.05f, hed.Severity + sev);`。
- `Source/MilkCum/Milk/Comps/Comp_BedsideStationStorage.cs:42-43,104-117` | **P2（待办 3.8）** | **证据**：`fluidRemainder`/`fluidRemainderSource` 仅按 `(int)InfusedFluidKind` 建键，双人床共用集液站时零头产主互相覆盖。 | **最优修复**：按 `(kind, producerId)` 分桶存储。
- `Source/MilkCum/Milk/Helpers/LatexDualResonanceHelper.cs:215-246` | **P2（待办 3.9）** | **证据**：两次 `DepositFluidNutrition(..., 0.20f)` 在 `MutualSexCooldownTicks`（60000 tick）冷却判断之外无条件执行，短时间重复互动可刷满共鸣池。 | **最优修复**：由 `TriggerSexBurstForOne` 返回 `bool`，仅触发成功时存入对应营养。

## 风格问题

- `Source/MilkCum/Milk/Fluids/FluidInfusionUtility.cs:154` vs `:168-190` | **P2（待办 3.5 / P1-6）** | **证据**：注释写「兼容受孕与自动椅泻精」，但 `RouteCumToWomb` 内未触发受孕尝试。 | **最优修复**：确认设计意图——导管灌精需要受孕则补受孕尝试，否则修正注释。
- `Defs/ApparelDefs/MilkCum_Apparel_PortablePumps.xml`、`MilkCum_Apparel_SterileBag.xml`、`MilkCum_Apparel_LivingLatex.xml` | **P2（待办 3.6）** | **证据**：主 `Defs/` 存在裸跨模组 `ApparelLayerDef` 引用（`rjw_Apparel_Breast`、`rjw_Apparel_Genitals`、`S16_Underwear` 50+ 处）。 | **最优修复**：补齐 `MayRequire="rim.job.world"`。
- `Source/MilkCum/Milk/Comps/Comp_NanoBodysuit.cs:170-176` | **P2（待办 3.7）** | **证据**：外层条件含 `anusLocked || urethraLocked`，内部仅拼接胸与私处文案，单锁肛门/尿道会多出空行。 | **最优修复**：补齐肛门/尿道锁定文案，仅列表非空时追加换行。
- `Source/MilkCum/Milk/Jobs/JobDriver_KeyholderAdjustGear.cs` | **P2（待办 3.10）** | **证据**：`AddFinishAction` 注册在 `MakeNewToils` 内，Shift 排队后未启动即取消时 `PendingActions` 闭包残留。 | **最优修复**：入队/切档时定期清理失效 `loadID`。
- `Source/MilkCum/Cumpilation/Leaking/Jobs/JobDriver_DeflateBucket.cs:44-60` | **P2（待办 3.11）** | **证据**：中断时未凑满 `fluidPerItem` 的 `amountDeflated` 小数残留丢失。 | **最优修复**：如需严格守恒，补 `AddFinishAction` 折回或落污物。
- `rjw-cummilk_batch30_fixes_post_1e2cc3fe.patch` 及 `Versions/Integrations/RJW/Assemblies`、`Versions/Release/Assemblies` | **P3（待办 6.8/6.9）** | **证据**：根目录误提交补丁文件（15,263 字节），遗留 2 个空旧目录。 | **最优修复**：删除并 `.gitignore` 加入 `*.patch`。
- `Source/MilkCum/Milk/Fluids/CatheterLinkUtility.cs:418`、`LatexAssimilationHelper.cs:195`、`JobDriver_UseLatexFacility.cs:288` | **P3（待办 6.7）** | **证据**：核心逻辑存在空 `catch {}` 静默吞错。 | **最优修复**：改为带 `OneShot` 的 `Log.WarningOnce`。
- `Source/MilkCum/Milk/Comps/Comp_BedsideStationStorage.cs:215-225` | **P3（待办 6.7）** | **证据**：相邻两段 `if (Scribe.mode == LoadSaveMode.PostLoadInit)`。 | **最优修复**：合并为一段。
- `Source/MilkCum/Milk/Helpers/LatexApparelVisualCache.cs:105-106` | **P3（待办 6.1）** | **证据**：静态 `TextureCache`/`GraphicCache` 缺少 `ClearTransientCaches()`。 | **最优修复**：设计贴图生命周期后补充并接入 `EmTransientCache.ClearAll()`。
- `Defs/ThingDefs/Apparel_FluidCare.xml` 及 `SpermTube_Empty.png` | **P3（待办 7.1/7.2 美术）** | **证据**：4 件自定义物品图标（`MilkCum_Catheter`、`MilkCum_NursingPad`、`MilkCum_AbsorbentUnderwear`、`MilkCum_SterileBag`）待补绘，`SpermTube_Empty.png` 底部有黑弧杂线。 | **最优修复**：补绘透明底 2D 图标并清理黑弧。

## 明确不做

- 婴儿啼哭、成长缸喂养、年龄回退、尿布、穿刺改产量、繁殖台提纯、四段羞耻、派系收乳任务、商队自动装瓶、酒味留在奶里、双孔同塞（保持阴道塞与肛塞分离）、`About.xml` 补回 `rim.job.world.onahole` 到 `<loadAfter>`。
- 不恢复旧 `Apparel/Latex` 路径与 28 件旧乳胶衣/集精腰带/体液密封衣，不删除 `MilkCum_Nano*` 形态穿戴图。
- 不强行把 `SemenInjectionHelper` / `FuckMachineTankInject` 塞进 `FluidInfusionUtility.AddFluid`。
- 不做翻译类审阅；不修改 `STATUS.md`、`来自Cursor.md`、`04-ChatGPT/*`、`01-总待办与执行顺序.md` 或在线 Google 文档；`99-待手动删除` 不当待办。
