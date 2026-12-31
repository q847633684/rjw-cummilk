# 要点

公式在 [lactation-math.md](lactation-math.md)。这里只记代码里看不出来、或改错会反复踩的决定。

## 池

- `Comp_BodyFluidMilkable` 组件注入与分轨：`Comp_BodyFluidMilkableInjector`（StaticConstructorOnStartup + PostLoadLong 幂等）向所有种族 `ThingDef.comps` 注入 `CompProperties_Milkable`（非人形默认 `milkFemaleOnly = true`）；`compClass` 统一由 `CompProperties_Milkable_Patch` 构造后置替换。**普通动物分轨**（`UseVanillaAnimalTrack`）：非人形、非 Anomaly 实体且当前未挂 `Lactating` 时直接走原版 `CompMilkable` 周期/年龄段/`milkFemaleOnly`/`Gathered`（不再强覆盖 `milkIntervalDays = 1`），双轨共同拦 `Dead` 与 `IsShambler`；人形、实体或已挂 `Lactating` 的动物走双池。**不再**运行期 `pawn.AllComps.Add`。
- 没有乳房 hediff 就不建池。`GetBreastPoolEntries` 不返回 null，空列表即可。不要再做「默认左右各 0.5」。
- **无菌袋账**：满袋 `1.0 = 1000 mL`，泵/对连 `1` 瓶份额 `= 0.2 = 200 mL`。手灌、导管、泵对连入腔都走这套。腔室吸收与同化按 `吸收毫升 / 200 × 该瓶营养`，保证 1 池单位最终仍回到 1 瓶营养与 1 同化 HP。瓶装物品饮用仍按人奶 `500` / 精液 `10` / 潮吹 `5` / 乳胶 `250 mL`。同床对连喂奶仍按瓶营养，不跟袋毫升混算。
- **胸型特性**（`RJW/RJWBreastTypeProfile`）：严格继承 RJW 原生产奶资格 `CanRjwBreastLactate`（`Breasts`/`Udders` + `CanLactate` + `fluidMultiplier > 0` + `Fluid != null`）+ `addedPartProps`（`solid && !betterThanNatural` 直接排除，不再用 `HydraulicBreasts`/`MechBreasts` 名字黑名单）+ `partTags`（`Resizable`/`STDImmune` 动态映射）+ 可选 `BodyFluidBreastTraitExtension` 按字段可空覆盖。`FeaturelessChest`/`PegBreasts` 排除。`ResinBreasts` 撑大上限 1.35、堵塞倍率 0.75；自然胸 1.2、Slime 1.5。全身聚合（容量加权）：`AllowEngorgedHediff`、回吸收覆盖、奶质 floor/cap、`GatherSpeedMult`（在 AnimalGatherYield 封顶之后乘）、`LustCatalystMult`、`MastitisRiskMult`（`STDImmune` 0.70）。Bionic/Archotech 硬顶停流不产污物；Archotech 回吸收 100%；Demon 胀满催情×1.6。永久泌乳保持不断奶且 Severity 不低于 `0.5`。同化与体液入腔遵循真实毫升（奶 `500` / 精 `10` / 潮吹 `5` / 乳胶 `250 mL`）与 `1 真实营养 = 1 同化 HP`；互绑时只吸收伴侣液体，绝不吸收自身液体。悬停仅非默认胸型显示 `BodyFluid.BreastTraitSummary`。
- 每个 RJW 乳房 hediff 是一对：`key_L` / `key_R`，同一个 `PairIndex`。进水、撑大、取奶都按对。多对时按对总满度优先扣。
- **真左右（虚拟池 + 健康页）**：池侧独立；人形泌乳时挂非 SexPart 的 `BodyFluid_BreastSideLeft/Right`（多对带序号，`TryMergeWith` 返回 false，避免同部位同 Def 合并），断奶清除。侧状态跟随对应 RJW 乳房的 `Visible`。非 Active 的泌乳人形也会同步侧状态。悬停分工：左/右乳只显本侧；RJW「一对乳房」显对总览+左右行；「泌乳中」仍是全身。`enableBreastAsymmetry`（写实开）在开启 RJW 尺寸时按 hediff `loadID` 种子拆左右 cap（总容量守恒）；关尺寸时保持每对 0.5+0.5。`loadID < 0` 时用 `BreastAsymmetryMath.StableSeed`。乳腺炎仍挂部位，但 `mastitisInflamedSides` 只罚命中侧；取奶排序和病侧奶质也按该集合。另一部位再挂炎时保留已有侧绑定。风险提示/奶量列按 `PairIndex` 标炎侧。健康页四层开关下挂参数滑条；满池信/挤奶工时等在耐受·溢出区。保留原 `Chest` 不拆不改，仅在其下直挂左右乳与左右乳头 4 个通用真实叶节点（不替换 RJW SexPart），并以 `(parentBreastLoadID, Side)` 作为唯一细账口径。
- 无胸却有 Lactating：`Active`/`ActiveAndFull` 要求乳池条目且容量&gt;ε，不会派挤奶工；`DrainForConsume` 空条目直接 0。
- 流速尺寸模式 `breastFlowSizeMode`：默认 SoftSqrt（Def×partFluid×√）；可选 FullFluidMultiplier（只用 Comp.FM、不乘 √）。RJW 的 `FluidMultiplier` **已含** Severity，SoftSqrt 勿再吃完整 FM。FM 钳制 **0～3**（允许 0：Hydraulic 等无流体）；`partFluidMultiplier&lt;0`（未初始化）SoftSqrt 当 1。
- 关 `rjwBreastSizeEnabled`：仍建池（有 hediff 时每对 0.5+0.5、流速×1，不拆不对称）；`MilkAmount` 同口径每对 ×1，不吃 FM，并跳过排除胸型。
- **容量读 RJW 原生单侧体积 mL**：静息 `baseSize/BodySize` 经 `PartSizeCalculator.Internal.TryGetBreastSize` 算单侧体积（mL，不微调平胸曲线，仅防负数）× `rjwBreastStorageRatio`（默认 `0.55`），再软收敛至上限 `5000 mL`；无旧虚拟 `+0.15`。勿读 ForceSize 后的 Severity。
- **视觉涨乳与孔道同步** `enableRjwBreastVisualSync`：乳房通过 `PartSizeCalculator.Inversion.TryInvertBreastVolume`（`restingVolMl + avgSideMilkMl`）可逆 `ForceSize` 撑大，空池/断奶 `UnforceSize`；拥有标记用 `loadID`（int）入档，未注册 `loadID (<0)` 跳过。阴茎/阴道/肛门/膀胱同样经 `RJWSexPartExtensions` + `RJWOrificeVisualSync` 接入 RJW 原生参数与可逆孔道 `ForceSize`（`visualForcedOrificeIds` 入档）。`DrainForConsume` / 泄撑大成功后即时 Sync。
- **胀满发情**：高压路径 **降低** Need_Sex（更易 Horny）；哺乳满足仍为加。
- **性爱泄撑大** `enableSexStretchMilkRelief`：按侧 `max(0,cur−baseCap)`；不算完整排空。
- 取奶：多对健康对优先。**吸奶**（`PreferHealthySides()`）同对内优先健侧再比满度；**挤奶**默认不带 PreferHealthy，同对内**先扣更满侧**（相同时先左）。`MilkSettings` 仍存亲喂/挤奶优先侧与多对优先对（奶表未单列，指定窗本次不收）。按侧流速退奶仅机制。护理优先炎侧。胸部接触只泄更满侧±0.05。床边+深度睡眠泵一律 skim（≤85% 则 want=0）。促排药 `BodyFluid_OxytocinSpray` 不涨耐受。冻奶极优免疫只认冻奶袋。
- **伴侣协助排奶** `BodyFluid_PartnerEmptyAssist`：真爱伴侣真扣池（Gentle）；有饿婴名单时保留约 0.5；右键+AI；与安抚（不扣池）分开。
- **囚犯/奴隶奶牛喂殖民地婴儿**：完整亲喂后 `DairyWetNurseGuilt` / `ColonyBabyFedByDairy`（达乳母阈值升档）；牧场戒律豁免。
- **停药退奶联动**（仍泌乳）：增产 ActiveMammaries 消退；断奶/分娩清诱导标志不开窗。适应脉冲=适应上限×0.35（非池容量+35%）；R×0.45；淤积/炎症；约 1 日窗内 ΔR×0.55、抽吸 0.85、排空门槛 0.50、易堵、偏满可护理。
- **P2a/P2b**：Boobjob/胸接触事后只抬更满侧 R，锁胸不泄撑大；伴侣安抚接 R/堵塞缓释；娱乐中伴侣可在对方发情时吸奶（留婴儿奶）；反向安抚低心情伴侣。
- **P3**：Slime/Resin 便携泵超基础容量减压档；床边睡眠抽 &gt;85% 余量；孕晚 Severity≥0.89 低强度积奶（不写产后）。产前热身**新建**的泌乳写 3 日短储备并标记 `prenatalWarmupActive`，分娩时 `AddFromBirth` 重置为出生储备（不再叠加 7 天全额）。（旧 Hydraulic 溢奶截留与 Mech 产奶维护/质控死代码已随 RJW 原生产奶判定清理。）
- 健康页悬停和进水用同一套 `GetBreastPoolEntries` + `breastFullness`。
- 读档：`SyncLeftRightFromBreastFullness` 在胸部条目暂空但 `breastFullness` 有水位时保留已 scribe 的 left/right，勿清零。名单 `EnsureAllowedLists` 在 PostLoadInit / PostSpawnSetup / 打开指定窗时跑，不在 CompTick 高频扫。

