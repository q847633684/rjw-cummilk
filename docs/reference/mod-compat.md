# 兼容

本模 packageId：`TianTian.BodyFluids`（品牌：乳井 / BodyFluid）。已内置泌乳主干 + Cumpilation；旧 Equal Milking / Cumpilation packageId 仅作探测软保。

## 目录边界（落位规矩）

| 位置 | 放什么 |
|------|--------|
| `Mods/<Name>/` | 外部模组 & 官方 DLC 的纯 XML/Patch/贴图（Biotech、Ideology、Royalty、Anomaly、DBH、VRE、Outposts、Achievements、Not-Semen-Processor…）。`LoadFolders.xml` 用 `IfModActive` 指向 |
| `Integrations/<Name>/` | 本模自带大型可插拔模块的 **XML/贴图**（RJW、GirlCum、RjwExBondage、ACI、ACI_SexperienceIdeo、**KCD**、PipeSystem）。**程序集不在此目录编**（除 PipeSystem DLL 经 Versions 加载） |
| `Source/BodyFluid/` | 主程序集源码：`Core` / `Milk` / `Cumpilation` / `Compat` / `UI` / **`RJW`** / **`ACI`** / **`KCD`（`namespace KCDsPiercings`）均编进 `Versions/1.7/Assemblies/BodyFluid.dll` |
| `Source/BodyFluid/Compat/<Name>Compat.cs` | 静态软桥（反射 / 可选 Harmony，**不**引用对方 DLL、**不**参与 Scribe） |
| `Source/PipeSystem` + `Versions/1.7/Integrations/PipeSystem` | 独立 `BodyFluid_PipeSystem.dll`（需 VEF）；不编进主 DLL |
| `Source/OnaholeIntegration` + `Versions/1.7/Integrations/Onahole` | 独立 `BodyFluid_Onahole.dll`（需 Onahole）。人奶和精液不再接入床管道 |
| `Source/BodyFluid.sln` | 统一解决方案（**4 个工程**：`BodyFluid`、`PipeSystem`、`OnaholeIntegration`、`BodyFluid.Tests`），配置 `1.7` / `net10.0` |

**禁止**顶层 `Source/RJW`、`Source/ACI` 假装独立工程。例外：`Source/BodyFluid/RJW/RjwEx` 保留 **`namespace rjwex`**（Def 类型名与上游 rjw-ex 互斥）；`Cumpilation.*` 命名空间保留（Def 类名依赖）。

Harmony：主入口 `PatchBootstrap.ApplyAll`（固定顺序）；废除全程序集盲扫与 RJW/VME 第二 Harmony id。PipeSystem 独立 DLL 自挂。

新兼容三件套：① 软桥只写 `Compat/<Mod>Compat.cs`（除非必须引用 DLL）；② 有 Def/Patch 放 `Mods/<Mod>/` 并配 LoadFolders；③ `About` `<loadAfter>` 补 packageId。

## 桥接（已实现）

| 机制 | 作用 |
|------|------|
| `PackageIdAliasPatch` | **只**伪装 `ModsConfig.IsActive(string)`（`__0`）；`AssemblyResolve`：`Cumpilation` / `EqualMilking` → BodyFluid.dll。**不**伪装 `ModLister.GetActiveModWithIdentifier`——硬依赖或用 ModLister 检测的扩展请启对应 CompatStubs 空壳 |
| `HarmonyPatchSelfCheck.RunAll` | 启动末尾：核心补丁未命中 `Log.Warning`；月经 1.7 / Fluids / RJW sex / 可选联动签名 `WarningOnce` |
| `CompatStubs/BodyFluid.Stub.Cumpilation` | 空壳占用 `vegapnk.cumpilation`（`loadBefore TianTian.BodyFluids`），过 About 硬依赖 / ModLister；`RulePackDef` 占位（勿用裸 `Def`） |
| `CompatStubs/BodyFluid.Stub.EqualMilking` | 空壳占用 `akaster.equalmilking`（`loadAfter TianTian.BodyFluids`），过 About 硬依赖 / ModLister；`RulePackDef` 占位 |
| 运行时 DLL 检测 | 若真·Cumpilation（packageId `vegapnk.cumpilation`）带 Assemblies，打 Error；**不能** About 互斥该 id（与空壳同 id） |
| RJW Onahole Extension | `rim.job.world.onahole.ext` | **软联动，不互斥** | 挤奶模块改走乳井 `DrainForConsume` 单池；床未复制 |
## 模组关系

