# 记忆库变更记录

本文件记录**记忆库本身**的新增、废弃与重要修订，便于追溯。格式：日期 + 变更类型 + 条目/说明。

---

## 2026-07-27

- **权限收敛落地**：指定窗唯一 who-gate（吸/手挤/机挤/奶制品/精液制品）；删设置「权限」Tab 与互哺矩阵 UI；删湿妈；紧急代哺改产主指定总闸；旧名单 `EM.PermListsVer`<2 清空。见 `design/权限系统收敛方案.md`。

- **权限收敛提案**：新增 `design/权限系统收敛方案.md`（三层 UI 澄清、停吸/挤名单预填、吸奶默认年龄感知、成人子女瓶/挤待拍板）；链到 `谁能喝-权限规格`。

## 2026-07-24

- **P1 启动优化**：主 Harmony 改 `ModInit.MainHarmonyPatchTypes` 显式列表（54 类，禁止 GetTypes/PatchAll）；`AddComp` / `AnimalExtractCumRecipeInjector` / `ThingDefsDeflate` 挪到 OnPostLoadLong；见 `design/启动优化-显式Harmony与PostLoadLong.md`，同步 `docs/HarmonyPatch主题清单.md`。
- **启动优化**：`Textures/` 删除 26 个与 dds 成对的冗余 png（约定见 `conventions/纹理资源.md`）；`MilkPipes_Atlas*` 640² 暂缓改 2ⁿ。收窄 `UpdateEqualMilkableComp` 目标集（已有 Milkable / 设置已配置 / Human），UI 列表仍覆盖 Humanlike/Animal/Mechanoid；见 `design/启动期Milkable扫描收窄.md`。
- **RJW 耦合审阅 P0/P1（不大解耦，加固收口）**：
  - 新建 `docs/RJW热点补丁登记.md`（TransferFluids / SatisfyPersonal / IngestFluids / SexTick / Orgasm / GetFluidAmount 等，对照代码）。
  - 新建 `docs/RJW写面清单.md`、`docs/RJW版本冒烟清单.md`。
  - 更新 `docs/RJW数据对齐清单与第三方集成.md`、`docs/Integrations索引.md`：**无 RJW=不支持**；`RjwModActive` 仅安全闸；About 硬依赖有意保持；有意不做 PartFluidState 大一统 / 妹汁薄层 / 畜化可选。
  - 更新 `design/RJW-Genes与月经深集成.md`：新 gene 默认 denylist、进水加权才白名单；月经继续反射不硬引用 DLL。
  - `index.md` / `docs/README` 登记。

## 2026-07-23

- **MF × LikesCumflation 心情**：`Patches/MenstruationFluids_LikesCumflation.xml`（MayRequire MF）给三则负面胀精/塞满 Thought 挂 `Cumpilation_LikesCumflation` nullifyingTraits，对齐 Lite；原版 Cumpilation 的 MayRequire 条目在本模互斥下不生效。

- **可选联动：Unleashed Gastronomy + DBH 瓶装解渴**：`EM_HumanMilk` → `RJW_Gastronomy_Humilk`；`Integrations/UnleashedGastronomy` 补粉末/炼乳/复水；`Mods/DBH` WaterExt；Gates 登记。

- **联动文档收口**：冲突矩阵登记 Onahole（`rim.job.world.onahole.ext`）可选联动非互斥、建议 RJW→MilkCum→Onahole；`Integrations索引` 补 EqualMilkLactationApi 读/排池、Onahole「扣池归对方、本模同步/记账」、Pipe/VNPE/DBH 对齐（Gastronomy 本树无）；genes 深集成补容量档/白名单维护一句；待办勾选 Integration 命名空间债（Menstruation 仍未勾）；skill 短注勿猜 namespace。

## 2026-07-17

