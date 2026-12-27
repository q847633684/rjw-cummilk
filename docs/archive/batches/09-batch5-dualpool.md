> **归档说明**：本文为历史只读快照，**严禁**当作活跃待办执行。现行真源见 `docs/PROGRESS.md`、`docs/reference/` 与根目录 `AGENTS.md`。

HEAD: a6a2b1ae | 更新时间: 2026-12-25 14:38

# 09 · Cursor 施工单（Batch 5 · 双池路线 A 重构 + 7 项 Bug 修复 + 5 大玩法）

> **状态**：Batch 5 已完成，本文件只作施工记录。后续执行以 `01-总待办与执行顺序.md` 为准。  
> **目标执行器**：Cursor（模型：`Grok 4.7`）  
> **已拍板决策**：**路线 A（上游深层储备 `Charge` → 下游独立左右乳池）** ＋ **5 个玩法点子全部采纳**。  
> **用法**：历史施工顺序为先 **子批 5A**，再 **子批 5B**。
> **基线状态**：Batch 1（真实左右乳 `03` + 生殖 `04`）与 Batch 2（统一权限 + XML 手术总闸 + 删 5 旧文件）已完成并绿灯（0 warnings/0 errors，82/82 测试通过，446 XML 0 错，EN/ZH Keyed 1397/1397）。

---

## ⚠️ 红线约束（Grok 4.7 必读）

1. **`TreatWarningsAsErrors=true`**：严禁任何未使用变量/字段/using/警告。
2. **直接改本地源码**：严禁生成 `.patch` 文件。
3. **纯 C# 测试文件保持兼容**：`DualMilkStoreMath.cs`、`LactationPoolState.cs`、`QualityPoolDrainMath.cs` 被 `Source/MilkCum.Tests/MilkCum.Tests.csproj` 直接链接编译，不要往里引入 `Verse` / `RimWorld` / `HarmonyLib`（保留它们原本仅用的 `System` / `UnityEngine` 数学依赖）。
4. **EN / ZH Keyed 1:1 严格对齐**：每次新增翻译键必须同时写入 `Languages/ChineseSimplified/Keyed/lang.xml` 和 `Languages/English/Keyed/lang.xml`。
5. **严禁重建 5 个旧权限文件**；**严禁添加 `rim.job.world.onahole`**；**禁动** `协同工作/99-待手动删除/`、`协同工作/来自Cursor.md`、`协同工作/04-ChatGPT/`。
6. **核心守恒不变量（绝对不能破）**：
   - **零双倍扣粮**：任何从 `Charge` 转移到左右乳池的奶量，**已经**在灌充 `Charge` 时付过饱食度，转入乳池时**绝不能**再计入 `actualProduced` 重复扣 `Need_Food`！
   - **零跨侧液流瞬移**：左右两池物理完全隔离，左满不再倒进右，左奶种绝不污染右奶种；神经（催产素喷乳反射 `R`）可以跨侧伴随触发。
   - **零 `SingleSideOnly` 串侧**：单侧挤奶只允许记入并抽取目标侧，`drainedKeys` / `drainedAmounts` 不得混入对侧。

---

## 子批 5A · 路线 A 核心重构 ＋ 7 项实查 Bug 全修复

### [x] 5A-1 消除 `Charge` 满后 `pendingAddedNutritionCredit` 漏水扣粮
- **文件**：
  - `Source/MilkCum/Milk/Helpers/LactatingAddedNutrition.cs`（`:15-24`）
  - `Source/MilkCum/Milk/Comps/CompMilkCumMilkable.Pool.cs`（`:136-216`）
  - `Source/MilkCum/Milk/Comps/CompMilkCumMilkable.cs`（`PostExposeData`）