## 周期与营养

- 当前地图池更新 60 tick；非当前地图 300 tick，步进按实际间隔放大（含 `ticksFullPool`）。U 与 Severity 每 200 tick 更新。乳腺炎 MTB 2000 tick。
- 分娩：`DoBirthSpawn` 用 **Postfix** 加 Lactating / 水池，避免 Prefix 被其它模组中途拦截时误加。
- 永久基因或动物常开时，U 不下降，也不因 U 归零结束。Severity 低于 `0.5` 时抬到 `0.5`。
- 1 池单位 = 挤出 1 件 = 该奶 `CachedNutrition`（人奶默认 **0.85**，≈一顿成年人饭）。吸奶按这个 1:1 扣池。
- 可挤：`maxFullness≥1` 时要求 `Fullness≥1` 整瓶才工单就绪；极小乳房（`maxFullness<1`）近满（×0.95）可挤排空。产瓶用 `gatherCarryover` 累计取整，**不用** `RoundRandom`；大乳只扣整瓶，小数留池。`lastGatheredTick` 专供「长时间未挤奶」心情（工单/泵/亲喂均刷）。
- 泌乳期胃容量：`LactationFoodMaxBonus = clamp(maxFullness×PerPoolUnit, 0, 5)`（不含撑大 1.2×；门控 `IsLactating`，不要求殖民地 Active）；由 `StatPart_LactationMaxNutrition` 挂载到原版 `StatDefOf.MaxNutrition`（显示在信息卡，不再 Patch `Need_Food.MaxLevel`）；饥饿线锚 0.40、极度饥饿锚 0.15（保证后者百分比更低）；连吃最多 4 份且仅非药物、`maxNumToIngestAtOnce==1`、单份营养≥0.45——`WillIngestStackCountOf` 与 `Thing.IngestedCalculateAmounts` 必须成对打，否则只抱走多份却桌上只吃 1 份。断奶 `ClearPools` 清 `gatherCarryover` 并钳食量。
- 饥饿应急回吸收：只在 `UrgentlyHungry`/`Starving` 或 `CurLevel≤min(0.15, MaxLevel×0.15)` 时，从池托到 `min(0.20, MaxLevel×0.20)`（效率折损）；并入 `UpdateMilkPools` 的 `reabsorbedThisStep`，无单独 Job。勿把门槛抬到 0.30（会原地自产自销不去吃饭）。
- 整瓶人奶/冻奶 `babiesCanIngest=false`：婴儿瓶喂用分装原版牛奶（1→17）；优先亲喂。
- 基类 `fullness` 是双池派生值（`SyncBaseFullness`）。外部模组直接写它（如 RJW Onahole 挤奶机）时，`ReconcileExternalBaseDrain` 在每次同步前按降幅从双池扣除（只处理减少，不存档，读档后首次同步跳过）。新增外部抽取方不需要单独打补丁。
- 流速对容量开方弱同比，钳在 0.5～2。常数在 `PoolModelConstants`。

