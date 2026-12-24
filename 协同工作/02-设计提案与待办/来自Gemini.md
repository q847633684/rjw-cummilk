# 来自 Gemini 的增量待办单（`HEAD: 80351017`）

- **核验范围**：`3622f108..80351017`（5 commits，65 files，`+619 / -229`）
- **交付约定**：直接修改本地源码，**不要生成 `.patch` 文件**。
- **本轮已核验落地（✅ 不用再改）**：
  - `#2`（T1–T4 乳胶衣 EN/ZH 命名与升级路线，`0eb268b8`）
  - `#9`（`下泌尿道` / `膀胱无灌注` / 术语统一，`0eb268b8`）
  - `#13`（KCD 5 处打歪穿刺漏译补齐，`0eb268b8`）
  - `#14`（生殖器拆 `GenitalsSemen` / `GenitalsVagina` 双卡与分轨进度条 + 8 行泌乳详情）
  - `#15` & `#18.5`（`妹汁` → `潮吹液`、`Bukkake` → `潮吹液覆盖` / `潮吹液`，`0eb268b8`）
  - `#18.2`（`KcdPiercingFluidAccessHelper` 软读穿孔 + 打歪警示 + 乳头打歪乳腺炎 MTB×0.88，`02c7e324`）
  - `#18.3`（`S16FoodIngestHelper` 挂 `Thing.Ingested`，产主香氛 + 蜜露润滑 + 饼干短时喷乳，`02c7e324`）
  - `#18.4`（`RDF_*` 乳胶 `MilkCum_LatexApparel` 标签核验齐全）
  - `#18.1` 初版（震动器接入设备栏、乳贴计入 `EcoSocialHelper`、`S16_ChainHarnessA`/`S16_NippleWristCuffs` 只读徽章、`VibratorPhysiologyMaintainHelper` 硬编码初版，`02c7e324` + `ad7ec6c2`）

## 0. [P0/P1 · 第 1 轮排查实锤] 穿脱、锁具与 Layer 补丁 4 处严重问题
1. **【P0 · 严重】5 个补丁文件共 26 处 `PatchOperationReplace` 漏写外层容器标签**：
   - `PatchOperationReplace` 会替换整个目标节点，裸 `<value><li>...</li></value>` 会删空 `<layers>` / `<bodyPartGroups>` / `<thingCategories>` 并产生非法裸 `<li>`（参考 `texPath` 正确写法 `<value><texPath>...</texPath></value>`）。
   - 精确清单（全仓扫描确认）：
     - `Patches/MilkCum_ApparelLayersFull.xml`（**8 处**：护理垫、刺激文胸、吸奶器、乳饰、内裤、文胸、束带、导尿管）
     - `Patches/MilkCum_S16ApparelLayers.xml`（**12 处**：`S16` 内裤与全部震动器）
     - `Patches/MilkCum_ChastityPlugLayers.xml`（**4 处**：`Cumpilation_Apparel_Plug`、`ChastityBelt`、`ChastityBeltO`）
     - `Patches/MilkCum_PumpLayers.xml`（**1 处**：`MilkCum_PortableCumPump`、`MilkCum_PortableVaginaPump`）
     - `Patches/MilkCum_S16ThingCategories.xml`（**1 处**：`MilkCum_NippleVibrator` 的 `/thingCategories`）
   - **修复**：每处 `<value>` 补回 `<layers>...</layers>`、`<bodyPartGroups>...</bodyPartGroups>` 或 `<thingCategories>...</thingCategories>`。（`MilkCum_RjwApparelLayers.xml` 用的是 `PatchOperationAdd`，结构正确。）
2. **【P1 · 严重】`Patches/MilkCum_S16ApparelLayers.xml` 共 7 件物品带 `Name=` 属性但 xpath 漏写 `@Name=`**：
   - 除了 3 款震动器（`S16_WiredVibrator`、`S16_DoubleWiredVibrator`、`S16_WiredAnalVibrator`），`Apparel_Panties.xml` 里的 `S16_MicroThong`、`S16_Thong`、`S16_HighThong`、`S16_BlackTape` 也带 `Name="..."` 属性。
   - **修复**：修第 1 条时，统一将这 7 件的 `xpath` 改为 `@Name="..." or defName="..."`。
