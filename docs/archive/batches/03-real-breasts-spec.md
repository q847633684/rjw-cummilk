> **归档说明**：本文为历史只读快照，**严禁**当作活跃待办执行。现行真源见 `docs/PROGRESS.md`、`docs/reference/` 与根目录 `AGENTS.md`。

HEAD: a6a2b1ae | 更新时间: 2026-12-25 14:38

# 03 · 真实左右乳叶节点待办（独立专项）

> **定位**：与 `01-总待办与执行顺序.md` 同级的独立施工清单，专管「真实左右乳独立叶节点」挂载迁移（对应主清单 **`12.0 [P1/前置架构]`** 指针）。  
> **交付要求**：直接修改本地源码，**不要生成 `.patch` 文件**；每步完成后跑 `dotnet build Source/MilkCum/MilkCum.csproj -c 1.7`（`TreatWarningsAsErrors=true`）。  
> **权威审阅底稿（严禁删除）**：[rjw-cummilk 深度审阅总清单（b257d03d）](https://docs.google.com/document/d/1LCHlAFJ5qMYkX1en2ULQ20XJyz1x95D3heIGnHx49x8/edit)  
> **更新时间**：2026-12-25 09:40（已拍板定稿：去冗余 `MilkCum_Breasts` 中间壳，直挂 `Chest` 下 4 个通用真实叶节点；补录隐藏防死锁与 `Recipe_TreatMastitis` 单侧修复）

---

## 一、目标与唯一边界（已按 RJW 1.6 `070e29d` 实锤）

采用**非破坏式解剖层级嵌套 + 隐藏 RJW 原生状态贴纸（留设置开关）**（**已实锤：`BodyDef` 层面父节点确定为 `Chest`**，不存在 `Breasts` 或 `Udder` 的 `BodyPartDef`；`Breasts`、`GenericBreasts`、`UdderBreasts` 全是挂在 `Chest` 上的 `Hediff`）：

```text
躯干（Torso / Body）
 └─ 胸部（Chest，RJW 原生 BodyPartDef；已用子覆盖率 0%；其上原生 Breasts 等 SexPart Hediff 留在原处不删，通过 Harmony Postfix Hediff.get_Visible 在健康面板隐藏并留设置开关）
     ├─ MilkCum_LeftBreast         （真实左乳叶节点；8 HP，C=40%；挂非 SexPart 的 MilkCum_BreastSideLeft 与单侧状态/伤病）
     │   └─ MilkCum_LeftNipple     （正式必做真实 BodyPartDef：左乳头；4 HP，C=20%；乳晕仅做数据/状态字段不占 BodyPartDef）
     └─ MilkCum_RightBreast        （真实右乳叶节点；8 HP，C=40%；挂非 SexPart 的 MilkCum_BreastSideRight 与单侧状态/伤病）
         └─ MilkCum_RightNipple    （正式必做真实 BodyPartDef：右乳头；4 HP，C=20%；乳晕仅做数据/状态字段不占 BodyPartDef）
```

- **隐藏原生贴纸 + 设置开关（防连坐死锁）**：RJW 原生 `Breasts` 等 `SexPart` Hediff **留在 `Chest` 原处不删**，通过 Harmony Postfix（`Hediff.get_Visible`）**在健康面板隐藏**，并**正式必做**提供模组设置开关（默认隐藏，留作排查/查看，已纳入验收清单）；`ForceSize` 贴图同步与第三方附属继续正常读取它。**代码实查防死锁**：`BreastSideSync.IsSideVisible`（`Source/MilkCum/Milk/Helpers/BreastSideSync.cs:25-36`）当前直接读取 `breast.Visible`，必须加线程重入守卫跳过自身隐藏 Postfix（或直接读 RJW 隐私配置），防止 `MilkCum_BreastSideLeft/Right` 随原生贴纸连坐隐身。
- **分层 `coverage` 校验与 `<parts>` 条件追加**：实查 RJW `1.6`（`Patches/BodyParts_Humanoid.xml` / `BodyParts_Animals.xml`）中 `Chest` 当前**无 `<parts>` 子标签且已用子覆盖率 `0%`**。补丁须用 `PatchOperationConditional` 先判 `<parts>` 是否存在再追加，避免报错；`左乳 (40%) + 右乳 (40%) = 80% ≤ 100%`，`MilkCum_LeftNipple` 分 `MilkCum_LeftBreast`（`20%`）、`MilkCum_RightNipple` 分 `MilkCum_RightBreast`（`20%`），**每一层均 ≤ `100%`**。

- **通用 XPath 补丁（加载顺序需晚于 RJW）**：`Defs/BodyDef/corePart/parts/li[def="Chest"]`（覆盖 `Human` 及 1.6 动物/鸟类的 `Body` / `Torso`，自动跳过无 `Chest` 的 `SnakeBody` / `TurtleShell` / `AnimalShell` 与机械体）。
- **唯一奶量细账 `(parentBreastLoadID, Side)`**：取消独立的总水位账本；左/右各自独立记录充盈度 `fullness`、排空时间、单侧淤积/堵奶状态。任何需要「整对乳房总奶量」或旧汇总视图的地方，统一通过 `GetBreastPoolEntries` / 汇总方法将同一 `loadID` 下的左 + 右实时相加得出，**绝不双账本**。
- **奶种与尺寸边界（默认读父级、改了才覆盖）**：奶种（`Fluid`、`FluidMultiplier` 及种族/基因奶种）、胸型与 `baseSize` 默认仍只留在父级 RJW 乳房 Hediff 上按 `loadID` 读取（不复制两份、不串种）；左右单侧**确定必做**提供 **4 项覆盖功能（大小覆盖 / 奶种覆盖 / 胸型覆盖 / 倍率覆盖）**，默认留空读父级、填写后优先用覆盖值（已正式纳入验收清单）。**外观红线不变**：RJW 立绘与第三方贴图仍按 `Chest` 上父级乳房对称渲染，仅数值/产奶/面板/文字支持左右不同。
- **兼容性**：完全保留原 `Chest` 名称与层级，保持 RJW、Sized Apparel、RimNudeWorld 与服装遮盖逻辑零破坏。

### 拟定部位数值表（`hitPoints` / 覆盖率 C / `depth`）

| 部位（按父子层级） | 位置（`depth`） | 血量（`hitPoints`） | 占父部位比例（C） | 同层 C 合计备注 |
| --- | --- | --- | --- | --- |
| 胸部（`Chest`，RJW 原生，不另建中间父壳） | 外部 | 原生 | 原生 | 实查已用子覆盖率 `0%`，无 `<parts>`，补丁用 `PatchOperationConditional` 追加 |
| ├ 左乳（`MilkCum_LeftBreast`） | 外部 | `8` | `40%` | 与右乳合计 `80%`（≤ `100%`） |
| │ └ 左乳头（`MilkCum_LeftNipple`） | 外部 | `4` | `20%` | — |
| └ 右乳（`MilkCum_RightBreast`） | 外部 | `8` | `40%` | 与左乳合计 `80%`（≤ `100%`） |
| &emsp;└ 右乳头（`MilkCum_RightNipple`） | 外部 | `4` | `20%` | — |

### 拟定部位扩展参数表（XML 配置，不写死在 C#）

| 部位 | 角色类型 | 性别归属 | 基础敏感度 | 流血倍率 | 外伤保护 | 穿戴遮挡组 |
| --- | --- | --- | --- | --- | --- | --- |
| 左乳 / 右乳 | 产液源 | 通用 | `1.2` | `0.5` | 正常 | 胸部 |
| 左乳头 / 右乳头 | 敏感 / 通道出口 | 通用 | `1.8` | `0.2` | 正常 | 胸部 |

---

## 二、迁移边界：「要做什么 / 唯一细账与单侧数据」vs「绝不迁移红线」

| 类别 | 明确规则 |
| --- | --- |
| **要做什么 & 已采纳单侧数据** | 1. **通用 XPath 补丁**：加载顺序晚于 RJW，使用 `Defs/BodyDef/corePart/parts/li[def="Chest"]`（配合 `PatchOperationConditional` 处理 `<parts>`）直接追加 `MilkCum_LeftBreast / MilkCum_RightBreast → MilkCum_LeftNipple / MilkCum_RightNipple`（**不建冗余中间父壳**；不写死 `Human`，自动跳过无 `Chest` 的 `SnakeBody` / `TurtleShell` / `AnimalShell` 与机械体）；**沿用现有 `CompMilkCumMilkable` 统一接管机制，不再额外跳过 `CompMilkable` 畜牧动物**（物种可挤奶由 `MilkCumSettings.IsMilkable()` 统一控制，本身不存在双倍产奶；RJW 给其添加 `Chest` 时按通用规则挂载左右叶节点并使用细账）。<br>2. **按 `(parentBreastLoadID, Side)` 建唯一奶量细账**：取消独立总水位账本，左/右各自独立记录 `fullness`、排空时间、单侧淤积/堵奶状态；汇总视图与整对总奶量统一经 `GetBreastPoolEntries` / 汇总方法按同一 `loadID` 的左 + 右实时相加（**绝不双账本**）。<br>3. **防多对合并**：XML 补丁只在 `Chest` 下挂一对 `MilkCum_LeftBreast` / `MilkCum_RightBreast` 叶节点；左右状态 Hediff 绑定父级乳房 Hediff 的 `loadID`，并**重写 `TryMergeWith` 返回 `false`** 防止同部位同名 Hediff 自动合并。<br>4. **已采纳迁移的 4 类单侧数据**：<br>　① **原版伤病与疼痛**：受击、割伤、冻伤、疤痕和包扎自然落到左乳或右乳，不再全堆在 `Chest` 上；<br>　② **局部刺激与状态**：单侧酸痛、充血、擦伤、乳头敏感度变化、局部同化进度挂到对应叶节点；<br>　③ **单侧排空/充盈状态**：直接以 `(parentBreastLoadID, Side)` 唯一细账记录充盈度、排空时间、单侧淤积/堵奶；<br>　④ **单侧穿戴/装置挂载点**：为后续单侧奶罩、吸乳头或贴片类状态预留左/右叶节点作为目标部位。<br>5. **单侧 4 项覆盖功能（确定必做，默认读父级、改了才覆盖）**：为左右乳单侧数据/状态增加**大小覆盖、奶种覆盖、胸型覆盖、倍率覆盖**；留空时顺着 `parentBreastLoadID` 实时读 `Chest` 上父级 RJW 乳房 Hediff（零复制、自动同步），设置了覆盖值时优先用覆盖值。<br>6. **按侧决定出奶产出物（改造 `EmitGatheredBySide`）**：出瓶不再统一套用组件自身 `ResourceDef`，而是按「该侧实际读取到的奶种（有覆盖用覆盖，没覆盖读父级）」决定生成物品（外观红线不变：RJW 立绘/第三方贴图仍按 `Chest` 上父级乳房对称渲染）。<br>7. KCD 穿孔与单侧健康/UI 判定按左右叶节点解析（单侧缺失/被毁/切除联动停用对应侧乳池）。 |
| **绝不迁移红线** | 1. **不动/不复制 RJW `SexPart` 乳房 `HediffDef`**：不把 `Breasts` / `GenericBreasts` / `UdderBreasts` 搬到叶节点上；奶种（`Fluid`、`FluidMultiplier` 及种族/基因奶种）与 `baseSize` 仅留父级；<br>2. **不动 `ForceSize` 贴图同步**：维持现有贴图缩放同步逻辑；<br>3. **不动全局 `Lactating` 总开关**：保留全局泌乳总开关语义；<br>4. **不做旧档迁移**：按已拍板口径**无需编写旧存档搬迁逻辑**，新档天生直接挂到对应叶节点并走 `(parentBreastLoadID, Side)` 唯一细账（无叶节点时自动回退原 `Chest`）。 |

---

## 三、4 步施工清单

- [~] **步骤 1 · 前置修复 + XML 定义、通用补丁、翻译与 `DefOf`**
  - **开工前必查**：先修复 `PawnBodyUtilExtensions.cs:84` 与 `BreastPoolExtensions.cs:338`（父节点名称已由 RJW 1.6 `070e29d` 实锤为 **`Chest`**，无需再待确认）。
  - 新增叶节点 `MilkCum_LeftBreast` / `MilkCum_RightBreast` 及**正式必做**子部位 `MilkCum_LeftNipple` / `MilkCum_RightNipple`（**不建冗余 `MilkCum_Breasts` 中间壳**；乳晕仅做数据/状态字段不占 `BodyPartDef`），配置合理 `hitPoints` / `skinCovered` / `beautyRelated` / `frostbiteVulnerability` 等属性，确保每层 `coverage` ≤ `100%`。
  - 添加**晚于 RJW 加载**的通用 XPath XML Patch：`Defs/BodyDef/corePart/parts/li[def="Chest"]`（须用 `PatchOperationConditional` 处理 `<parts>` 是否已存在），在 `Chest` 下直挂左右乳及正式必做的左右乳头（自动覆盖 `Human` 及 1.6 动物/鸟类的 `Body` / `Torso`，自动跳过 `SnakeBody` / `TurtleShell` / `AnimalShell` 与机械体；**校验 `Chest` 下子部位 `coverage` 总和 ≤ 100%**，避免启动报红字；**不动原 `Chest` 定义与层级**）。
  - 补齐 `Languages/ChineseSimplified/DefInjected/BodyPartDef/` 简中翻译（左乳 / 右乳）。
  - 在 `MilkCumDefOf` 补充对应 `BodyPartDef` 静态引用，杜绝运行期字符串硬查找。

- [~] **步骤 2 · 唯一细账 `(parentBreastLoadID, Side)` 改造、统一解析与 `TryMergeWith` 防合并**
  - **全仓梳理并适配所有读写 `breastFullness` 及调用 `GetBreastPoolEntries` 的位置**：取消独立总水位账本，统一改为读写 **`(parentBreastLoadID, Side)` 唯一细账**（左/右各自独立记录 `fullness`、排空时间、单侧淤积/堵奶）；任何需要整对总奶量或旧汇总视图的调用方统一改为对同一 `loadID` 下的左 + 右实时相加（确保**单侧吸空、另一侧仍胀**真实生效）。
  - **源码现状对照（`origin/main@134aa85`）**：
    - `GetBreastPoolEntries`（`BreastPoolExtensions.cs:214-275`）当前使用列表下标 `baseKey + "_" + i + "_L/_R"`，摘除靠前乳房会导致下标前移读到旧水位——进一步印证迁到 `loadID` 唯一细账的必要性；
    - `CompMilkCumMilkable.PruneStaleSideKeys`（`CompMilkCumMilkable.cs:741-754`）目前仅清理了断奶/淤积/轻柔排空等 5 个字典，**未清理 `breastFullness`**（仅在 `ClearPools()` 整段泌乳结束时清空），改造时需一并补上对失效 `loadID` 的修剪；
    - `Hediff_MilkCumBreastSide.LabelBase`（`Hediff_MilkCumBreastSide.cs:13-21`）目前仅对 `pairIndex > 0` 追加 ` (序号)` 不带奶种，且 `BreastPoolTooltipHelper.BuildBreastPairBlockInner`（`BreastPoolTooltipHelper.cs:140-142`）丢弃了 `sectionLabel`（只显示“左乳/右乳”），改造时需一并补全奶种/编号展示。
  - 新增统一解析辅助方法（如 `GetBreastSidePart(pawn, side, motherBreastHediff)`）：优先返回 `MilkCum_LeftBreast` / `MilkCum_RightBreast`，找不到叶节点时无缝回退原 `Chest`。
  - **`MilkCum_BreastSideLeft` / `MilkCum_BreastSideRight` 绑定所属 RJW 乳房 Hediff 的 `loadID`**，不再单靠 `PairIndex` 序号；**重写左右状态 Hediff 的 `TryMergeWith` 返回 `false`**，防止多对乳房同部位同名 Hediff 自动合并。
  - 将 4 类已采纳单侧数据（原版伤病疼痛、局部刺激/敏感度/局部同化、单侧排空/充盈细账、单侧穿戴/装置目标部位）按规则挂入对应叶节点；奶种（`Fluid`、`FluidMultiplier` 及种族/基因奶种）与 `baseSize` 统一经 `loadID` 读取父级乳房 Hediff，不复制两份。
  - **新增单侧 4 项覆盖功能与按侧出奶改造（确定必做，已纳入验收清单）**：
    - 在左右乳单侧数据/状态中加入 **大小覆盖、奶种覆盖、胸型覆盖、倍率覆盖** 4 个覆盖字段；统一读取口按「有覆盖用覆盖，留空则沿 `parentBreastLoadID` 实时读 `Chest` 上父级 RJW 乳房 Hediff」实现。
    - 改造 `CompMilkCumMilkable.EmitGatheredBySide`（`CompMilkCumMilkable.Gather.cs:823, 907`）：目前统一生成组件自身的 `ResourceDef`（单一奶种）；改为按**该侧实际读取到的奶种**（有覆盖用覆盖，没覆盖读父级）决定生成的奶物品。
    - 保持外观红线不变：RJW 立绘与第三方贴图仍按 `Chest` 上父级乳房对称渲染，仅数值/产奶/面板/文字支持左右不同。
  - 不动 `ForceSize` 贴图同步与全局 `Lactating` 总开关，**不做旧档搬迁逻辑**。

- [~] **步骤 3 · 单侧毁坏 / 切除 / 乳腺炎 / KCD 穿孔联动**
  - 监测单侧叶节点缺失、被毁或被手术切除：按 `(parentBreastLoadID, Side)` 定位并自动停用对应侧细账与乳池、停止该侧产奶与泵抽，并同步刷新 UI 卡片与总奶量汇总（不影响另一侧健康乳房正常运行，也不串到其他对乳房）。
  - **原生贴纸隐藏防死锁（必做）**：通过 Harmony Postfix（`Hediff.get_Visible`）隐藏 RJW 原生 `Breasts` 时，`BreastSideSync.IsSideVisible`（`Source/MilkCum/Milk/Helpers/BreastSideSync.cs:25-36`）必须加线程重入守卫跳过自身隐藏 Postfix（或直接读 RJW 隐私配置），禁止直接读 `breast.Visible` 造成左右乳状态 Hediff 连坐隐身。
  - **乳腺炎治疗手术单侧精准化（必做）**：改造 `Recipe_TreatMastitis.cs:24-33`（当前循环治疗全身所有 `MilkCum_Mastitis`），改为仅治疗传入目标 `BodyPartRecord part` 对应的那一侧，并接入统一 XML 手术总闸（`DefModExtension_SurgeryAccess`）。
  - 单侧乳腺炎与局部刺激仅影响对应侧叶节点及其细账/疼痛/挤奶状态，与另一侧解耦。
  - 对齐 KCD 乳头穿孔（`KCD_Piercing_*`）挂点：按左右叶节点解析（无叶节点时回退 `Chest`），并与 `12.8` 新鲜穿孔愈合联动衔接。

- [ ] **步骤 4 · 多场景验证**
  - 现状（`a6a2b1ae`）：代码侧已挂叶节点、`SuppressHide` 与单侧 `Recipe_TreatMastitis`。`协同工作/记忆库/要点.md` 已改为「保留原 `Chest` 不拆不改，仅在其下直挂左右乳与左右乳头 4 个通用真实叶节点」，并以 `(parentBreastLoadID, Side)` 为唯一细账。实机多场景未做。
  - **单侧吸空/另一侧仍胀实测**：验证泵抽单侧后，另一侧 `fullness`、排空时间与淤积状态保持独立，`GetBreastPoolEntries` 汇总值精确等于左 + 右之和，无双账本漂移。
  - **新档人形种族**：验证 `Torso/Body → Chest → MilkCum_LeftBreast / MilkCum_RightBreast → MilkCum_LeftNipple / MilkCum_RightNipple` 层级、健康标签页伤病自然落位（受击/割伤/冻伤/疤痕/包扎）、服装遮盖、Sized Apparel / RimNudeWorld 无报错。
  - **非类人动物与跳过种族核验**：验证无 `Chest` 的 `SnakeBody` / `TurtleShell` / `AnimalShell` 与机械体未被误补；核实沿用 `CompMilkCumMilkable` 接管的畜牧动物在挂叶节点后产奶正常、无重复计入。
  - **多对乳房、奶种隔离与单侧切除/乳腺炎**：验证 `(loadID, Side)` 唯一细账与 `TryMergeWith => false`，多对乳房切除第 1 对或单侧后，第 2 对左右状态与奶量不串号、不合并、不串奶种；单侧停产停抽不影响另一侧。
  - **单侧覆盖与按侧出瓶实测**：验证 4 项覆盖留空时跟随父级、单侧设置奶种覆盖后 `EmitGatheredBySide` 按侧产出不同奶物品，且立绘仍保持对称父级渲染。
  - **隐藏原生乳房标签设置开关实测（必做）**：验证默认状态下健康面板隐藏 RJW 原生 `Breasts` 标签；开启设置开关后可完整恢复显示供排查/查看。
  - **多对溢乳污渍/湿衣贴图汇总实测（必做）**：验证底层按 `(loadID, L/R)` 独立追踪（抽空一对不误清另一对湿衣状态），且贴图视觉汇总渲染与实际湿衣/污渍状态一致。
  - **文档同步**：`要点.md` 已同步。本步剩余项是实机核验。

---

## 四、按 `(parentBreastLoadID, L/R)` 细化优化（9 项 · 已采纳）

- [x] **1. 抽奶优先级按侧排序（改造 `PairDrainPriorityRank`）**
  - 将原本按「整对」排队改为按「某对某侧 `(loadID, L/R)`」排队：**护理侧最前 → 健康正常侧 → 发炎侧靠后**；同档按满度降序，避免一侧发炎连累健康对侧被甩到最后。
- [x] **2. 清除旧下标回查与统一 `loadID` 侧键**
  - 改造 `BreastSideSync.IsSideVisible`（`Helpers/BreastSideSync.cs:25-36`）与护理偏好 `MilkSettings.preferPairIndex`，改为绑定 `parentBreastLoadID`，不再解析末尾下标 `_idx`。
  - 现有已为侧键字典的数据统一随 key 方案升级为 `(loadID, L/R)`：`weaningFactorBySide`、`undrainedDayAccumBySide`、`gentleReliefDayAccumBySide`、`hardEngorgeDayAccumBySide`、`lastGatherGentleBySide`、`mastitisInflamedSides`、`clogReliefUntilTickBySide`、`letdownReflexByKey`、`qualityPoolDrainedKeys`、`sessionDrainAmounts`。
- [x] **3. 乳腺炎精准结算（修复“隔山打牛”）**
  - 改造 `CompMilkCumMilkable.Gather.cs:764-777`：工单挤奶的 `-0.05f` 缓解改为**仅作用于本次实际扣到的侧键**（配合 `mastitisInflamedSides` / 叶节点），不再遍历缓解全身所有 `MilkCum_Mastitis`。
- [x] **4. 湿衣、溢乳与长期满池按 `(loadID, L/R)` 追踪**
  - 将 `ticksFullPool`、`lastTickOverflowLeakLeft/Right`、`ShirtWetLeft/Right`（以及多对溢乳时的污渍归属判定）改为按 `(loadID, L/R)` 独立追踪，避免抽空一对就误清全身湿衣或单对满池触发全身 `longFull` / `longEngorged` 风险；**贴图视觉汇总确定必做**：贴图视觉绘制时按侧/整对执行正式汇总并纳入验收清单（不再按需延后）。
- [x] **5. `capacityAdaptation` / `gatherAdaptThetaMult` 按 `(loadID, L/R)` 独立演化**
  - 各侧各自根据本侧满度压力与手/机挤方式演化扩容适应，允许单侧/单对独立扩容适应。
- [~] **6. `AddInflammationPulse`（炎症刺激积分池）按 `(loadID, L/R)` 累加**（注：当前沿用全身炎症标量 `currentInflammation` + 按侧 `mastitisInflamedSides` 定位病侧，不拆四层核心平衡公式）
  - 该侧憋奶、强力抽吸只增加该侧的炎症风险，不连累健康对侧。
- [x] **7. `lastGatheredTick` / `lastWorkGatherTick` 按 `(loadID, L/R)` 记录**
  - 仅刷新本次实际排奶/工单挤奶的侧时间点；需要全角色最近一次时间时，现取各侧 `max` 即可。
- [x] **8. 胸锁判定（`IsBreastChastityLocked`）按 `(loadID, L/R)` 判断**
  - 支持按某对某侧判断是否被锁；全身锁仍可作为一键全锁，但底层判断落到各侧，不连累未锁侧。
- [x] **9. 胀痛状态（`MilkCum_BreastsEngorged`）按 `(loadID, L/R)` 挂到对应叶节点/单侧**
  - 仅该侧长期满度/胀痛时触发该侧，不把健康未满侧也标成胀痛。
- **保持全局/原处不拆的底线 3 项**：**`Chest` 上 RJW 原有 `SexPart` 乳房 Hediff、`ForceSize` 贴图同步、全局 `Lactating` 泌乳总开关**（且不做旧档迁移）。

---

## 五、按侧乳房 UI 排版规范（已采纳）

- **保持紧凑小卡片**：乳腺仍是器官卡片网格里的一个小卡片，不拆成占满整行的大分区。
- **沿用原版对向进度条（中间满格）**：每对乳房下方一条水平进度条，**正中央为满格分界线**；**左乳从最左端向中间填充**，**右乳从最右端向中间填充**。
- **多对与单侧操作**：单对且左右一致时隐藏序号，多对时在同一小卡片内按对紧凑堆叠多条对向进度条；单侧状态角标（正常 / 护理 / 发炎 / 胀痛 / 已锁 / 已损毁）、单侧覆盖标记（仅覆写时显示）与单侧操作紧凑挂在对应左/右半边旁或轻量浮层中。
- **细致信息拆为「左乳健康 / 右乳健康」两块**：悬停/详情浮层仍沿用原有的细致信息条目（容量/奶量、奶种、大小、胸型、倍率、排空时间、淤积/断奶/胀痛、炎症/乳腺炎、湿衣/溢乳、锁状态等），但拆成独立的「左乳健康」与「右乳健康」两个健康块，各自展示该侧真实数据（不再混在一起或丢弃 `sectionLabel`）。
- **器官类型直接读取 RJW 原生 Hediff（不另维护名单）**：乳房（及阴道 / 阴茎 / 肛门同理）的器官类型显示直接读取 RJW 原生 `hediff.LabelCap` / `def.label` 与 `def.defName` / `SexPart` 标签；左右乳默认顺着 `parentBreastLoadID` 读取父级 RJW 乳房 Hediff 名称（如“人类乳房”“机械乳房”），仅在有单侧覆盖时优先显示覆盖值。

---

## 六、防踩坑硬规则（5 条 · 已全部采纳）

1. **摘除与打烂联动**：
   - RJW 手术摘除 `Chest` 上整对乳房 Hediff 时，同步清理其绑定的左右状态 Hediff 与 `(loadID, Left/Right)` 两格细账，避免“幽灵奶量”。
   - 战斗中仅损毁单侧叶节点（如左乳）时，父级乳房 Hediff 仍在 `Chest` 上，对应单侧停产归零，右侧照常；待安装仿生乳或再生长恢复后重新启用该侧。
2. **脏数据自动清理**：
   - 在读档 / 定时校验或刷新时自动扫描细账：凡 `parentBreastLoadID` 在 `Chest` 上已不存在（如换种族、基因重置、修改器替换乳房），自动删除对应失效记录，防止脏数据堆积。
   - **代码现状**：`CompMilkCumMilkable.PruneStaleSideKeys`（`CompMilkCumMilkable.cs:741-754`）目前仅清理 5 个字典、未清理 `breastFullness`，改造时一并补上失效 `loadID` 修剪。
3. **健康面板区分多对**：
   - 多对乳房时，左右状态 Hediff 的显示标签必须带上奶种名或编号（如 `左乳（牛奶）` 或 `第 2 对·左乳`），方便玩家一眼区分归属。
   - **代码现状**：`Hediff_MilkCumBreastSide.LabelBase`（`Hediff_MilkCumBreastSide.cs:13-21`）目前仅对 `pairIndex > 0` 追加 ` (序号)` 不带奶种，且 `BreastPoolTooltipHelper.BuildBreastPairBlockInner`（`BreastPoolTooltipHelper.cs:140-142`）丢弃了 `sectionLabel`（只显示“左乳/右乳”），改造时一并补全。
4. **原版产奶动物（`CompMilkable`）沿用统一接管（已核查 `origin/main@134aa85`）**：
   - 现有仓库已通过 `Patch_CompProperties_Milkable.cs`、`CompMilkCumMilkableInjector.cs` 与 `Patch_CompMilkable.cs` 将原版 `CompMilkable` 统一替换为 `CompMilkCumMilkable` 并压制基类 `Active`/`Gathered`（物种可挤奶由 `MilkCumSettings.IsMilkable()` 统一控制），**本身不存在双倍产奶**。
   - 因此**不再额外跳过 `CompMilkable` 畜牧动物**：只需在 RJW 给其添加了 `Chest` 时按通用规则挂载左右乳叶节点并使用细账。
5. **部位覆盖率（`coverage`）校验**：
   - XML 补丁按 `Chest → MilkCum_LeftBreast / MilkCum_RightBreast → MilkCum_LeftNipple / MilkCum_RightNipple` 分层挂载时，须用 `PatchOperationConditional` 处理 `<parts>` 是否存在，并确保**每一层**直接子部位 `coverage` 总和均不超过 `100%`，避免启动报红字。

---

## 七、与主线 `01-总待办与执行顺序.md` 的依赖关系

- **建议前置窗口**：在主线 **`12.1`（内置模块 XML 清单收口）** 与 **`12.8`（KCD 穿孔与开口协同）** 开工之前完成本专项（或至少先定死步骤 1–2 的部位定义、通用 XPath、`(parentBreastLoadID, Side)` 唯一细账、`TryMergeWith => false` 与统一解析接口），避免后续 `12.x`、KCD 穿孔与乳腺炎逻辑返工。
- **不影响批次 1 / 批次 2**：主线批次 1（锁门后端硬伤 P0/P1）与批次 2（UI 控制栏修复）可先行推进，与本专项无冲突。
