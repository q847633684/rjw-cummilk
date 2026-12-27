> **归档说明**：本文为历史只读快照，**严禁**当作活跃待办执行。现行真源见 `docs/PROGRESS.md`、`docs/reference/` 与根目录 `AGENTS.md`。

HEAD: a6a2b1ae | 更新时间: 2026-12-25 14:38

# 08 · Cursor 施工单（Batch 4 · 三腔室、通用同化、KCD/S16/孕期曲线、SiblingBond 与架构去重）

> **状态**：Batch 4 已完成，本文件只作施工记录。后续执行以 `01-总待办与执行顺序.md` 为准。  
> **目标执行器**：Cursor（模型：`Grok 4.7`）  
> **用法**：历史施工顺序为子批 **4A → 4B → 4C → 4D**。
> **基线状态**：
> - Batch 1（真实部位 `03` + `04`）与 Batch 2（三模块统一权限 + XML 手术总闸 + 删 5 旧文件）已完成并绿灯（0 warnings/0 errors，82/82 测试通过，446 XML 0 错，EN/ZH Keyed 1397/1397）。
> - 建议先完成 `07-Cursor施工单-Batch3-UI与收口.md` 后再启动本单（4A/4B 依赖 `Comp_PawnAnatomy` 与 `AnatomyRoutingMath`，目前均已就绪）。

---

## ⚠️ 红线约束（Grok 4.7 必读）

1. **`TreatWarningsAsErrors=true`**：零警告零错误。
2. **直接改源码**：严禁生成 `.patch` 文件。
3. **严禁重建 5 个旧权限文件**（`BreastAccess.cs` / `GenitalAccess.cs` / `PartAccessUtility.cs` / `CatheterControlDispatch.cs` / `BondageMilkingToils.cs`）。
4. **严禁添加 `rim.job.world.onahole`** 到 `About/About.xml`。
5. **EN / ZH Keyed 1:1**：新增或修改任何翻译键必须同时写入 `Languages/ChineseSimplified/Keyed/lang.xml` 和 `Languages/English/Keyed/lang.xml`。
6. **纯 C# 单测文件**（`AnatomyRoutingMath.cs` 等）不得引入 `Verse` / `RimWorld` / `HarmonyLib`。
7. **禁动目录/文件**：`协同工作/99-待手动删除/`、`协同工作/来自Cursor.md`、`协同工作/04-ChatGPT/`。
8. **不要手写 20+ 份重复的 `HediffDef`**（4B 必须用通用模板/动态字典存储各部位同化进度）。

---

## 子批 4A · 三腔室共享 XML `mL` 上限、`1:1:1` 供能、催化剂与 `13.4 / 13.7` 流速

### [x] 4A-1 三腔室绑定与 `Cumpilation` 共享 `mL` 上限（防双倍容量）
- **文件**：
  - `Source/MilkCum/Milk/Fluids/FluidInfusionUtility.cs`
  - `Source/MilkCum/Milk/Fluids/FluidPhysiologyUtility.cs`
  - `Source/MilkCum/Milk/Comps/HediffComp_FluidInfusion.cs`
  - `Source/MilkCum/Milk/Fluids/AnalSterileBagFlowUtility.cs`
  - `Source/MilkCum/Cumpilation/Cumflation/CumflationUtility.cs`
  - `Source/MilkCum/Cumpilation/Cumflation/StuffingUtility.cs`
  - `Source/MilkCum/Milk/Helpers/SemenInjectionHelper.cs`
  - `Source/MilkCum/Milk/Data/AnatomyRoutingMath.cs`（已定义 `MilkBottleMl=500`, `CumUnitMl=10`, `GirlCumUnitMl=5`）
- **硬规格**：
  1. 腔室容量直接从 `Comp_PawnAnatomy` / `AnatomyNodeDef` XML 读取，**严禁硬编码多套冲突上限**：
     - 膀胱 → 真实 `MilkCum_Bladder`：`0–1000 mL`
     - 直肠 → 真实 `MilkCum_Rectum`：舒适 `150–300 mL` / 上限 `400–500 mL`
     - 子宫 → `AnatomyNodeDef` `MilkCum_Node_Uterus`：非孕 `35–90 mL` / 上限 `100 mL`，孕期曲线最高 `5000 mL`
  2. **消除双容积冲突**：`Cumpilation_Cumflation`、`Cumpilation_Stuffing`、`SemenInjectionHelper` 与 `FluidInfusionUtility` 写入前必须检查**对应腔室当前总已占 `mL`（含奶 + 精 + 潮吹 + 尿 + 乳胶等全部液种）**，只允许写入 `maxCapMl - totalOccupiedMl`；杜绝「子宫同时装下 100 mL 奶 + 105% 精液膨胀」。
  3. **DBH 尿意对齐**：在 `Source/MilkCum/Compat/DubsBadHygieneCompat.cs` 中按 `1 尿意 = 10 mL` 对齐 `MilkCum_Bladder` 容量与排空。
  4. **通道节点不存液**：尿道/阴道/阴茎 `AnatomyNodeDef` 只提供 `flowCoeff`（男尿道 `0.8`、女尿道 `1.0`）与门禁计算，实际存液落到三腔室。