3. **【P1 · 严重】`Source/MilkCum/Milk/HarmonyPatches/Patch_NanoSuitExclusiveGear.cs` 锁与无菌袋漏洞**：
   - `:51` 仍为 `if (worn == null || !addingNano) return true;`，穿着带锁紧身衣时再换穿独立导尿管 / 三泵 / 塞具 / 贞操具跳过前置持钥校验与无菌袋保护。
   - `:149-162` `KeepLinkedSterileBagWithWearer` 只解绑了 `Comp_Catheter.AttachedBag` 与 `Comp_NanoBodysuit.AttachedSterileBag`，**漏掉了 `GameComponent_AnalSterileBag`（肛塞挂袋）**。
   - **修复**：去掉 `!addingNano` 提前返回，并在 `KeepLinkedSterileBagWithWearer` 中补上肛塞无菌袋的安全解绑与移回。
4. **【P2 · 漏项】`Patch_NanoSuitExclusiveGear.cs:107` `IsGenitalExclusive` 漏掉 `AnalPlug*` 与 `Chastity*`**：
   - 给别人强穿肛塞或贞操具时未按 `genital` 意愿名单校验，建议补齐。


## 0.5. [P1/P2 · 第 2 轮排查实锤] 体液闭环与边界数值 8 处问题
1. **【P1 · 严重】`VibratorPhysiologyMaintainHelper.cs:62-63` 给纯女性硬挂 `Cumpilation_ActiveCowpersGland`**：
   - `TickGenitalMaintain` 未判断阴茎/前列腺，纯女性戴阴道震动器也会被硬挂男性尿道球腺活跃状态，找不到生殖器部位时甚至 `?? pawn.GetBreastOrChestPart()` 挂到胸口。
   - **修复**：仅在有阴茎/前列腺时维持 `Cumpilation_ActiveCowpersGland`；纯阴道角色改为维持轻量 `MilkCum_Lubricated`。
2. **【P1 · 严重】`Cumpilation_Apparel_Plug` 阴道塞错配成肛塞层**：
   - `Defs/ThingDefs/Apparel_Plug.xml:7` 明确是纯阴道塞（`Seals the vagina only`），但 `Patches/MilkCum_ChastityPlugLayers.xml` 把它配成了 `AnalInsertableBondage` + `AnusBPG`。
   - **修复**：改为 `<layers><li>VaginalInsertableBondage</li></layers>` 和 `<bodyPartGroups><li>GenitalsBPG</li></bodyPartGroups>`。
3. **【P2 · 中】`GameComponent_AnalSterileBag.cs` 字典只增不清理死亡角色**：
   - `ports` 从不剔除已死亡/已销毁的角色 `thingIDNumber`，长期存档会残留无效条目；建议在 `ExposeData` 或定期清理时移除无效项。
4. **【P3 · 低】`FluidAccessSnapshot.cs:292` `ShowGenitalsSemen = hasPenis || hasCum;`**：
   - 按“有对应部位才显示”原则，建议确认是否需要仅在 `hasPenis`（或确有精液产出）时显示精液卡。
5. **【P2 · 中】`Patches/RjwGenes_Fertilin.xml:8-15` 缺判重，可能挂出双份 `outcomeDoer`**：
   - 已核验上游 `vegapnk/RJW-Genes` `main` 源码（`Patch_Cum_Ingestion_Fertilin.xml` + `IngestionOutcomeDoer_LifeForceOffset.cs`）：上游数值**同样是 `<FertilinPerUnit>2</FertilinPerUnit>`**（公式 `ingestedCount * FertilinPerUnit / 100`，即每份 `20` 液体回 `+2%`），**数值无需改动**。
   - 真正风险：本模无条件 `<PatchOperationAdd>`，若同时启用上游 `Mods/Cumpilation` 补丁会挂进两份 `outcomeDoer` 叠成 `+4%`/份。
   - **修复**：加 `PatchOperationConditional` 判重 `outcomeDoers/li[@Class="RJW_Genes.IngestionOutcomeDoer_LifeForceOffset"]`。