| 模组 | packageId | 关系 | 说明 |
|------|-----------|------|------|
| 独立 Cumpilation（带 DLL） | `vegapnk.cumpilation` | **勿同装** | 用 stub 空壳即可；真 DLL 会双重加载 |
| RJW Milk Humanoid 等 | 见 About | **互斥** | 已声明 |
| RJW Extension | `rimworld.ekss.rjwex` | **互斥** | 拘束/开锁/肛塞 + 假阳具工位已内置 `Integrations/RjwExBondage`（同 defName）；阴道防漏塞仍 `Cumpilation_Apparel_Plug` |
| RJW KCD Piercings | `kcd.piercings` | **互斥** | 穿孔饰品手术线已收编：`Integrations/KCD`（`KCD_*` defName 保留）+ `Source/BodyFluid/KCD`（`KCDsPiercings` C#）。Harmony 经 `PatchBootstrap` 有界注册，勿同开独立 mod |
| RimJobWorld | `rim.job.world` | **依赖** | 基线 **Ed86 `master`**（非 `rjw7`）。拘束类型在 `rjw` 命名空间（`bondage_gear_def` / `CompHoloCryptoStamped` 等），DefInjected 目录用 `rjw.bondage_gear_def`。乳房/分娩挂接；`Source/RJW/*.cs` **编进 BodyFluid.dll**（勿再单独编 RJW.csproj，防双挂）；`BodyFluid.RJW.ApplyPatches` 注册全部 RJW Harmony；**容量平时实时读 `hediff.Severity`（仅本模 `ForceSize` 撑大期间读 `baseSize/BodySize` 防正反馈，不覆写第三方 `ForceSize`/直接改 `Severity`）+ 虚拟泌乳加成**；涨奶可用可逆 `ForceSize` 同步视觉（不改永久 baseSize）。编译引用本机 `Mods/rjw/1.6/Assemblies/RJW.dll`（游戏仍可跑 1.7） |
| RJW Genes | `Vegapnk.rjw.genes` | **可并存** | `About` 已声明 `loadBefore Vegapnk.rjw.genes`。需启用 `BodyFluid.Stub.Cumpilation` 才会加载其 `Mods/Cumpilation`（膨胀爱好/免疫、活体精液桶、吃精液回 Fertilin）。`RjwGenesCompat` 软桥：① `JobGiver_GetLifeForce.GetStoredCum` 以 `Priority.Last` Postfix 校验 `CanConsumeMilkProduct` 防产主限制死循环；② 自动椅/假阳具工位灌注（`FuckMachineTankInject`）同步 `rjw_genes_inflatable` / `rjw_genes_elasticity` 抵消 Hediff。胸围未由本模 `ForceSize` 时实时读 `Severity`（兼容 `rjw_genes_no_breasts`，不回弹、不覆写外部覆写）；已移除 `rjw_genes_big_breasts` / `extra_breasts` / 不存在的 `hyper_breasts` 重复基因倍率。**1.7 注意**：需确认上游是否已更新 1.7 程序集（其 1.6 DLL 直接引用已迁移命名空间的 `Hediff_Pregnant.Tick`） |
| Sized Apparel for RJW（SAR / SA0） | `OTYOTY.SizedApparel` | **贴图设计目标**（About 强烈建议，非硬依赖） | 维护 BM/PM/VM（**无组合泵**）。BM 胸围锚 `Breasts_*`。PM/VM 无后缀 worn 对齐身体裆 UV；ApparelBodyParts 对齐 SAR 生殖器贴图像素空间（运行时骨骼偏移）。无 SAR 时三泵穿戴都按 SAR 器官比例落到官方原版躯干。`ShowPrivateCrotch`；勿 `IgnorBreastSize`。SABPE 7–10 不强制。`About` `loadAfter` |
| Latex | `Nekonomicon.Latex` | **可并存，非依赖** | 纳米衣形态穿戴图已拷到 `Textures/Things/Pawn/Humanlike/Apparel/BodyFluid_NanoSuit` 等自有路径，不要改回原模组的 `LatexBodySuit` 路径。About 只写 1.6。运行时不借它的图 |
| Gonadz Reloaded | `RJW.GonadzReloaded` | **软桥共存**（`b36bbec4` 已解除互斥） | `About.xml` 已移入 `<loadAfter>`；`Source/BodyFluid/Compat/GonadzCompat.cs` 通过反射对接 `Gonadz.GonadzApi`（睾丸/卵巢完好与损毁、阉割、器官生育力、多子宫倍率与雌激素流速），并打通 `rjw.parasite`（`loadBefore rjw.parasite`） |
| RJW Balls and Ovaries | `teheeitsme525.rjwgenderorgansmod` | **互斥** | About `incompatibleWith`。与本模真实腔室 / `AnatomyNodeDef` 勿同开 |
| Industrial Milk 等 | 认 `akaster.equalmilking` | **可试** | 开 EqualMilking stub；与 Human Cattle 互斥时勿开该 stub |
| Girl Cum Plus | `ROBTRG.RJWGirlCumPlus` | **硬互斥** | About `incompatibleWith`；本模自有 `BodyFluid_GirlCum` 始终随 RJW 加载。勿同开 |
| Human Cattle | `Doop.HumanCattle` | **另一产品** | **不冒充**；产奶经济/调教 API 本模没有 |
| Milk Variations | 认 Human Cattle | **不做桥** | 跟 Human Cattle 生态 |
| Dubs Bad Hygiene / Lite | `Dubwise.DubsBadHygiene` / `.Lite` | **可选软联动** | 见下节；探测用 `ModsConfig.IsActive`，勿用已安装未启用的 `GetModWithIdentifier` |