## 炎症

满池压力项 α·P² 的 **P** 与 `ticksFullPool` 看**更满侧**满度÷该侧基础容量，舒适线仍 0.95；回落时任一侧仍 ≥0.95 则 `ticksFullPool` 不清零。连续满池达约 1 游戏日（`ticksFullPool ≥ 60000`）后 FullGate 才开。伤和卫生照常推高 I。

## 权限

- 身体权限走三模块：`BodyPortResolver` 只读事实，`AccessPolicy` 纯裁决，`AccessExecutor` 做开口、走近和复原。7 个统一端口（`[Flags] UnifiedBodyPort`）：左乳、右乳、阴茎、阴道、统一尿道、肛门、头部/口。真实部位映射：左右乳/左右乳头→对应胸侧，`BodyFluid_Bladder`→统一尿道，`BodyFluid_Rectum`→肛门。瓶装奶/精液/偷喝走 `AccessPolicy.EvaluateConsumable`，只查产主成品名单和饮用者口部。手术走 `DefModExtension_SurgeryAccess` + `Patch_SurgeryAccessGate`。`AccessGate` 与同化查询已全面迁移至 `UnifiedBodyPort`（旧 `AccessGatePart` 与 `FromLegacyPart` 已删除），`AccessGate` 仍保留意愿/能力/持钥扫描，锁事实转调 `BodyPortResolver`。`IsAdult()` 仅保留上游入口与语义区分（哺乳喂奶方统一收口在 `BodyFluidSettings.CanBreastfeedEver` 与 `CanFeed_PostFix`）。
- 真实部位只加 6 个男女通用 `BodyPartDef`：`Chest → BodyFluid_LeftBreast/RightBreast → BodyFluid_LeftNipple/RightNipple`，人形 `Pelvis → BodyFluid_Bladder`，`Anus → BodyFluid_Rectum`。其余精细器官走 XML `AnatomyNodeDef` + `Comp_PawnAnatomy`。全仓 `1` 单位精液 = `10 mL`，`1` 单位潮吹液 = `5 mL`。
- 设置里的哺乳页：种族级「谁可以喂谁」。
- 产奶表：被自动喂食 `canBeFed`。没有「自己挤奶」列。成人新建默认 `canBeFed=false`；勾选列在幼体始终显示，成人仅当对应种族哺乳总开关开着时显示。人形「成人」跟 `Pawn.IsAdult()`：生物年龄满设置 `adultMinYears`（默认 16，范围 16～25）。哺乳、挤奶、爱语、世界生成恋人、同床 lovin、原版恋爱、RJW 人形性行为、原版取卵、节育环、胚胎植入读这条线。同床 lovin 是原版恋人同床行为；装 RJW 后由 RJW 接管 lovin 工单，本模只加滑动条年龄门槛。奶质禁劣质和初乳免疫只看原版婴儿阶段，人形约 0～2 岁。原版取卵、节育环、胚胎植入的年龄判断直接读滑动条，原版不再另判一次 16 岁。催乳药、吸奶泵、Onahole 挤奶、其它生育手术、成人手术、假阳具工位、乳胶舱床池、导管对连、湿衣和体液动画、同胞羁绊、成人向想法、穿孔、美容手术、雕塑舱周期、仅成年服装与穿衣菜单、共床睡觉、求婚婚礼、泻精、软管喂食不卡这条线。仅成年服装仍按原版发育阶段，人形约 13 岁可穿。原版恋爱不再先卡 16 岁。动物、机械体仍看各自婴儿年龄设置。
- 指定窗（`Window_ProducerRestrictions`）：顶行只读（产物、泌乳、满度、剩余天数、等效剂量，口径同奶表列）；次行自己操作（手挤、机挤、被喂食）；底行他人白名单（吸/手/机/吃 + 筛选搜索）。无玩家断奶按钮；挤奶侧/乳对偏好不在此窗。胸部锁灰态与 AI/菜单共用 `AccessGate` / `BodyPortResolver`（见 [lactation-math.md](lactation-math.md) §12.17）。无菌袋收在穿戴条里：挂载/卸下/高低挂只在穿戴条，不受导尿管或泵的设备锁拦截；没穿活体衣且没挂袋时合成一条「未穿活体衣 · 未挂无菌袋」。满度 ≥80% 且有空袋时卸下旁有「换空袋」。背包里未挂的备用袋不算外接，除非穿着独立泵。本人持匹配实体全息钥可即时解部位锁并自挤；脑内神经钥匙仍不能单独解总锁。未上锁时开关泵、开口和形态立即生效，不派人走近。持钥人显示同时认脑内钥匙和背包实体钥。`LL_LivingLatex*` 连体衣和束带挂纳米衣同款部位锁与内置泵，并与独立泵/导尿管互斥；面具仍只锁嘴。乳房、私处、膀胱和已挂袋底部有液位条，满 80% 换警示色。膀胱卡只显示去向（入袋、对连、漏地、高挂灌入）。阀门和尿道锁在点开膀胱后的展开里。非远程调整派出持钥人后，标题旁显示「正在前往调整」。吸乳垫更换在乳房卡，吸液内裤更换和贞操笼尺码在私处卡。
- 塞住/泄精：无奶表列与玩家开关；`Comp_SealCum.IsEffectivelySealed` = 阴道贞操带或 `Cumpilation_Sealed`（塞子服饰挂 **阴道** 部位，健康页「阴道塞住」，与肛门 `Plugged` 分开）；泄精派工 `CanStartDeflateJob` = 未封堵 + `AccessPolicy.Evaluate` 的 `Vagina` 端口。肛塞 `Plugged` → DBH `JobGiver_UseToilet*` 不派如厕。纳米衣只有连体衣形态算包裹：此时内置泵开、身体上锁时 `AccessPolicy` / `BodyPortResolver` 只读拒绝接触、并挂肛塞。袍和束带暂停泵。查询路径不要改形态；未上锁时由工单开始或 `AccessExecutor.PreparePortToils` 再换形态：哺乳和胸部接触换成袍，性交互换成束带，如厕换成不穿，进食和吸奶换成不戴头套，说话、社交和安抚换成露嘴头套。哺乳者自己的头套不动，也不改对方头套。连体衣包裹时移速抵消装备 `+2`，并再扣旧紧身连体衣的 `0.08`；包裹 Hediff 仍另扣 `Moving -0.10`。未上锁连体的内置肛塞不挡如厕派工，工单开始后再换成不穿并拔塞。锁嘴才让 `WillEat` 失败；未锁盖嘴时查询放行，进食工单开始再不戴头套。
- 指定按部位、两条线独立（不看原版性别互斥）：
  - 产奶列：`ShowsMilkRestrictionColumns` = 泌乳中 || 有乳池（RJW 乳房 hediff）||（雌性可产奶**动物**预配置）。人形不要单用 `IsMilkable()`。
  - 射液：`HasOrgasmFluidGenitals`（Fluid + `produceFluidOnOrgasm`）。与产奶列可并存（扶她、药泌乳男）。
  - 吃列名单共用 `allowedConsumers`；文案：仅奶→吃制品，仅精→吃精液，奶+精→吃奶/精。
