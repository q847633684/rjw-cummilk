HEAD: 6dd77818 | 更新时间: 2026-12-26 04:15 (北京时间)

# rjw-cummilk 巡检状态（STATUS）

- **基准 Commit（`origin/main`）**: `6dd77818c453c25219a203cee70c73c113bd3548`（`未完成1`，`2026-12-26 03:49:43 +0800`）
- **上次 STATUS 基准**: `c4ff92f6`（2026-12-26 02:20）
- **巡检区间**: `5667dca9..6dd77818`（共 27 个提交；重点核验 `cfb75e05`、`c4ff92f6`、`f9cf2e5d`、`6dd77818`）
- **其他远端分支**: `origin/cursor/fix-patch-replace-value-wrappers-a361`（`6db58401`，`2026-12-24 08:49:57 +0800`，仍未删除）
- **目标版本**: RimWorld 1.7（`net10.0` / Waylith），不做旧存档迁移，不引入重型框架
- **RJW 引用策略**: 日常构建与实机测试继续用本机 **RJW 1.6 程序集回退** 编译；待附属模组普遍支持 RJW 1.7 后，再单独放入 RJW 1.7 DLL 并跑一次 `-p:RequireRjw17=true` 探路。
- **验证状态**: **静态代码推断，未经游戏内验证**。本沙箱无 `dotnet` SDK，未执行编译与单测；`Versions/1.7/Assemblies/` 下 DLL 已核对存在且随 `6dd77818` 更新（`MilkCum.dll` 1,640,448 B / `MilkCum_Onahole.dll` 4,608 B / `MilkCum_PipeSystem.dll` 16,896 B）。
- **现行架构**: 6 个通用真实 `BodyPartDef` + XML `AnatomyNodeDef` + `BodyPortResolver` / `AccessPolicy` / `AccessExecutor`。唯一膀胱，权限走三模块。

## 全量静态审计指标（`6dd77818`）

- XML 校验（含 `Defs/`、`Patches/`、`Integrations/`、`Mods/`、`About/`、`Languages/`、`LoadFolders.xml`，排除 `其他模组/`）：`503 / 503` 通过，`0` 错误
- UTF-8 / `U+FFFD` 校验：`0` 错误
- 重复 `defName`（按 DefType）：`0`
- `About.xml` `supportedVersions`：`['1.7']`；`modDependencies`：`['brrainz.harmony', 'Ludeon.RimWorld.Biotech', 'rim.job.world']`
- `LoadFolders.xml` `IfModActive` 相对 `About.xml` `<loadAfter>` 缺失：仅 `rim.job.world.onahole`（已知 Won't-Do，不报）
- `MilkCumDefOf` 非 `MayRequire` 缺失（计入 `Patches/` 注入）：`0`
- Keyed 本地化 1:1 校验：`ZH=1350 / EN=1350 / ZHDUP=0 / ENDUP=0 / ZH_ONLY=0 / EN_ONLY=0`
- 非测试 `.cs` 文件数：`622`
- 废弃符号残留（`TickIndependentCharge`、`pendingAddedNutritionCredit`、`TransferChargeToBreastPools`、`DrainChargeNutrition`、`Hediff_ProlactinTolerance`、`DeepReservePoolEq`）：`0` 命中
- 空 `CompPostTick` / `Tick` / `PostTick` 覆写：`0` 命中

## 已落地摘要

- `6dd77818`（`未完成1`）& `f9cf2e5d`（`修改年龄限制滑条`）：新增 `IsBabyForNursing()` 解耦婴儿亲喂与全局成年线；`MilkQualityHelper.cs` 改为仅对婴儿阻断劣质奶与施加负心情；`CompMilkCumMilkable.cs` 区分 `active` 与 `producing` 以便已泌乳角色正常进水；`ChildcareHelper.cs`、`WorkGiver_MilkCumMilk.cs`、`Recipe_Vasectomy.cs` 对齐判定；新增 `Patch_RomanceAgeGate.cs`、`Patch_AdultPlayAgeGate.cs`、`Patch_AdultSurgeryAgeGate.cs`、`Patch_RjwSexAgeGate.cs` 并同步补全 `HarmonyPatchSelfCheck.cs`；清理 `Patch_NanoSuitExclusiveGear.cs` 内多余的 `IsAdultOnlyApparel`；更新三泵及阴道塞无 SAR 穿戴贴图。
- `cfb75e05`：普通动物分轨回原版 `CompMilkable`（`UseVanillaAnimalTrack`）；乳池唯一主库 + `Charge` 单向只读镜像 + 单轨扣粮；胃容量迁至 `StatDefOf.MaxNutrition` 的 `StatPart_LactationMaxNutrition`（XML + C# 已核对）；耐受恢复天数改 XML `<showDaysToRecover>true</showDaysToRecover>` 并删除 `Hediff_ProlactinTolerance.cs`。
- `HediffComp_TwinBond.cs`：已确认将原空 `CompPostTick` 替换为带 `IsHashIntervalTick(250, delta)` 节流与空值防护的 `CompPostTickInterval`（上轮唯一 P3 风格问题已关闭）。
- `4bc7cdce`、`2acfe5da`、`3359bbf8`、`3ab88912`、`2c8cf7e4`、`a6a2b1ae`、`a666b634`、`7a6835bf`：详见历史提交记录（双池路线 A、三腔室 1:1:1、两档互绑与死锁维生、`Window_ProducerRestrictions` 模块化 UI、世代公式统一、`15.1`–`15.13`）。

## 当前活跃问题（三分类）

### 真 bug

无（0 项）。（静态代码推断，未经游戏内验证）

### 风格问题

- `Source/MilkCum/Milk/HarmonyPatches/Patch_AdultSurgeryAgeGate.cs:96-113` | P3 | `ReplaceAgeSixteen` 仅按字面量 `ldc.i4.s 16` / `ldc.i4 16` 的出现次数（`expected = 1` / `2`）做 Transpiler 替换，未锚定周围年龄比较上下文 IL；若 RimWorld 1.7 小版本改动任意无关常量 `16` 或方法 IL 结构，可能触发警告或误替 | 在匹配 `16` 前增加前后 IL 上下文（如 `get_AgeBiologicalYears` / `bge` / `blt`）锚定，并在实机/本地编译期对照 RimWorld 1.7 目标方法 IL 核验。

### 值得但非必需

- `其他模组/`（未接入 `LoadFolders.xml` 的参考目录，含大量未引用文件） | P3 | 仍在仓库根目录跟踪 | 建议移出仓库或加入 `.gitignore` 以保持审计与搜索清爽。
- `origin/cursor/fix-patch-replace-value-wrappers-a361`（`6db58401`） | P3 | 远端分支自 `2026-12-24` 未再更新，功能已被 `main` 覆盖 | 确认无需保留后可删除该远端旧分支。
- `6dd77818`（提交标题为 `未完成1`） | P3 | 提交信息标注尚未收口，且 `Patch_AdultSurgeryAgeGate.cs` 的 Transpiler 未经游戏内实机日志验证 | 后续补完后更新提交信息并在本地执行 `dotnet build Source/MilkCum/MilkCum.csproj -c 1.7` 与实机进游戏检查 Harmony 自检日志。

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
- `Patches/` 注入的 `RecipeDef`（如 `MilkCum_BottleHumanMilkToVanillaMilk`）不算 `MilkCumDefOf` 缺失