- **问题**：原 `ComputeEffective` 只要「双库未同时满」就按原版全额 `AddedNutritionPerDay` 预扣饱食度，`pendingAddedNutritionCredit` 只有 `0.05f` 硬顶且不存档；小胸/高压慢产角色在 `Charge` 满后持续白扣饿度。
- **具体改法**：
  1. **核心改动（路线 A 上下游分工）**：`LactatingAddedNutrition.ComputeEffective(lact, vanillaBase)` 改为**只看 `Charge` 自身是否已满**：
     ```csharp
     float full = lact.Props?.fullChargeAmount ?? 1f;
     if (lact.Charge >= full - 1e-4f) return 0f;
     ```
     含义：`Charge`（上游深层储备）只在**自身正在灌充**时收取原版常驻营养费；`Charge` 一旦满槽立刻停收，绝不再借着乳池未满而无限漏水！
  2. 在 `CompMilkCumMilkable.cs` 的 `PostExposeData` 中把 `pendingAddedNutritionCredit` 存入存档（`Scribe_Values.Look(ref pendingAddedNutritionCredit, "MilkCum.PendingAddedNutritionCredit", 0f);`），防止读档丢信用额度；`ClearPools()` 中维持清零。

### [x] 5A-2 实现「上游 `Charge` → 下游左右乳池」按需缓释/激增补水（零双扣粮）
- **文件**：
  - `Source/MilkCum/Milk/Comps/CompMilkCumMilkable.Pool.cs`
  - `Source/MilkCum/Milk/Comps/HediffComp_MilkCumLactating.cs`
  - `Source/MilkCum/Milk/Data/DualMilkStoreMath.cs`
- **具体改法**：
  1. 在 `DualMilkStoreMath.cs` 新增纯函数 `ComputeChargeReleaseAmount(float chargeNutrition, float roomPoolUnits, float perUnit, bool nonFood, float maxReleasePoolUnits)`，返回 `(float chargeUsed, float poolAdded)`，严格保证 `chargeUsed <= chargeNutrition` 且 `poolAdded <= roomPoolUnits`。
  2. 在 `CompMilkCumMilkable.Pool.cs` 新增内部方法 `float TransferChargeToBreastPools(IReadOnlyList<BreastPoolEntry> entries, float adaptMult, int deltaTicks, HediffComp_MilkCumLactating lact)`：
     - 遍历有效侧，找出当前填充比 **`< 0.80f`** 基础容量的侧；
     - 基础缓释速率：每小时每侧约 **`0.06` 池单位**（`deltaTicks / 2500f` 缩放）；若该侧有喷乳反射 `letdown > 0.1f`，速率提高至最高 `3×`；
     - **保护单侧特殊奶种**：若某侧有自定义奶种覆写（`BreastSideOverride` 指定了非默认奶种且营养与默认不同），按目标侧 `perUnit` 或跳过自动混入（保持单侧特殊奶纯净）；
     - 把实际转入总量 `transferredPool` 单独记录，**不加入 `actualProduced`**（调用 `UpdateMilkPools` 时：`float actualProduced = Mathf.Max(0f, (leftFullness + rightFullness) - beforePoolTotal - transferredPool) + nutritionOverflowTotal;`），彻底杜绝双倍扣粮！
  3. 在 `UpdateMilkPools` 中：**在常规进水前或进水后调用 `TransferChargeToBreastPools`**（推荐在 `beforePoolTotal` 快照之后、常规 `TickGrowth` 之前执行，确保 `transferredPool` 被准确减去）。

### [x] 5A-3 左右双池完全独立进水/撑大/溢漏（消灭跨侧倒水）
- **文件**：
  - `Source/MilkCum/Milk/Data/LactationPoolState.cs`（`:53-111`）
  - `Source/MilkCum/Milk/Comps/CompMilkCumMilkable.Pool.cs`（`:600-665`）
  - `Source/MilkCum.Tests/LactationPoolStateTests.cs`