### [x] 4A-2 `1:1:1` 供能、活性催化剂与 `13.4 / 13.7` 流速口径
- **文件**：
  - `Source/MilkCum/Milk/Fluids/CatheterFlowUtility.cs`
  - `Source/MilkCum/Milk/Fluids/CatheterLinkUtility.cs`
  - `Source/MilkCum/Milk/Comps/Comp_PortableBreastPump.cs`（重点检查 `:448-449` 先存后路由顺序）
- **硬规格**：
  1. **废除直接转饱食度的「互哺导流」**：停用 `TryDivertMutualFeeding` 直接跳瓶补 `needs.food` 的捷径，所有液体一律走「导管灌入对方腔室 → 腔室吸收加饱食度」物理路线。
  2. **严禁吸收自身液体**：保留并强化 `CatheterLinkUtility.cs:429-431` 校验（`e.sourceProducer != pawn` 且非 `LivingLatex` 不吸收自身流体）。
  3. **`1:1:1` 统一换算**：`1 Nutrition = 1 同化血量 HP = 1 活性衣耐久`。
     - `同化 HP = (mL / unitMl) * ThingDef.Nutrition`（奶为主力供能）。
     - **精液 / 潮吹液活性催化剂**（**不要改动**原版 `ThingDef.Nutrition = 0.002`）：累计吸收满 **`10 mL`** 触发限时 Buff（持续 **`12 小时` / `30000` ticks**，同化速率 **`+15%`**，**可刷新不叠层**）。
  4. **按小时互传流速与吸收上限**（替代旧纯时间互绑被动 `1.7/h` 与导管白嫖 `0.16/天`）：
     - 默认：流速 **`100 mL/h`** ｜ 吸收 **`80 mL/h`**
     - 互绑（导管直连）：流速 **`300 mL/h`** ｜ 吸收 **`280 mL/h`**
     - 互绑 + 同床：流速 **`400 mL/h`** ｜ 吸收上限 **`480 mL/h`**（超额 `80 mL/h` 仅用于消化腔室内已有**对方**存液）
     - **互绑与互挂乳胶袋仍二选一互斥**（互挂袋沿用 `1.5×`）。
  5. **活性衣耐久与同化解耦**：常规自然磨损（默认日 `7%` / 满同化 `2.45%`）只管耐久与维修；穿戴活性衣推进同化时，**每天额外扣 `1` 点耐久 → 直接转 `1` 点同化 HP**（展示舱/乳胶床/强共振等不掉耐久时不触发）。
  6. **修 `Comp_PortableBreastPump.cs:448-449`**：先确认实际路由/送出后再计入共振池/同化加速池，不再从共鸣池重复支取饱食度。
  7. **纯逻辑单测**：在 `Source/MilkCum.Tests/AnatomyAndSideDrainTests.cs` 补测共享 `mL` 剩余空间、`10 mL / 12h / +15%` 催化剂阈值、默认/互绑/同床流速常数（放纯函数进 `AnatomyRoutingMath.cs`）。

---

## [x] 子批 4B · 通用同化模板（`05` 模块二 + `13.7` 独立同化 + `13.8 #4`）

- **文件**：
  - `Source/MilkCum/Milk/Comps/HediffComp_LatexAssimilation.cs`（清理旧静态部位硬编码，重点锚点 `:276-277`, `:1043-1210`, `:1342-1346`, `:1430`, `:1671-1690`）
  - `Defs/HediffDefs/Hediffs_LatexAssimilation.xml`
  - `Defs/LatexAssimilationCostDefs/LatexAssimilationCosts.xml`
  - `Source/MilkCum/Milk/Fluids/CatheterLinkUtility.cs`（移除 `:502-524` `TryNudgeAssimilation` 直接改 `cachedOverallProgress`）
  - `Source/MilkCum/Milk/Fluids/FluidInfusionUtility.cs`（`:476-505` 按真实部位/节点查同化进度）
  - `Source/MilkCum/Milk/Buildings/Building_LatexBed.cs`
  - `Source/MilkCum/Milk/Buildings/Building_LatexPool.cs`
  - `Source/MilkCum/Milk/Recipes/Recipe_CleanseLatexAssimilation.cs`
