# 体液（Body Fluids / TianTian.BodyFluids）总进度与状态（PROGRESS）

> HEAD: `1d5b9001` + 自建内衣层/收回层已撤回 | 更新时间: 2027-01-01 23:05 (北京时间)
> 实机验收见 `docs/QA_CHECKLIST.md` 6.11：总结论仍不通过。生育双乘已改代码，待重启目视；女性年龄曲线仍未生效。
> 本文件是唯一活跃进度与状态真源。历史记录见 `docs/archive/`，多 AI 交接见 `docs/HANDOFF.md`，实机人工验收见 `docs/QA_CHECKLIST.md`，挂起贴图见 `docs/ART_BACKLOG.md`。

## 1. 近期落地（已入库）

- **删除未使用的 S16 贴身层（2027-01-01 WIP）**：
  - [x] 删除 `S16_OnSkin` 定义与中文注入。本模 S16 衣服已改走 RJW 的 `BeltsOnSkinBondage`，没有任何衣服再引用这一层。
- **对连入腔与无菌袋毫升统一（2026-12-30 WIP）**：
  - [x] 泵对连入腔改走满袋 `1000 mL` 账：`1` 瓶份额 `0.2 = 200 mL`，与手灌/导管一致（`FluidInfusionUtility.BottledAmountToChamberFraction`）。瓶装饮用营养口径不变。待进游戏核对 1 瓶人奶对连与手灌都进约 200 mL。
  - [x] 腔室吸收/同化改按袋账：`200 mL = 1` 瓶营养与同化 HP（`ComputeFluidNutrition`）。瓶装饮用口径不变。
- **性腺尺寸接入现行系统（2026-12-30 WIP）**：
  - [x] 左右睾丸/卵巢按角色稳定掷直径，阴囊掷松弛；睾丸直径缩放 RJW 排精量，卵巢/睾丸完好度与直径进入生育，阴囊松弛影响容积与郁结，健康页悬停显示。
  - [x] 原版怀孕开启时，RJW 生育 Postfix 不再重复乘性腺倍率（`RJWSexAndFertility.cs`）。待重启后核对健康页不再出现 182%。
- **Gonadz Reloaded 改回互斥（2026-12-30 WIP）**：
  - [x] 删除 `Compat/GonadzCompat.cs` 及流速/生育/解剖同步/设置页全部软桥调用；`About.xml` 将 `RJW.GonadzReloaded` 写回 `<incompatibleWith>`。
- **实机未翻译与社交卡报错（2026-12-30 WIP）**：
  - [x] 健康页同胞 Hediff / Thought、灌注 Thought、活体胸罩内裤、S16 Thought、ACI 日常家庭 Thought 等缺失中文 DefInjected 已补齐（标签审计缺口 0）。
  - [x] `ChineseKinshipHelper` 改为快照配偶/关系列表，社交卡 Postfix 吞掉绘制期集合改写，避免 Character Editor 刷 `Collection was modified`。
- **乳胶服装外观管线收口（2026-12-30 WIP）**：
  - [x] XML `DefModExtension_ApparelVisualStyle` 作为静态观感真源；启动扫描按扩展改写地面 `graphicClass`/`shaderType`。
  - [x] 透明/不透明活体衣保持两件 Def、共用贴图；仅 `BodyFluid_NanoBodysuit` 可运行时切换样式。
  - [x] 恢复逐像素乳胶细腻效果：压暗、高光、透明高光回实；结果按源贴图缓存。
  - [x] 活体胸罩/内裤继续 SAR alias 复用 RDF 图；`RDF_Dollsuit` 1293 张 SAR 图已评估（515 唯一哈希，约 650 张 1096 字节占位），本轮不删。
  - [x] 衣服 Def 暂不合并。
  - [x] 地面 `Graphic_*Single` 读取 XML `alphaScale`/`glossBoost`/`darkenFactor`/`tint`；有血统的活体衣地面图同步血统染色。