## Dubs Bad Hygiene（可选）

| 机制 | 行为 |
|------|------|
| 乳腺炎卫生 | 勾选时读 Hygiene Need（`1−%`）；Need 缺失或未勾选 → **房间清洁度**（不再填 0.5） |
| 四层炎症 I | 同一 `GetHygieneRiskFactorForMastitis` 连续值 |
| Cumpilation 放气 | `Mods/DBH` 给 `DubsDirtyTerletBase` / `DubsDirtyShowerBase` 加 `Comp_DeflateClean` |
| 隔间门挡视线 | `ToiletStallDoor` + `DefModExtension_BlocksLineOfSight`；泄精隐私 `LeakCum_PrivacyUtil.CumpilationLineOfSight`（上游 1.2.7） |
| 口渴与膀胱 | `enableDbhThirstBladder`：产奶耗水 `min(0.06, units×0.18)`（约 1 瓶扣 18%）、回缩吸收对称返还、缺水（&lt;20%）流速 ×0.75、饮奶/乳制品补水；如厕（Bladder 突升）顺带排出部分 Cumflation/Stuffing |
| 温泉深度联动 | `enableDbhHotSpringDeep`：泡温泉时加速减炎、暂缓 `ThoughtWorker_LockedEngorgedRestless` 焦躁；极度胀奶无防护时低概率漏奶污物 |
| 卫生双向反馈 | `enableDbhHygieneFeedback`：踩到 `BodyFluid_HumanMilkFilth` / 漏液微幅降 Hygiene；淋浴/泡澡（Hygiene 一次 ≥+0.18）与用水槽洗净时与 DUR 表层、脚边渍同卸可见溅层；勾选时再轻微减炎 |
| 污水管网排污 | `enableDbhSewagePush`：`JobDriver_DeflateClean` 与 `JobDriver_CleanSelfWithSink` 反射调用 DBH `CompPipe.pipeNet.PushSewage` 推送废液 |

设置页显示「当前数据源」；`About` `loadAfter` DBH。实现：`DubsBadHygieneCompat`（`IsDubsBadHygieneModPresent` 结果缓存，避免设置页每帧扫 ModLister）。

第三方作者：请同时认 `TianTian.BodyFluids`。

## 可选联动（2026-12 批）

