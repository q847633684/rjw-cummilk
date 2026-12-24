# rjw-cummilk 巡检状态（STATUS）

- **基准 Commit（`origin/temp/local-20261221`）**: `80351017`（`Docs: 来自Cursor translation + vibrator physiology sync`，2026-12-24 00:05:45 +0800）
- **`origin/main` 基准**: `429aff8c`（`main` 分支自 2026-12-20 后无新提交；最新开发与修复集中于 `origin/temp/local-20261221`）
- **巡检区间**: `b257d03d..80351017`（`temp/local-20261221`，33 个新提交）
- **目标版本**: RimWorld 1.7（`net10.0` / Waylith），不做旧存档迁移，不引入重型框架
- **RJW 引用策略**: 日常构建与实机测试继续用本机 **RJW 1.6 程序集回退** 编译（缺 1.7 DLL 时构建脚本的默认行为）；**待后续附属模组普遍支持 RJW 1.7 后**，再单独放入 RJW 1.7 DLL，跑一次 `-p:RequireRjw17=true` 做 API 断层探路（勿默认开启该属性、勿为此改 `Directory.Build.props` 或业务代码）。
- **验证状态**: 静态代码推断，未经游戏内验证。沙盒无 `dotnet` SDK，未执行编译与测试；未编造 FPS/TPS/GC 数据。
- **静态脚本核查结果（`80351017`，仅扫实际加载路径）**:
  - XML 格式错误：0
  - UTF-8 / `U+FFFD` 异常：0
  - 重复 `defName`：0
  - `MilkCumDefOf` 非 `MayRequire` 缺失：0
  - 非测试 C# 文件数：`541`
  - `LoadFolders.xml` `IfModActive` 未列于 `About.xml` `<loadAfter>`：仅 `rim.job.world.onahole`（已知 Won't-Do，豁免）
  - `Versions/1.7/` DLL 产物：`MilkCum.dll`（1.4M）、`MilkCum_PipeSystem.dll`（17K）、`MilkCum_Onahole.dll`（4.5K）

## 本轮已落地 / 已修复（`b257d03d..80351017`）

- **上轮 3 项 P0 与 4 项 P1 全部闭环验证**：
  - `Source/MilkCum/Cumpilation/Cumflation/CumflationUtility.cs:202-204`：`RemoveHediff(cumf)` 前已置 `cumf.Severity = 0f;`（修复泄精死循环）。
  - `Source/MilkCum/Core/PatchBootstrap.cs:38`：`Patch_Bill_PawnAllowedToStartAnew_WornLatexUpgrade` 已显式注册。
  - `Source/MilkCum/Milk/Comps/Comp_PortableGenitalPumpBase.cs`：已移除 `Filth_Dirt`；`3a9e18db` 保留便携泵未送出余量并重试。
  - `Source/MilkCum/Cumpilation/Cumflation/JobDriver_OverflowingCumflation.cs:25`：已改用 `TryGetCumflationHediff(pawn)`。
  - `Source/MilkCum/RJW/FuckMachine/FuckMachineTankInject.cs:252,259`：已补 `Mathf.Min(1.05f, ...)` 钳制与 `RjwGenesCompat.NotifyExternalInflation`。
  - `Source/MilkCum/Milk/Helpers/SemenInjectionHelper.cs:37-39`：已补 `> 1.01f` 溢出队列检查与 `RjwGenesCompat.NotifyExternalInflation`。
  - `Source/MilkCum/Milk/Helpers/LatexApparelVisualCache.cs:109`：已补充 `ClearTransientCaches()`。