- **Wave 1 全域机制/性能/UI/外部生态联动修复 + Wave 2 七项新玩法扩展（4.2～4.8）（2026-12-30 WIP）**：
  - [x] **Wave 1 Lactation 与权限核心修复**：便携泵未外接变地面污渍并附警示；`BodyPortResolver` 伴侣死/倒/离图互锁豁免；`AccessPolicyCore` 放行持实体钥自救与持钥医疗手术（同步更新 `AccessPolicyTests`）；`TryWarmRoomMastitisRelief` 节流至 250-tick 与早退；`PawnRenderNode_BodyFluidOverlays` 廉价门控；`Patch_CompRottable_Unified` O(1) 活跃冻精罐查表与静态缓存；远行/乳胶舱暂停回乳衰减；`RaceMilkDefaultsBootstrap` 补 `VRE_Gauranlenkin`/`VRE_Animakin`；床边站多堆二级菜单；清理 3 项旧 NHT 纸娃娃符号巡检。
  - [x] **Wave 1 Gameplay（Fluids / Latex / Bond / RJW）核心修复**：独立肛塞无菌袋 250-tick 驱动与 O(W+N) 清理；互锁应急伴侣死亡/离图可达并停用独立泵强榨；乳胶舱停层契约弹出与人奶疗伤扣液；跨腔室/无菌袋/手动灌注按绝对 mL 守恒及精液共享三腔室容量；`CleanupProducerlessItems` 降频 15000-tick、豁免商业人奶/冷冻样本/活跃冻精罐/`producerKind` 并禁扫 `BuildingArtificial`；活性乳胶 1:1:1 经济守恒；生物太极数值悬停可视化、原版奶按营养折算 mL、无契约停止漂移与死 Pawn 清理；后期同化肝肾抗毒与仿生覆膜温和化；喂食机与假阳具工位对齐三模块权限；修复 `SiblingBondState` 判定顺序。
  - [x] **Wave 1 外部生态联动与 PipeSystem/Cumpilation/ACI 优化**：`RjwGenesCompat` 非虚直调防递归与分补丁容错；`SiblingGenesCompat` 修正真实类名；`OnaholeCompat` 补 `rim.job.world.onahole.ext` 与动物奶营养等价换算、`DropCumFilth` 恢复 `LookupFluidGatheringDef` IL 锚点；`RjwStretchingCompat` 读 `originalSeverity` 并排除撕裂伤；`DubsBadHygieneCompat` 补 `HotTub`/`Sauna` 与全限定名；新建 `VanillaRanchingCompat` 与 `Mods/NMM/Patches/Patch_NmmApparel.xml`；`QuirksCompat` 补 7 项软桥；4 份补丁升级 `MayRequire`/`MayRequireAnyOf`；`PipeSystem` 以 `Comp_DrawAttachments` 替代全局 `DrawAt`；`Bukkake`/`ACI` 性能优化。
  - [x] **Wave 1 UI/UX 升级与本地化**：白名单窗去死按钮、修 `OpenFocused`、加视口裁剪与快捷操作；`BodyFluidSettings` 零分配 `HashCode` 指纹、防 `MenstruationCompat.IsFluidsOverridingCumpilation` 污染落盘与 `RestoreDefaults()`；6 页签设置页专家参数折叠、Radio 互斥、Mod 安装标示与二次确认；右键锁具/无菌袋/NHT 快捷菜单减负；新增 102 对 Keyed 键。
  - [x] **Wave 2 新玩法扩展（4.2～4.8；4.1 明确跳过）**：
    - 4.2 单产主无酒精臻选窖藏（`MilkAgingMath` + 5 项单测、`BodyFluid_MilkAgingCask`、`BodyFluid_AgedReserveMilk`/`Cheese` 与 `BodyFluid_ForemilkProteinPaste`）；
    - 4.3 Anomaly 虚空异奶炼成（`BodyFluid_VoidCurdSerum`、`BodyFluid_ContainmentSedativeEmulsion` + 越狱 MTB ×2.5）与诡秘乳压排空析出活铁/暗黑研究；
    - 4.4 Biotech 血族 `BodyFluid_Gene_Hemolactation` 绯红血乳（联动耗血原、无咬伤补血原）与 Highmate/Impid/Dirtmole 三异种风味奶；
    - 4.5 生物太极灵液共鸣（接 KCD 穿孔容差 + Royalty 灵能双修回 focus/散热）与 Ideology `BodyFluid_HarmonizationRite` 调和仪；
    - 4.6 22 节点腺体郁结（`BodyFluid_GlandCongestion` → 温泉/伴侣/理疗转舒缓）与 3 项可逆生殖医学手术（严格守 `AdultSurgeryAge` + `DefModExtension_SurgeryAccess`）；
    - 4.7 KCD 穿孔材质共鸣（活铁/灵能容差、金/玉社交美观、玻璃钢/铀奴隶压制，绝不改产量）与伴侣锻造/安装烙印心情；
    - 4.8 PipeSystem 动物奶末端自动化（`BodyFluid_MilkPipeTrough` 恒温奶槽 + `Building_FluidFeedMachine` 仅原版动物奶 `Milk` 自动补液软桥）；
    - Wave 2 补齐 38 对 Keyed 键与 49 个新增 Def 中文 `DefInjected`。
