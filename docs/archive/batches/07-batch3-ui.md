> **归档说明**：本文为历史只读快照，**严禁**当作活跃待办执行。现行真源见 `docs/PROGRESS.md`、`docs/reference/` 与根目录 `AGENTS.md`。

HEAD: a6a2b1ae | 更新时间: 2026-12-25 14:38

# 07 · Cursor 施工单（Batch 3 · UI 弹窗、外口文案、缓存复位、旧纳米衣清理、`12.13 #1–5`、`14.2`）

> **状态**：Batch 3 已完成，本文件只作施工记录。后续执行以 `01-总待办与执行顺序.md` 为准。  
> **目标执行器**：Cursor（模型：`Grok 4.7`）  
> **用法**：历史施工顺序为 **B3-1 → B3-10**。
> **基线状态（已完成，切勿回退或重做）**：
> - **Batch 1（真实部位地基 `03` + `04`）已完成**：6 个男女通用真实 `BodyPartDef`（`MilkCum_LeftBreast` / `MilkCum_RightBreast` / `MilkCum_LeftNipple` / `MilkCum_RightNipple` / `MilkCum_Bladder` / `MilkCum_Rectum`）+ 22 个 XML `AnatomyNodeDef` + `Comp_PawnAnatomy` + `GenitalStateSync`（`1 Cum = 10 mL`、`1 GirlCum = 5 mL`）+ 隐藏原生贴纸防死锁 `SuppressHide`。
> - **Batch 2（统一权限 + XML 手术总闸 + 旧 5 文件删除）已完成**：`BodyPortResolver` / `AccessPolicy` / `AccessExecutor` / `DefModExtension_SurgeryAccess` / `Patch_SurgeryAccessGate` 已落地；最小服装 XML 清理与 `12.13 #6`（`Patches/NanoBodysuit_DLCStats.xml`）已完成；已删除 5 个旧文件。
> - **最近一次验证**：`dotnet build Source/MilkCum/MilkCum.csproj -c 1.7 --no-restore` **0 warnings, 0 errors**；`dotnet test Source/MilkCum.Tests/MilkCum.Tests.csproj --no-restore` **82 / 82 passed**；XML 446 个 0 错；EN/ZH Keyed **1397 / 1397（0 diff）**。

---

## ⚠️ 红线约束（Grok 4.7 必读，违反即返工）

1. **`TreatWarningsAsErrors=true`**：严禁出现任何未使用变量、未使用字段、未使用 `using`、CS1998/CS0618 等任何警告。
2. **直接改本地源码**：**严禁生成 `.patch` 文件**。
3. **严禁重建已删除的 5 个旧权限文件**：
   - `BreastAccess.cs`
   - `GenitalAccess.cs`
   - `PartAccessUtility.cs`
   - `CatheterControlDispatch.cs`
   - `BondageMilkingToils.cs`
   所有权限、锁态、持钥判断统一走 `MilkCum.Milk.Permissions.BodyPortResolver` / `AccessPolicy` / `AccessExecutor`（或现存薄门面 `AccessGate`）。
4. **严禁把 `rim.job.world.onahole` 加进 `About/About.xml`**（作者明确 Won't-Do）。
5. **EN / ZH Keyed 1:1 严格对齐**：每次在 `Languages/ChineseSimplified/Keyed/lang.xml` 新增/改名 Key，**必须同步**在 `Languages/English/Keyed/lang.xml` 新增/改名完全相同的 Key。
6. **纯 C# 单测链接文件保持纯净**：`BreastDrainMath.cs`、`AnatomyRoutingMath.cs`、`NanoSuitCapabilities.cs`、`AccessPolicyCore.cs`、`DualMilkStoreMath.cs`、`LactationPoolState.cs`、`QualityPoolDrainMath.cs` 被 `Source/MilkCum.Tests/MilkCum.Tests.csproj` 直接链接编译（无 RimWorld/Harmony 程序集），不要往这些文件引入 `Verse` / `RimWorld` / `HarmonyLib`。
7. **禁动目录/文件**：不要修改 `协同工作/99-待手动删除/`、`协同工作/来自Cursor.md`、`协同工作/04-ChatGPT/`。
8. **先读上下文再改**：下面给出的行号为当前工作区基线锚点，编辑前先用读取工具确认周围 10–20 行。

---

## 原子施工任务（B3-1 ～ B3-10）

