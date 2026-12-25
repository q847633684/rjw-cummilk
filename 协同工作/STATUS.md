HEAD: 2acfe5da | 更新时间: 2026-12-25 13:50

# rjw-cummilk 巡检状态（STATUS）

- **基准 Commit（`origin/main`）**: `2acfe5da`（两档互绑清晰化，2026-12-25）
- **上次 STATUS 基准**: `5667dca9`（`更新文档`）
- **巡检区间**: `5667dca9..2acfe5da`（7 个新提交）
- **工作区**: `main` 与 `origin/main` 对齐。本轮只同步进度文档，未改代码、未编译、未跑测试、未做游戏内验证。
- **目标版本**: RimWorld 1.7（`net10.0` / Waylith），不做旧存档迁移，不引入重型框架
- **RJW 引用策略**: 日常构建与实机测试继续用本机 **RJW 1.6 程序集回退** 编译；待附属模组普遍支持 RJW 1.7 后，再单独放入 RJW 1.7 DLL 并跑一次 `-p:RequireRjw17=true` 探路。
- **验证状态**: 静态代码对照 `01` / `03` / `04` / `05` 与施工单 `07` / `08` / `09`。`[~]` 表示代码已推到 `main`、尚未经 Gemini 核验。

## 本轮已落地（`5667dca9..2acfe5da`）

- `7a6835bf`：Batch 1 / Batch 2 主体。6 个通用真实 `BodyPartDef`（`MilkCum_LeftBreast` / `RightBreast` / `LeftNipple` / `RightNipple` / `Bladder` / `Rectum`）+ XML `AnatomyNodeDef` + `Comp_PawnAnatomy`；`BodyPortResolver` / `AccessPolicy` / `AccessExecutor` / `DefModExtension_SurgeryAccess`；删除旧权限 5 文件（`BreastAccess.cs`、`GenitalAccess.cs`、`PartAccessUtility.cs`、`CatheterControlDispatch.cs`、`BondageMilkingToils.cs`）。
- `a7e3d11d`：`12.5` / `12.11` / `12.12` / `12.13 #6` / S16 服装 XML 收口。仓内已无 `MilkCum_NeckAccessory`。
- `eedcb7e3`：文档更新。
- `3ab88912`：Batch 3 UI 与收口、Batch 4 下游联动与 SiblingBond、Batch 5 双池路线 A + 5 大玩法。
- `3359bbf8`：`Window_ProducerRestrictions` 模块化 UI 重做。
- `6a98fa24`：删除无用内容。
- `2acfe5da`：两档互绑（`LatexMutualTier`：实体互持锁钥 / 活体衣+神经钥匙环）、互锁死锁应急维生、导尿管三态流向、乳胶床多端口闭环、双人交感共鸣、指定窗伴侣互切。

`01` 中已标 `[~]`、待 Gemini 核验的主项：`10.1`–`10.8`、`10.10`、`10.11`、`11.3`、`11.4`、`12.0`–`12.7`、`12.11`–`12.13`、`13.1`–`13.8`、`14.2`、`14.5`。

## 当前活跃问题（已同步本轮收尾修复）

### 已修复（编译 0 警告 / 0 错误，测试 78/78 通过）

- `11.2` `Patch_NanoSuitExclusiveGear.ResolveWearActor`：`JobDefOf.Wear` 且 `targetA` 为本衣时已恢复 `return wearer;`（末尾未知来源仍返回 `null`）。
- `11.1 / 14.4` `AccessGate.IsKeyholderForPart`：已修复纳米衣上锁时提前返回、忽略同部位独立锁具的漏洞；现须同时持有纳米衣锁钥与同部位全部已上锁独立装备钥匙。
- `10.9`：`PawnColumnDefs.xml` 中 `Milk_ProducerRestrictions` 列宽 `110 → 136`；新 UI 全部滚动向量均为实例字段且 `SwitchToMutualPartner` 时归零。
- `10.12`：`Comp_PortableBreastPump` / `Comp_PortableGenitalPumpBase` 已补 `SetAutoPump(bool, bool byKeyholder)` / `SetForcedMode(bool, bool byKeyholder)` 防御重载（保留 1 参重载兼容方法组委托）。
- `12.8`：`CompJewelryInstall` 已接入 `BodyPortResolver.ResolvePortFromBodyPart` + `GetPortFacts` + `IsAuthorizedKeyholder` 校验开口与持钥。
- `12.9`：`JobGiver_PumpAutonomy` 自动开内置泵已避让 `!nano.OpenBreasts`，便携泵补 `byKeyholder: false`。
- `12.10`：`Building_FluidFeedMachine.IsMouthBlockedByApparel` 已转调 `BodyPortResolver.IsMouthBlocked`。
- `14.1`：`LatexDualResonanceHelper` 与 `CatheterLinkUtility` 的 `PairKey` 已统一转调 `SiblingBondUtility.GetPairKey`。
- `要点.md`：已更新「保留原 `Chest` 不拆不改，仅在其下直挂左右乳与左右乳头 4 个通用真实叶节点」。

### 仍开口的低优 / 可选项

- `13.9`：`HediffComp_TwinBond` 已有全同胞 / 半同胞系数与免疫相似；共同基因共鸣与可选设置开关未见。
- `14.3`：`BloodlineTracker.GetGeneration` 仍独立于 `ACI` 内部。

### 文档与实机验收未收口

- `03` 步骤 4 实机多场景及第四节 9 项按侧细账核验。
- `04` 步骤 5 的人形/动物/双性实机回归。
- `01` 文末 4 项实机验收清单。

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