- **P1 泌乳核心**：外写桥接按 key/侧比例保留虚拟左右（`ScaleToTotalPreservingProportions` + 单测）；WorkGiver 连续 Job 改 `casualInterruptible`/joy/workGiver 判定；BreastfeedPatch 清理 SetAutofeeder + CanFeedBaby 进食中跳过；瓶饮 vs 吸奶代码侧已由 PartialMilk Nutrition 补丁 × `MilkNutritionEconomy` 对齐（实机体感仍可抽检）。
- **P2 落地：SeekBoobfeed 精简找奶**：`JobGiver_SeekBoobfeed` + `MC_SeekBoobfeed`；总闸 `seekBoobfeedEnabled` 默认关；挂 NursingComfort / 权限 / ActiveSuckle；设计见 `design/SeekBoobfeed精简找奶.md`；**仍互斥 HC**。
- **P2 落地：瓶品质 → QualityCategory**：`mapBottleQualityToVanilla` 默认关；`MilkQualityCategoryUtility` 映射 Awful～Legendary；见 `design/奶瓶品质与QualityCategory.md`。
- **P1 集成/精液/Decattle**：PipeSystem 硬 `GetNamed`→SilentFail+缺 Def Warning 早退；精液餐食 `AmountEaten` 改 `ingestedCount×unitAmount`；对照 HC Decattle/biosculpter 记入缺口矩阵并补 needs/工种刷新与材料说明（仍互斥 HC）；顺带修 CleanSelfWithSink NaN 根因（除零）。Compatibility transpile TODO 评估后保留。
- **事件心情节流落地**：穿戴挤奶 `TryApplyApparelMilkingMood`（日冷却 + EM_Allowed）；性交吸奶 `EM_SexSuckledBy` / `EM_SexNursedSomeone`（0.25 日冷却）；矩阵与待办勾选。
- **文档债**：拟真 SYS 表加状态列（已落地/默认开|关，SYS-10 默认关）；逻辑图/四层待办 QualityCategory 改为「内部双轨；对接原版 P2」。
- **待办升格**：SeekBoobfeed 精简 Job 树、原版 QualityCategory 可选对接从「有意不做」迁入 P2；**HC（Doop.HumanCattle）互斥不变**（自研路径、禁止同开）；缺口矩阵同步。
- **待办升格**：穿戴挤奶 / 性交吸奶事件心情从「有意不做」迁入 P2（防刷策略待定）；`design/挤奶吸奶心情矩阵.md` 改为待办引用。
- **待办清单重编**：`docs/待办清单.md` 改为「当前已知缺陷/缺口/债务」P0–P2 可勾选清单（设置 UI 重启验证、Menstruation 实机、外写桥接、Pipe GetNamed、文档拟真状态等）；明确有意不做（SeekBoobfeed/妹汁大池/同开/QualityCategory）；`index.md` / `docs/README` 同步登记。
- **妹汁 P0～P2**：ADR-011 兴奋薄层；ADR-012 Thought/渗漏/摄取；ADR-013 可选小缓冲 + `Cumpilation_GirlCum` 收集 + 月经 `CurrentVisibleStage` 湿润地板（反射，失败 skip）。
- **妹汁 P0/P1**（同日早些）：ADR-011/012 初版落地。
- **设置 NRE 修复**：`CompProperties_Milkable.Set` 在 milkTypeDefName 为空时不再 GetNamed(error)；`comps`/`Risk`/角色 MilkSettings 存档空引用兜底；可挤奶表 DisplayText/产物按钮空安全。
- **Genes/月经深集成**：进水优先月经可见阶段；rjw-genes 白名单+门控+denylist（补 much_fluid 漏计）；月经 Gizmo 静态确认无抑制补丁，实机清单加固；挤奶心情文档确认已完成。
- **性交时吸奶**：SexTick 节流 + 可选高潮突发；`TrySuckleDuringSex`；设置默认关；复用哺乳权限与 Lust。
- **ADR-014 乳池容量与营养密度分离**：`MilkNutritionEconomy`；`milkNutritionPerPoolUnit`（默认 0.15）、`lactationCostEfficiency`（默认 0.7）；池单位仅容量，吸奶/奶瓶/产奶扣费/回缩统一换算。
- **ADR-015 品质影响营养密度**：营养 = 池体积 × 密度 × 品质因子（`Clamp(0.3+q,0.5,1.2)`，0.7=基准）；病奶更稀、初乳因品质加成更浓；开关 `milkQualityAffectsNutrition`（默认开）；吸奶/奶瓶/婴儿统计同源品质；顺带修整瓶 `EM_HumanMilk` 无 CompPartialMilk 导致的不补水。
- **伦理+P1/P2 全量落地**：ADR-009 紧急他婴；湿妈开关；旁观心情；刺激主路径 UI + Hand 阶梯；胀满喂/自挤优先级；初乳 Hediff；断奶曲线默认开。
- **ADR-010 身份分流**：产主同意优先；奴囚产主瓶/挤=殖民者可；奴囚默认不能喝/吸殖民者奶（有配偶也不默认）；湿妈/旁观心情记规格待做；`IsDefaultAllowedConsumer/Milker/BreastfeedTarget` 已接线。
- **配偶日常可直接吸**：纠正 ADR-008——Lover/Spouse 喝与吸均为日常伦理（`allowBreastFeeding`）；畜化例外仅针对非配偶成人；`AllowBreastFeedByAge` / `JobGiver_BreastFeedAdult` / 谁能喝总表已对齐。
- **谁能喝总表 + ADR-009 + P1/P2**：新建 `design/谁能喝-权限规格.md`（直接吸/瓶/料理 × 角色）；ADR-009 锁定他婴紧急例外触发（濒饿 + 无合法乳源且无瓶粮 + 同地图，仅直接吸）；`design/生物学手感-P1P2路线图.md`（刺激主路径、阶梯、胀满、初乳/断奶/昼夜）。
- **ADR-008 家庭伦理 / 断奶**：制品空名单回落子女+Lover/Spouse（与吸奶同集）；`AllowedToBreastFeed` 接线年龄门控；成人哺乳需畜化总闸 + `allowBreastFeedingAdult`；`JobGiver_BreastFeedAdult` / 右键菜单对齐；权限开放接口文档同步。
- **离线测试基建**：Ideology/Pipe/RJW `Sex` DefOf 补 `[MayRequire]`/`[MayRequireIdeology]`；重建 `Source/MilkCum.Tests`（11 测通过：`FluidPoolState` + 压力/激素）；三份 `*_simulate.py` 重写为 ΔL=raw、SeverityPerDay=0.10；修订 ADR-006（Tests 恢复、妹汁仍延后）。
- **离线体检**：Release 编译 0 警告；DefOf/Keyed/ADR 抽样通过；domain 常量表去掉已删 B_T/k/E_min。