### [x] B3-1（`10.1` · P0）多件活性衣焦点错位修复
- **文件**：`Source/MilkCum/UI/Window_ProducerRestrictions.Cards.cs`
- **锚点**：
  - `:421` `extraMaster` 高度计算（当前直接读 `s.Nano`）
  - `:510-530` `CurrentFocusPill` / `CurrentFocusPillOk` 的 `FluidAccessPartFocus.Wear` 分支（当前直接读 `s.Nano`）
  - `:142` 或穿衣三栏中若还有直接读 `s.Nano` 的控制项，逐一检查（保留确实代表“主全身衣”的展示项，焦点穿戴栏一律走 `WearFocusNano(s) ?? s.Nano`）
- **具体改法**：
  1. 在 `DrawDetailPanel`（`:421` 附近）把 `s.Nano` 改为 `Comp_NanoBodysuit wearNano = WearFocusNano(s) ?? s.Nano;`，用 `wearNano` 计算 `extraMaster`（`wearNano != null && wearNano.IsHololocked && wearNano.Suit != null ? 26f : 0f`）。
  2. 在 `CurrentFocusPill(s)` 和 `CurrentFocusPillOk(s)` 的 `FluidAccessPartFocus.Wear` 分支中改用 `Comp_NanoBodysuit wearNano = WearFocusNano(s) ?? s.Nano;`。
  3. 搜索本文件内 `s.Nano` 的所有引用，确认 `Wear` 面板的标题胶囊、预留高度、形态/头套/锁控制栏不再错读非焦点件。
- **验收**：同时穿戴多件纳米/活性衣切换焦点时，胶囊锁态、高度和按钮全部跟随当前选中衣物。

---

### [x] B3-2（`10.2` · P1）挂袋穿戴条动态换行算高
- **文件**：`Source/MilkCum/UI/Window_ProducerRestrictions.Cards.cs`
- **锚点**：`:208`（`float rowH = hung ? 70f : 30f;`）及 `:210-295` 胶囊绘制区
- **具体改法**：
  1. 将固定 `70f` 替换为动态测量函数（按实际 `PlacePill` 列表宽度与 `inRect.width - pad * 2f` 模拟换行：记下当前行宽 `curX`、行高 `lineH`、换行次数 `lines`）。
  2. 当 `hung`（有挂袋行）时，在胶囊总高度之上加挂袋行高度，再加底部内边距，确保底部灰标在窄窗口或英文长词下不被裁切。
  3. 注意**不要**让测量逻辑重复执行按钮点击回调（抽一个纯布局计算，或先算完行位置列表再绘制）。
- **验收**：中英文界面下多胶囊换行均不溢出、不被底部边框裁切。

---

### [x] B3-3（`10.3` · P1）无菌袋状态行与高低挂按钮防重叠
- **文件**：`Source/MilkCum/UI/Window_ProducerRestrictions.Cards.cs`
- **锚点**：搜索 `noInput` / 无菌袋状态绘制（原清单锚点 `:1230-1283`）
- **具体改法**：
  1. **保留全弹窗唯一的高低挂切换按钮**（不要删按钮，也不要在其他处复制一个）。
  2. 将「当前无输入源」文案与右侧高低挂按钮做明确分区或分行（左文本宽度限制为 `row.width - btnW - 8f`；若英文文本超出单行则增高行高或独立换行显示）。
- **验收**：英文长串「No active input source」与高低挂按钮零重叠。

---

### [x] B3-4（`10.4` · P1）`DetailValueColor` 修复 `"On"` 子串误染绿
- **文件**：`Source/MilkCum/UI/Window_ProducerRestrictions.Cards.cs`
- **锚点**：`:1901-1930` `DetailValueColor(string key, string value)`
- **具体改法**：
  1. 新增静态辅助方法：
     ```csharp
     static bool HasWholeWord(string text, string word)
     {
         if (text.NullOrEmpty() || word.NullOrEmpty()) return false;
         int start = 0;
         while (start <= text.Length - word.Length)
         {
             int idx = text.IndexOf(word, start, StringComparison.OrdinalIgnoreCase);
             if (idx < 0) return false;
             bool leftOk = idx == 0 || !char.IsLetterOrDigit(text[idx - 1]);
             int end = idx + word.Length;
             bool rightOk = end >= text.Length || !char.IsLetterOrDigit(text[end]);
             if (leftOk && rightOk) return true;
             start = idx + 1;
         }
         return false;
     }
     ```
  2. 将 `DetailValueColor` 绿色分支里的 `"On"` 从 `HasAny(value, ..., "On")` 移出，改为 `|| HasWholeWord(value, "On")`。
  3. 同步检查 `"Open"` 是否也有短词误伤风险（如 `Opened`/`Reopen` 尚可接受，但 `"On"` 必须走词边界，避免 `Action` / `Condition` / `Session` / `Lactation` / `Option` 全变绿）。