6. **【P3 · 漏补】`MilkCum_FrozenSemenStraw` 漏打 Fertilin XML 补丁**：
   - `RjwGenesCompat.cs:101` 的 `IsSemenProduct` 包含 `Cumpilation_Cum` 与 `MilkCum_FrozenSemenStraw`，但 `Patches/RjwGenes_Fertilin.xml` 仅补了 `Cumpilation_Cum`。
7. **【P2 · 数值对齐上游阶梯已拍板】`RjwGenesCompat.cs:443` `DrinkCumflation_Prefix` 对齐上游 `Patch_SexTicks_ChangePsyfocus`**：
   - 已核验上游 `vegapnk/RJW-Genes` `main` 三档原生阶梯（按每 `20` 液体折算）：**吃物品 `+2%`（`1×`） ＜ 嘴抽 `+10%`（`5×`：`0.10f` 严重度→`+0.05f`） ＜ 私处直吸 `+20%`（`10×`：`GetTotalFluidAmount / 100`）**。
   - **已定修复**：用户确认保留上游三档阶梯（私处吸 > 嘴抽 > 吃物品），不改私处直吸；将 `DrinkCumflation_Prefix` 改为对齐上游嘴抽系数——`float drained = CumflationUtility.DrainCumflation(source, cumflation, 0.10f);` 并按实际抽走量折算 `Fertilin` 回复 **`0.05f * (drained / 0.10f)`**（防止余量不足 `0.10f` 时白赚整份回复）。
8. **【P1 · 权限/锁门遗漏】`RjwGenesCompat.cs` 未拦截私处直吸 / `Sexual_Drainer` 与嘴抽锁门**：
   - 扫完 `RjwGenesCompat.cs:178-193` 全部 6 个补丁入口，确认 **3 处权限盲区**：
     - **`DrinkCumflation_Prefix`（`:440`）**：只查了 `CanConsumeMilkProduct(sample)` 白名单，**漏查源角色生殖器/体液锁门**（如 `AccessGate` / 贞操具），补锁检查后无权直接 `return false`。
     - **`RJW_Genes.Patch_SatisfyPersonal_LifeForceGain.TransferFertilin`**：完全未 Patch，私处/口交结束回 `Fertilin` 直接绕过白名单与锁门；建议加 Prefix 校验权限。
     - **`Patch_SatisfyPersonal_LifeForceGain.Postfix` 的 `Sexual_Drainer` 分支**：同样固定给 `+0.25f` `Fertilin` 且绕过白名单与锁门；一并校验。
   - （备注：若后续做成年同胞伴侣 `#50` 排他，需同时拦截 `RJW_Genes.JobGiver_LifeForce_RandomRape`。）


## 0.6. [P1/P2 · 第 3 轮排查实锤] UI 卡面显隐、进度条数据源与弹窗小修 4 处
1. **【P1 · 规则已定】5 张部位卡改为严格按真实器官显隐（`FluidAccessSnapshot.cs:139-164, 292-293`）**：
   - 现状：非机械体的乳房/下泌尿道/后庭默认全显示，精液卡为 `hasPenis || hasCum`。
   - **修复**（用户已确认“真的有对应部位才显示”）：
     - `ShowBreasts`：`hasBreasts || showMilk || pawn.IsLactating()`
     - `ShowGenitalsSemen`：`hasPenis`（不再因无阴茎却带 `hasCum` 强行多出精液卡）
     - `ShowGenitalsVagina`：`hasVagina`（保持）
     - `ShowBladder`：`!mechLike` 且具备泌尿器官/已装导尿管
     - `ShowAnus`：`hasAnus`