- **阶段 2–8 与迁移联动落地**：
  - `f316d2c8`–`b966d009`：阶段 2–8（体液权限窗迁入吸乳垫/吸液内裤/贞操笼、肛塞读档、纳米泵恢复、导尿管对连与软管、冻精罐腐败 Tick、4 件专属物品图标、RJW Genes 软桥、空精子管杂弧清理、空目录清理）。
  - `4c0a421f`–`3622f108`：加载顺序、肛塞无菌袋、启动耗时打点、服装层/BPG/分类重构、乳头饰品图标与吸附内裤图标重绘。
  - `02c7e324` / `0eb268b8` / `ad7ec6c2`：S16 震动器生理维持（`VibratorPhysiologyMaintainHelper.cs`）、S16 食品联动（`S16FoodIngestHelper.cs`）、KCD 穿孔软读（`KcdPiercingFluidAccessHelper.cs`）及中英文翻译统一。

## 当前活跃问题（`80351017`，静态代码推断，未经游戏内验证）

### 真 bug

无（0 项）。

### 风格问题

- `Source/MilkCum/Milk/Helpers/VibratorPhysiologyMaintainHelper.cs:69,85` | 严重度（P3） | 证据（IL/调用链）：新增辅助类在运行期重复调用 `DefDatabase<HediffDef>.GetNamedSilentFail(defName)`，未做静态字典/字段缓存。 | 最优修复：改为静态只读缓存字段或 `Dictionary<string, HediffDef>` 惰性缓存。
- `Source/MilkCum/Milk/Helpers/S16FoodIngestHelper.cs:35-37` | 严重度（P3） | 证据（IL/调用链）：每次食用触发均重复调用 `DefDatabase<ThoughtDef>.GetNamedSilentFail(...)` 查找 `MilkCum_GirlCumScentComfort` / `Awkward` / `ComfortMild`。 | 最优修复：改为静态惰性缓存字段或直接挂入 `MilkCumDefOf`。
- `Source/MilkCum/Milk/Helpers/KcdPiercingFluidAccessHelper.cs:68,80` | 严重度（P3） | 证据（IL/调用链）：重复调用 `DefDatabase<HediffDef>.GetNamedSilentFail(defName)` 查询穿孔 Hediff，未做缓存。 | 最优修复：改为静态缓存映射。

### 值得但非必需

- `其他模组/`（提交 `ebed01f3`） | 严重度（P3） | 证据（IL/调用链）：仓库根目录 `RFD 1.0.7 A` 与 `rjw-shiny-expansion-main`（15,000+ 参考文件）未接入 `LoadFolders.xml`，不影响运行但拖慢 Git 拉取与 Diff。 | 最优修复：确认参考完毕后移出主仓或加入 `.gitignore`。

### 已落地但仍待游戏内确认

- 阶段 2–8 核心流程、S16 震动器生理维持、肛塞无菌袋、启动打点汇总与 `origin/main` 合并计划。

## 明确不做（Won't-Do）

- 婴儿啼哭、成长缸喂养、年龄回退、尿布
- 穿刺改产量、繁殖台提纯、四段羞耻
- 派系收乳任务、商队自动装瓶、酒味留在奶里
- 双孔同塞（保持阴道塞与肛塞分离）
- `About.xml` 补回 `rim.job.world.onahole` 到 `<loadAfter>`（作者明确不做）
- 恢复旧 `Apparel/Latex` 路径或已删除的 28 件旧乳胶衣/集精腰带/体液密封衣
- 删除 `MilkCum_Nano*` 形态穿戴图

## 技术豁免与反误报规则

- 中文翻译缺口（延后处理，不报）
- `HumanMilk.tex.png` / `Integrations/` 贴图路径（`<texPath>.../Name.tex</texPath>` 对应 `Name.tex.png`）
- `net10.0` 下 `foreach (var k in dict.Keys) dict[k] = ...` 不抛异常
- `ThingComp.PostIngested` Harmony 钩子（`CompIngredients` 未覆写）
- 剩余约 40 处低频 `GetBreastPoolEntries()`
- `TransformLabel` 缓存、`FoodOptimality` 装箱、`Stuffing`/`Bukkake`/`GatheringUtility` 字典缓存
- `DBH`/`PrivacyPlease`/`RJWSexAndFertility` 委托编译
- `BloodlineMeditationPatches` ACI 计算、`Stages.cs` 162 阶段、`hungerFactor = 1f`