- **硬规格**：
  1. **动态键进度字典（禁止新建 20+ 份 `HediffDef`）**：
     - 覆盖 6 个真实部位（`BodyPartRecord` defName 或 partIndex 键）+ `Comp_PawnAnatomy` 当前激活的全部 `(AnatomyNodeDef.defName, parentLoadID)`。
     - 存档字段使用 `Scribe_Collections.Look(ref ..., LookMode.Value, LookMode.Value)`（旧档缺键默认 `0f`）。
  2. **父 → 子解锁**：父部位达 **`99.9%`** 解锁子部位推进；同级按剩余血量比例并行，溢出预算顺延到下一层；分母按激活部位 `GetMaxHealth` + `AnatomyNodeDef.maxHp` **动态求和**（不写死天数）。
  3. **不可再生器官跳过**：`HandleTubeRegrowthTick` 显式检查 `AnatomyNodeDef.canRegrow`（跳过 `MilkCum_Node_Hymen` 处女膜）。
  4. **稳固门槛与各渠道速率**：
     - `>= 0.25` 不衰减；`< 0.25` 未维持每天掉 **`0.04`** 进度。
     - 泡同化管：**`8.0/h`**（注入状态 `1.15×`）；乳胶池（仅躯干皮肤）：**`5.0/h`**（扣池液）；双人互动脉冲：**`8/次`**（1 天冷却）。
  5. **收口绕路**：删除 `CatheterLinkUtility.TryNudgeAssimilation` 中直接写 `ctrl.cachedOverallProgress` 的旧写法，统一走 `HediffComp_LatexAssimilation` 正式推进接口。
  6. **权限查自身部位（`13.8 #4`）**：`FluidInfusionUtility.cs:476-505` 取消 `Urethra` / `Bladder` / `Head` 回退查全身总进度；双性角色按对应真实部位/节点分开查。
  7. **健康 UI 防刷屏**：同化 Hediff 的 `CompTipStringExtra` 默认只显示总结与前若干进行中项，其余折叠/汇总计数。

---

## 子批 4C · KCD 穿孔迁移、S16 敏感度、视觉与孕期子宫曲线（`05` 模块五/六/七/八）

### [x] 4C-1 KCD 穿孔与饰品迁至真实左右乳头 + `AnatomyNodeDef`
- **文件**：
  - `Source/MilkCum/KCD/Recipe_CosmeticSurgery.cs`（`:36-62`, `:117-155`）
  - `Source/MilkCum/KCD/Recipe_CosmeticRemoval.cs`（**真 Bug**：`:30` `FindTarget(pawn)` 和 `:62` 忽略传入的 `BodyPartRecord part`！）
  - `Source/MilkCum/KCD/CompJewelryInstall.cs`（`:216` 硬编码 `"Chest"`）
  - `Source/MilkCum/KCD/ChainInstallHelper.cs`
  - `Source/MilkCum/KCD/KcdPiercingFluidAccessHelper.cs`
  - `Integrations/KCD/Defs/RecipeDefs/Recipes_Piercings.xml`、`Recipes_Removal.xml`、`Recipes_JewelryInstall.xml`
- **硬规格**：
  1. **修复 `Recipe_CosmeticRemoval.FindTarget` 误拆对侧 Bug**：改为 `FindTarget(Pawn pawn, BodyPartRecord part)`，优先精确匹配 `hediff.Part == part`；仅在无精确匹配时按兼容性回退。
  2. 乳头穿孔锚点从 `"Chest"` 迁移至真实 `MilkCum_LeftNipple` / `MilkCum_RightNipple`（兼容已有 `MergeNippleSide` 旧档 Hediff）。
  3. 下身/肛周穿孔绑定对应 `AnatomyNodeDef`，刺激收益与新鲜穿孔愈合速率乘对应节点 `sensitivity`。
  4. **`12.8` / `12.9 #3` 未愈合穿孔 × 关口开泵联动**：新鲜穿孔未愈合时若强行关口并开启该部位泵，暂停伤口愈合，并发送一次轻提示（`Messages.Message` / 卡片提示，EN+ZH Keyed）；未上锁时自主 AI 不主动关口开泵。

