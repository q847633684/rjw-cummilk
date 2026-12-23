HEAD: 429aff8c (2026-12-20 核验通过)

> 说明：相对 `a76fe045` 已拉取并核验 `429aff8c`（共变动 219 个文件；非测试 C# 文件 542 → **505**，净减 37）。自动静态核验：**XML 语法错误 0**、**同类型重复 `(DefType, defName)` 0**、**Keyed EN/ZH 1227/1227 差异 0**。已核实落地：`BodyFluidVisualHelper.cs` 失效状态名修复、3 处 `.First()` 空列表崩溃修复、`MilkCumSettings.cs` 存档键名统一、2 处 `CompPostTick` 降频、`Building_LatexDisplayPod.cs` 改遍历 `SlavesOfColonySpawned`、删除空文件 `RJW.cs` 与死文件 `PawnColumnWorker_MilkProducer.cs`、合并 27 个 `*CompProperties_*.cs` 与 13 个短文件、内联 8 个单点辅助类、统一 4 组高频重复挂载补丁（`TransferFluids` 5→1、`TryGetGraphicApparel` 4→1、`SatisfyPersonal` 3→1、`Notify_ApparelAdded/Removed` 2/3→1）。

## 真 bug

无新问题（上轮 4 项 P2、`BodyFluidVisualHelper.cs` 失效状态名、3 处 `.First()` 崩溃与 NaN 源头均已确认修复）。

## 风格问题

1. `Source/MilkCum/Milk/Comps/CompMilkCumMilkable.cs:402-405` | **P3** | **证据**：`allowedSucklers`、`allowedHandMilkers`、`allowedMachineMilkers`、`allowedConsumers`（`LookMode.Reference`）在 `PostLoadInit` 中未见 `RemoveAll` 清理 `null` 或已销毁小人引用。 | **最优修复**：下次改动该文件时，在 `PostLoadInit` 中统一剔除 `p == null || p.Destroyed`。

2. 剩余 5 处重复挂载 Harmony 补丁（新增 2 处，其余延续）：
   - `WorkGiver_DoBill.TryFindBestBillIngredientsInSet`（3 处）：`LivingLatexRecipePatches.cs:255`、`Recipe_DonorSyringe_CopyDonor.cs:77`、`FluidRecipePatches.cs:10` | **P3** | **证据**：新功能加入后由 2 处增至 3 处。 | **最优修复**：按职责收敛或明确 `Priority` 顺序。
   - `Pawn_JobTracker.StartJob`（2 处）：`HediffComp_LatexVacuumBed.cs:44`、`NanoBodysuitPatches.cs:71` | **P3** | **证据**：两处均挂在 `StartJob` 上。 | **最优修复**：保持低风险各自独立即可，若后续出现顺序冲突再统一分发。
   - 延续：`GenRecipe.MakeRecipeProducts`（3 处）、`Bill.IsFixedOrAllowedIngredient`（3 处）、`FoodUtility.WillEat`（2 处，均在 `NanoBodysuitPatches.cs:37,48`）。 | **P3** | **最优修复**：`FoodUtility.WillEat` 同文件可顺手合二为一，其余按需归口。

3. `Source/PipeSystem/Alert_MilkingPipeDisconnected.cs:39,44,62,68` | **P3**（延续，独立项目待非沙盒环境验证） | **证据**：`GetReport()` 重复查找 `MilkCum_MilkNet` 与 `Milk`，且双次遍历 `AllBuildingsColonistOfClass<Building_Milking>()`。 | **最优修复**：静态缓存并合并为单次遍历。

4. `Source/MilkCum/Milk/Helpers/LatexApparelVisualCache.cs:105-106` | **P3**（延续，可选） | **证据**：静态 `TextureCache` / `GraphicCache` 无 `ClearTransientCaches()` 入口。 | **最优修复**：补充并接入 `EmTransientCache.ClearAll()`。

5. `Defs/ThingDefs/Apparel_FluidCare.xml` | **P3**（已知待补） | **证据**：`MilkCum_NursingPad` 仍借用原版布料地面图标。 | **最优修复**：后续补绘专属地面图标并替换 `<texPath>`。

## 明确不做

- 婴儿啼哭、成长缸喂养、年龄回退、尿布、穿刺改产量、繁殖台提纯、四段羞耻、派系收乳任务、商队自动装瓶、酒味留在奶里、双孔同塞（保持阴道塞与肛塞分离）、`About.xml` 补回 `rim.job.world.onahole` 到 `<loadAfter>`。
- 不恢复旧 `Apparel/Latex` 路径与 28 件旧乳胶衣/集精腰带/体液密封衣，不删除 `MilkCum_Nano*` 形态穿戴图。
- 贴图压缩/去重/缩图本次不做；遵守既有技术豁免与反误报规则（见 `STATUS.md`）。