- **问题**：原 `LactationPoolState.TickGrowth` 左满后把 `flowLeftPerTick` 加到右乳，且两侧未同时满基础容量时不许撑大。
- **具体改法**：
  1. 在 `LactationPoolState.TickGrowth` 中（保留旧静态签名避免破坏外部，或同步更新单测预期——**推荐直接按新语义改写 `TickGrowth` 并更新 `LactationPoolStateTests.cs`，加注释说明已按路线 A 改为左右独立**）：
     - 左乳独立调用 `SingleBreastTickGrowth(leftFullness, flowLeftPerTick, leftBaseCap, stretchCapLeft)` → 写回 `leftFullness` 与 `leakLeft`；
     - 右乳独立调用 `SingleBreastTickGrowth(rightFullness, flowRightPerTick, rightBaseCap, stretchCapRight)` → 写回 `rightFullness` 与 `leakRight`；
     - `return leakLeft + leakRight;`。
  2. 彻底移除「左溢倒右」「两侧同满才撑大」的跨侧耦合逻辑。
  3. 同步检查 `CompMilkCumMilkable.Pool.cs:625-645` 的 `count == 2` 分支：每一侧单独计算 `ApplySingleOverflowTraits` / `SingleOverflowForNutrition`。

### [x] 5A-4 `DrainDualStore` 改为「外部只抽真实乳池 + 抽干时仅向目标侧按需激增补水」+ 修 `SingleSideOnly` 串侧 + 修停药粘滞折损
- **文件**：`Source/MilkCum/Milk/Comps/CompMilkCumMilkable.Gather.cs`（`:41-155`）
- **具体改法**：
  1. **外部永不直接拆分 `Charge` 到无关对侧**：
     - 第一步：先走 `DrainForConsume(poolWant, drainedKeys, ignoreBreastLock: true, drainedAmounts, countAsEmptying: false, recordSessionDrain: recordSession, sideOptions: sideOptions)` **只从真实左右乳池抽**。
     - 第二步：若乳池抽完仍欠 `stillNeededPool > DualMilkStoreMath.Epsilon` 且 `lact.Charge > DualMilkStoreMath.Epsilon`：
       - 计算本次要从 `Charge` 释放的激增池量（**仅补给本次实际抽取的目标侧！**）：
         - 若 `sideOptions.SingleSideOnly` 为真，则目标侧只有 `onlyKey` 这一侧，激增释放只记入 `onlyKey`（**绝对禁止调用 `AttributeChargeDrainToSides` 分摊给对侧！**）；
         - 否则按 `drainedKeys`（本次确实被抽到的侧；若原本全空则按 `sideOptions.SidePreference` 选择的有效侧）记录；
       - 从 `lact.DrainChargeNutrition(...)` 扣除对应营养。
  2. **修复停药粘滞折损乘在 `want` 上失效的问题（`:46-47`）**：
     - **删除** `want = LactationPhysiologyMath.ApplyWithdrawalDrainEfficiency(want, InPostDrugWithdrawalWindow);`。
     - 改为计算「本次最多可抽走的库存比例上限」：
       ```csharp
       float availablePoolEq = DualMilkStoreMath.TotalPoolEquivalent(charge, pool, perUnit, nonFood);
       float maxDrainable = LactationPhysiologyMath.ApplyWithdrawalDrainEfficiency(availablePoolEq, InPostDrugWithdrawalWindow);
       float wantPoolEq = (wantIsNutrition && !nonFood && perUnit > DualMilkStoreMath.Epsilon) ? want / perUnit : want;
       float cappedPoolEq = Mathf.Min(wantPoolEq, maxDrainable);
       ```
       效果：大 `want`（机器/手挤排空）在停药期确实只能抽走一部分存量，余量粘在池里；婴儿小口喝奶（`wantPoolEq < maxDrainable`）不再被无辜克扣！