## 2026-07-15

- **死代码清理与接线**：删 Shared/Models 三空壳；删恒 1 耐受桩与未用 B_T/k/E_min；分娩 `AddFromBirth` 改用 `BaseValueTBirth`；`CompMilkQuality` 检查信息+市价因子；四层五开关上「导管与模型」UI+Keyed；`Unweaned` 所需 Need 迁常驻 `MC_CattleNeeds.xml`；`EM_MilkSore`/`_Masochist`；Quirk 反射接线；解开 VFEM 工业压酪；realism 里程碑/断奶曲线 Scribe 与字段默认对齐；一张图注明无 Ideo 时 Blessing 门控空。
- **系统文档收口**：新建 [docs/一张图读懂-泌乳与设置](docs/一张图读懂-泌乳与设置.md) 并 README/index 置顶；逻辑图正文一～六对齐 ADR-007/60tick/全局 Drain；domain/design/缺口矩阵/流体架构术语收口；设置 UI 框架文首改为现行 7 Tab 地图；生理拟真页交叉 hint（Keyed）；过时文档灰条（代码审计/四层待办/吃药模拟）；`Source/索引.md` 池类型/Drain/可选分侧害人细表修正。
- **可选拟真分侧（ADR-007）**：乳组=每条 RJW 乳房 Hediff；`breastVirtualSideSplitEnabled`（默认 true）+ `breastVirtualSideSplitMultiPair`（默认 false，多对不拆左右）；稳定键附 `#listIndex`；悬停标明虚拟/组池；改设置脏化全图条目缓存。
- **系统体检 P2**：规格 scrub（双池 PoolIndex、domain、ADR-001/003、逻辑图审计过时标记）；`ModIntegrationGates` 统一 packageId（含 Genes/Onahole 正式 Id、DBH 收紧）；ADR-006 妹汁与 Tests 正式延后。
- **系统体检 P0/P1**：去畜化手术与 biosculpter de-cattle 调用 `ClearPlacation`；满畜化挤奶 Moody（`cattleConditioningMoodyChance`）；NotMilked leeway 改为 3 日；冲突矩阵月经/MF 改为可选联动。
- **双源对照**：新增 `design/双源功能缺口矩阵.md`（EM/HC/MilkCum 三列对照；Antilactin、Blessing/Specialist、Unweaned **已补**）；`docs/冲突矩阵与载入策略.md` 确认 `Doop.HumanCattle` + `akaster.equalmilking` 互斥；`index.md` design 节登记。
- **双源对照落地（代码侧）**：`IsBlessed`/`IsSpecialist` 真门控；`EM_Antilactin`；`Unweaned` + 吸奶挂钩；`ModIntegrationGates` 扩展；死代码清单刷新；Menstruation 实机清单。
- **Ideo/挤奶门控收口**：`NotifyPoolDrained`→`IncreaseSeverity`；穿戴/Onahole 补钩；成人安抚 Need+Suckle；仪式 Role/PreceptComp/专员饥饿总闸；无 Ideo 挤奶记忆多阶段；子系统摘要与缺口矩阵同步。
- **P2 文档收口**：ADR-005（瓶饮 Consumed / 哺乳 Provided）；缺口矩阵补 YAMM 延后清单（Placation/Captives/Rearing/NotMilked）；子系统写明心情双轨与 History 边界。
- **YAMM Ideo 扩展移植**：Placation（心情进水因子挂双池 conditions）+ Rearing meme；Captives 九戒（读 L）；NotMilked_Respected（抑制 EM 久未挤叠乘）；SeekBoobfeed 整套不移植。
- **文档**：`docs/Menstruation实机核对清单.md`；畜化审阅落地记录更新。
- **P0 落地（畜化 Ideology 总闸漏检）**：`Source/MilkCum/CattleConditioning/` 下 7 个 `ThoughtWorker_MC_*`、`Patch_Pawn_NeedsTracker_ShouldHaveNeed_MC`、进食/哺乳/供乳 History（`McHumanMilkIngestHistory`/`McHumanMilkNursingHistory`/`McHumanMilkProvisionHistory`）、仪式 Outcome（`RitualOutcomeEffectWorker_MC_CattleBlessing`/`Rehabilitation`）、`HediffComp_MC_LimitHediffStage`、`JobDriver_MC_HandMilkHuman` 结算前统一补 `cattleConditioningSystemEnabled` 早退。见 `design/代码审阅-畜化调教-2026-07.md` 落地记录。
- **P1 落地（品质双轨合流）**：`CompEquallyMilkable.GetMilkQualityForProducer` 成为瓶品质唯一权威路径；`enableMilkQuality` 开启时直接取 `HediffComp_EqualMilkingLactating.GetMilkQuality()`，关闭时回退旧 L 二档启发式；急性病灶硬覆盖不变。同时修复该文件内两处乱码注释。见 `design/代码审阅-泌乳系统核心逻辑-2026-07.md`。
- **自检（Menstruation 显示）**：静态复核 `SyncBaseFullness`/`TryBridgeExternalWrites`，未发现明显逻辑 bug；RJW_Menstruation 月经 Gizmo 显示条件与本 mod `fullness` 字段无直接依赖，结论写入待办清单，保持「需实机」未勾选。
- **确认（单元测试）**：仓库内确认无 `MilkCum.Tests` 源码/项目，待办保持未勾选、未凭空重建。
- **更新**：`docs/待办清单.md`（品质双轨、Ideology 总闸、Menstruation 自检结论）。