| 模组 | 形态 | 说明 |
|------|------|------|
| VE Cooking Expanded | `Mods/VCE`（`IfModActive=vanillaexpanded.vcooke`） | 人奶奶酪 `VCE_HumanMilkCheese` + 奶酪机 Patch；人奶酸奶/干酪灶台配方在根 `Defs/RecipeDefs/`（不依赖 VCE） |
| VTE / 商队 | `tradeTags` Patch | `BodyFluid_DairyProduct` / `BodyFluid_LactationDrug` |
| Achievements Expanded | `Mods/Achievements` | 人奶食用、酸奶制作、泌乳 hediff |
| Vanilla Outposts | `Mods/Outposts` | `BodyFluid_Outpost_Milking`（ChooseResult）；人奶技能系数 Animals 0.3 + Medicine 0.1（相对原版牛奶 Animals 4，对齐 0.85 营养重标） |
| VRE Phytokin/Fungoid | `Mods/VRE` | `BodyFluid_PhytokinSapMilk` / `BodyFluid_FungoidSporeMilk` |
| Ideology | `Mods/Ideology` + `IdeoCompat` | 神圣/牧场/禁忌挤奶伦理 |
| Rimworld Animations | `c0ffee.rimworld.animations` + `Integrations/RimworldAnimations` | 关键帧抽插节拍让身上已有奶、精液挂液闪动略甩；做爱/onahole 姿势下胸前湿渍/挂液/便携泵罩杯侧瓶跟 `Body` 矩阵对齐、躯干 `visible` 关键帧藏起时不画；`RimworldAnimationsCompat` + `PawnRenderPoseVisualHelper`；未装则无补丁 |
| Hawkeye32 RJW Animations | `Mods/HawksAnims`（`IfModActive=Hawkeye32.Hawks.Anims` + Rimworld Animations） | 假阳具工位动画透视软钩：跟 `RenderNodeTag_XrayOy` 关键帧（offset/scale/visible），隐藏乳井 `BodyFluid_RenderNodeTag_FMXray`；不复制 Hawk 贴图；未装 Hawk 时仍用 `Integrations/RimworldAnimations` 自有透视 |
| [DUR] Aftermath Visuals | 内置 `Cumpilation.Bukkake.Visuals` + `DurAftermathVisualsCompat` | 覆精 T3 叠层已内置（贴图 `Textures/PW/Bukkake`）；与 `dur.cumpilation.visuals` 互斥。T3 最上层随 `HediffComp_BukkakeSurfaceWet` 风干；洗澡/清洗身体清风干表层（成人） |
| Privacy Please | `PrivacyPleaseCompat` | 挤奶中 `PrivacyCheckForPawn` |
| RJW Menstruation | `MenstruationCompat` | 本机基线 **lutepickle `dev`（含 1.7）**。周期流速：卵泡、排卵、黄体和怀孕略降，出血和恢复期回到基准。挤奶乳头进度；清洗阴道封堵（浮菜单+FailOn）。可配：`enableMenstruationWashCumflationDrain`（清洗→消退 Cumflation）、`enableDeflateDrainMenstrualCums`（放气/漏精→轻度排 cums）。`About` `loadAfter` 含 `rjw.menstruation`。多胎 PostBirth 幂等。边界见下「月经两套精液」 |
| Menstruation Fluids | 同上 + 旧 defName | 本机基线 **ElToro `master`（含 1.7）**（其 `dev` 仅 1.6）。`MilkFullness` → 双池满度。方案 B：`Cumpilation_CumBucket` 等旧名；椅凳占位 `designationHotKey`/`Styleable` 供其 Remove。本模 `loadBefore` 含 `eltoro.rjw.menstruation.fluids`，让 Fluids 在本模 Def 之后打补丁。不要改回 `loadAfter`：Cumpilation 空壳排在本模之后，Fluids 又排在 `vegapnk.cumpilation` 之后，再让本模排到 Fluids 之后会循环加载 |
| Gonadz Reloaded | `GonadzCompat` | 已解除互斥（`<loadAfter>`），反射软桥接 `Gonadz.GonadzApi` 与雌激素流速 |
| Nice Health Tab | `NiceHealthTabCompat` / `NiceHealthTabDollOverlay` / `NiceHealthTabQuickMenu` | 健康页娃娃叠层与快捷菜单（`e3e69b39`、`330143a8`） |
| RJW Climax / Stretching | `RjwClimaxCompat` / `RjwStretchingCompat` | 高潮与扩张软桥 |
| RimJobWorld - Parasite | `About.xml` `<loadBefore>rjw.parasite</loadBefore>` | 本模先加载供其继承 `Cumpilation_BaseStuffed` / `Cumpilation_Hediff_Cum_Base` |
| Sexperience | `SexperienceCompat` | 挤奶/哺乳 Sex XP |
| Quirks | `QuirksCompat` | 现行 `ThingComp_QuirkTracker.HasQuirk(QuirkDef)`；Ensure 时缓存恋乳/体液相关 QuirkDef 表（Preferred + Breast/Milk/Lactat 子串），HasLactationQuirk 只扫该表并复用 invoke 参数数组；`HasNamedQuirk` 供 Messy/Breeder 等 |
| ACI 泌乳轻桥 | `AciLactationCompat` | **零耦合**：只读 Strong Blood / Inbred 基因与 `ACI_Kin_Seeking_Favored` 理念；流速·炎 MTB·精液轻修正；与 Biotech/本模泌乳基因**同乘区互斥**；强血亲喂记忆；不改 ACI 继承核心 |
| VIE Memes | ACI `RoyalSuccessionPatches` | 工坊 `VanillaExpanded.VMemesE`（DLL `VanillaMemesExpanded`）。1.7 确认 `Pawn CheckFirstBorn(Pawn)`；Initialize 校验 ReturnType≠Pawn 则跳过。血脉爵位继承 Prefix（需理念 `VME_TitleInheritance_Inherited` + 设置开启） |
| VME | `VmeCompat` | 奶箱候选人 / LayMilk 软挂 |
| Adaptive Storage 等 | SpecialThingFilter | 人奶产物过滤 |
| DBH Hot Springs | 房间建筑名 | 温泉房卫生风险×0.5 |
| RJW Onahole Extension | `OnaholeCompat` + `Integrations/Onahole`（`BodyFluid_Onahole.dll`） | 上机暂停便携泵；阴道防漏塞仅藏贴图不落地。人奶和精液不进奶管，也不再接入 Onahole 床管道。未装 Onahole 无补丁 |