### [x] 4C-2 S16 振动器、机械与溢出视觉对齐
- **文件**：
  - `Source/MilkCum/Milk/Helpers/VibratorPhysiologyMaintainHelper.cs`
  - `Source/MilkCum/RJW/FuckMachine/Building_FuckMachine.cs`、`FuckMachineTankInject.cs`
  - `Source/MilkCum/Cumpilation/` 溢漏/颜射/封堵相关文件
- **硬规格**：
  1. 振动器刺激收益乘对应 `AnatomyNodeDef`（阴蒂/阴道/前列腺）或真实 `MilkCum_Rectum` 的 `sensitivity`。
  2. 炮机灌液 `FuckMachineTankInject.cs` 严格遵守 4A 的三腔室共享 XML `mL` 上限。
  3. 核验 `Bukkake` / `SealCum` 封堵与视觉层在 6 真实部位下无空引用、无错位。

### [x] 4C-3 孕期子宫容积曲线与双侧性腺缺损联动
- **文件**：
  - `Source/MilkCum/Milk/Fluids/GenitalStateSync.cs`
  - `Source/MilkCum/Milk/Comps/Comp_PawnAnatomy.cs`
  - `Source/MilkCum/Milk/HarmonyPatches/Patch_Hediff_BasePregnancy.cs`（搜索确认路径）
- **硬规格**：
  1. 子宫容量曲线按孕期进度平滑从非孕 `35–90 mL`（上限 `100 mL`）插值到足月 **`5000 mL`**。
  2. 依据 `Comp_PawnAnatomy` 节点状态：双侧卵巢/输卵管缺损 → 降低/归零受孕能力；双侧睾丸/输精管缺损（含结扎）→ 停止产精输送（保留前列腺液/基础外观语义）。

---

## 子批 4D · SiblingBond 修复与增强（`13.1–13.3, 13.5, 13.6, 13.9`）+ 架构去重（`14.1, 14.3, 14.5`）

### [x] 4D-1 `13.1` 修复 `Defs/HediffDefs_SiblingBond.xml` 属性正负号写反
- **文件**：`Defs/HediffDefs_SiblingBond.xml`
- **精确改动**：
  - `:11` `MilkCum_SiblingCoSleepEase`：`restFallFactorOffset` `0.05` → **`-0.05`**（降低疲劳消耗）
  - `:76` `MilkCum_TwinContractMark`：`MentalBreakThreshold` `0.04` → **`-0.04`**（更不易精神崩溃）
  - `:113` `MilkCum_SiblingTraitEcho`（Stage 1）：`MentalBreakThreshold` `0.03` → **`-0.03`**
  - `:117` `MilkCum_SiblingTraitEcho`（Stage 2）：`MentalBreakThreshold` `0.05` → **`-0.05`**

### [x] 4D-2 `13.2` 修复 `ExitMap` Postfix 里离图提示失效
- **文件**：`Source/MilkCum/Milk/SiblingBond/Patch_SiblingBondExpansion.cs`（`:80-86`）
- **具体改法**：`Pawn.ExitMap` 完成后 `__instance.Map` 已为 `null`，导致 `partner.Map != __instance.Map` 恒提前返回。新增 `[HarmonyPrefix]` 用 `out Map __state`（或按 `Map` 状态传递）在离图前捕获原地图，Postfix 中改为判断 `partner.Spawned && partner.Map == __state && !partner.Destroyed`。

### [x] 4D-3 `13.3` 对齐 `DeepEmpathyEnabled` 开关与互锁豁免
- **文件**：
  - `Source/MilkCum/Milk/SiblingBond/SiblingBondState.cs:66-72`
  - `Source/MilkCum/Milk/SiblingBond/SiblingExclusivityHelper.cs:31`
  - `Source/MilkCum/Milk/HarmonyPatches/Patch_SiblingBondHooks.cs`
- **具体改法**：
  1. `DeepEmpathyEnabled(Pawn a, Pawn b)` 尊重用户开关（不要恒返回 `rec.deepEmpathy || rec.twinContract`）。
  2. 对齐 `MutualLockUnlockGate` 与 `SiblingExclusivityHelper` 对「互持全息钥放行医疗/脱衣」的豁免口径。

