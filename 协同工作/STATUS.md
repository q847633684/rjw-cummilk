HEAD: c6ca38e1 | 更新时间: 2026-12-26 01:25

# rjw-cummilk 巡检状态（STATUS）

- **基准 Commit（`origin/main`）**: `c6ca38e1`（工作区未提交：吸阴泵贴图统一与无 SAR 路径修复）
- **上次 STATUS 基准**: `5e660114`（文档整理）
- **巡检区间**: `5e660114..2c8cf7e4`（`15.1`–`15.11`）加上本轮未提交的 `14.3` 世代统一与 `15.12` / `15.13` 权限补口
- **工作区**: `main` 相对 `origin/main` 有未提交代码与文档。本轮落地吸阴泵 SAR / 物品图 / 无 SAR 穿戴图，并修无 SAR 三泵路径劫持与 SAR `Vagina` 抬层。无 SAR 穿戴裆位按 SAR 阴道贴图加骨骼偏移重锚。`dotnet build Source/MilkCum.MilkCum.csproj -c 1.7` 零警告零错误。`dotnet test Source/MilkCum.Tests/MilkCum.Tests.csproj -c 1.7` 105 通过。日常仍用 RJW 1.6 程序集回退。未做游戏内验证。未提交。
- **目标版本**: RimWorld 1.7（`net10.0` / Waylith），不做旧存档迁移，不引入重型框架
- **RJW 引用策略**: 日常构建与实机测试继续用本机 **RJW 1.6 程序集回退** 编译；待附属模组普遍支持 RJW 1.7 后，再单独放入 RJW 1.7 DLL 并跑一次 `-p:RequireRjw17=true` 探路。
- **验证状态**: 静态对照 `01` / `03` / `04` / `05` / `06`。`[~]` 表示代码已落地、待 Gemini 核验。本轮 `14.3`、`15.12`、`15.13` 尚未提交推送。`07` / `08` / `09` 是已完成施工记录。
- **现行架构**: 6 个通用真实 `BodyPartDef` + XML `AnatomyNodeDef` + `BodyPortResolver` / `AccessPolicy` / `AccessExecutor`。唯一膀胱，权限走三模块。

## 已落地摘要

- `7a6835bf`：Batch 1 / Batch 2 主体。6 个通用真实 `BodyPartDef` + XML `AnatomyNodeDef` + `Comp_PawnAnatomy`；`BodyPortResolver` / `AccessPolicy` / `AccessExecutor` / `DefModExtension_SurgeryAccess`；删除旧权限 5 文件。
- `3ab88912`：Batch 3 / 4 / 5。施工记录见 `07` / `08` / `09`。
- `3359bbf8`：`Window_ProducerRestrictions` 模块化 UI 重做。
- `2acfe5da`：两档互绑、互锁死锁应急维生、导尿管三态流向、乳胶床多端口闭环、双人交感共鸣、指定窗伴侣互切。
- `a6a2b1ae`：`ResolveWearActor` 回退本人；`IsKeyholderForPart` 同时核独立锁；列宽 `136`；便携泵 `byKeyholder`；`CompJewelryInstall` 开口/持钥；自动开泵避让已关胸部开口；喂食机转调 `BodyPortResolver.IsMouthBlocked`；`PairKey` 统一；`要点.md` 胸部叶节点口径。
- `5e660114`：开发方案、记忆库、共用改代码规范与协同入口对齐。
- `2c8cf7e4`：`15.1`–`15.11` 全栈审计修复。头套锁补键；读档仅在未初始化时补 U；去掉组织适应旧标量回填；导尿管与 FamilyDaily 查找改为地图 `AllPawns` 加世界 pawn；核心 Def 走 `MilkCumDefOf`；泌乳 Hediff 类归入 `MilkCum.Milk.Comps`。
- 工作区未提交：`14.3` 世代公式统一到 `BloodlineGenerationMath`；`15.12` Holokey 开锁按持钥人拦互锁与束臂；`15.13` Holokey 右键收起/取下拦束臂。吸阴泵 `16.3`–`16.5` 已重画 SAR / 物品图 / 无 SAR 穿戴图；无 SAR 时三泵按各自目录挑图；SAR `Vagina` 罩子抬层。`dotnet build Source/MilkCum.MilkCum.csproj -c 1.7` 零警告。`dotnet test` 105 通过。未做游戏内验证。

`01` 中已标 `[x]`：`10.9`、`10.12`、`11.1`、`11.2`、`12.8`、`12.9`、`12.10`、`14.1`、`14.4`。  
`01` 中已标 `[~]`、待 Gemini 核验：`10.1`–`10.8`、`10.10`、`10.11`、`11.3`、`11.4`、`12.0`–`12.7`、`12.11`–`12.13`、`13.1`–`13.8`、`14.2`、`14.3`、`14.5`、`15.1`–`15.13`。

## 当前活跃问题

### 仍开口

- `13.9`：`HediffComp_TwinBond` 已有全同胞 / 半同胞系数与免疫相似；共同基因共鸣与可选设置开关未见。
- `05`：`3.2` / `6.2` / `7.1` 仍开口或未逐条核完。
- `14.3` 同胞判断两处重复暂不合并；世代公式已统一。

### 文档与实机验收未收口

- `03` 步骤 4 实机多场景及第四节 9 项按侧细账核验。`要点.md` 已同步。
- `04` 步骤 5 的人形/动物/双性实机回归。
- `01` 文末 4 项实机验收清单。
- `14.3` / `15.12` / `15.13` 待提交、推送与进游戏抽查世代、互锁开锁、束臂拿钥匙。

### 风格问题

无新报。上轮 `HediffComp_TwinBond` 空 `CompPostTick` 已改为 `CompPostTickInterval`。

### 值得但非必需

- `其他模组/` 参考目录仍未接入 `LoadFolders.xml`。
- `origin/cursor/fix-patch-replace-value-wrappers-a361` 旧功能分支是否删除，本轮未核。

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