设置「联动」页可关各桥；未装模组时 no-op。

## 月经两套精液（设计边界）

| 系统 | 存什么 | 本模关系 |
|------|--------|----------|
| 月经 `cums`（宫腔精液列表） | Menstruation 内部 | 清洗可清；**封堵时拦清洗**。吸阴泵 / 假阳具工位**不**读写。放气时可配轻度 `CumOut` |
| Cumflation / Stuffing（肚胀 hediff） | Cumpilation 系 | 泄精、精液罐、DBH 如厕等。清洗时可配按 portion 消退 Severity（**非**精确体积换算） |
| 吸阴泵 `BodyFluid_*VaginaPump` | `GirlCum` + Cumflation → 妹汁/精液瓶 | 不抽月经 `cums`（清洗阴道另路） |
| `rjwLactationFertilityFactor` | 本模泌乳侧 | 对月经模组受精判定穿透弱；不另写桥 |

## 管道存档键

`CompMultiResourceStorage` 只读写 `storedResource_{pipeNet.defName}`；不做旧键 / 本地化 `Resource.name` 回填。

## 管网出液质量

`PipeConvertMilkQualityStamp`：在 `CompConvertResourceToThing`（及同名启发）转换期间，`ThingMaker.MakeThing` 对人奶/动物奶若无质量则盖 **0.65**（`enableMilkQuality` 开时）。管网只走动物奶，无质量轴，不保留入液盖章。

## 管道注意（玩家易混）

| 方案 | packageId / 路径 | 建议 |
|------|------------------|------|
| 本模 PipeSystem | `Integrations/PipeSystem` + VEF | 只输送动物挤奶站的动物奶；设置「启用内置奶管系统」可藏建造栏并停用动物站入管（`enableBuiltInPipeSystem`） |
| Industrial Milk Management | `ROBTRG.RJWIndustrialMilkManagement` | **勿与本模管道双开**；二选一。它认 EqualMilking stub / Human Cattle |
| Human Cattle + Milk Variations | 另一产奶生态 | 玩本模时建议关闭，避免双产奶/双戒律 |
| S16 Extensions（`Euclidean.s16.core`） | **硬互斥**（`About incompatibleWith`） | `Integrations/S16` 收编内裤与缺口 `S16_*`（裙/振动器/精液料理/乳头贴与独有穿刺/拘束/碳纤甲）；**贴图沿用 S16 原有 `Things/Apparel/…` 穿戴对齐**。五件 `BodyFluid_NippleJewelry` 仍用乳井自有 pawn 贴图。`CompHediffApparel` + 振动器 Hediff 子系统在主 DLL。勿与完整 S16 同开。 |
| KCD 乳头穿孔 vs 乳井胸口饰品 | 内置 KCD | **可并存** | KCD 为手术 `Hediff_Piercing`（饰品装在 hediff 上）；乳井为 `Comp_ApparelNippleRing` 等 **胸口装备层**。穿孔/装饰品仅成人（`pawn.IsAdult()`）。**现实穿孔**：打孔 **只耗药品** → 空孔（`HediffComp_PiercingChannel` 慢闭合）；装饰品 **`KCD_Install_Jewelry_On_Piercing`** / gizmo（手术单 `Bill_InstallPiercingJewelry` 记穿孔 `loadID`，同部位多孔时健康页先选孔，物品菜单直接列出各孔）；戴满约 5 日取下 → 孔永久；撑开塞/刺激棒 → 撑大不合拢；**身体链** `KCD_Attach_Chain_*`（双乳/单侧/双乳+VCH），不打孔材料。**效果**：疼痛在 **各部位 hediff**（愈后无坠/负重几乎不疼）；刺激/性满足仅在 **戴饰品且已愈**；链的疼/刺激/性/工作/移动按 **穿过孔数 0.75 递减** 落在每个孔对应 hediff，链另有全局工作/移动惩罚（有上限）。**阴蒂包皮戴链**：走路或打架时该处 Hediff 更疼，性满足高于只穿乳头的链；空孔不扯。打坏的孔不能穿链。易伤仅铃/负重/牵引环/撑开塞。心情三档与受虐/色情/苦行/无性 **不动**。 |