- **验收**：英文值 `"Action"` / `"Condition"` / `"Session"` 不再染绿；`"On"` / `"Pump: On"` 正常染绿。

---

### [x] B3-5（`10.5` + `10.7` · P1）双性拆卡作用域标签与总览单锁胸锁一致
- **文件**：`Source/MilkCum/UI/Window_ProducerRestrictions.cs`
- **锚点**：
  - `:240-248` `scopeName` switch
  - `:397-418` `bothOverview` 消费列（`allowedConsumers`）的 `cForceOn` / `cForceClosed`
- **具体改法**：
  1. **`10.5`**：在 `scopeName` switch 中补齐两项：
     - `FluidAccessPartFocus.GenitalsSemen => "MilkCum.FluidAccessScopeGenitalsSemen".Translate(),`
     - `FluidAccessPartFocus.GenitalsVagina => "MilkCum.FluidAccessScopeGenitalsVagina".Translate(),`
     并在 `Languages/ChineseSimplified/Keyed/lang.xml`（如：`生殖器（精液）` / `生殖器（阴道）`）和 `Languages/English/Keyed/lang.xml`（如：`Genitals (Semen)` / `Genitals (Vagina)`）同步补齐这 2 个 Key。
  2. **`10.7`**：看 `:405-413`：
     - 当前 `bothOverview` 下 `cForceOn` 写了 `(hasLock || genitalLock) && (forceLockOn || cumForceOn)`，导致**只锁胸锁**或**只锁生殖锁**时奶消费列表锁态与实际奶消费拦截规则（奶白名单与精液白名单已分离）不一致。
     - 对齐原则：
       - `mode == ConsumeLabelMode.Cum`：只看 `genitalLock`（`cumForceOn` / `cumForceClosed`）；
       - `allowedConsumers`（牛奶/成品消费列，含 `bothOverview` 显示牛奶列表时）：对齐实际奶消费拦截规则（只看 `breastLock` → `forceLockOn` / `forceClosed`；不要因为单纯锁了贞操带就把喝瓶装奶锁死）。
       - 若 `bothOverview` 下 `allowedConsumers` 的 Tooltip 需区分，保持已有 Key 即可，勿删奶/精各自独立卡片上的锁态提示。

---

### [x] B3-6（`10.6` + `10.11` · P1）内置纳米泵无权置灰、禁用原因 Tooltip 与 `PartControlBarNeedsSecondRow` 一致性
- **文件**：`Source/MilkCum/UI/Window_ProducerRestrictions.Cards.cs`
- **锚点**：
  - `:820-858` 胸部内置泵与强榨模式按钮
  - `:895-935` 生殖器内置泵与强榨模式按钮
  - `:1721-1731` `PartControlBarNeedsSecondRow()` 与 `PartControlBarVisible(s)`
- **具体改法**：
  1. **`10.11`**：在胸部内置泵块和生殖器内置泵块分别计算授权（**禁止调用已删的 `CatheterControlDispatch`**，使用现有权限层）：
     - 先查实际方法签名（在 `Source/MilkCum/Milk/Permissions/` 下 grep `CanConfigure` / `IsAuthorized` / `HoldsAllRequiredKeys` / `CanControlPart`）：
       ```csharp
       bool canControl = !partLocked || BodyPortResolver.Resolve(producer, port).HoldsAllRequiredKeys(actor, physicalOnly: false);
       ```
       （注意核对 `BodyPortResolver` 中实际公开方法名，若 `AccessPolicy` 已有更直接的 `CanControl` 包装则优先调用 `AccessPolicy`。）
     - 当 `!canControl` 时，开关泵按钮（`pumpRect`）和强榨按钮（`modeRect`）都传 `enabled: false`，并挂 `TooltipHandler.TipRegion(rect, "MilkCum.FluidAccessLockedNeedKeyholder".Translate());`。
  2. **`10.6`**：为 `modeRect` 补全禁用原因 Tooltip：
     - `open` → `MilkCum.FluidAccessPumpBlockedByOpenTip`
     - `!canControl` → `MilkCum.FluidAccessLockedNeedKeyholder`
     - `!nano.IsHololocked` → 新增 EN/ZH Key（如 `MilkCum.FluidAccessForcedNeedMasterLock`：「需先开启全身总锁才可切换强榨」/ `"Master hololock must be enabled for forced mode."`）
     - `!pumpOn` → 新增 EN/ZH Key（如 `MilkCum.FluidAccessForcedNeedPumpOn`：「需先开启吸泵」/ `"Turn the pump on first."`）
  3. **`10.6`（`HasPenis` 一致性）**：把 `PartControlBarNeedsSecondRow()` 改为 `PartControlBarNeedsSecondRow(FluidAccessSnapshot s)`，将 `:1728` 里的 `FindWornCage() != null` 改为：
     ```csharp
     bool hasCage = (focus == FluidAccessPartFocus.GenitalsSemen || focus == FluidAccessPartFocus.Genitals) && s.HasPenis && FindWornCage() != null;
     if (IsGenitalsFocus(focus) && (FindAbsorbApparel(genital: true) != null || hasCage))
         return true;
     ```
     同步更新本文件内所有 `PartControlBarNeedsSecondRow()` 调用点（传入 `s`）。