- 产奶表「指定」列：左自挤手/机亮灭，右他人名单非零摘要（全零显示「空」）；不含自挤人数。`ShouldShowFor` = 人形 || 产奶列 || 射液生殖器。
- 产奶表生命周期用 `Milk_LifeStage` 文案成/幼/婴，不用原版 LifeStage 白圆。满度/剩余天数/等效剂量单元格居中。
- `MilkSettings` 只有 `allowSelfHand`、`allowSelfMachine`、`canBeFed`。
- 手和机都开时，产主 28 格内有可用挤奶机器就走机器，否则手挤。人形只用 `BodyFluid_MilkingPump` / `BodyFluid_MilkingElectric`；非人形只用 `BodyFluid_AnimalMilkingStation`。没有动物站时，允许手挤的动物仍可原地手挤。收容平台上的实体不走挤奶机器，在平台旁挤。吸奶不走挤奶台。
- 吸奶名单只预填一次（女性：子女 + 伴侣）。清空后不自动填回。吃制品名单空 = 只有产主自己。
- `CanCreateManualFeedingJob` 补丁只拦自喂；`AutofeedMode.Never` 只关自动，不拦手动瓶喂。
- 吸奶名单只卡亲喂路径（`ChildcareHelper` / `CanMomBreastfeedBabyNow`），不打 `CanFeedBaby`（否则瓶喂也被拦）。胸部接触预检/关泵/开锁统一走 `AccessGate` + `AccessExecutor`（吸、哺、护、手/机挤、指定窗）。
- 他人挤奶始终贴身（TargetA）；仅自挤走上机格（TargetB）；台可仍给 SpeedOffset。动物去动物挤奶站时，殖民者先靠近动物，再把动物带到站旁可站格，然后贴身挤。
- 主动吸奶 AI：硬过滤征召/战斗/灭火/急救手术/吃饭/食量&lt;15%/休息&lt;10%；伴侣可睡中吸；门槛满度≥0.2（名单有饿婴儿时≥0.5）；按伴侣/闲娱/满度/抢奶惩罚/乳腺炎劣质/距离评分；寻路 `Danger.Some`；追逐中目标征召或距离&gt;45 中止。吸奶中每≈200 tick 续 `ForceWait(800)`，拉开&gt;2.5 格中止。成人互喂不抱人、不送婴儿床。不接 `aiPreferHighFullnessTargets`。
- 吸奶/挤奶隐私：复用 `LeakCum_PrivacyUtil.CanSeeDeflateSpot`（exclude=双方+伴侣）；受 `Cumpilation.Leaking.Settings.EnablePrivacy` 与 Exhibitionist 豁免。找点顺序：已私密→卧室→25 格有顶私密→原地；`Danger.Some` + 活动区；非人形跳过避嫌。主动吸奶用 TargetB 约会点；吸奶过程中周期性 `PrivacyPlease`；挤奶台在 Yield 相同档位优先私密；纯手挤 TargetB 可为私密格。