---

## 2026-07-14

- **P0 落地**：Lust typeof(ChildcareHelper) + Prepare；畜化手挤/机挤 skipMilkingMoodMemories；逻辑图文首摘要与总图对齐 SeverityPerDay/60tick/全局 Drain。

- **全量整理**：对照代码同步目录与 Integration 路径；清理 `Source/MilkCum/Build`、`Build/MilkCum.Tests` 残留与空 `VanillaExpanded/`。
- **Docs 收口**：`泌乳系统-全部说明` → 重定向逻辑图；`流体与分侧架构`、`审阅-药物数值`、`待办-泌乳池优化全部实现方案` 迁入记忆库，Docs 仅留重定向；保留 `ENCODING.md` + `README.md`。
- **新增 design**：`CattleConditioning子系统`、`MilkingApparel穿戴挤奶`、`代码审阅-*-2026-07`（泌乳/畜化/集成）；迁入 `流体与分侧架构-方案整理`、`审阅-药物数值`。
- **更新**：`Source目录结构梳理`、`Integrations索引`、`待办清单`（勾选已实现项、测试项目改回未完成）、`Source/索引.md` 目录树、`index.md`；旧泌乳审阅标「已过时」。

---

## 2026-04-09

- **新增**：`docs/RJW数据对齐清单与第三方集成.md` — RJW 与本 mod 的数据边界、维护检查清单、第三方 API/桥接推荐、基因·药与 `rjwBreastPoolCapacityMode` 对照、精液侧说明与代码锚点。
- **更新**：`docs/README.md`、`index.md` 登记与快速查找；`docs/Integrations索引.md` 文首增加指向该文档的链接。
- **追加**：同文件新增「八、追加的 RJW 对齐」— MilkDef/Comp 替换/Active Patch、性·生育·Lust、无 RJW 降级、药品 SeverityPerDay 只读边界、DBH 卫生；补充维护提示。