---

### [x] B3-7（`10.8` · P1）建筑 Gizmo 替换 `BaseContent.BadTex` 与占位图标
- **步骤**：
  1. 先全仓搜索：`Select-String -Path 'Source\MilkCum\**\*.cs' -Pattern 'BadTex'`（递归查找）。
  2. 重点检查 `Source/MilkCum/RJW/FuckMachine/Building_FuckMachine.cs` 中所有 `Command_Action` / `Command_Toggle` 的 `icon = ...`。
  3. 仅使用仓库内**已真实存在**的 `Textures/` 贴图路径或原版 `TexButton.*` / `TexCommand.*`（替换 `BaseContent.BadTex`），**不要**引用不存在的 `<texPath>` 导致红叉贴图。

---

### [x] B3-8（`12.1` 外口 UI 文案 + `10.9` `"再生："` 本地化 + `05` 模块九）
- **文件**：
  - `Languages/ChineseSimplified/Keyed/lang.xml`
  - `Languages/English/Keyed/lang.xml`
  - `Source/MilkCum/UI/FluidAccessSnapshot.cs`
- **具体改法**：
  1. `Languages/ChineseSimplified/Keyed/lang.xml`：
     - `:581` `<MilkCum.NanoBreastsLock>胸部锁</MilkCum.NanoBreastsLock>` → `胸锁`
     - `:595` `<MilkCum.NanoSlitBreasts>胸口</MilkCum.NanoSlitBreasts>` → `乳孔`
     - `:596` `<MilkCum.NanoSlitGenitals>私处</MilkCum.NanoSlitGenitals>` → `下体开口`（静态回退值，动态显示见第 3 步）
     - `:597` `<MilkCum.NanoSlitAnus>后庭/塞</MilkCum.NanoSlitAnus>` → `肛门`
     - `:598` `<MilkCum.NanoSlitUrethra>尿道</MilkCum.NanoSlitUrethra>` → `尿道口`
     - `:1339` `<MilkCum.FluidAccessCathHiddenUrethraOpen>尿道已开口，导尿管控制已隐藏</MilkCum.FluidAccessCathHiddenUrethraOpen>` → `尿道口已打开，导尿管控制已隐藏`
  2. 同步核对 `Languages/English/Keyed/lang.xml` 对应 6 个 Key（确保一致且简练）。
  3. **`12.1` 下体开口按实际器官动态显示**：在 `FluidAccessSnapshot.cs` 组装开口列表/文案的地方，写一个小辅助函数：
     ```csharp
     static string DynamicGenitalOrificeLabel(bool hasVagina, bool hasPenis)
     {
         if (hasVagina && hasPenis) return "MilkCum.OrificeDualGenitals".Translate(); // 阴道口/阴茎开口 | Vaginal/Penile opening
         if (hasVagina) return "MilkCum.OrificeVagina".Translate(); // 阴道口 | Vaginal opening
         if (hasPenis) return "MilkCum.OrificePenis".Translate(); // 阴茎开口 | Penile opening
         return "MilkCum.NanoSlitGenitals".Translate();
     }
     ```
     同步补齐这 3 个 EN/ZH Key。
  4. **`10.9` `"再生："` 本地化**：将 `FluidAccessSnapshot.cs:222` 的硬编码 `$"再生：{assim.regrowthTargetLabel} {assim.regrowthProgress.ToStringPercent()}"` 替换为 `"MilkCum.FluidAccessRegrowthProgress".Translate(assim.regrowthTargetLabel, assim.regrowthProgress.ToStringPercent())`，EN/ZH 同步新增。
  5. 确认四个开口切换按钮（`MilkCum.FluidAccessOpenShortOn/Off`）保持简短的 `已开口` / `未开口`（不要塞部位名）。
  6. 若弹窗详情块显示精细 `AnatomyNodeDef`，默认折叠/汇总一行，不逐条铺满 20 行。