- **`2d7dfce7` 1.7 原生钩子迁移 + 7 大域全量深度审阅修复（2026-12-30）**：
  - **1.7 原生架构减负**：`Comp_HediffApparel` / `Comp_LivingLatexSuit` / `Comp_NanoBodysuit` 迁移至原生 `Notify_Equipped`/`Notify_Unequipped` 与 `PostPreApplyDamage`；`StatPart_SiblingCoSleepRest`、`StatPart_ACIBloodlineMeditation`、`Comp_BodyFluidMilkable.CompGetGizmosExtra()` 与 `PawnRenderNode_BodyFluidOverlays` 替代全局 Harmony 补丁；清理 8 处自补丁并将热方法合并为统一 Hub（`Patch_CompRottable_Unified`、`Patch_RecipeMakeProductsHub` 等）。
  - **7 大域全量审阅修复（26 High + 30 Medium + 24 Low 全部清零）**：
    - 核心与纯计算：补全预设指纹 7 字段与 Simple 预设参数；`Data/` 纯公式全面防 `NaN`/`Infinity`/溢出；拆分 `BreastPoolSideMetrics` 并新增 7 项单元测试（**116/116** 通过）。
    - 部位权限与业务玩法：修复分体纳米内衣（上装/下装/定制服）权限、视觉与快捷菜单；修复 `Comp_DonorSemen` 拆堆、`Comp_BodyFluidMilkable` 双侧适应截断/强挤驱动/手动泵视觉、`ChildcareHelper` 机械体统计与空引用、导尿管/纳米衣卸袋与缓存清理、`RelationSyncGuard` 订婚/完婚误判、`Cumpilation` 水槽清洗与器官倍率独立追踪、`KCD` 重复打孔/愈合阈值 `0.80f`/链条 VCH 权限校验、`PipeSystem` `OutputResource` 品质盖章，并清除 `RjwBondageHelper` 死代码与全套热路径 Gizmo/湿斑未缓存贴图。
    - 本地化、XML 与工具：修复 `AnatomyNodeDef` / `BodyFluid.Gear.*` 中文 `DefInjected` 目录、`S16` 无效层与 `Chastity*` XPath；全仓 Keyed（含 `Cumpilation`、`KCD`、`PipeSystem`、`ACI` 冥想说明）100% 统一 `BodyFluid.*` 前缀零例外；可选 `Mods/*`/`Integrations/*` 中文 `DefInjected` 全部归位各自条件目录；升级 `Scripts/PrePushCheck.ps1` 为全 `[xml]` DOM + 查重 + 全 Integrations 覆盖，修复 `tools/_audit_tex_paths.py` 实现 0 误报。
- **`5a2e04f2` 统一 ACI 命名空间与 Keyed、清理死代码与空壳工程、同步规则与文档**：
  - 删除空壳 `Source/OnaholeIntegration/` 与 `BodyFluid_Onahole.dll`（解决方案收口为 3 工程）；压平 `BodyFluid.ACI` 与 `BodyFluid.ACI.*`；`/learn` 规则落盘至 `AGENTS.md` 与 6 个 Skill。
