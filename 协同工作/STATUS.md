# rjw-cummilk 巡检状态（STATUS）

- **进度以** `01-总待办与执行顺序.md` **为准**。
- **当前分支**: `temp/local-20261221`
- **当前 HEAD**: `d10ed24c`（2026-12-23 16:55:09 北京时间，`更改`）
- **基准 Commit（`origin/temp/local-20261221`）**: `b257d03d`（`推送`，2026-12-22 21:21:05 +0800）
- **`origin/main` 基准**: `429aff8c`（`main` 分支自 2026-12-20 后无新提交；最新开发与修复集中于 `origin/temp/local-20261221`）
- **权威总清单（唯一主清单，严禁删除）**: [rjw-cummilk 深度审阅总清单（b257d03d）](https://docs.google.com/document/d/1LCHlAFJ5qMYkX1en2ULQ20XJyz1x95D3heIGnHx49x8/edit)
- **去重说明（2026-12-23）**: 所有已收录在 `rjw-cummilk 深度审阅总清单（b257d03d）` 中的活跃问题（P0-1 ~ P0-3、P1-1 ~ P1-6、P2 全部、可选清理及美术待办）已自本文档移除，避免双份维护。本文档仅保留总清单**未覆盖**的独有差异项、基准元数据、已落地摘要与豁免规则。
- **目标版本**: RimWorld 1.7（`net10.0` / Waylith），不做旧存档迁移，不引入重型框架
- **验证状态**: 静态代码推断，未经游戏内验证。沙盒无 `dotnet` SDK，未执行编译与测试；未编造 FPS/TPS/GC 数据。
- **静态脚本核查结果（`b257d03d`，仅扫实际加载路径）**:
  - XML 格式错误：0
  - UTF-8 / `U+FFFD` 异常：0
  - 重复 `defName`：0
  - `MilkCumDefOf` 非 `MayRequire` 缺失：0

## 本轮已落地 / 已修复（`f8e8aa25..b257d03d` 及此前核验闭环）

- `686f9b2f`（batch9，32 项）：修复 `f8e8aa25` 的 7 项 P1/P2 问题（男性子宫校验、精液禁入分流、`RefreshLatexInfusionBuffs`、`PumpExternalConnection`、导尿管底栏 `actor`、`DrawCheckColumn` 只读、`Downed` 自动泵等）。
- `0ed5046b`：`CatheterControlDispatch.IsAuthorizedKeyholder` 增加 `part` 参数并复用 `IsRemote(actor, target, part)`。
- `fe018f2a`：导尿管流路单一真相源（`IsBuiltInHiddenByOpenUrethra` / `IsFlowPathActive`），打开尿道自动关阀并清空挂法。
- `c55572ef` / `a944f828` / `5c5fcd66` / `0e099934`：`PartAccessUtility` 外部锁具覆盖、`IsAiAvoidedGear` 改组件检测、泵暂停原因与消耗提醒分离。
- `107c2860`：`RimworldAnimationsCompat.cs` 改为 `Expression.Lambda` 编译强转包装并加 `try/catch` 兜底。
- `b541424d`：`MilkCum_LatexRecreationPod` `passability` 改为 `PassThroughOnly`，`fillPercent = 0.75`，`pathCost = 70`。
- `1e2cc3fe`：删除旧补丁文件。
- 已核验修复（自旧 `来自Gemini.md` / `待办-代码重构与接入原版清单.md` 移出）：
  - `Source/MilkCum/Milk/Comps/CompMilkCumMilkable.cs:412`：`PostLoadInit` 已调用 `EnsureAllowedLists()` 清理 `null` / 已销毁小人引用（并非现存 bug）。
  - `Source/PipeSystem/PipeSystem.cs`：`CompMultiResourceStorage` / `CompProperties_MultiResourceStorage` 死类已移除。
  - `Source/PipeSystem/Alert_MilkingPipeDisconnected.cs`：`MilkCum_MilkNet` 静态缓存已落地。

## 活跃问题索引（已去重）

> **P0-1 ~ P0-3、P1-1 ~ P1-6、P2、根目录 `.patch`、空 `Versions/` 目录与 4 件物品图标 / `SpermTube_Empty.png` 美术待办均已完整收录于权威总清单**：[rjw-cummilk 深度审阅总清单（b257d03d）](https://docs.google.com/document/d/1LCHlAFJ5qMYkX1en2ULQ20XJyz1x95D3heIGnHx49x8/edit)，此处不再重复罗列。

### 本文档独有差异项（总清单未覆盖）

#### 风格问题

- `Source/MilkCum/Milk/Helpers/LatexApparelVisualCache.cs:105-106` | 严重度（P3） | 证据（IL/调用链）：静态 `TextureCache` / `GraphicCache` 以 `InstanceId` 与 `Path` 为键，缺少 `ClearTransientCaches()` 清理入口。注：需先设计贴图生命周期（避免 `GraphicDatabase` 缓存图形指向已销毁贴图或读档泄漏）。 | 最优修复：设计贴图生命周期后补充 `ClearTransientCaches()` 并接入统一缓存清理点。

#### 值得但非必需

- `其他模组/`（提交 `ebed01f3`） | 严重度（P3） | 证据（IL/调用链）：根目录 `RFD 1.0.7 A` 与 `rjw-shiny-expansion-main`（15,000+ 参考文件）未接入 `LoadFolders.xml`，不影响运行但拖慢 Git 拉取与 Diff。 | 最优修复：资源迁移完毕后移出主仓或加入 `.gitignore`。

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