---

### [x] B3-9（`12.4` 切档清缓存 + `12.6` 退役旧纳米硬编码与 `NotifyJobStarting` + `12.7`/`13.8 #3` 关口自动摘未锁外设）
- **文件**：
  - `Source/MilkCum/Milk/World/GameComponent_MilkCumLifecycle.cs`
  - `Source/MilkCum/Milk/Helpers/EmTransientCache.cs`
  - `Source/MilkCum/Milk/Helpers/NanoBodysuitUtility.cs`
  - `Source/MilkCum/Milk/Comps/Comp_NanoBodysuit.cs`
- **具体改法**：
  1. **`12.4`**：在 `GameComponent_MilkCumLifecycle.cs` 的 `StartedNewGame()` 与 `LoadedGame()` 中调用 `EmTransientCache.ClearAll()`；检查 `EmTransientCache.ClearAll()` 是否覆盖：
     - `Window_ProducerRestrictions` 静态焦点（如 `wearFocusThingId`、滚动位置字典，若有则暴露 `ClearTransientCaches()` 并调用）
     - `BreastPoolTooltipHelper.ClearTransientCaches()`
     - `PawnAnatomyUtility` 缓存
     - 其余静态字典缓存。
  2. **`12.6`**：
     - 在 `NanoBodysuitUtility.cs:150-175` 检查 `IsFullBodyNanoApparel` / `IsUpperPieceNano` / `IsLowerPieceNano`，将硬编码 `defName` 判断改为读取 `CompProperties_NanoBodysuit` 的 `pieceScope` / `openings` / `pumps` / `plugs` / `infusions`（若某个 XML 还没标 `pieceScope`，保留最小兜底并打印 `Log.WarningOnce` 提醒，不要悄悄失效）。
     - 搜索全仓 `NotifyJobStarting(` 的所有调用点：把实际还在用的原版/第三方 `Ingest / UseToilet / RJW Sex` 桥接迁到 `AccessExecutor.ExternalJobOpeningBridge`（Batch 2 已建好）；确认零调用后再移除 `NanoBodysuitUtility.NotifyJobStarting`。
  3. **`12.7` / `13.8 #3`（关口自动摘未锁外部设备）**：
     - 在 `Comp_NanoBodysuit.cs:365` `SetOpening(...)` 处理某部位从 `true → false`（关口）时：
       1. **先验权**：若 `!byKeyholder && !ai && partLocked`，直接返回 `false`（**绝不能**在无权时先扒掉别人未锁乳贴再失败！）。
       2. **扫描该端口外部独立占用设备**（经 `BodyPortResolver` 获取非本件 `Suit` 的占用衣物，如乳贴、乳环、独立导尿管、塞子、便携泵）：
          - 若存在**已上锁**的外部设备且操作者不持该外设钥匙 → 放弃关口并返回 `false`（若传了提示上下文则提示先解锁/摘除该外设）。
          - 若均为**未上锁**的外部设备 → 先调用 `pawn.apparel.TryDrop(ap, out _, pawn.PositionHeld, forbid: false)` 安全卸下。
       3. **关口完成后**：将该部位对应的内置泵模式重置为 `NanoPumpMode.Off`（待机，不自动恢复强榨档）。

---

### [x] B3-10（`12.13 #1–#5` 对称性与硬编码清理 + `14.2` 便携泵合并）
> 注：`12.13 #6`（`Patches/NanoBodysuit_DLCStats.xml`）已在 Batch 2 完成，跳过。

1. **`12.13 #1`（`Source/MilkCum/RJW/RjwBondageHelper.cs:208-227`）**：
   - 检查 `GearBelongsToPart`（或对应胸/阴/肛/口归属判断），统一与 `BodyPortResolver` 的归属/锁态规则，消除「胸/阴看 `IsLocked: true`，肛/口不看锁态」的不对称。