2. **【P1 · 严重】`Window_ProducerRestrictions.Cards.cs:1327-1329, 1372-1385` 及 `FluidAccessSnapshot.cs:500-513` 精液卡进度条数据源错位**：
   - `DrawPartFillBar` 对 `GenitalsSemen` 取了 `Mathf.Max(Cumflation.Severity, GenitalFluidFill01(producer))`，把“被灌精膨胀度”混进了精液条。
   - **更隐蔽的 bug**：`GenitalFluidFill01` 和 `GenitalFluidFill01Static` 遍历了 `Genital_Helper.get_AllPartsHediffList(pawn)`（**所有性器官，含乳房/阴道/肛门**）并硬除以 `50f`。
   - **修复**：`GenitalsSemen` 进度条去掉 `Cumflation`，且 `GenitalFluidFill01` / `GenitalFluidFill01Static` **严格只读取阴茎部位**的 `FluidAmount`。
   - **顺带补齐后庭卡进度条（用户已采纳）**：`Cards.cs:373` 与 `DrawPartFillBar` 补入 `FluidAccessPartFocus.Anus`，直接关联 `FluidInfusionUtility.TryGet(producer, FluidInfusionChamber.Anus)` 的 `Severity`（满 ≥80% 同样变橙红警示）。
3. **【P2 · 体验】双性角色两张生殖器卡共用同一份 `GenitalPill` / `GenitalAssimBadge`（`Cards.cs:309, 311`）**：
   - 底层 `GenitalsLocked` / `OpenGenitals` 共用可以保留，但建议将两张卡各自的状态/异常文案区分开，避免双性角色两张卡出现一模一样的提示。


4. **【P2 · 体验已拍板（HTML 预览确认）】`Dialog_GeneConfig.cs:17` 加宽与预览**：
   - 从 `280×450` 扩至约 `400×460`；为复杂度 / 代谢效率 / 超凡原质补齐完整名称、数值范围提示与 Tooltip；产奶量与泌乳效率各自成组，滑块旁常显当前值，底部补一行实时等效倍率预览（保留 RimWorld 原版样式；`Window_Search.cs` 维持现状，不做增强）。

## 0.7. [P1/P2 · AI 自主行为深扫] 4 处 `JobGiver` 缺陷
1. **【P1 · 严重】`JobGiver_SemiAssimResupply.cs:31-38` 走过去什么都不干**：
   - 找到活性乳胶袋后直接返回 `JobMaker.MakeJob(JobDefOf.Goto, bag)`，无到场挂袋/高挂收尾逻辑；且袋在自己背包里时仍会触发 `Goto(bag)` 空转。
   - **修复**：背包内已有袋时直接调用 `TryAttachBag(..., HighInfuse)`；地面袋改为专用轻量 JobDriver 或到场回调。
2. **【P2 · 中】`JobGiver_CatheterAutonomy.cs:113-114`（`JobGiver_CatheterLinkWorkBias`）缺跨图校验且误用 `??`**：
   - 漏查 `partner.Map == pawn.Map`（跨图寻路风险）；且 `targetA.Cell` 是值类型，无效时为 `IntVec3.Invalid` 而非 `null`，`??` 拦不住。
   - **修复**：补 `partner.Map != pawn.Map` 返回 `null`；若 `!cell.IsValid` 回退到 `partner.Position`。
3. **【P2 · 中】`JobGiver_CatheterAutonomy.cs:54-68` 满袋换新与空袋状态失真**：
   - `:54-56` 未校验 `TryAttachBag(empty)` 返回值（失败时可能停在“无袋但仍 `LowDrain`”）；`:64-66` `needPee` 时未判断 `bag != null` 就将挂法设为 `LowDrain`。
4. **【P3 · 低】`JobGiver_PumpAutonomy.cs:61-62` 自主开泵把「强榨档」降回「基础档」**：
   - `else if (fullness >= 0.80f) nano.SetBreastPumpMode(NanoPumpMode.Basic, ...)` 缺 `&& nano.BreastPumpMode == NanoPumpMode.Off`，会把已开启的 `Forced` 悄悄降回 `Basic`。
5. **【P2 · 中】`JobGiver_MilkSelf.cs:11-28` 派工前未查 `BreastAccess.CanReachBreasts(pawn, pawn, out _)`**：
   - 胸部上锁且本人无钥匙时仍会派发 `JobDefOf.Milk` 自挤任务，容易出现“接任务→被拒→取消”抖动。