### [x] 5A-5 统一 4 处漏网抽取点 + 修复应急回吸收漏抽 `Charge` + 对齐 UI 显示
1. **统一 4 处漏网 `DrainForConsume` → `DrainDualStore`**：
   - `Source/MilkCum/Compat/OnaholeCompat.cs:244`（注释已写双库，实际错调了 `DrainForConsume`）
   - `Source/MilkCum/Milk/Ideology/RitualOutcomeEffectWorker_MilkCum_MilkingCeremony.cs:38`
   - `Source/MilkCum/Milk/MentalStates/MentalState_UncontrolledVent.cs:104`
   - `Source/MilkCum/Milk/Helpers/LactationSocialHelper.cs:532`
   （全部保留原有 `ignoreBreastLock` / `countAsEmptying` / `drainedKeys` 参数，切换为 `wantIsNutrition: false`。）
2. **修复 `TryDrainEmergencyHungerReabsorb` 漏抽 `Charge`**（`Source/MilkCum/Milk/Comps/CompMilkCumMilkable.Pool.cs:285-312`）：
   - 先抽真实乳池 `DrainForConsume(toDrain, ignoreBreastLock: true, countAsEmptying: false)`；
   - 若 `drained < poolNeeded` 且 `Charge` 仍有存量，直接调用 `lact.DrainChargeNutrition(...)` 补齐剩余营养缺口，并折算回池当量返回累加进 `reabsorbedThisStep`。
3. **对齐括号与悬停文案**（`Source/MilkCum/Milk/Comps/HediffComp_MilkCumLactating.cs:486-558, :676`）：
   - 括号保持显示真实乳池水位 `Fullness / maxFullness`（这是直观的乳房充盈度）；
   - 在悬停文案 `TipDualStore` 行明确标出：**「乳池：X ｜ 深层储备：Y（当量 Z） ｜ 合计：W」**（更新 EN/ZH Keyed 或复用已有 3 参数格式补齐说明），避免玩家看到括号 `0%` 却可挤奶时误以为是 bug。
   - **预计产瓶数**（`:558` `estiItems`）改为读取 `TotalPoolEquivalent()`（与 `IsMilkReadyToGather` 口径一致）。

---

## 子批 5B · 5 大玩法点子全部落地 ＋ 单元测试

### [x] 5B-1 玩法 1 · 前奶 / 后奶分层（Foremilk / Hindmilk）
- **纯数学**：在 `Source/MilkCum/Milk/Data/DualMilkStoreMath.cs` 新增：
  ```csharp
  /// <summary>返回 0（纯前奶）.. 1（纯后奶）。前 50% 高水位偏前奶，低 35% 偏后奶。</summary>
  public static float ComputeHindmilkRatio(float fillRatioBefore, float fillRatioAfter)
  {
      float avg = Mathf.Clamp01(0.5f * (fillRatioBefore + fillRatioAfter));
      return Mathf.Clamp01(Mathf.InverseLerp(0.65f, 0.25f, avg));
  }
  ```
- **物品盖章与合堆**：
  - `Source/MilkCum/Milk/Comps/CompProperties_ShowProducer.cs` 新增字段 `public float hindmilkRatio = -1f;`（`-1` 表示未记录/非人乳；`0..1` 表示前→后奶），写入 `PostExposeData`。
  - 在 `PreAbsorbStack`（若本 Comp 尚未覆写则补上）按 `stackCount` 加权合并 `hindmilkRatio`（避免前奶+后奶合堆失真）。
  - 在 `TransformLabel` / `CompInspectStringExtra` 中：若 `hindmilkRatio >= 0f && hindmilkRatio <= 0.20f` 标注 `前奶`（`Foremilk`）；若 `hindmilkRatio >= 0.65f` 标注 `后奶`（`Hindmilk`）。EN/ZH 1:1 新增 Key。
  - 在 `CompMilkCumMilkable.Gather.cs` 产瓶处计算并写入 `show.hindmilkRatio`（按抽取前后 `fullness / baseCap` 算）。