2. **`12.13 #2` + `14.2`（`Source/MilkCum/Milk/Comps/Comp_PortableGenitalPumpBase.cs:108-125`）**：
   - 修 `GetCompOn(Apparel apparel, Pawn pawn)`：双性角色同时有 `Vagina` 和 `Penis` 时不再用 `if (HasVagina) return vag; if (HasPenis) return cum;` 永远屏蔽吸精泵。
   - 新增按端口/类型查找重载（如 `GetCompOnForPort(Apparel, Pawn, UnifiedBodyPort)` 或 `GetAllWornGenitalPumps(Pawn)`），保留原签名做兼容或迁移调用点；
   - **`14.2`**：抽一个轻量共用助手（如 `ResetToStandby()`）供胸泵与生殖器泵统一执行“停机回待机”，但保留两类泵各自独立字段和双性双泵实例。
3. **`12.13 #3`（`Source/MilkCum/UI/Window_ProducerRestrictions.Cards.cs:1770-1780`）**：
   - 在 `FindWornExternalAnalPlug()` / 查阴道塞处移除硬编码 `"Cumpilation_Apparel_Plug"`，改为复用 `FluidInfusionUtility.HasVaginalPlug` 或 `Comp_ApparelSealCum` / `Comp_SealCum` 组件判断。
4. **`12.13 #4`（`Source/MilkCum/UI/FloatMenuOptionProvider_Holokey.cs:26,30,41,61` 与 `Source/MilkCum/UI/FloatMenuOptionProvider_LockableApparel.cs:34,45`）**：
   - 将 `"Holokey"` / `"Hololock"` 原始字符串比较改为 `DefOf`（先检查 `MilkCumDefOf` 或 RJW `def` 静态缓存，若为软引用则缓存 `DefDatabase<ThingDef>.GetNamedSilentFail(...)` 或 `def.GetCompProperties<...>()`）。
5. **`12.13 #5`（`Source/MilkCum/Milk/Helpers/MilkCumNippleJewelryHelper.cs:29-31`）**：
   - 移除 `def.defName == "S16_WiredNippleVibrators"` 硬编码兜底，统一走 `apparel.tags` 或对应 `CompProperties` 声明（顺手确认 `Integrations/S16/Defs/Apparel/` 或 `Patches/MilkCum_S16ApparelLayers.xml` 中 `S16_WiredNippleVibrators` 已带对应 tag）。

---

## ✅ 统一验证命令（全部做完后复制执行）

```powershell
# 1. 主工程编译（TreatWarningsAsErrors=true，必须 0 警告 0 错误）
dotnet build Source\MilkCum\MilkCum.csproj -c 1.7 --no-restore

# 2. 纯逻辑单元测试（必须全部通过）
dotnet test Source\MilkCum.Tests\MilkCum.Tests.csproj --no-restore

# 3. 检查 5 个已删旧文件未被重建
@('BreastAccess.cs','GenitalAccess.cs','PartAccessUtility.cs','CatheterControlDispatch.cs','BondageMilkingToils.cs') | ForEach-Object {
  $hits = Get-ChildItem Source\MilkCum -Recurse -Filter $_
  if ($hits) { Write-Error "LEGACY FILE RECREATED: $_" } else { Write-Output "OK absent: $_" }
}

# 4. EN / ZH Keyed 1:1 校验
[xml]$zh = Get-Content -Raw -Encoding UTF8 'Languages\ChineseSimplified\Keyed\lang.xml'
[xml]$en = Get-Content -Raw -Encoding UTF8 'Languages\English\Keyed\lang.xml'
$zhKeys = $zh.LanguageData.ChildNodes | Where-Object NodeType -eq Element | ForEach-Object Name
$enKeys = $en.LanguageData.ChildNodes | Where-Object NodeType -eq Element | ForEach-Object Name
Compare-Object $zhKeys $enKeys
Write-Output "ZH=$($zhKeys.Count) EN=$($enKeys.Count)"

# 5. 全量 XML 语法校验
$bad = 0
Get-ChildItem -Path Defs,Patches,Integrations,Languages,About -Recurse -Filter '*.xml' | ForEach-Object {
  try { [void][xml](Get-Content -Raw -Encoding UTF8 $_.FullName) } catch { $bad++; Write-Output "XML ERR: $($_.FullName): $($_.Exception.Message)" }
}
Write-Output "XML_ERRORS=$bad"
```