6. **【P3 · 低】`JobGiver_PartnerEmptyAssist.cs:20-22` & `JobGiver_ComfortLactatingPartner.cs:23` 漏查 `pawn.CanReserve(partner)`**：
   - 仅查了 `CanReach`，伴侣正在被其它强制任务占用或治疗时可能抢目标。


## 0.8. [P2 · ACI 亲属与浪漫判定] 2 处细节隐患
1. **`Source/MilkCum/ACI/Patches/Harmony/RomanceCompatibilityPatches.cs:36-39` 天气距离提前返回**：
   - `!IsWithinWeatherRange(pawn, otherPawn)` 时直接 `__result *= 0.1f; return;`，跳过了后面的血缘/观念倍率判断（即使设置禁止该关系，也会因距离远而只乘 `0.1` 不拦截）。
   - **修复**：改为仅乘 `0.1f` 不提前 `return`，继续走后续血缘与观念判定。
2. **`Source/MilkCum/ACI/AciPatchBootstrap.cs:9` Biotech 环境不对称（备注）**：
   - 没装 Biotech 时 `MilkCum.ACI` Harmony 补丁不挂载，而 `MilkCum_Kinship*` 体液伦理心情仍会照常跑，建议确认是否需要在设置/说明里标明。
3. **`RomanceCompatibilityPatches.cs:208-209` 硬编码英文拒绝提示（P2）**：
   - `"Kinship preferences forbid this relationship"` / `"Colony settings forbid this family relationship"` 改为走 `.Translate()` Keyed 键。
4. **`RomanceCompatibilityPatches.cs:190-193` 死语句与档位撞车（P3）**：
   - `ACI_Kin_Seeking_Favored` 与 `ACI_Kin_Seeking_Common` 均返回 `1f`；第 193 行 `PawnHasPrecept(initiator, "ACI_Kin_Seeking_Rare");` 返回值未用，直接落入 `return 0.25f;`（建议区分档位或删死语句）。
5. **`RomanceCompatibilityPatches.cs:175, 180-181` 静态初始化时序风险（P3）**：
   - `RomanceHelper` 用 `readonly` 缓存了 `ACIMod.RelationshipValidator` / `ACIMod.PreceptHandler`，若静态构造早于 `ACIMod` 初始化会永久缓存为 `null`；改为每次现读并做空值检查。
6. **`LactationSocialHelper.cs:769` 姻亲/远亲漏查白名单授权（P2）**：
   - 第 4 步（成年直系/同胞）会先查 `IsAllowedSuckler` / `allowedConsumers` 授权，第 5 步（姻亲/远亲）却直接发越界尴尬；建议与第 4 步对齐，授权过则豁免。
7. **`LactationSocialHelper.cs:786` 未授权成人吸吮给陌生人也发亲属越界心情（P3）**：
   - 两个无血缘关系的陌生人也会拿到 `MilkCum_KinshipFluidAwkwardStrong`（简中描述写的是“与亲属或姻亲……”）；建议区分文案或独立非亲属尴尬心情。

## 0.9. [P1/P2 · 存档、队列、异常隔离与双池分摊实锤] 5 处隐患（未发布，无需旧档迁移）
1. **【P1 · 严重】`Source/MilkCum/ACI/Systems/Reproduction/BirthProcessorComponent.cs:52-53, 74, 79-89`**：
   - `ProcessSingleBirth` 在 `birthManager == null || settings == null`（`:74`）提前 `return`，但外层 `:53` **无条件将 `babyId` 写入 `_processedBabies`**，导致该婴儿被永久跳过。
   - `ScheduleBabyProcessing`（`:79-89`）缺队列去重（仅查 `_processedBabies`），重复调用会重复入队。
   - **修复**：`ProcessSingleBirth` 改为返回 `bool`（成功才加入 `_processedBabies`），失败保留重试上限/过期；新增 `pendingIds` 集合防重复入队。（备注：`:129` `FindBirthPawns` 已合并为单次遍历，无需重复改。）