## 对外接口（第三方边界）

### 探测软保

| 调用方期望 | 现状 |
|------------|------|
| `IsActive("vegapnk.cumpilation")` / `IsActive("akaster.equalmilking")` | `PackageIdAliasPatch` 在本模已加载时返回 true |
| About / `ModLister.GetActiveModWithIdentifier` 硬依赖旧 id | 另开对应 CompatStubs 空壳；**不**伪装 ModLister |
| 程序集名 `Cumpilation` / `EqualMilking` | `AssemblyResolve` → `BodyFluid.dll` |

### 方案 B 内容软保（月经 Fluids 等）

| 稳定 defName / API | 说明 |
|--------------------|------|
| `Cumpilation_CumBucket` / `Cumpilation_Advanced_Cum_Bucket` | 精液桶；**不改名** |
| `stool_with_cumbucket` / `chair_with_cumbucket` / `autochair_with_cumtank` | 假阳具工位椅/罐；**不改名** |
| 其它已有 `Cumpilation_*` Def | 合并线旧名；**不改名** |
| `Cumpilation.*` C#（如 `CumflationUtility`） | 同名命名空间编进 BodyFluid.dll |

### 硬切（须改挂本模）

| 旧 | 新 |
|----|----|
| defName / 抽象名 `EM_*` | `BodyFluid_*` |
| Keyed / Scribe `EM.*` | `BodyFluid.*` |
| Equal\* 类型（Settings / Lactating / Milkable / WorkGiver…） | `BodyFluid*` / `BodyFluidSettings` / `HediffComp_BodyFluidLactating` 等 |
| Human Cattle API | **没有，也不冒充** |

`Cumpilation.Settings` 转到 `BodyFluidSettings`。第三方作者：探测请认 `TianTian.BodyFluids`；打补丁请用 `BodyFluid_*` Def 与新类型名。

Gonadz 用 `IsActive("vegapnk.cumpilation")` 再反射 `CumflationUtility`。它的 Postfix 只声明 `(Pawn, ref float)`，原方法还有 `SexFluidDef`，签名偏松，一般仍能挂上。

## X-Ray & 纸娃娃扩展协议（`XRayOverlayDef`）

本模参考 RJW Menstruation 的「分层 XML + 透明 PNG」可扩展设计，提供 **`BodyFluid.Milk.Defs.XRayOverlayDef`**（基类见 `Defs/XRayOverlayDefs/XRayOverlays_Core.xml`），第三方种族、胎儿、避孕环、器官或寄生虫模组**无需编写任何 C#**，只需新增 XML 与透明 PNG 即可挂接到 X-Ray 2.0/经典视图与 Nice Health Tab 纸娃娃：

