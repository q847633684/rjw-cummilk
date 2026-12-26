HEAD: 21a68ea2 | 更新时间: 2026-12-26 15:06 (北京时间)

# rjw-cummilk 巡检状态（STATUS）

- **基准 Commit（`main`）**: `21a68ea2d712530423ed56c3d825078123dee720`（工作区含未提交改动：批次 F–I）
- **上次 STATUS 基准**: `6dd77818`（2026-12-26 04:15）
- **巡检区间**: `6dd77818..21a68ea2` + 本地未提交批次 F–I
- **其他远端分支**: `origin/cursor/fix-patch-replace-value-wrappers-a361`（`6db58401`，`2026-12-24 08:49:57 +0800`，仍未删除）
- **目标版本**: RimWorld 1.7（`net10.0` / Waylith），不做旧存档迁移，不引入重型框架
- **RJW 引用策略**: 日常构建与实机测试继续用本机 **RJW 1.6 程序集回退** 编译；待附属模组普遍支持 RJW 1.7 后，再单独放入 RJW 1.7 DLL 并跑一次 `-p:RequireRjw17=true` 探路。
- **验证状态**: **已本地执行构建与单测，尚未游戏内实机验证**。`dotnet build Source\MilkCum\MilkCum.csproj -c 1.7 --no-restore` **0 警告 / 0 错误**；`dotnet test Source\MilkCum.Tests\MilkCum.Tests.csproj --no-restore` **100 / 100 通过**（RJW 1.6 程序集回退）。
- **现行架构**: 6 个通用真实 `BodyPartDef` + XML `AnatomyNodeDef` + `BodyPortResolver` / `AccessPolicy` / `AccessExecutor`（全仓已统一使用 `[Flags] UnifiedBodyPort`，移除 `AccessGatePart` 与 `FromLegacyPart`）。唯一膀胱，权限走三模块。

## 全量静态审计指标（`21a68ea2` + 未提交改动）

- XML 校验（含 `Defs/`、`Patches/`、`Integrations/`、`Mods/`、`About/`、`Languages/`、`LoadFolders.xml`，排除 `其他模组/`）：`503 / 503` 通过，`0` 错误
- UTF-8 / `U+FFFD` 校验：`0` 错误
- 重复 `defName`（按 DefType）：`0`
- `About.xml` `supportedVersions`：`['1.7']`；`modDependencies`：`['brrainz.harmony', 'Ludeon.RimWorld.Biotech', 'rim.job.world']`
- `LoadFolders.xml` `IfModActive` 相对 `About.xml` `<loadAfter>` 缺失：仅 `rim.job.world.onahole`（已知 Won't-Do，不报）
- `MilkCumDefOf` 非 `MayRequire` 缺失（计入 `Patches/` 注入）：`0`
- Keyed 本地化 1:1 校验：`ZH=1475 / EN=1475 / DIFF=0`
- 非测试 `.cs` 文件数：`603`
- 废弃符号残留（`TickIndependentCharge`、`pendingAddedNutritionCredit`、`TransferChargeToBreastPools`、`DrainChargeNutrition`、`Hediff_ProlactinTolerance`、`DeepReservePoolEq`、`AccessGatePart`、`FromLegacyPart`、`OptionalModuleHub`、`TickFromHediffApparel`、`TryMilkEthicsAwkward`）：`0` 命中
- 空 `CompPostTick` / `Tick` / `PostTick` 覆写：`0` 命中

## 已落地摘要

- **本地未提交（基于 `21a68ea2`，批次 F–I + `05` / `13.9` 收口）**：① 拆解 `IsBabyForNursing()` 与全局成年线（`adultMinYears` 默认 16，16–25），补齐 5 处 `IsAdult()` 遗漏门禁并将喂奶方收口至 `MilkCumSettings.CanBreastfeedEver`，删除 13 处纯下游冗余调用（现存 26 行 / 27 次），修复 `RJWLustIntegration` 与 `BabyAge` 默认值；② 按 `25a9c980.md` 清理死文件 `OptionalModuleHub.cs`、5 个未引用 `MilkCumDefOf` 字段（保留 3 个挂有 `ThoughtWorker` 的同胞 XML）、孤立 `MilkCum_RecoveringFromLactationDistress`（XML+简中）、51 个 0 引用方法/空壳、`TryMilkEthicsAwkward` 旧转发、S16 震动器旧分流，并修正 2 处过时注释；③ 7 个半成品小玩法上线生效（`NotifyOutsiderMeddle`、`NoteForcedBypass`、`CoSleepRestMultiplier`、`SexFluidAmountMultiplier`、`GetSemenOutputMultiplier`、`UnbreakableKeepsLock`、`OrgasmRushDrainFactor`，不破坏乳池营养 1:1）；④ `AccessGatePart` 全仓 12 文件迁移到 `[Flags] UnifiedBodyPort` 并删旧枚举与 `FromLegacyPart`；⑤ 补齐 `05` 的 `3.2` / `6.2` / `7.1` 全部代码缺口（地面无菌袋走近读条去硬编码 `byKeyholder: true`、3 处束臂拦截、乳胶床鉴权收口、偷奶口部 `FailOn`、自动机精确端口与共享 XML `mL` 腔室上限）与 `13.9` 方案 B（修复 `HediffComp_TwinBond` 共同父母 `kinWeight` 判定）。详见 `协同工作/02-设计提案与待办/来自Gemini.md`。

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
- `13.9` 裁剪项（人传人感冒传染、共同正负基因动态放大、成年稳态基因及对应新开关；保留已落地的亲缘梯度、同房免疫加速与社交护短）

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