- **玩法效果**：
  - **前奶**（`<= 0.20f`）：在 `PostIngested` 中若已启用 DBH，额外恢复 `+35%` 口渴值（`DubsBadHygieneCompat` 提供轻量方法）。
  - **后奶**（`>= 0.65f`）：在 `PostIngested` 及 `Breastfeed.cs` 中给予最多 **`+20%` 实际营养恢复**（按 `hindmilkRatio` 线性插值 `1.0 → 1.2`），并对婴儿/幼儿附加正向心情记忆 `MilkCum_HindmilkSatisfied`（EN/ZH 1:1 新增 `ThoughtDef` 与翻译）。
  - 预留 `GetHindmilkBonus(Thing milk)` 静默工具给奶酪/黄油加工（`FluidRecipeExtender` 若易接入则给优质概率/产量小加成）。

### [x] 5B-2 玩法 2 · 单侧偏心喂养与不对称组织适应
- **文件**：
  - `Source/MilkCum/Milk/Comps/CompMilkCumMilkable.cs`（`:243`, `:488`, `:516`, `:1064-1108`）
  - `Source/MilkCum/Milk/Comps/CompMilkCumMilkable.Pool.cs`（`:35-60`）
- **具体改法**：
  1. 新增 `private Dictionary<string, float> capacityAdaptationBySide;` 并在 `PostExposeData` 保存；旧档载入若字典空且旧标量 `capacityAdaptation > 0f`，按现有 `entries` 容量比例迁移进字典（保持 `CapacityAdaptation` 只读属性返回字典之和）。
  2. 新增 `public void AddSideCapacityAdaptation(string key, float amount)`（钳制到单侧 `GetAdaptationCapacityCap(entry.Capacity)`）；保留 `AddCapacityAdaptation(float amount)` 按比例分摊给所有有效侧。
  3. 池更新时每侧根据**自身**满度压力 `P_side` 与近期排空频率独立增减自己的 `capacityAdaptationBySide[key]`；长期只挤/只吸左乳，左乳容量会明显大于右乳，右乳则走原有 `GetSideWeaningFlowRatio(key)` 温和回乳。

### [x] 5B-3 玩法 3 · 双侧催产素伴随喷乳反射（物理隔离、神经连通）
- **文件**：`Source/MilkCum/Milk/Comps/HediffWithComps_MilkCumLactating.cs`（搜索 `OnGatheredLetdownByKeys`）
- **具体改法**：
  1. 当抽挤/吸吮 `sideKey` 提升 `letdownReflexByKey[sideKey]` 时，找出同一 `PairIndex` 的对侧 `otherKey`（若存在且未缺失）：
     - 对侧同步获得 **`40%` 伴随喷乳反射增量**（`delta * 0.4f`）。
  2. **高水位伴随渗奶爽点**：若触发伴随反射时，对侧当前填充比 **`>= 0.85f`**（相对适应后基础容量），且未被密封阻挡外泄，调用 `milk.DepositOverflowFilth(PoolModelConstants.OverflowFilthThreshold * 0.35f, applyWetShirt: true)`（自动经过乳垫/湿衣系统吸收）。

### [x] 5B-4 玩法 4 · 水位 × 设备闭环（高压快挤 + 低水位强榨「追奶 Power Pumping」）
- **文件**：
  - `Source/MilkCum/Milk/Jobs/`（手动挤奶速率处，搜 `JobDriver_Milk` / `CompMilkCumMilkable.Gather`）
  - `Source/MilkCum/Milk/Comps/Comp_PortableBreastPump.cs`（`:200-260`）
  - `Source/MilkCum/Milk/Comps/Comp_NanoBodysuit.cs`（内置胸泵 Forced tick）