---

## 2026-04-03

- **新增**：`design/拟真子系统开关清单与优先级.md` — 拟真向子系统 SYS-01～09 总表、P0/P1/P2 落地顺序、代谢门控优先级草案、与用户口述需求的对照表；`index.md` design 节已登记。

---

## 2026-03-14

- **新增**：代码审阅文档。基于实际代码审查，新增两个设计决策文档：
  - `design/代码审阅-泌乳系统核心逻辑.md`：审查 `CompEquallyMilkable` 和 `UpdateMilkPools` 实现
  - `design/代码审阅-药物系统实现确认.md`：确认吸收延迟、耐受公式等药物系统实现
  
- **更新**：索引文件 `index.md`：
  - 在 design 部分添加两个新审阅文档的链接
  - 在标签表中新增 `#审阅`、`#泌乳`、`#药物` 标签
  - 更新推荐标签表，便于按主题检索
  
- **确认**：通过代码审查验证记忆库设计与实际实现的一致性：
  - 确认吸收延迟 15000 tick 基准正确实现
  - 确认耐受公式 `E_tol(t) = [max(1−t, 0.05)]^exponent` 准确实现
  - 确认双池系统、定时器系统等核心逻辑与设计一致

## 2026-03-24

- **清理**：修复记忆库中的无效/过时链接与占位链接，消除整理时的“假链接噪音”。
  - `design/泌乳刷新策略与性能.md`：`decisions/ADR-001...` 改为正确相对路径 `../decisions/...`
  - `design/激素模型-催乳素与排乳反馈.md`：`docs/...` 改为 `../docs/...`
  - `domain/mod定位-流体系统三大系统.md`：`design/...` 改为 `../design/...`
  - `domain/快速参考.md`：旧 `../../Docs/...` 迁移路径改为 `../docs/...`
- **整理**：将模板中的占位超链接改为纯文本/代码样式，避免出现不可点击的伪链接：
  - `README.md`、`建议与改进.md`：占位链接写法改为「新条目（相对路径）」
  - `schema.md`：模板示例改为代码样式 `记忆库/docs/xxx.md#锚点`，不再使用占位超链接