2. **【P2 · 中】`Source/MilkCum/Cumpilation/Common/HediffComps/HediffComp_FluidChange.cs:25-26, 61, 70-83`**：
   - 使用 `storedHediffs` + `storedDefs` 双平行列表按索引关联；`:61` `sexPart.GetPartComp().Fluid = storedDefs[i]` 缺 `i < storedDefs.Count` 与 `GetPartComp() != null` 检查，列表错位会直接抛异常。
   - **修复**：**直接改为单一 `List<FluidChangeRecord>`（`Hediff Part` + `SexFluidDef OriginalFluid`），本模未发布，无需保留旧存档双列表迁移逻辑。**

3. **【P1 · 严重】`Source/MilkCum/Cumpilation/Common/HediffComps/HediffComp_FluidAmountChange.cs:45, 55-59`**：
   - 添加时执行 `comp.partFluidMultiplier *= Props.multiplier`，移除时仅在 `Props.multiplier != 0f` 时乘以倒数恢复。若 `Props.multiplier == 0f`，移除后 `partFluidMultiplier` 会永久归零。
   - **修复**：未发布无需旧档迁移；直接改为记录原始倍率（`List<FluidAmountRecord>` 含 `Hediff part` + `float originalMultiplier`），移除时直接恢复（若同部位存在多个倍率 Hediff，按当前存活记录重算以免互盖）。
4. **【P2 · 中】`Source/MilkCum/Cumpilation/Common/Patch_TransferFluids_Unified.cs:24-35`**：
   - 5 个处理器（`Bukkake`、`GangbangBukkake`、`Cumflation`、`Stuffing`、`UpdateRecordAndGiveThoughts`）顺序执行且无异常隔离，任一环节抛异常会阻断后续全部步骤。
   - **修复**：保留确定性执行顺序，给每个独立步骤包一层 `try/catch` 并记录模块名与异常（涉及同一状态修改的需保持边界清晰）。

5. **【P2 · 中】`Source/MilkCum/Milk/Comps/CompMilkCumMilkable.Gather.cs:79-99, 114-126`**：
   - `DrainDualStore` 在 `:80` 先执行 `DrainForConsume(...)` 扣除乳池，到 `:98` 才调用 `AttributeChargeDrainToSides(...)`；后者（`:120, 125`）读取扣除后的实时 `GetFullnessForKey(...)` 当权重。若乳池刚被排空，各侧均退化为 `0.01f`，导致 `Charge` 扣量被均分到原本没奶的一侧（影响按侧分瓶与前/后奶统计）。
   - **修复**：在 `:79` 执行 `DrainForConsume` 前记录一份扣除前各侧水位快照，`AttributeChargeDrainToSides` 按快照算权重。（备注：双池 `Pool.cs:632-635` 已调用带 `out leakL, out leakR` 的重载并传给 `:881` `AbsorbMilkOverflow`，无需再改。）

## 16. [P3 · 第 4–5 轮收尾] 软引用保护 + 残留翻译键 + `妹汁` 剩余 5 处精确行号
- **软引用保护（全仓扫出 17 处 `GetNamed`，优先修无 `false` 的硬查）**：
  - `Source/MilkCum/Cumpilation/Cumflation/CumflationUtility.cs:75`：`DefDatabase<JobDef>.GetNamed("Cumpilation_OverflowingCumflation")` 改为 `GetNamedSilentFail` 并判空。
  - `Source/MilkCum/Milk/Helpers/PawnBodyUtilExtensions.cs:125`：`GetNamed(value.milkTypeDefName, true)` 改为 `GetNamedSilentFail` 并判空（防止存档移除奶源 mod 时报错）。
  - `Source/MilkCum/Milk/Data/Gene_MilkTypeData.cs:54`：`DefDatabase<GeneCategoryDef>.GetNamed("Milk")` 补 `false` / `GetNamedSilentFail` 与空值保护。
  - `Source/MilkCum/Core/MilkCumBootstrap.cs:39` 与 `Source/MilkCum/Milk/Helpers/Lang.cs:191, 197–199`：硬查 `"Milk"` / `"Age"` / `"GoJuice"` 建议统一收口 `DefOf` 或安全查询。
  - （全仓 `11,084` 张贴图路径核验 0 缺失。）