- **具体改法**：
  1. **高水位快挤**：当目标侧处于撑大区（`fullness > baseCap`）时，手动挤奶 / 吸吮速度乘 **`1.20f`**。
  2. **低水位强榨（追奶 Power Pumping）**：当便携泵或内置胸泵处于 **Forced 档** 且被抽侧填充比 **`< 0.15f`** 时：
     - **不白嫖免费奶量**；
     - 转为微量追奶：`lact.NotifySuckStimulus(0.05f)`、`milk.AddSideCapacityAdaptation(sideKey, 0.002f)`（按小时缩放）、微增 `weaningReserveDays`；
     - 代价：提高该侧受控炎症脉冲 `lact.AddInflammationPulse(0.012f)`（按小时缩放），并给轻微提示/Tooltip 注明「低水位强榨触发追奶（有乳腺炎风险）」（EN/ZH Keyed）。

### [x] 5B-5 玩法 5 · 母性应激喷乳（Emergency Maternal Letdown）
- **文件**：
  - `Source/MilkCum/Milk/Comps/CompMilkCumMilkable.cs`（新增 `int lastEmergencyLetdownTick = -1;` 存档字段，12 小时冷却 = `30000` ticks）
  - `Source/MilkCum/Milk/HarmonyPatches/Breastfeed.cs`（`:340-379` `GreedyConsume_Prefix`）
  - `Defs/ThoughtDefs/`（新增 `MilkCum_MaternalEmergencyLetdown`）+ EN/ZH Keyed
- **具体改法**：
  1. 在 `GreedyConsume_Prefix` 中，当 `drainedNutrition < nutritionWanted * 0.5f` 且满足全部条件：
     - 调用方是正在哺乳的母亲喂养自己亲生/收养婴儿（检查 `baby.relations.DirectRelationExists(PawnRelationDefOf.Parent, mother)` 或 `mother.GetParents()` / 当前 `JobDriver_Breastfeed` 目标）；
     - 母亲 `mother.needs?.food != null && mother.needs.food.CurLevel > 0.25f`；
     - 冷却已过（`lastEmergencyLetdownTick < 0 || Find.TickManager.TicksGame - lastEmergencyLetdownTick >= 30000`）。
  2. 触发应急喷乳：
     - 计算救急缺口 `needNut = Mathf.Min(nutritionWanted - drainedNutrition, 0.35f)`；
     - 从母亲饱食度扣除 `needNut * 1.5f`（钳制保持至少 `0.15f` 不直接饿死）；
     - 把 `needNut` 补进 `drainedNutrition` 返回给婴儿；
     - 刷新 `lastEmergencyLetdownTick`，赋予母亲心情记忆 `MilkCum_MaternalEmergencyLetdown`（轻微疲劳/母爱情绪），并弹出一条短 Mote/消息（EN/ZH Keyed）。

### [x] 5B-6 单元测试扩展
- **文件**：
  - `Source/MilkCum.Tests/DualMilkStoreMathTests.cs`
  - `Source/MilkCum.Tests/LactationPoolStateTests.cs`
- **必测用例**：
  1. `ComputeChargeReleaseAmount`：不超 `chargeNutrition`、不超 `roomPoolUnits`、`nonFood` 与食物奶均正确。
  2. `LactationPoolState.TickGrowth`：左满右空时**左不倒右**，左独立撑大并独立溢出 `leakLeft > 0, leakRight == 0`。
  3. `ComputeHindmilkRatio`：高水位（0.8→0.6）偏前奶 `<= 0.15`，低水位（0.3→0.1）偏后奶 `>= 0.75`，单调递减且钳制在 `[0, 1]`。
  4. `ApplyWithdrawalDrainEfficiency`（按可用库存封顶语义验证大 `want` 被限制、小 `want` 不误伤）。

---

## ✅ 统一验证命令（5A 和 5B 各完成后分别运行）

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
$zhKeys = $zh.LanguageData.ChildNodes | Where-Object NodeType -eq Element | ForEach-Object Name
$enKeys = $en.LanguageData.ChildNodes | Where-Object NodeType -eq Element | ForEach-Object Name
Compare-Object $zhKeys $enKeys
Write-Output "ZH=$($zhKeys.Count) EN=$($enKeys.Count)"
```