## 设置窗

默认「主乳池」。**6 大玩法主 Tab**：`主乳池`（基础与乳池 / 健康与模型 / 哺乳）| `种族与基因`（挤奶表 / 标签 / 种族覆盖 / 基因产奶）| `多体液`（体液与配方 / 精液膨胀）| `乳胶与装备` | `同胞与血统`（羁绊与双修 / 血统 ACI，仅 Biotech）| `外部联动`（桥接 / DBH / RJW / Dev）。基础、健康和联动的桥接页是双栏整页滚动。体液设置和 ACI 设置都在对应页签直接展开。预设是简单 / 写实 / 牧场，默认简单。写实额外开高潮液波动（人）与性爱促泌；简单/牧场关。健康页可单独开关压力软抑制、喷乳反射、炎症、组织适应、乳汁质量和耐受动态。简单和牧场默认关，写实默认开。预设管辖玩法与数值：四层模块及其参数、乳腺炎与耐受、乳房容量/流速/天数/增益/回缩吸收、RJW 玩法开关、Cumpilation 核心开关与对应数值。点选预设会把这批字段全部写回该预设的值。手改这批字段后预设变为自定义。菜单显隐、中文称谓、可选桥接、种族表、基因、ACI、哺乳权限、成年雌性动物默认泌乳、体液隐私、溢出污物名和体液食谱开关不归预设管，改它们不会变成自定义。生育规则跟随最后一次套用的预设：写实在自定义后仍走阶段生育，简单和牧场仍用滑块。

## 中式家庭称谓

- 只改 UI 文案，**不要**新增/替换 `PawnRelationDef`。
- 逻辑集中在 `ChineseKinshipHelper`；社交卡挂 `SocialCardUtility.GetRelationsString`（需 self+other）；指定窗 `RelationLabel` 共用 helper。
- 简繁中文自动启用；`forceChineseKinshipLabels` 可在其它语言强制开启。中间亲属缺失则回退原版 label。
- 覆盖 1.7 原版家庭/伴侣关系（含曾祖、叔公、隔代表、继亲、前任、羁绊）。
- `SiblingInLaw`：原版无 Def（软解析）；逻辑含双向——配偶的兄弟姐妹（伯叔姑舅姨子）与兄弟姐妹的配偶（嫂子/弟媳/姐夫/妹夫）。
- 未覆盖：`Overseer` / `ParentBirth`（非传统家庭称谓）。

## 信息卡

不要给 `RaceProperties.SpecialDisplayStats` 或动物产奶统计再打补丁，打开信息卡会崩。产奶类型用表格列；点奶的类型用 `Dialog_MessageBox`，不要 `Dialog_InfoCard(milkDef)`。本 mod 的 StatWorker 只在需要时用 `StatWorker_PawnOnlySafe`，不要用全局 Prefix 把非 Pawn 的属性整表关掉。