- **废弃 Keyed 键**：`Languages/ChineseSimplified/Keyed/lang.xml:1252-1253` 删除无用的 `MilkCum.FluidAccessExpandedBar`、`MilkCum.FluidAccessExpandedBarNoPill`（及英文对应键）。
- **渲染缓存清理（P3）**：`Source/MilkCum/Milk/Visuals/PawnRenderNode_LatexGloss.cs:25-68` 的静态 `GlossMaterialCache` 补 `ClearCache()`，并在读档/新开局清理点调用（与 `LatexApparelVisualCache` 对齐）。
- **右键强制补液（P3）**：`Source/MilkCum/Milk/WorkGivers/WorkGiver_LatexFurniture.cs:46` 将 `!pool.allowAutoRefuel` 改为 `!forced && !pool.allowAutoRefuel`（关自动补液时允许右键强制补一次）。
- **剩余 `妹汁` 5 处精确位置**：
  - `About/About.xml:100, 101`（Mod 管理器简介可见）与 `:73`（注释）
  - `LoadFolders.xml:25`（注释）
  - `Mods/Ideology/Defs/Precepts_MilkDiet_Roles_Ritual.xml:222`（注释）

- **构建发布门禁（P2）**：`Directory.Build.props:11-18` 当前默认 `-c 1.7` 无独立 `Release` 配置，缺 RJW 1.7 DLL 时会回退 1.6 并仅打印 `Message`。**已采纳**：新增开关属性（如 `-p:RequireRjw17=true`，并在发布检查/`PrePushCheck.ps1` 传入），在 `MilkCumCheckRjwFallback` 中缺 RJW 1.7 DLL 时直接 `<Error>` 中断构建；本地日常开发仍保留 1.6 fallback 提示。

## 18. [P2 · 后续收口] 将硬编码生理维持升级为统一轻量 XML `Comp` / 访问掩码（用户已全部采纳）
> 说明：`ad7ec6c2` 已做了硬编码初版，以下为**统一参数化 + 消除双套维护**的收口方案（不破坏旧存档）。

1. **震动器组 `CompProperties_VibratorEffects`**（替换 `VibratorPhysiologyMaintainHelper` 里的 `switch (linkedHediff.defName)` 硬编码，并补齐纯肛震动器的前列腺/塞具效果）：
   - XML 参数：`mammaryBoost`、`prostateBoost`、`lubricationBoost`、`plugAnus`（bool）。
   | `defName` | 中文名 | 部位 | `mammaryBoost` | `prostateBoost` | `lubricationBoost` | `plugAnus` |
   | --- | --- | --- | :---: | :---: | :---: | :---: |
   | `MilkCum_NippleVibrator` | 泌乳震动乳贴 | 乳房 | 轻度（沿用现行） | — | — | 否 |
   | `S16_WiredNippleVibrators` | 有线乳头跳蛋 | 乳房 | 轻-中（有线持续） | — | — | 否 |
   | `S16_Vibrator` | 震动器 | 阴道 | — | — | 中 | 否 |
   | `S16_WiredVibrator` | 有线震动器 | 阴道 | — | — | 轻-中（持续） | 否 |
   | `S16_WiredAnalVibrator` | 有线肛用震动器 | 后庭 | — | 轻-中（前列腺） | 轻 | 是 |
   | `S16_VibratorDouble` | 双震动器 | 阴道+后庭 | — | 轻 | 中-高 | 是 |
   | `S16_DoubleWiredVibrator` | 双头有线震动器 | 阴道+后庭 | — | 轻-中 | 中-高 | 是 |