### [x] 4D-4 `13.5` / `13.6` / `13.9` 三档关系分层与成年同胞健康增强
- **文件**：`TwinBondUtility.cs`、`HediffComp_TwinBond.cs`（**顺手删掉 `:9-12` 空 `CompPostTick` 覆写！** 改用 `CompPostTickInterval(ref float, int delta)`）、`SiblingBondAdultExtrasHelper.cs`、`SiblingBondState.cs`
- **硬规格**（全成年门槛 `AdultMinYears = 18f`，尊重 `allowSiblings` 开关）：
  1. **追赶式同步同化（`13.5`）**：成年同胞互绑双方进度不等时，合并两人增量集中加给落后方（如 A=30%, B=50% → A+2, B+0）；追平后各自 +1。全身同化推进 + 去除未满同化负面 + 保留伴侣尿液吸收。
  2. **痛感分担（`13.6 #1`）**：`DeepEmpathyEnabled` 开启、同房且一方痛感明显偏高时，提供可开关的轻量痛感匀平（避免伤员痛晕）。
  3. **专属照护加成 & 同床恢复拉齐（`13.6 #2–3`）**：亲自包扎/喂液给予小幅治疗质量或愈合加成；同床睡眠时疲劳/轻伤较重方恢复小幅加快。
  4. **亲缘梯度与基因/免疫联动（`13.9`）**：全同胞系数最高（半同胞/远亲递减），微调同步同化/同床恢复/痛感分担；免疫抗体传播双刃剑；共同正/负基因特质轻微共鸣（加可选 ModSettings 开关，不卡主线）。

### [x] 4D-5 `14.1` 合并双份配对键与同房分离计时
- 保持配对键唯一且稳定（无序/有序语义一致），补齐 `!Spawned || Dead` 清理与 `EmTransientCache.ClearAll()` 切档复位。

### [x] 4D-6 `14.3` 合并世代计算 + 共享带缓存血缘底座
- 世代公式统一为：`非血亲 -> 0`，`血亲 -> clamp(max(母, 父) + 1, 1, 3)`。
- 保留 `allowSelf`、空引用、死亡校验参数与 Biotech/RJW 双模组兼容。
- **严禁**把全血亲与 `SiblingBondUtility.IsSiblingRelation` 强行压平，**严禁**拿 `ChineseKinshipHelper` 中文称谓反推底层逻辑。

### [x] 4D-7 `14.5` ACI 血统基因双补丁一致性（统一保留第三代）
- **文件**：
  - `Source/MilkCum/ACI/Compat/RimJobWorld/RJWGeneInheritancePatches.cs`
  - `Source/MilkCum/ACI/Patches/Harmony/GeneticPatches.cs`
  - `Source/MilkCum/ACI/Systems/Genetics/InheritanceCalculator.cs`（`:45` 清理遗留 TODO）
- **具体改法**：
  1. 两边在清空旧血脉/近亲基因前，**统一扫描完整基因列表**，只要存在 `ACI_Strong_Blood_Gen3` 或 `ACI_Inbred_Gen3` 就直接保留并跳过重抽（修复 `RJWGeneInheritancePatches.cs:39` 只看第一个 `preexistingGene == null` 的漏判）。
  2. 没有第三代基因时才调 `InheritanceCalculator.GetBloodlineGeneToAssign(...)`。
  3. 对齐 RJW 路径写入 `HediffComp_ACI_Bloodline.inheritedBloodlineGene`（若存在对应 Comp）。

---

## ✅ 每个子批完成后统一验证命令

```powershell
dotnet build Source\MilkCum\MilkCum.csproj -c 1.7 --no-restore
dotnet test Source\MilkCum.Tests\MilkCum.Tests.csproj --no-restore
$bad = 0
Get-ChildItem -Path Defs,Patches,Integrations,Languages,About -Recurse -Filter '*.xml' | ForEach-Object {
  try { [void][xml](Get-Content -Raw -Encoding UTF8 $_.FullName) } catch { $bad++; Write-Output "XML ERR: $($_.FullName): $($_.Exception.Message)" }
}
Write-Output "XML_ERRORS=$bad"
[xml]$zh = Get-Content -Raw -Encoding UTF8 'Languages\ChineseSimplified\Keyed\lang.xml'
[xml]$en = Get-Content -Raw -Encoding UTF8 'Languages\English\Keyed\lang.xml'
Compare-Object ($zh.LanguageData.ChildNodes | Where-Object NodeType -eq Element | ForEach-Object Name) ($en.LanguageData.ChildNodes | Where-Object NodeType -eq Element | ForEach-Object Name)
```