- **`e6ea9ab2` 官方 RimWorld / C# 命名与 `Defs/` 目录全面标准化**：
  - 防撞名（Tier 1）：消除全部 10 个裸/冗余 `defName`（`Milk`、`DrugDurationMultiplier`、`Lactating_Drug`、`Lactating_Permanent`、`Heavy_Lactating_Permanent`、`Mote_MilkBit`、`Milk_Fullness`、`Milk_ProducerRestrictions`、`Milk_Dev`、`Chemical_BodyFluid_Prolactin_Chemical` → 统一 `BodyFluid_*`）与 4 个裸 `Keyed` 键（`SomeonesRoom`、`MilkFullness`、`LactatingStoppedBecauseHungry`、`Fluid_Multiplier_Zero` → 统一 `BodyFluid.*`，修复原版键劫持）。
  - 目录与元数据（Tier 2）：将 `Defs/` 根目录全部 17 个散落 XML 归入标准 `Defs/<DefType>Defs/` 子目录（根目录剩 **0** 个散落文件）；`About/About.xml` `<author>` 更新为 `TianTian (credits: Akaster, Vegapnk, Telanda)`。
  - C# 风格统一（Tier 3）：统一 `Comp_BodyFluidMilkable`、`Comp_BodyFluidMilkableInjector`、`Comp_HediffApparel`、`Comp_ShowProducer` 下划线风格；20 个顶层 Harmony 补丁类与文件名统一为 `Patch_*` 前缀。
- **`826950fe` 全仓品牌更名（`Body Fluids` / `体液` / `TianTian.BodyFluids`）与 2 段式扁平命名空间统一**：
  - 英文 **`Body Fluids`** / 中文 **`体液`**、`packageId`: **`TianTian.BodyFluids`**；同步更新 `rjw-anatomy-xray/About/About.xml` 的 `<loadAfter>`。
  - 自家命名空间全部扁平化为 2 段式：`BodyFluid.{Core,Data,Lactation,Fluids,Latex,Bond,Gear,KCD,RJW,ACI,UI,Compat}`（`KCDsPiercings` → `BodyFluid.KCD`、`rjwex` → `BodyFluid.Gear`、`BodyFluid.ACI.*` → `BodyFluid.ACI` 与 Keyed `BodyFluid.ACI.*`；仅保留外部生态例外 `Cumpilation.*`）。
  - 修复叠词类名 `HediffComp_BodyFluidBodyFluid` → `HediffComp_BodyFluidFacade`；全部 `BodyFluid_*.xml` 文件名统一为 RimWorld `<类别>_<主题>.xml` 风格（剩余 `0` 个 `BodyFluid_*.xml`）；工程与产出 DLL 统一为 `BodyFluid.dll` / `BodyFluid_PipeSystem.dll` / `BodyFluid_Onahole.dll`。
- **`6bcd61ea` 7 层纵向架构重构 + 6 页签设置页**：
  - 彻底移除旧 `Source/BodyFluid/Milk/`，重构为 7 层纵向目录：`Core/`、`Data/`（30 个纯公式）、`Lactation/`（167 文件）、`Gameplay/{Fluids(41), Latex(34), Bond(31), Gear(14)}/`、`Modules/{Cumpilation, ACI, KCD, RJW}/`、`UI/`、`Compat/`。
  - Mod 设置页按玩法重构为 **6 大页签**：`主乳池` / `种族与基因` / `多体液` / `乳胶与装备` / `同胞与血统` / `外部联动`（EN/ZH 成对新增 20 个 Keyed 键，`1657 → 1677`）。
- **`1a86eca3` & `4b595ac1` UI 死代码瘦身 + NHT 双条件门控修复 + 内部收编**：
  - `FluidAccessSnapshot.cs`（`1,841 → ~120` 行）与 `UiFlowLayout.cs`（`422 → ~185` 行）瘦身，合并 4 个超碎单用 UI 文件，净删约 2,000 行僵尸代码。
  - 修复 `NiceHealthTabCompat.cs` 回归 Bug：门控改为 `Installed && AnatomyXRayCompat.IsActive`，确保单装 NHT 但未装 `TianTian.AnatomyXRay` 时健康页仍保留体液按钮。
  - 4 大历史并入模块收编入 `Modules/`，清理空壳目录并将旧审阅报告归档至 `docs/archive/reviews/`。
