> **归档说明**：本文为历史只读快照，**严禁**当作活跃待办执行。现行真源见 `docs/PROGRESS.md`、`docs/reference/` 与根目录 `AGENTS.md`。

HEAD: a6a2b1ae | 更新时间: 2026-12-25 14:38

# 05 · 真实身体部位与统一权限下游改造待办（独立专项）

> **定位**：与 `01-总待办与执行顺序.md`、`03-真实左右乳叶节点待办.md`、`04-真实生殖系统叶节点待办.md`、`06-统一权限与全流程思维导图树.md` 同级的全仓下游适配清单，承接 `03`（`Chest` 直挂 4 个通用真实胸部叶节点）与 `04`（2 个通用真实腔室 `BodyPartDef` ＋ XML `AnatomyNodeDef` 动态器官树）及「三模块解耦统一权限 + XML 手术总闸」落地后的全模块联动改造。  
> **交付要求**：直接修改本地源码，**不要生成 `.patch` 文件**；每阶段完成后跑 `dotnet build Source/MilkCum/MilkCum.csproj -c 1.7`（`TreatWarningsAsErrors=true`）。  
> **权威审阅底稿（严禁删除）**：[rjw-cummilk 深度审阅总清单（b257d03d）](https://docs.google.com/document/d/1LCHlAFJ5qMYkX1en2ULQ20XJyz1x95D3heIGnHx49x8/edit)  
> **扫描基线**：`origin/main@a6a2b1ae` ｜ **更新时间**：2026-12-26 16:05（`[~]` = 代码已落地并编译单测通过、待实机验证。`3.2` / `6.2` / `7.1` 已于 `2026-12-26` 补齐全部代码缺口并标为 `[~]`，仅余 `7.1` 覆盖层实机目视确认。）

---

## 推进顺序（避免返工）

- **阶段 A（紧随 `03` 落地）**：模块 〇（胸部 4 真实叶节点 + 隐藏防死锁）→ 四（产奶细账 + `Recipe_TreatMastitis`）→ 五（乳头穿孔）→ 六（乳贴/胸泵）→ 九（胸部 UI 与测试）
- **阶段 B（紧随 `04` 落地）**：模块 〇（`MilkCum_Bladder`/`MilkCum_Rectum` + `AnatomyNodeDef` + `Comp_PawnAnatomy`）→ 一（三腔室共享 `mL` 上限与导管）→ 三（三模块解耦权限 + XML 手术总闸 + 删 5 旧文件）→ 八（受孕/结扎/注射与容积曲线）
- **阶段 C（全量收口联动）**：模块 二（全真实+子器官通用同化）→ 五（下身穿孔）→ 六（振动器/贞操笼/自动机/挤奶机）→ 七（溢出与视觉）→ 九（全量 UI 与单测回归）

---

## 〇、前置唯一底座（6 通用真实 `BodyPartDef` ＋ XML `AnatomyNodeDef`）

- [~] **0.1 统一真实部位与 `AnatomyNodeDef` 解析器**
  - 位置：`Source/MilkCum/Milk/Fluids/RjwBodyPartLookup.cs`、`Source/MilkCum/Milk/Helpers/PawnBodyUtilExtensions.cs`、新增 `AnatomyNodeDef` + `Comp_PawnAnatomy`
  - 内容：
    - 统一解析 **6 个 100% 男女通用真实 `BodyPartDef`**：`Chest → MilkCum_LeftBreast / MilkCum_RightBreast → MilkCum_LeftNipple / MilkCum_RightNipple`、`Pelvis → MilkCum_Bladder`、`Anus → MilkCum_Rectum`（无冗余中间父壳，无双膀胱/双尿道 `BodyPartDef`）；
    - 统一管理 20+ 精细器官 **XML `AnatomyNodeDef`**（`Comp_PawnAnatomy` 按角色实际 RJW `Penis / Vagina / Anus` Hediff 的 `parentLoadID` 动态实例化），提供唯一查询口读取角色当前激活器官、敏感度、流血倍率、通量系数、容量 `mL`、可接受液体与 `canRegrow`。
- [~] **0.2 零幽灵部位与状态生命周期规则**
  - 内容：
    - 6 个真实部位男女通用，20+ 性别互斥器官仅按真实 RJW Hediff 动态创建 → **0 异性幽灵部位**，**无需**为战斗随机命中/冻伤/生日疾病/机械液/雕塑舱编写性别屏蔽黑科技；
    - 双性角色统一尿道路由：有 `Penis` 走男性尿道 `AnatomyNodeDef`（`flowCoeff = 0.8`），仅 `Vagina` 走女性尿道 `AnatomyNodeDef`（`flowCoeff = 1.0`），均连向唯一 `MilkCum_Bladder`；切除阴茎后自动切回女性尿道节点，膀胱存液无损保留；
    - `处女膜` 在 XML 设 `canRegrow = false`，`HediffComp_LatexAssimilation.HandleTubeRegrowthTick` 显式跳过；
    - 仿生/机械器官跳过自然乳腺炎、自然分泌与活体同化；摘除器官时清空对应 `parentLoadID` 子器官节点与腔室残液；`04` 仅对人形挂载。
- [~] **0.3 性能缓存、原生贴纸隐藏防死锁与防刷屏**
  - 位置：`RjwBodyPartLookup.cs`、`PawnBodyUtilExtensions.cs`、`BreastSideSync.cs:25-36`、`GenitalStateSync.cs:31-42`、`Source/MilkCum/Compat/NiceHealthTabDollOverlay.cs`
  - 内容：
    - 按 `pawn.thingIDNumber` 缓存激活部位与 `AnatomyNodeDef` 索引，仅在器官增删、手术、复活或切档时重建，严禁热路径遍历 `AllParts`；
    - **隐藏 RJW 原生贴纸防死锁（必做）**：通过 `Hediff.get_Visible` Postfix 隐藏原生 `Breasts / Penis / Vagina / Anus` 时，`BreastSideSync.IsSideVisible` 与 `GenitalStateSync.IsGenitalStateVisible` **必须加线程重入守卫跳过自身 Postfix**（或直读 RJW 隐私配置），禁止直接读 `parent.Visible` 导致 6 个状态 Hediff 连坐隐身；
    - 健康页与纸娃娃默认折叠/汇总精细子器官，避免刷屏。

---

## 一、腔室储液、导管与生理吸收（43+ 个文件）

- [~] **1.1 三腔室绑定与 `Cumpilation` 共享 `mL` 上限（防双倍容量）**
  - 位置：`FluidInfusionChamber.cs`、`FluidInfusionUtility.cs`、`FluidPhysiologyUtility.cs`、`HediffComp_FluidInfusion.cs`、`AnalSterileBagFlowUtility.cs`、`CumflationUtility.cs`、`StuffingUtility.cs`、`SemenInjectionHelper.cs`、`GenitalStateSync.cs:23`
  - 内容：
    - 膀胱 → 真实 `MilkCum_Bladder`（`0–1000 mL`）；直肠 → 真实 `MilkCum_Rectum`（舒适 `150–300` / 上限 `400–500 mL`）；子宫 → `AnatomyNodeDef` `子宫`（非孕 `35–90` / 上限 `100 mL`，孕期至 `5000 mL`）；直接读取 `04` 的 XML `mL` 容量参数与 `acceptedFluids`，通道节点（尿道/阴道/阴茎）仅作门禁与流速计算、不存液；
    - **消除双容积冲突**：`Cumpilation_Cumflation`（挂点对齐真实/宿主子宫语义）、`Cumpilation_Stuffing`、`SemenInjectionHelper` 与 `FluidInfusionUtility` **必须共享同一套 XML `mL` 腔室上限**，防止子宫同时装下「100 mL 奶 + 105% 精液膨胀」；
    - **精液 `mL` 统一口径**：将 `GenitalStateSync.cs:23` 旧 `FluidToMlFactor = 0.17f`（`3.4 mL`）统一对齐为 **`1 单位精液 (Cum) = 10 mL`**。
- [~] **1.2 导管互传、流速通量与卫生系统对齐**
  - 位置：`CatheterFlowUtility.cs`、`CatheterLinkUtility.cs`、`CatheterUtility.cs`、`GameComponent_CatheterLink.cs`、`JobGiver_CatheterAutonomy.cs`、`DubsBadHygieneCompat.cs`
  - 内容：
    - 流速与阻塞改读通道 `AnatomyNodeDef` 的 `flowCoeff` 及扩张/回缩状态；`MilkCum_Bladder` 与 *Dubs Bad Hygiene* 尿意按 `1 尿意 = 10 mL` 对齐；
    - 落地 `13.7` 新互传吸收口径：`mL → Nutrition → 同化 HP`（`1:1:1`），**禁止吸收自身液体**（沿用 `CatheterLinkUtility.cs:429-431` 校验），互绑+同床超额 `80 mL/h` 仅消化对方存液；
    - **活性催化剂初版数值**：奶类为主力供能（支持共享池/互传）；精液与潮吹液（不动原版 `Nutrition=0.002`）累计吸收满 **`10 mL`** 触发限时催化 Buff（持续 **`12 小时`**，同化速率 **`+15%`**，**可刷新不叠层**）。

---

## 二、活体乳胶同化系统（32 个文件）

- [~] **2.1 通用同化模板（覆盖 6 通用真实部位 + 全部激活 `AnatomyNodeDef`）**
  - 位置：`HediffComp_LatexAssimilation.cs`（重点清理 `:276-277, :1043-1210, :1342-1346, :1430, :1671-1690`）、`Defs/HediffDefs/Hediffs_LatexAssimilation.xml`、`Defs/LatexAssimilationCostDefs/LatexAssimilationCosts.xml`、`MilkCumDefOf.cs`
  - 内容：
    - 取消仅含 `Breasts`/`Genitals` 的静态写法，改为按真实 `BodyPartRecord` 或 `AnatomyNodeDef + parentLoadID` 各自记录独立进度，覆盖 `03`/`04` 全部激活部位；
    - 按树父→子推进（父满 `99.9%` 解锁子节点），分母按激活部位 `hitPoints / maxHp` 动态求和（不写死天数）；健康面板默认折叠/汇总防刷屏；
    - `HandleTubeRegrowthTick` 显式读取 `canRegrow`（跳过 `处女膜`），清理旧 `"Chest"/"Breasts"/"Genitals"/"Anus"` 与旧 `MilkCum_LatexPart_Breasts/Genitals` 硬编码。
- [~] **2.2 同化周边系统适配**
  - 位置：`ThoughtWorker_LatexAssimilation.cs`、`LatexAssimilationDamagePatch.cs`、`Recipe_CleanseLatexAssimilation.cs`、`PawnRenderNode_LatexGloss.cs`、`Comp_LivingLatex.cs`、`LatexDualResonanceHelper.cs`、`Building_LatexBed.cs`、`Building_LatexPool.cs`
  - 内容：清洗手术、受伤抵抗、共振判定、光泽渲染与床/池进度写入全部走统一新接口，清理 `CatheterLinkUtility.TryNudgeAssimilation` 直接改写 `cachedOverallProgress` 的旧写法。

---

## 三、三模块解耦统一权限、XML 手术总闸与旧权限删除（核心收口）

> 全流程可视化树与重点物件/身份分流详见 `06-统一权限与全流程思维导图树.md`。

- [~] **3.1 三模块解耦架构 ＋ 声明式 XML 手术总闸（替代巨石 `AccessGate.cs`）**
  1. **`BodyPortResolver`（纯只读物理事实层 · 零副作用）**：
     - 统一 7 端口：`LeftBreast`、`RightBreast`（普通衣自动合并整胸；未来独立拉链衣按左/右单独判定）、`Penis`、`Vagina`、`Urethra`、`Anus`、`Head`（支持聚合掩码如 `Breasts = LeftBreast | RightBreast`）；
     - 一次性聚合覆盖目标端口的**全部衣物**（外层 + 多件中层纳米/活性衣 + 内层便携泵/导尿管/塞子/口球，全读 `12.1` XML 能力清单），输出 `PortPhysicalState`：`IsActive`、`IsOpen`（**真开/真关，删掉 `|| !Locked`**）、`Locks`（三层锁，区分机械锁 vs 全息锁）、`Occupiers`（共容 vs 占用）、`IsAssimilated100`、`HoldsAllRequiredKeys(actor, physicalOnly)`（全仓唯一持钥扫描口，集成 `SiblingBond` 双生互锁门）；
     - **直供全部外部兼容桥（消除平行判定）**：`LockableApparelPatches.cs`（RJW 7 个 `Genital_Helper.*_blocked`，**删 `AutoPump != true` 旧豁免**，对接纳米衣开口）、`NanoBodysuitPatches.cs`（`FoodUtility.WillEat`/社交统一查 `Head` 含独立口球）、`DubsBadHygieneCompat.Toilet.cs` & `AnalPlugs.cs`（按 `Anus`/`Urethra` 查，不再看总锁 `IsHololocked`）、`Comp_SealCum.cs` & `MenstruationCompat.cs`（按 `Vagina` 查，覆盖闭口纳米衣与内置阴道塞）、`Alert_NanoBodysuitMouthLocked.cs`（改纳囚犯/奴隶+独立口球+`openMouth`）、`MentalState_UncontrolledVent.cs`（查 `Breasts`+束臂）。
  2. **`AccessPolicy`（纯函数裁决层 · 零副作用 · 100% 可单测）**：
     - **第 0 层轻路径 `EvaluateConsumable(eater, product)`**：只查产主成品白名单（按奶 vs 精液分流，修复 `PawnMilkQueryExtensions.cs:102` 牛奶误查 `ConsumeCum` 的 bug）+ 饮用者 `Head` 口部（不查产主身体与锁）。覆盖瓶装奶/精液、`Comp_BedsideStationStorage`、`JobDriver_TakeFromBedsideStation` 与 **`JobGiver_StealMilk` / `JobDriver_StealMilk`（偷喝瓶装奶，跳过白名单但仍查偷喝者 `Head`）**；
     - **第 1–4 层 `Evaluate(AccessRequest)` → `AccessDecision`**：用统一请求结构体（`Actor`、`Target`、`TargetPorts`、`ActorPort` 双向校验、`Intent: Use/Configure/WearOrRemove/Surgery/Emergency`、`NeedsHands`、`BypassWillingness`）替代旧 13 个 `AccessGateAction`；统一内置访客/盟友保护、上锁压制白名单（不清空原名单）、双生互锁门与医疗排他（补齐 `WorkGiver_BreastCare.cs`）、全链三层锁干跑验钥、聚合端口部分放行，直出 `ExecutionMode: RemoteInstant / PhysicalWalk / Denied` + `FailReasonKey` + `PlannedSteps`。
  3. **`AccessExecutor`（唯一有副作用执行层）**：
     - 明确锁态语义：**`Use`（日常挤奶/吸奶/灌液/护理）临时开开口 → 干活 → `Restore` 关回开口并保留原有部位锁（不再永久解锁；便携泵回待机不自动恢复强榨）**；**`Surgery` 术后按 `12.8` 保持开口打开**；**`Configure`（弹窗/右键/挂摘袋）`RemoteInstant` 秒生效，`PhysicalWalk` 派 1.5s 走近 Job**；
     - `Restore / Rollback` 前必验 `target != null && !target.Dead && suit.Wearer == target`；
     - **废除平行后门 `NanoBodysuitUtility.NotifyJobStarting`**，改为极薄 `ExternalJobOpeningBridge`（仅桥接原版/第三方 `Ingest / UseToilet / RJW Sex`，直接转调 `AccessPolicy` + `AccessExecutor`，删除旧喂食机豁免）。
  4. **声明式 XML 手术总闸 `DefModExtension_SurgeryAccess`**：
     - 在 `RecipeDef` XML 声明 `<port>`、`<keepOpenAfter>`、`<isMedical>`，挂载统一 Harmony Hook（`Bill.PawnAllowedToStartAnew` + `Recipe_Surgery.ApplyOnPawn`）；
     - 一次性锁死全部 9 个手术与注射：`Recipe_Vasectomy`、`Recipe_DonorInsemination`、`Recipe_SemenInjection`（含 `SemenInjectionHelper` 自用注射器）、`Recipe_ExtractCum`、`Recipe_TreatMastitis`、`Recipe_CleanseLatexAssimilation`（含 `SiblingExclusivityHelper`）、`Recipe_CosmeticSurgery`、`Recipe_CosmeticRemoval`、`Recipe_InstallPiercingJewelry`；
     - 为 `Recipe_UpgradeWornLockedLatex.cs:135`（`DoBill` 内直接调 `Wear`）提供内部穿戴上下文或 `DoBill` 识别，防止被 `11.2` 误杀。
  5. **服装与补丁 XML 全量清单（无遗漏）**：
     - `Apparel_RDF.xml`、`Apparel_LivingLatex.xml`、`Apparel_LivingLatex_BraUnderwear.xml`、`Apparel_NanoStandalone.xml`、`Apparel_FluidCare.xml`、`Apparel_Catheter.xml`、`Apparel_Plug.xml`、`Integrations/RJW/Defs/ThingDefs/Apparel_PortableCumPump.xml`、`Apparel_PortableVaginaPump.xml`、`Integrations/RjwExBondage/Defs/ThingDefs/Base/Items_Plugs_base.xml`、`Integrations/S16/Defs/Apparel/Apparel_Panties.xml`；
     - 补丁：`Patches/MilkCum_ApparelLayersFull.xml`、`Patches/MilkCum_ChastityPlugLayers.xml`、`Patches/MilkCum_PumpLayers.xml`、`Patches/MilkCum_S16ApparelLayers.xml` 全量；移除/降级 `Patches/MilkCum_RjwApparelLayers.xml` 的死静态互斥。
- [~] **3.2 原 8 条推演 + 11 处实查漏洞收口清单（落地必全覆盖）**
  1. 轻路径分离（`CanConsumeMilkProduct` 牛奶不再误查 `ConsumeCum`；偷喝瓶装奶查口部）；
  2. 双向动作同步预检（`JobDriver_ForcedBreastfeed` / `ChildcareHelper` / `Breastfeed.cs` / `JobDriver_ActiveSuckle` 补齐受喂者/吸奶者 `Head` 口球与口锁）；
  3. 执行模式直出（`RemoteInstant` / `PhysicalWalk` / `Denied` + 原因）；
  4. 聚合端口部分放行（左乳锁死右乳通畅时放行 `[RightBreast]`）；
  5. 全链三层锁干跑验钥；
  6. 多衣叠加聚合（全开才通畅、任一锁住即上锁）；
  7. 紧急/倒地豁免（只跳意愿不跳物理锁）+ 拒奶崩溃不拦囚犯/奴隶/强制（修复 `WorkGiver_MilkCumMilk.cs:50`）+ 满容锁死溢漏兜底；
  8. 复原空引用守卫（`target != null && !target.Dead && suit.Wearer == target`）；
  9. **清除两处漏网 `SelectedPawns` 私有鉴权**：`HediffComp_LatexVacuumBed.cs:73-84`、`Hediff_ChastityCage.cs:62-82`；
  10. **封堵右键隔空瞬移后门**：`FloatMenuOptionProvider_SterileBag.cs:46-199`（删硬编码 `byKeyholder: true`、查阴道/束臂/访客保护/双性 `Vagina`/穿戴者实体钥自灌/走近读条）与 `FloatMenuOptionProvider_LockableApparel.cs:148-166`（查束臂/访客禁锁/双生互锁门/走近读条）；`Patch_CompUnlockBondageGear_DoEffect_Lockable` 同步接双生互锁门；
  11. **全量束臂衣（`hands_blocked`）收口 + 禁吸自身**：**束臂衣拦截自操作/押送他人上挤奶机**（`AccessGate` 旧 `MachineMilk` 未拦 + `Building_Milking.cs:69`），同时补齐 `FloatMenuOptionProvider_LivingLatex` / `JobDriver_FieldRepairLivingLatex`、`JobGiver_SemiAssimResupply`（**同步过滤自身产主袋**）、`JobDriver_PartnerEmptyAssist`、`FloatMenuOptionProvider_Holokey`、`FloatMenuOptionProvider_LatexFurniture.cs:139`；`Cumpilation/Leaking/*`（`Recipe_ExtractCum` / `JobDriver_DeflateClean` / `JobDriver_DeflateDirty`）改走 `Vagina` 端口而非粗 `Genitals`。
- [~] **3.3 旧权限层删除与重构清单（5 个必删文件 + ~41 个调用方全量迁移）**
  - **直接删除 5 个旧文件**：`BreastAccess.cs`、`GenitalAccess.cs`、`PartAccessUtility.cs`、`CatheterControlDispatch.cs`、`BondageMilkingToils.cs`（并清理 `RjwBondageHelper` 残留的 `Collect*SealsNeedingUnlock`）。
  - **瘦身重构核心入口**：`AccessGate.cs`（拆分为 `BodyPortResolver` + `AccessPolicy` + `AccessExecutor` 后退场或仅留薄门面）、`FuckMachineOrifice.cs`（删吸泵豁免）、`Building_FluidFeedMachine.cs`（删软管穿透豁免）、`Building_LatexBed.cs`（删自遍历持钥人）、`MilkPermissionExtensions.cs` / `CompMilkCumMilkable.Permissions.cs`。
  - **同步迁移其余调用方（实测全仓共 41 个 `.cs` 引用旧 4 文件 + `BondageMilkingToils`）**：`Cumpilation\Leaking\*`（6 文件）、`Compat\RjwGenesCompat.cs:325-343`、`Compat\DubsBadHygieneCompat.cs`、`Compat\MenstruationCompat.cs`、`Milk\Helpers\MenuHelper.cs`、`ChildcareHelper.cs`、`Milk\HarmonyPatches\Breastfeed.cs`、`LockableApparelPatches.cs`、`NanoBodysuitPatches.cs`、`Patch_NanoSuitExclusiveGear.cs`、全部 10+ 个 `Givers / Jobs`、`RJW\FuckMachine\*`、`UI\FluidAccess*` / `Window_ProducerRestrictions*` / `FloatMenuOptionProvider_*`。

---

## 四、产奶细账、乳腺炎与湿衣（60+ 个文件，紧随 `03` 落地）

- [~] **4.1 `(parentBreastLoadID, 左/右)` 唯一细账、单侧覆盖与治疗精准化**
  - 位置：`CompMilkCumMilkable.cs / .Pool.cs / .Gather.cs`、`BreastPoolExtensions.cs`、`BreastSideSync.cs`（含 `:25-36` `IsSideVisible` 防隐藏死锁）、`RealisticOverflowWetHelper.cs`、`BreastPoolTooltipHelper.cs`、`MilkRiskTipHelper.cs`、`LactationSocialHelper.cs`、`HediffComp_MilkCumLactating.cs`、`Recipe_TreatMastitis.cs:24-33`
  - 内容：按 `03` 清空旧 `_idx` 下标回查，全面切换 `(loadID, L/R)` 唯一细账与单侧 4 项覆盖（大小/奶种/胸型/倍率）；单侧受伤/切除、乳腺炎缓解、`Recipe_TreatMastitis`（按目标 `part` 治疗，不再循环清全身）、溢乳湿衣与贴图汇总全部精准落到对应侧。

---

## 五、KCD 穿孔与整容手术集成（`Integrations/KCD`，全量 17+ 文件）

- [~] **5.1 穿孔手术与饰品迁至真实左右乳头 ＋ `AnatomyNodeDef`**
  - 位置：`Integrations/KCD/Defs/RecipeDefs/Recipes_Piercings.xml`、`Recipes_Removal.xml`、`Recipes_JewelryInstall.xml`、`Recipe_InstallPiercingJewelry.cs`、`Recipe_CosmeticSurgery.cs`、`Recipe_CosmeticRemoval.cs`、`CompJewelryInstall.cs`、`ChainInstallHelper.cs`、`KcdPiercingFluidAccessHelper.cs`、`JewelrySurgeryBillPatch.cs`、`KCD_Extensions.cs`
  - 内容：
    - 乳头穿孔精确迁至真实 `MilkCum_LeftNipple / MilkCum_RightNipple`（改写 `Recipe_CosmeticSurgery.cs:120-150` 的 `MergeNippleSide` 单 Hediff 合并与 `CompJewelryInstall.cs:217` 硬编码 `"Chest"`；更新 `ChainInstallHelper.cs` 与 `KcdPiercingFluidAccessHelper.cs`）；
    - 修复 `Recipe_CosmeticRemoval.cs:62-75` 的 `FindTarget(pawn)` **忽略传入 `BodyPartRecord part`** 导致误拆对侧的 bug；
    - 下身/肛周穿孔绑定对应 `AnatomyNodeDef`（阴蒂/阴蒂包皮/大小阴唇/阴茎/阴囊/括约肌），刺激收益与新鲜穿孔愈合乘对应节点 `sensitivity`；全部 KCD 手术接入 `DefModExtension_SurgeryAccess` XML 手术总闸。

---

## 六、S16 振动器、乳贴、贞操笼与机械设备（80+ 个文件）

- [~] **6.1 S16 穿戴与振动器适配**
  - 位置：`Integrations/S16/Defs/Apparel/`（`Apparel_Vibrators.xml`、`Apparel_NippleStickers.xml`、`Apparel_NipplePiercing.xml`、`Apparel_Panties.xml`）、`VibratorPhysiologyMaintainHelper.cs`
  - 内容：乳贴/乳环挂至真实左右乳头（支持单侧）；振动器按实际 `AnatomyNodeDef`（阴蒂/阴道/前列腺）或真实 `MilkCum_Rectum` 关联，刺激收益乘对应部位 `sensitivity`。
- [~] **6.2 贞操笼、便携泵、塞具与自动机械适配**
  - 位置：`Hediff_ChastityCage.cs`（清除 `:62-82` `SelectedPawns`）、`AnalPlugs.cs`（`:76-80` 挂点与 `:32-46` 如厕端口）、`RjwBondageHelper.cs`、`Building_Milking.cs:69`（补束臂拦截）、`Building_FuckMachine.cs`、`FuckMachineOrifice.cs`、`FuckMachineTankInject.cs`、`Comp_PortableBreastPump.cs`、`Comp_PortableCumPump.cs`、`Comp_PortableVaginaPump.cs`、`Building_LatexDisplayPod.cs`
  - 内容：按激活 `AnatomyNodeDef` 通道与真实储液腔室（`MilkCum_Bladder` / `MilkCum_Rectum` / 子宫节点）校验可装性、锁阻断与灌液目标；自动机灌液与溢出严格走共享 XML `mL` 上限。

---

## 七、体液溢出、颜射/淋浴与视觉层（Cumpilation & 渲染）

- [~] **7.1 溢出、封堵与覆盖层兼容**
  - 位置：`BukkakeUtility.cs`、`Patch_TransferFluids_GangbangBukkake.cs`、`PawnRenderNode_BukkakeOverlay.cs`、`Comp_ApparelSealCum.cs`、`Comp_SealCum.cs`、`HediffComp_LeakCum.cs`、`JobDriver_DeflateClean.cs`、`JobDriver_DeflateDirty.cs`、`DurAftermathVisualsCompat.cs`、`PortablePumpTransparentShaderPatch.cs`
  - 内容：溢出与防漏封堵按真实腔室（`MilkCum_Rectum` / `MilkCum_Bladder` / 子宫节点）与统一端口（`Vagina` / `Anus` / `Urethra`）判定；核验体表覆盖层与 `Chest`、透明泵渲染无报错、无错位。

---

## 八、受孕、生育、结扎与生殖状态同步（18+ 个文件）

- [~] **8.1 孕期子宫容积曲线、结扎/注射手术与器官缺损联动**
  - 位置：`GenitalStateSync.cs`、`Hediff_MilkCumGenitalStates.cs`、`Recipe_Vasectomy.cs`、`Recipe_DonorInsemination.cs`、`Recipe_SemenInjection.cs`、`RjwInseminationHelper.cs`、`RJWSexAndFertility.cs`、`Patch_Hediff_BasePregnancy.cs`、`RJWGeneInheritancePatches.cs`、`RjwGenesCompat.cs`
  - 内容：受精与孕期子宫容积曲线（非孕 `35–90 mL` → 孕期至 `5000 mL`）绑定至 `子宫` `AnatomyNodeDef`；`Recipe_Vasectomy` 结扎/复通迁至 `输精管` `AnatomyNodeDef`；双侧卵巢/输卵管或睾丸/输精管缺损联动生育力与产精状态；全部手术接入 `DefModExtension_SurgeryAccess`。

---

## 九、UI 弹窗、右键菜单、提示与单元测试

- [~] **9.1 UI 与右键菜单适配**
  - 位置：`FluidAccessSnapshot.cs`、`Window_ProducerRestrictions.cs / .Cards.cs / .Table.cs`、`FloatMenuOptionProvider_SterileBag.cs`、`FloatMenuOptionProvider_LockableApparel.cs`、`FloatMenuOptionProvider_LatexFurniture.cs`
  - 内容：限制弹窗卡片、右键挂袋/锁菜单与健康页提示统一读取激活部位、`AnatomyNodeDef` 与 `mL` 腔室水位，精细子器官与多部位同化进度默认折叠汇总展示。
- [~] **9.2 单元测试补齐与回归**
  - 位置：`Source/MilkCum.Tests/BreastDrainMathTests.cs`、`Source/MilkCum.Tests/QualityPoolDrainMathTests.cs`（及新增 `AccessPolicyTests` / `BodyPortResolverTests` / `AnatomyNodeTests`）
  - 内容：覆盖 `AccessPolicy` 纯函数全矩阵（轻路径分流/偷喝口球/双向校验/聚合部分放行/干跑验钥/机械锁 vs 脑波锁/访客保护/双生互锁/束臂拦挤奶机操作）、单侧产奶与 4 项覆盖、双性单尿道通量路由与唯一 `MilkCum_Bladder`、三腔室共享 `mL` 上限与催化剂触发。