2. **乳贴与乳环组 `CompProperties_NippleCoverEffects`**：统一覆盖 `S16_RoundStickers`、`S16_BlackStickers`、`S16_StickersC` 与 `S16_WoodenPins`、`S16_HeavyNippleRings`、`S16_NCA`、`S16_NCB`（参数：`leakReduction`、`painStim`、`comfortOffset`）。
3. **自家护理/乳饰组并入同套 `Comp`（消重）**：`Defs/ThingDefs/Apparel_FluidCare.xml`（8 件：`MilkCum_NursingPad`、`MilkCum_LactationStimBra`、`MilkCum_AbsorbentUnderwear`、`MilkCum_NippleRing`、`MilkCum_NippleBarbell`、`MilkCum_NippleClamp`、`MilkCum_NipplePastie`、`MilkCum_NippleVibrator`）合并进上述统一口径，消除 `MilkCum_` 与 `S16_` 双套维护。
4. **内裤与拘束链组**：`Apparel_Panties.xml`（`S16_MicroThong`、`S16_Thong`、`S16_HighThong`、`S16_BlackTape`）与 `Apparel_Bondage.xml`（`S16_ChainHarnessA`、`S16_NippleWristCuffs`）补轻量 `fluidLeakShield` / `latexCompatible`。
5. **后庭塞具分级组**：`AnalPlugSmall` / `AnalPlugMedium` / `AnalPlugLarge` / `AnalPlugExpandable` 补阶梯参数 `retentionBonus`、`stretchTarget`、`prostateBoost`。
6. **贞操具访问掩码（`CompProperties_ChastityAccess` 或 `DefModExtension`）**：`ChastityBelt`、`ChastityBeltO`、`ChastityCage` 配置 `blocksPenis`、`blocksVagina`、`blocksAnus`、`allowCatheter`，主面板与 `Patch_NanoSuitExclusiveGear` 改读字段。
7. **KCD 穿孔饰品差异化（可选）**：如要给 `Items_Jewelry.xml`（10 件）补效果，直接给 `KCD_Piercing_*` 的 **`HediffDef`** 挂轻量 `DefModExtension`，不给耗材物品挂 `Comp`。
   - （常规外衣/护甲与 `Armbinder`/`Blindfold`/`GagBall`/`GagRing`/`Legbinder` 保持原状，不强加 `Comp`。）
8. **其余高频硬编码热点（一并收口，不急着改的放低优先级）**：
   - **精液/配方 `defName ==`（优先）**：`Recipe_DonorSyringe_CopyDonor.cs:19–21, 27–28, 35, 41–43`（9 处）、`FluidRecipeExtender.cs:399, 409, 419, 743`（4 处）建议迁至 XML `DefModExtension`/标签。
   - **部位/塞具 `defName ==`（优先）**：`FluidInfusionUtility.cs:61, 65, 67, 69, 76, 278`（6 处：`Genitals`/`Bladder`/`Pelvis`/`Torso`/`Cumpilation_Apparel_Plug`）及 `PiercingEffectRules.cs`（5 处）。
   - **字符串模糊匹配（中/低）**：`KcdPiercingFluidAccessHelper.cs:72`（`EndsWith("_Botched")`）、`FluidAccessSnapshot.cs:1414`（`Contains("Milking")`）、`FamilyUtility.cs:115`（`Contains("Grand"/"Uncle"/...)` + 5 处 `case`）、`MeditationCalculator.cs:355, 357`（`Contains("Console"/"Computer")`）、`MultiGenerationDetector.cs`（3 处 `case`）、`FluidAccessSnapshot.cs`（3 处 `case`）。
   - **集中软引用字典（低）**：`GetNamedSilentFail` 全仓 234 处（集中于 `HediffComp_LatexAssimilation.cs` 23、`RjwGenesCompat.cs` 15、`EcoSocialHelper.cs` 10、`DubsBadHygieneCompat.cs` 9、`ChineseKinshipHelper.cs` 9），后续按模块抽成静态缓存字段减少拼错风险；跨 mod `AccessTools` 字符串反射（249 处）本身属软兼容常规写法，保持静态缓存即可。

## 19. [P3 · 已拆分独立文档] 成年同胞伴侣专属玩法（62 条 · 9 阶段 + `RJW-Genes` 软兼容附录）
- 已全部拆出为独立待办文件：`02-设计提案与待办/待办-成年同胞伴侣专属玩法.md`（与主修 bug 清单解耦，便于分阶段排期推进）。