- **`8e4b9c41` X-Ray 2.0 独立模组拆分（`TianTian.AnatomyXRay`）**：
  - 全量迁移 `Assets/XRayV2/`、`Defs/{XRayOverlayDefs,XRayToolAnimDefs}/`、27 个 X-Ray 源码/纯计算/测试文件与相关工具文档至 `../rjw-anatomy-xray`（独立 Git 仓）。
  - 本仓仅保留零硬引用反射软桥 `Source/BodyFluid/Compat/AnatomyXRayCompat.cs`，并清理 96 张未引用旧 `Textures/UI/XRay/` PNG。

## 2. 活跃待办与已知问题

### 活体紧身衣形态 / 层 / 开口

> 2027-01-01 用户口径。代码已改，待进游戏目视。此前 `nano_suit_coverage_and_layer_gate.patch` 不按原样合入。

- [x] **衣身两轴，不再三形态互斥替换**（`Comp_NanoBodysuit` / `NanoBodyForm` / `FloatMenuOptionProvider_NanoControl` / `NanoBodysuitUtility.BodyPath`）：
  - 底层：收回 / 活性紧身衣 / 活性束带。紧身衣与束带互斥，同一时间只能有一种。
  - 外层：乳胶袍可开可关。
  - 允许：只穿紧身衣、只穿束带、只穿袍、紧身衣外罩袍、束带外罩袍。
  - 禁止：紧身衣与束带同时穿。
  - 袍不再替换底层贴图；底层继续画紧身衣或束带，袍另挂外层（做法接近现有头套 render node）。
- [x] **服装层**（`Defs/ThingDefs/Apparel_NanoBodysuit.xml`、`Apparel_LivingLatex.xml`、`Apparel_NanoStandalone.xml`、`Patches/Patch_ApparelLayersFull.xml`）：
  - 活性紧身衣 / 纳米紧身衣：保持 `OnSkin`。
  - 活性束带：改到 `OnSkin`，与紧身衣同层互斥。撤销现行把束带改到 `BeltsOnSkinBondage` 的补丁。
  - 乳胶袍：从 `OnSkin` 改到 `Middle`，可单独穿，也可罩在紧身衣或束带上。
- [x] **密封看底层**：底层是紧身衣才算全身密封；只穿袍或底层是束带不算。袍在外面不改变底层密封。密封紧身衣下贴身层只留皮肤、项圈/钥匙项链/纹身，以及开口后对应部位的功能件；普通内衣内裤即使开口也不放行。
- [x] **开口改成多份 XML，穿戴互斥交给原版**：
  - 开口状态做成多份 XML（闭口紧身衣保留 `ChestBPG` / `GenitalsBPG` / `AnusBPG` 等覆盖组；打开哪一处，对应 XML 就去掉该部位组）。
  - 穿衣能不能叠、部位盖没盖，交给原版 `CanWearTogether` / `bodyPartGroups` / 层规则。
  - C# 不再做开口**穿戴**判断：删除或停用 `Patch_NanoSuitExclusiveGear_Wear` 里按 `OpenBreasts` / `OpenGenitals` / `OpenUrethra` 拦截泵和导尿管的逻辑，也不再新写一套 C# 覆盖门禁去替代原版。
  - 开闭口动作本身仍可由现有菜单/锁触发，但触发后应切到对应开口 XML，而不是只改 C# 布尔值再在 Harmony 里补判穿戴。
  - 制作台只做默认闭口整衣。开口 XML 不得带 `recipeMaker`，也不得进入升级/手术配方的原料或产物。现行默认开口本就是闭口（`Comp_NanoBodysuit` 的 `openBreasts` 等默认为 `false`）；T1 紧身衣/袍/束带在裁缝台制作，T2 活体紧身衣由闭口 `BodyFluid_NanoSuit` 升级而来。
