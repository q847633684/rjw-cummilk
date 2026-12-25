# rjw-cummilk 巡检状态（STATUS）

- **基准 Commit（`origin/main`）**: `5667dca9`（`更新文档`，2026-12-24 23:07:38 +0800）
- **上次 STATUS 基准**: `80351017`（`origin/temp/local-20261221` 已合入 `main` 并删除）
- **巡检区间**: `80351017..5667dca9`（45 个新提交）
- **目标版本**: RimWorld 1.7（`net10.0` / Waylith），不做旧存档迁移，不引入重型框架
- **RJW 引用策略**: 日常构建与实机测试继续用本机 **RJW 1.6 程序集回退** 编译；待附属模组普遍支持 RJW 1.7 后，再单独放入 RJW 1.7 DLL 并跑一次 `-p:RequireRjw17=true` 探路。
- **验证状态**: 静态代码推断，未经游戏内验证。沙盒无 `dotnet` SDK，未执行编译与测试；未编造 FPS/TPS/GC 数据。
- **静态脚本核查结果（`5667dca9`，仅扫实际加载路径）**:
  - XML 格式错误：0
  - UTF-8 / `U+FFFD` 异常：0
  - 重复 `defName`：0
  - `MilkCumDefOf` 非 `MayRequire` 缺失：0（注：`MilkCum_BottleHumanMilkToVanillaMilk` 由 `Patches/MilkRecipe.xml:8` 注入，非缺失）
  - 非测试 C# 文件数：`582`
  - `LoadFolders.xml` `IfModActive` 未列于 `About.xml` `<loadAfter>`：仅 `rim.job.world.onahole`（已知 Won't-Do，豁免）
  - `Versions/1.7/` DLL 产物：`MilkCum.dll`（1.5M）、`MilkCum_PipeSystem.dll`（17K）、`MilkCum_Onahole.dll`（4.5K）

## 本轮已落地 / 已修复（`80351017..5667dca9`）

- **上轮 3 项 P3 风格问题全部已修复**：
  - `Source/MilkCum/Milk/Helpers/VibratorPhysiologyMaintainHelper.cs`：已清理未缓存 `GetNamedSilentFail`。
  - `Source/MilkCum/Milk/Helpers/S16FoodIngestHelper.cs`：已清理未缓存 `GetNamedSilentFail`。
  - `Source/MilkCum/Milk/Helpers/KcdPiercingFluidAccessHelper.cs`：已清理未缓存 `GetNamedSilentFail`。
- **主要功能与重构合并入 `main`**：
  - `0e4a3332` / `de2f74fd` / `d2674339` / `0a0373b4` / `70001eac` / `f1847dc8` / `2a1f814d`：流体组件与缓存收口、`Dialog_GeneConfig` UI、双池充能快照、ACI 出生队列去重与瞬时失败重试、KCD 穿孔部位饰品扩展。
  - `0b5c28a3`–`a5437fc9`：成年同胞伴侣（`SiblingBond`）与 `FamilyDaily` 落地（18 岁门槛、配对 Tick、情绪/死亡同步、隐私/餐饮/排他规则、同图重逢）。
  - `9d03ae76` / `12232cdc` / `6196c49b` / `27a56f80`：消除无参 `GetBreastPoolEntries` 分配、Harmony 1.7 目标与启动扫描整合、缓存管道加载标志、RJW rjw7 双编译命名空间适配。
  - `134aa85b` / `9160f8e6` / `5667dca9`：新增「真实的乳房」相关待办文档。

## 当前活跃问题（`5667dca9`，静态代码推断，未经游戏内验证）

### 真 bug

无（0 项）。

### 风格问题

- `Source/MilkCum/Milk/SiblingBond/HediffComp_TwinBond.cs:9-12` | 严重度（P3） | 证据（IL/调用链）：`CompPostTick(ref float severityAdjustment)` 仅调用 `base.CompPostTick(ref severityAdjustment);` 无任何实际逻辑，保留空覆写会在每个携带该 Hediff 的小人上产生多余的每 tick 虚调用。 | 最优修复：移除空 `CompPostTick` 覆写（或在实现同房情绪/痛感分担时改用 RimWorld 1.7 的 `CompPostTickInterval(ref float, int delta)`）。

### 值得但非必需

- `其他模组/`（提交 `ebed01f3`） | 严重度（P3） | 证据（IL/调用链）：仓库根目录 `RFD 1.0.7 A` 与 `rjw-shiny-expansion-main`（15,000+ 参考文件）未接入 `LoadFolders.xml`，不影响运行但拖慢 Git 拉取与 Diff。 | 最优修复：确认参考完毕后移出主仓或加入 `.gitignore`。
- `origin/cursor/fix-patch-replace-value-wrappers-a361`（`6db58401`） | 严重度（P3） | 证据（IL/调用链）：存在未删除的旧功能分支（`main` 已有 `0e4a3332 Fix: patch Replace wrappers and plug/S16 xpath (#0)`）。 | 最优修复：确认已完全合入 `main` 后删除该远端临时分支。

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