## 管道

`PipeSystem` 不能编进主 DLL，否则没装 VEF 也会在启动时解析类型。单独编 `BodyFluid_PipeSystem.dll`，放到 `Versions/1.7/Integrations/PipeSystem`。`dotnet build -c 1.7 Source/PipeSystem/PipeSystem.csproj`。

奶管只走动物奶 `BodyFluid_MilkNet`。已去掉人奶管 `BodyFluid_HumanMilkNet`、人奶龙头 `BodyFluid_HumanMilkTap`，以及 Onahole 精液共用管 `BodyFluid_SemenNet`。人奶物品贴图保留。

只有 `BodyFluid_AnimalMilkingStation` 把原版 `Milk` 送进奶管。没装 VEF、没接管或罐满时，动物奶落在站旁。人形挤奶泵和床边集液站的产出不进管。动物站不依赖 VEF，研究 `BodyFluid_Research_MilkPipelines`。研究在 `BodyFluid_ResearchTab`。纳米连体衣研究是 `BodyFluid_Research_NanoBodysuit`。碳纤维护甲仍用 `S16_Armor`。动物站工作视觉是液位条加软管。电动挤奶台和性爱机工作时还会画 `PistonRod` 往复杆。建筑贴图是一张俯视 `AnimalMilkingStation.png`，站本身不旋转。

## 床边集液站储存

`BodyFluid_BedsidePumpStation`（80 W）带 `Comp_BedsideStationStorage`：便携泵卧床产出按 **站内储存（12 堆）→ 站旁落地** 路由（`PortablePumpBedDrainHelper.TryRouteFromBed`）。不进奶管。只有这条路线能放入；内容物不在地图上，搬运工不搬入也不取走，AI 寻食也看不到。产主印章随物品保留，同产主才合堆。通电约 2h 充满冷量（`coldCharge` 0～1），满时 `poweredRotFactor=0` 不推进腐败；断电/关闭后冷量约 3 日线性掉光，腐败倍率 `Lerp(1, poweredRotFactor, coldCharge)`。每次 TickRare 直接 `CompTickInterval`。1.7 容器内 Rare 物品不会被 `ThingOwner.DoTick` 按 250 节拍稳定驱动，不要改回容器 Tick。视觉软管使用者在 `Comp_BedsideStationVisual.CompTickRare` 扫 `CompFacility.LinkedBuildings` 上的床位乘员；该建筑是 Rare，不要把扫描写进 `CompTick`。床边站、电动挤奶台、动物挤奶站、性爱机的活塞/软管/液位画在 `PostDraw`，Def 必须 `drawerType` `MapMeshAndRealTime`（`BuildingBase` 默认 `MapMeshOnly` 不会进 `PostDraw`）。电动挤奶台与性爱机还要 `tickerType` `Normal`，否则 `CompTick` 不跑。右键「取出」进背包，「食用」取 `WillIngestStackCountOf` 份后接 `Ingest`，菜单先挡 `CanConsumeMilkProduct` + `WillEat`。拆除/卸下时 `PostDeSpawn` 全部掉落。

## 代码位置

> 已迁移至按需技能表：[.agents/skills/csharp-harmony-arch/references/code-entry-map.md](../../.agents/skills/csharp-harmony-arch/references/code-entry-map.md)。

## Keyed / DefInjected

> 已迁移至按需技能：[.agents/skills/localization-and-art/SKILL.md](../../.agents/skills/localization-and-art/SKILL.md)（主包当前为 **5** 个 Keyed 文件 / 1677 键；`Languages/English/DefInjected/` 现存 21 个乳胶系 XML）。

## 玩法切片（已做）