- [x] **身体权限继续读开口**：哺乳、性交、挤奶、如厕、口部使用等仍走 `BodyPortResolver` → `AccessPolicy` → `AccessExecutor`，继续读取开口事实。原版只接管穿衣互斥与部位覆盖，不接管身体接触权限。
- [x] **AI 让路跟着改**：现行哺乳切袍、性交切束带、如厕收回。袍改外罩后，哺乳不能再靠“换成袍”解除紧身衣密封，应开胸或把底层切到束带/收回。
- [x] **衣服冲突清单**：已整理，见 `docs/reference/nano-apparel-conflicts.md`。
- [x] **活体紧身衣不含头开口**：`LL_LivingLatexCatsuit` 的 `openings` 改为胸、下体、尿道、后庭。开口和形态变体从母 Def 继承。头套仍走独立面罩，或 T3 纳米衣自带的头套形态。
- [x] **活性束带不含头开口**：`LL_LivingLatexHarness` 同样只保留胸、下体、尿道、后庭。
- [x] **仅纳米衣含头开口**：T3 `BodyFluid_NanoBodysuit` 及其形态变体保留头、胸、下体、尿道、后庭，因为纳米衣可切换头套形态。其余带开口衣服都不含头：活体紧身衣、活性束带、赛博外骨骼、RDF 宠物重甲、胸罩、内裤。RDF 宠物重甲上锁后仍由 `blocksOralWhenLocked` 封口。
- [x] **取消独立透明阶，T2 活体衣可切透明**：删除 `LL_TransparentLivingLatex*` 衣物、开口变体和对应升级/在身手术。T2 紧身衣、束带、猫耳面罩、胸罩、内裤在形态菜单里切换不透明/透明。纳米衣组装和在身手术改吃 T2 三件套。纳米衣仍保留原有更多外观项。
- [x] **纳米衣显示名改为 T3**：原 T4 活性纳米紧身衣及形态变体的中英显示名改为 T3·终阶。`defName` 仍是 `BodyFluid_NanoBodysuit`。赛博外骨骼自己的 T3 编号未改。
- [x] **恢复加层之后的改动**：`1d5b9001` 之后未提交的数值、覆盖、胸罩内裤贴皮层、删除 `BodyFluid_Underwear`、收回真脱衣试验已撤回。
- [x] **撤回自建内衣层和收回层**：删除 `BodyFluid_Underwear`、`BodyFluid_Retracted` 及其中文注入。紧身衣不再占内衣层。内裤、胸罩、S16 丁字裤补丁回到加层前。收回形态改占 `OnSkin` 颈部。

### 真 bug

无（0 项；静态核验，未经游戏内验证）。

### 风格问题 / 值得改进

- [x] **P3-1 `OnGUI` 贴图逐帧查找缓存**：`Source/BodyFluid/Compat/NiceHealthTabDollOverlay.cs` 已增设静态路径字典缓存并接入 `EmTransientCache.ClearAll()`。
- [x] **P3-2 `SexXRayStateTracker` 缓存淘汰与顺位修复**：已随 X-Ray 2.0 拆分迁入独立模组 `TianTian.AnatomyXRay`。
- [x] **P3-3 仓库卫生**：过期 `cursor/*` 分支已清理；`协同工作/{RawXRay,xray,图库}/` 已加入 `.gitignore` 脱离 Git 跟踪（本地保留）。
- [x] **P3-4 `RjwPatchBootstrap.cs` 冗余扫描行**：已移除 `Source/BodyFluid/Modules/RJW/RjwPatchBootstrap.cs` 内重复的 `BodyFluid.Gear` 扫描行并更新 `PatchBootstrap.cs` 过时注释。

### 进度收口说明

- 原 `01-总待办与执行顺序.md` 中合入 `main` 的批次 1–5、UI 重构、权限三模块、`12.x`–`15.x` 及 `16.1–16.6` / `16.21` 均已归档至 `docs/archive/batches/01-legacy-master-todo.md`；需进游戏目视确认的项已统一收口到 `docs/QA_CHECKLIST.md`。
- 贴图重绘挂起项（`16.7–16.19`）维护在 `docs/ART_BACKLOG.md`。
- `13.9` 已按方案 B 收口（保留亲缘梯度、同房免疫加速与社交护短；其余裁入下方 Won't-Do）。
- `RJW.GonadzReloaded` 已回到互斥（删除 `Compat/GonadzCompat.cs`）；尿道实现为 XML `AnatomyNodeDef`（`BodyFluid_Node_UrethraMale/Female`）。