- **补全索引**：将 `docs/RJW乳房定义与rjw-cummilk使用说明.md` 收录到 `index.md` 与 `docs/README.md`。
- **一致性修正**：`docs/RJW乳房定义与rjw-cummilk使用说明.md` 修正文内前后矛盾（补充 `TryGetBreastSize(...).weight` 的实际使用场景），并增加「最后与代码核对」。
- **激进清理（UI 历史方案收口）**：删除重复且与当前实现冲突的旧 UI 方案文档，保留单一入口与审阅结论。
  - 删除：`design/模组设置UI系统整理与优化方案.md`
  - 删除：`design/模组设置窗口完整UI结构.md`
  - 删除：`design/模组设置UI专业级重构方案.md`
  - 删除：`docs/设置UI模拟显示.md`
  - 同步：`index.md`、`docs/README.md`、`docs/设置UI重构框架.md` 移除/替换上述引用，统一改为以 `design/UI审阅结论.md` + `docs/设置UI重构框架.md` 为入口。

## 2026-03-25

- **乳池基容量模式**：代码与 UI 仅保留三档（严重度 / 重量 / 体积），已移除取大与混合；无旧档精细迁移承诺。Keyed 中已删未再使用的模式标签；`RJW乳房定义与rjw-cummilk使用说明.md` 中与「取大/混合」相关的表述已对齐。

## 2026-03-24

- **修正**：`docs/RJW乳房定义与rjw-cummilk使用说明.md` 中关于 `PartSizeCalculator` 的描述与现代码不一致，已改为：
  - `TryGetBreastSize` 在容量模式为「重量」时用于读取 `weight`
  - `TryGetCupSize` 等其余接口未使用
- **整理**：将该文档补充进 `docs/README.md` 与 `index.md` 的 docs 索引，避免“存在但不可检索”的无效记忆。

## 2026-03

- **整理**：记忆库索引与 docs 入口统一整理。① **docs/README.md**：补全 docs 下全部文档索引，按「泌乳系统 / 参数与清单 / 冲突与报错 / UI与文案 / 建议与待办 / 模拟与脚本」分类，并增加快速查找项（报错记录、Patch/集成）。② **index.md**：新增「记忆库根目录」节，收录 README、架构说明、建议与改进、changelog-memory 的链接与说明；docs 节「其它」说明补充「报错记录、Integrations」；按标签快速跳转增加 `#报错` → docs/报错修复记录。

- **整理（补做 2/4/5/6）**：① 命名与收口约定：README「维护」下新增「命名与收口约定」表。② 去重与收口：docs/README 中 Source 相关两条加互补说明；design/00-概览 引用改为 记忆库/docs/。③ 约定与保鲜：多处加「最后整理：2026-03」；建议与改进新增「六、整理时做哪些事」checklist。④ 清理与优化：链接格式已统一。

---

## 2025-03（续）

- **迁移**：将项目根目录 `Docs/` 全部迁入 `记忆库/docs/`，规格文档与记忆库统一存放；更新 README、架构说明、schema、index、domain/design/decisions 及规则中对 Docs 的引用为 `记忆库/docs/`；**删除**原 `Docs/` 下所有已迁移文件，仅保留 `Docs/README.md` 作重定向。约定写入规则与 conventions：迁移后须删除旧文件，不保留双份。

## 2025-03

- **新增**：记忆库初始结构（README、架构说明、schema、index、design/conventions/domain/decisions 及 00-概览）。
- **新增**：design/双池与PairIndex；conventions/EMDefOf与代码位置；domain/代码常量与公式对应、domain/快速参考；decisions/ADR-001～ADR-003。
- **新增**：.cursor/rules/use-memory-bank.mdc（AI 使用记忆库指令）。
- **约定**：重要条目增加「最后与代码核对」；schema 增加废弃与替代约定；index 增加推荐标签表。
- **约定**：README/架构说明注明「当前记忆默认针对 1.6」；README 增加检索入口句（先看 index + domain/00-概览）。
- **新增**：本 changelog-memory.md。