- MilkQuality 盖章→食用心情加深、配方继承最低质量、婴儿禁劣质（WillEat）；乳腺炎挂最满乳对、Drain 健康对优先、病对抽奶压质量；专属哺乳好感、机挤牲畜感 Thought。
- 含牛奶的料理可扩成人乳、精液、妹汁：启动扫描 `FluidRecipeExtender`。原版简餐原料槽是 `FoodRaw`，命中条件用 `filter.Allows(Milk)`，不要只看 `thingDefs` 里有没有 `Milk`。牛奶槽仍可用肉菜；只有工单勾了特殊体液时才改选料。消耗按营养向上取整。新建工单默认不勾这些体液，也不改已保存工单。黑名单在扫描后仍扩展配方，只在选料时拦住特殊体液，改名单当场生效。多名产主、或有产主和无盖章体液混用时，成品不盖单人产主，检视写混合来源。料理种类写入 `Comp_ShowProducer.fluidMealKind`，实际用过的体液写入 `fluidMealMask`。合堆裁掉原料名单后，名称、人乳过滤、精液过滤、食用记录和戒律都按掩码认，不能只看「特调」。不同体液组合不合堆。合堆裁掉原料后，按掩码把体液写回名单，并优先丢掉别的原料。专用人奶酸奶、奶酪不要从原料名单回推料理前缀。料理合堆看流体种类和产主，不按生成 tick 拆开。扩展料理不继承奶质，产主只用于名称和来源，不套奶制品食用名单，检视也不写食用名单，也不进偷喝。只接受牛奶的原料槽仍把牛奶当底料。特殊体液按浪费最少来补缺口。体液食谱开关不归预设管。
- 食用盖章制品：`PostSplitOff` 拷产主/`producerKind`/质量；`FoodUtility.WillEat(Pawn,Thing,…)` + `JobDriver_Ingest` 再拦 `CanConsumeMilkProduct`（含瓶喂）；伴侣（Lover/Fiance/Spouse）→`BodyFluid_PartnerAteMyProduct`；非 Parent/Child/Sibling/HalfSibling 且（无直接关系或好感≤0/敌对）→产主 `BodyFluid_StrangerAteMyProduct`、食用者 `BodyFluid_AteStrangersMilk`（名单只控权限）。
- 人名/种族标签只改 `TransformLabel`；挤奶/便携吸奶器/配方继承**始终写入** `producer`/`producerKind`，关标签不能变成无产主奶。便携泵**按侧分瓶**；同侧跨 RareTick 出瓶质量取该侧缓冲最差样。
- 挤奶台 **温和/标准/强力**（Gizmo 循环）：速度/产量/炎症脉冲/喷乳倍率；机挤偏置组织适应 θ。
- 保育瓶喂质量优先（Baby/Child `FoodOptimality`）；`BodyFluid_PasteurizeHumanMilk` 巴氏抬质量≥0.55；管网出液盖中性质量 0.65。
- Boobitis / 束胸类服装 → 组织适应 θ/ω 乘子（**不写** FluidMultiplier）。
- 便携吸奶泵 / 吸精泵对称：无锁自管；带锁开关=仅 Holokey（名单管意愿）。开关在体液权限弹窗，不在底栏。持钥可右键强挤/强吸（囚犯奴隶挤奶可 AI 自动）。开=抽；带锁关=同级密封。无锁泵只在机械加工台制作。带锁泵由对应无锁泵加钢、零件和全息锁改装，不从零做。可扩肛塞带锁版同样由无锁版加全息锁改装，并保留原材质。见 [lactation-math.md](lactation-math.md) §12.10/§12.17。
- 机挤/手挤 `Gathered` 与泵同口径：**按侧分堆盖章**（总件数按扣量比例分摊）。
- **贴图**：吸奶 **BM**、吸精 **PM**（体型穿戴）。**不做组合泵**（与分体泵重复）。**无锁/带锁同外形**（同 RJW/rjw-ex，不另画、不改色）。署名见 About。身体模组目标：**Sized Apparel for RJW**（`OTYOTY.SizedApparel`）。BM 穿戴乳影遮罩 + SAR `Female_0..5`；无 SAR 时 BM 五体型都有 `_0..6`，PM/VM 五体型都有 `_0..5`，无后缀回退默认档。PM 另有 `Textures/SizedApparel/ApparelBodyParts/{BodyFluid_*CumPump}/` 下 `Penis|Balls_{Body}_{0..5}_{dir}`。物品/基因/Gizmo/职务图标须**透明底**（勿纯黑不透明底）；暗色描边类（雕塑舱 Reset、部分基因）需浅色描边才在深色 UI 可读。基因各有独立图标；催精剂/催乳剂/润滑凝胶/气味精油自有物品图；人奶污渍、乳母/挤奶师职位、雕塑舱三周期各有专用图。
- **胸部密封**：不做独立贞操罩；带锁吸奶泵**关奶通道**即 `IsBreastChastityLocked`。纳米衣连体衣包裹的接触密封走 `CanQueryBodyAccess`，不要把包裹当成关泵密封，否则内置泵抽不了池。
- **rjw-ex 拘束包**（无 rjw-ex 时加载）：Def/语言/贴图均在 `Integrations/RjwExBondage`（含 `Textures/`）。带锁/开锁服装 + 肛塞（一次一孔；阴道防漏仍 `Cumpilation_Apparel_Plug`）。与 `rimworld.ekss.rjwex` 互斥。口塞穿戴图按脸型选（`GagApparelGraphicPatch`）。双孔同塞未做。无锁织物/皮革拘束在缝纫台做，无锁贞操件在锻造台做。带锁版只在机械加工台用对应无锁件加原料和全息锁改装，并保留原材料质、耐久和品质。小号/微号贞操笼也由无锁贞操笼改装。
- **假阳具工位**（原 rjw-ex 机交）：`FuckMachineWooden`；凳/鞍/自动椅 **defName 用旧 Cumpilation 名** `stool_with_cumbucket` / `chair_with_cumbucket` / `autochair_with_cumtank`（对外兼容 Fluids 等）。男肛；有阴道可选阴/肛（建筑 Gizmo）。塞/贞操/封精挡对应孔。鞍式+自动椅：温和/标准/强力。自动椅：拘束+耗电+**精液罐**——泵出盖章瓶→储位；浮菜单「从精液罐接受注入」坐灌阴（Cumflation）/肛（Stuffing）；权限同吃制品（`allowedConsumers`）；注入 Job 走 `AccessExecutor.PreparePortToils`（持钥临时开口，同泄精）；有效灌入才耗瓶；可选 **允许自动灌入**（默认关，复用 `JobGiver_UseFuckMachine`）。骑乘不抽腹；**不做机器侧主动抽奶**。骑乘/自动椅**有效会话结束**按「非胸部接触」口径调用 `RJWSexAndFertility.ApplyForPair`（回乳储备/喷乳 R/泄撑大/泌乳期性爱想法，均受 `rjwSexAddsLactationBoost`/`rjwSexBoostLetdown`/`enableSexStretchMilkRelief` 等开关门控）。
- **精液桶（方案 B）**：`Cumpilation_CumBucket` / `Cumpilation_Advanced_Cum_Bucket` 已恢复（储位 + Gathering + `Comp_DeflateBucket`）；**不做**床边绑定 `CompCumBucketLink`。
- **自有妹汁线**（`Integrations/GirlCum`，RJW 时始终加载；`About` 与 `ROBTRG.RJWGirlCumPlus` **硬互斥**）：`BodyFluid_GirlCum` 瓶 + Gathering（25/10）；污物/自动椅与精桶可收。盖章 + `CanConsumeMilkProduct`；清污刷瓶读 `FilthProducerRegistry`。食用：`Cumpilation_ConsumedGirlCum`（受渐进食用开关）。易坏：`DeteriorationRate` 90 + `CompRottable`≈1.5 日。木/鞍椅≈性爱产液；**自动椅只收不灌**：骑乘结束若 `FluidGatheringBuilding` 且高潮/满时会话 → `HandleFluidGatherer`（先于 CumFilth）。下游：`BodyFluid_LubricantGel`→`BodyFluid_Lubricated`（工位 Rest×0.55、塞 Thought 降一档，~12h）；`BodyFluid_GirlCumScent` 盖章精油（恋人/自己/好感≥20 安心，否则尴尬）。**不做**成瘾/High/喝液增产/专用妹汁桶/坐灌。
- **阴道塞穿戴**：`Cumpilation_Apparel_Plug` 物品图 `Things/Item/VagPlugLarge`，穿戴 `Things/Pawn/Humanlike/Apparel/VagPlug/VagPlug`。五体型南、东、北按同体型 SAR 身体阴部比例落到官方原版裆位；探出轮廓再收回。物品图与穿戴都是灰底座加金钮，透明底。肛塞另件，不共用这套图。
- **便携泵贴图 / SAR**：维护 **BM**（`PortableBreastPump`）、**PM**（`PortableCumPump` + `ApparelBodyParts/BodyFluid_*CumPump`）、**VM**（`PortableVaginaPump` + `ApparelBodyParts/BodyFluid_*VaginaPump`；冰蓝倒卵罩）。穿戴**乳影遮罩**。BM 无 SAR：五体型 × `_0..6` × 三向，把已验收 SAR `Breasts_*` 罩按躯干比例落到官方原版 `Naked_{Body}_{dir}`；北向空档补体侧罩缘；无后缀＝`_3`。PM/VM：**两套坐标**——无后缀 worn 跟身体网格 UV；`ApparelBodyParts` 跟 SAR `Penis|Vagina` 贴图像素空间（运行时骨骼偏移）。PM/VM 无 SAR 穿戴的裆位按同体型 SAR 身体上画出的阴部比例，落到原版躯干上；罩子若探出轮廓再收回身体内。东向 SAR 阴道源图是空的，穿戴罩用侧视椭圆。VM 穿戴与物品图改成半透明冰蓝玻璃罩，下端微阀口，不再复用吸精泵粉调外形。无 SAR 时三泵按各自根目录和 RJW 器官尺寸档挑图，禁止再把吸精/吸阴泵解析成吸奶泵路径。SAR 渲染 `Vagina` 罩子与阴茎/阴囊一样抬高 `+0.05`。穿戴半透明；BM 须加 `SizedApparel_IgnorBreastSize`（否则 SAR 判定 unsupported 会隐藏原乳房/乳头）；PM/VM `SizedApparel_ShowPrivateCrotch`。About **强烈建议** SAR。**已取消组合泵**（避免与分体泵重复）。VM 抽妹汁（`GirlCum` FluidAmount）+ 阴道 **Cumflation** 装对应精液瓶；**不**抽月经宫腔 `cums`（清 `cums` 走月经「清洗阴道」；封堵时本模软桥灰显+FailOn）。

### 贴图 backlog

> 已迁移至 [../ART_BACKLOG.md](../ART_BACKLOG.md)。

## Harmony / 覆写

- 原版 `CompMilkable.Active`：只压掉 **精确类型** `CompMilkable`；`CompBodyFluidMilkable` 与其它模组子类放行。
- 启动覆写 `JobDef.Milk` / `WorkGiver Milk` / `Lactating.hediffClass` 前打冲突 Warning（仍覆写为本模）。不可挤奶类人的 Severity≤0.9999 约束在 `PostTick`，不在 `GetCurStage`。

## 活跃进度与实机验收

> 已统一迁移至 [../PROGRESS.md](../PROGRESS.md) 与 [../QA_CHECKLIST.md](../QA_CHECKLIST.md)，本文件不再维护第二份待办。