## 3. 明确不做（Won't-Do）

- 婴儿啼哭、成长缸喂养、年龄回退、尿布
- 穿刺改产量、繁殖台提纯、四段羞耻
- 派系收乳任务、商队自动装瓶、酒味留在奶里
- 双孔同塞（保持阴道塞与肛塞分离）
- `About.xml` 补回 `rim.job.world.onahole` 到 `<loadAfter>`（作者明确不做）
- 恢复旧 `Apparel/Latex` 路径或已删除的 28 件旧乳胶衣/集精腰带/体液密封衣
- 删除 `BodyFluid_Nano*` 形态穿戴图
- `13.9` 裁剪项（人传人感冒传染、共同正负基因动态放大、成年稳态基因及对应新开关）
- 旧存档兼容 / 迁移垫片（未发布阶段不做）
- RimWorld 1.6 / 1.5 多版本兼容分支

## 4. 技术豁免与反误报规则

- 中文翻译缺口（延后处理，不报）
- `HumanMilk.tex.png` / `Integrations/` 贴图路径（`<texPath>.../Name.tex</texPath>` 对应 `Name.tex.png`）
- `net10.0` 下 `foreach (var k in dict.Keys) dict[k] = ...` 不抛异常
- `ThingComp.PostIngested` Harmony 钩子（`CompIngredients` 未覆写）
- 剩余约 40 处低频 `GetBreastPoolEntries()`
- `TransformLabel` 缓存、`FoodOptimality` 装箱、`Stuffing`/`Bukkake`/`GatheringUtility` 字典缓存
- `DBH`/`PrivacyPlease`/`RJWSexAndFertility` 委托编译
- `BloodlineMeditationPatches` ACI 计算、`Stages.cs` 162 阶段、`hungerFactor = 1f`
- `Patches/` 注入的 `RecipeDef`（如 `BodyFluid_BottleHumanMilkToVanillaMilk`）不算 `BodyFluidDefOf` 缺失
- `Languages/English/DefInjected/` 现存 21 个乳胶系 XML（保持现状，不盲目删除或扩写）

## 5. 仓库基线指标（2026-12-30 实测）

- 本地化 Keyed（全仓 100% `BodyFluid.*` 零例外）：主包 `5` 文件 `EN=1806 / ZH=1806`；`Integrations/ACI` `113` 键；`Integrations/KCD` `31` 键；`Integrations/PipeSystem` `6` 键（合计 `1956/1956`，全部 1:1 零差异、0 重复键、0 裸键）
- 源码与 Def 结构：`7` 层纵向目录（`Data` 30 文件 / `Lactation` / `Gameplay` / `Modules`），`Defs/` 根目录 `0` 散落文件，0 裸 `defName`，根 `DefInjected` 0 可选模组残留
- 身体架构：`6` 通用真实 `BodyPartDef` + `22` XML `AnatomyNodeDef`
- 外部兼容：`12` `Mods/*`（含新建 `Mods/NMM`）+ `11` `Integrations/*` + `Compat/AnatomyXRayCompat.cs`（独立模组无硬引用软桥）
- 目标环境：RimWorld `1.7`（`net10.0`），日常编译沿用 RJW `1.6` 程序集回退
- 最新验证：`PrePushCheck.ps1` **全部通过**（3 工程 **0 警告 0 错误**、`BodyFluid.Tests` **122/122** 通过、全范围 Keyed DOM 1:1 通过、XML 0 错误、DLL 反射 × XML **966/966 0 缺失**、C# `.Translate()` **0 缺失**、`tools/_audit_tex_paths.py` **0 缺失**）
- 产出 DLL 精确路径：`Versions/1.7/Assemblies/BodyFluid.dll`、`Versions/1.7/Integrations/PipeSystem/Assemblies/BodyFluid_PipeSystem.dll`