| 字段 | 说明 |
|------|------|
| `slot` | 目标槽位：`PelvisBase` / `WombFetus` / `WombOvum` / `WombDevice` / `WombParasite` / `BladderDevice` / `RectumDevice` / `MammaryDetail` / `DollOuter` / `DollOrgan` |
| `sexFilter` | `Any` / `FemaleOnly` / `MaleOnly` |
| `raceDefNames` / `xenotypeDefNames` | 按种族 `ThingDef` 或 Biotech 异种过滤（留空=不限） |
| `requiredHediffDefNames` / `requiredGeneDefNames` | 命中列表任意一项即可（留空=不限） |
| `onlyEggPregnancy` / `excludeEggPregnancy` | 区分卵生/虫卵妊娠与胎生妊娠 |
| `minProgress` / `maxProgress` | 进度区间（妊娠传孕期 `0..1`，否则取匹配 Hediff `Severity`；默认 `-1..2` 不限） |
| `texPath` / `assetRelPath` | `texPath` 走 `Textures/`（`ContentFinder`）；`assetRelPath` 直读定义模组 `Assets/` 无损 RGBA32 PNG |
| `uvX, uvY, uvW, uvH` | 归一化中心坐标与宽高；可选 `rotationDeg`、`tint`、`layerOrder`、`priority` |
| `scaleWithProgress` / `minScale` / `maxScale` | 是否随进度动态缩放（如胎儿随孕周长大） |
| `repeatForMultiCount` / `multiSpreadX, multiSpreadY` | 多胎/多卵/多寄生虫对称排布 |
| `pulseSpeed` / `pulseAmplitude` | 透明度呼吸脉冲动画 |
| `replaceSlotDefault` | 设为 `true` 时替代该槽位内置默认图（如自定义种族胎儿替换人类孕期切面，保留 X-Ray 2.0 渲染） |
| `sidebarBadge` / `sidebarBadgeColor` | 在 X-Ray 侧边栏追加自定义胶囊标签 |

```xml
<Defs>
    <BodyFluid.Milk.Defs.XRayOverlayDef ParentName="BodyFluid_XRayOverlayBase">
        <defName>MyRace_CustomFetus</defName>
        <slot>WombFetus</slot>
        <sexFilter>FemaleOnly</sexFilter>
        <raceDefNames><li>MyRace_ThingDef</li></raceDefNames>
        <excludeEggPregnancy>true</excludeEggPregnancy>
        <minProgress>0.01</minProgress>
        <maxProgress>1.0</maxProgress>
        <assetRelPath>MyRace/Fetus.png</assetRelPath>
        <uvX>0.515</uvX><uvY>0.450</uvY><uvW>0.18</uvW><uvH>0.18</uvH>
        <scaleWithProgress>true</scaleWithProgress>
        <minScale>0.35</minScale><maxScale>1.05</maxScale>
        <repeatForMultiCount>true</repeatForMultiCount>
        <replaceSlotDefault>true</replaceSlotDefault>
        <sidebarBadge>MyRace Fetus</sidebarBadge>
    </BodyFluid.Milk.Defs.XRayOverlayDef>
</Defs>
```

### NHT + `NHT - RJW Genitalia` + `RJW Menstruation` 配合定案

- **保留对方 309 张纸娃娃手绘 PNG**：乳井零 C# 纸娃娃简笔画，也不在 NHT 内脏视图画奶量/腔室液位条（仅叠加溢乳垫/便携泵/湿痕真 PNG 与缺失/乳腺炎/锁闭坏状态微标）。
- **接管右侧面板槽位**：屏蔽 `NHTRJWGenitalia.PanelRenderer`（`DrawMainDollPrefix` / `DrawOverlayPostfix`）、`AnusWindow.Prepare` 及 `NHTRJW_Anus_*`/`NHTRJW_OuterAnus_*` 游离贴图；改放乳井 **正向双乳** + **骨盆三腔室（含顶部 Menstruation 经期进度条）** 两个直开全窗按钮（左键直开全窗、右键快捷操控），移除左上冗余「操控▾」按钮。
- **X-Ray 全窗深度联动**：左右双乳/骨盆主图/侧栏/底栏均支持右键直达权限与设备菜单；深度读取 `RJW Menstruation` 周期条、排卵、受精信息、活精、供体列表、妊娠物种/父母及 `清洗` / `月经窗` 入口；人类孕期直接回归 `W1–W3 / M1–M10` 真医学切面 PNG。
- **独立 X-Ray 2.0 软桥**：通过 `Compat/AnatomyXRayCompat.cs` 无硬引用反射对接 `TianTian.AnatomyXRay`（`AnatomyXRay.API.AnatomyXRayBridge`）；未安装时静默降级为 no-op。
