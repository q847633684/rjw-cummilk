# 泌乳系统逻辑图

本文档描述 rjw-cummilk 泌乳系统。现行激素契约只在〇节完整写出。第二～四节描述现行数据流，激素数字以〇节为准。第十二节保留仍在用的池、反射、压力和炎症公式。文中仍把 **L** 写成当前状态量的段落，属于已弃用的旧模型，不要按那些段落改代码。

---

## 〇、激素层状态机（已实现）

激素层拆成回乳储备 **U**、产量档 **Severity**、吸吮刺激 **S**，以及永久旁路。玩家态 **L** 弃用，不做旧档回填。双池满度、按侧 R/P/I、环境倍率、额外饥饿职责不变。`drive = 0.5 × yieldMult(Severity)`。

### 状态变量

| 符号 | 含义 | 存档 |
|------|------|------|
| **U** | 回乳储备天数。规律有效排空时保持；停止排空后下降，到 0 断奶 | 是（`BodyFluid.WeaningReserveDays`） |
| **最近有效排空** | 上次有效排空的 tick | 是 |
| **Severity** | Lactating 严重度，决定产量 | 是（原版 hediff） |
| **S** | 吸吮刺激度 0~1。参与喷乳和显示，不减慢扣天数 | 是 |
| **永久** | 基因或动物常开旁路 | 派生，不另存 |

### 产量

- `Severity >= 0.5`：`yieldMult = 1 + (Severity − 0.5)`。`0.5 → 1.0×`，每再多 `0.5` 增加基础产量的 `50%`。Severity 硬顶 `3.0`，最高 `3.5×`。
- `Severity < 0.5`：`yieldMult = Severity / 0.5`，再钳到 `[0.1, 1]`。
- 仅当进入时或落地后 Severity 已经 `>= 0.5`，回落与维护才以 `0.5` 托底。原本和落地都低于 `0.5` 的保持低剂量。
- `Severity > 0.5` 时按约 2 游戏日半衰期向 `0.5` 回落。仍在维持窗口内时暂停回落。回落不断奶。
- 挤奶件数不再按 `ceil(Severity)` 叠乘。`lactatingEfficiencyMultiplierPerStack` 默认 `1.0`，只作为与 Severity 无关的平坦倍率。

### 维持与回乳

- 有效排空：当前 tick 往前 60000 tick 内累计排出达到当时 `maxFullness` 的 `0.35`，或本次把当时已有的奶基本排空。基本排空要求排空前奶量至少为 `max(0.1, maxFullness × 0.1)`，避免极小残量被抽干也算有效排空。完整亲喂按已有效排空计。计入：手挤、机挤、自挤、亲喂、泵奶。不计入：溢奶、上锁渗漏、乳腺护理排淤积、偷喝。
- 维持窗口：人形 `1.0` 游戏日。动物 `max(1.0, milkIntervalDays)`。开始泌乳时先给一个维持窗口的宽限。
- 窗口内有有效排空时，U 保持不变。超过窗口没有有效排空时，U 每天下降 `1 × (1 + stasisAccel)`；炎症开启时再乘 `(1 + η·I)`。下降不乘 `E_tol`。
- 饥饿停产期间暂停 U 下降。空池上的挤奶尝试不算失败排空。
- 回乳开始后再次有效排空时，U 恢复到最近一次给药或分娩写入的储备。同一次给药或分娩只恢复一次，避免之后每次排空都把已经消耗掉的大储备整份恢复。
- `weaningFactor` 按池侧存储，只继续降低该侧流速。全局值是各侧平均值。断奶只看 U。
- 上锁、拒绝挤奶或倒地导致无法排空时，超过维持窗口后照常回乳。
- U 降到 `0` 且不是永久旁路时，移除 Lactating、清双池、清 S 与附属药物 Hediff。
- 有效排空不抬 Severity。Severity 只由服药、分娩和回落决定。
- S 在吸吮时升高，约 12 小时半衰期回落。被挤一侧的喷乳反射 R 照旧抬高。挤奶不再给 L 加量，也不再把 Severity 往 1 推。

### 服药、分娩与旁路

- 普通催乳素基准日 `baselineMilkDurationDays` 默认 `7`。这是没有有效排空时回乳储备能撑多久，不是规律排空时的寿命上限。
- 有 `toleranceChemical` 时：`ΔU = 药基准日 × (rawSeverity / 0.5) × E_tol(t_before) × 种族药物倍率`，再乘剂量份数。没有该字段时不乘 `E_tol`。药参见 `BodyFluidLactatingDrugExtension`（基准日、吸收延迟倍率/跳过、兴奋门槛、诱发/负担标记）；缺扩展回退设置与代码默认。
- Severity 增量用 XML severity × 份数，不用耐受削过的值，再钳到 `3.0`。U 独立累加，不受 Severity 上限限制。
- `TryMergeWith` 只合并 Severity，不加 U，并保留小数。U 只在生效结算处加一次。补药后 U 与 Severity 不低于补药前。
- 吸收延迟队列按剂保存是否豁免耐受。同 tick 到期的各剂分别计算 ΔU 后再相加。
- `BodyFluid_Lucilactin` 的 Lactating GiveHediff 不带 `toleranceChemical`。Joy 上的该字段保留。它不再制造永久泌乳。
- 分娩写入或叠加 `birthInducedMilkDurationDays`，不乘药物 `E_tol`。落地 Severity 至少 `0.5`。
- 性爱促泌只增加少量 U：`rjwSexLactationBoostDeltaS / 0.5 × 1` 天，再乘种族药物倍率。基准是 1 天，不用 `baselineMilkDurationDays`。
- 永久基因或动物常开时，U 不下降，也不因 U 归零结束。Severity 低于 `0.5` 时抬到 `0.5`，已高于 `0.5` 的不压回。永久基因不再写成 `0.9999`。
- 永久基因移除或关掉动物常开后，从当时写入一份基准回乳储备。
- 缺少 U 且 `ReserveInitialized` 为 false 时给基准储备，不用 `0`。已初始化的 U 按存档值保留，包括 `0`。
- 非可挤奶类人继续把 Severity 钳在 `0.9999`。
- 生物雕塑舱的泌乳加强只增加少量 U。Cumpilation 催乳若进入本模型，同样只加 U。
- 悬停：维持窗口内显示维持中，并显示停止排空后还剩多少 U。永久显示永久。
- `RemainingDays` 只读当前 U，不初始化储备。初始化放在给药、分娩、tick、池更新、流速拆解、调试字符串，以及悬停、括号标签、产奶表和心情判断这些显示路径。永久泌乳的悬停、括号标签和流速拆解不读剩余天数，也不因此初始化。生育读取走 `ReserveInitialized` 与 `WeaningReserveDays`。尚未初始化时按维持中、剩余比例 1 计算。
- 生理流速、生育系数和产后缓解的纯计算在 `LactationPhysiologyMath`。游戏对象上的取值在 `LactationPhysiologyHelper`。
- 激素饱和不再改 drive。`enableToleranceDynamic` 的 μ 改读 Severity。
- 设置默认 7 只作用于尚未保存过的 `baselineMilkDurationDays`。

```mermaid
stateDiagram-v2
  [*] --> Idle
  Idle --> Active: drugDelayDone_or_birth_or_permanentEnter
  Active --> Idle: U_le_0_and_not_permanent
  Active --> Active: maintain_U_inside_window
  Active --> Active: drain_U_after_window_without_emptying
  Active --> Active: doseAdd_U_and_Severity
  Active --> Active: effectiveEmptying_refresh_maintenance
```

---

## 一、符号与概念

| 符号/概念 | 含义 |
|-----------|------|
| **L** | 已弃用。旧模型把 L 当作唯一状态量，L ≤ 0 时泌乳结束。现行断奶只看 U，见〇节 |
| **E_tol(t)** | 统一耐受系数 = max(1 − 耐受 t, 0.05)。实现可选用指数：E_tol = [max(1−t, 0.05)]^exponent（toleranceFlowImpactExponent）；设置 allowToleranceAffectMilk 关闭时恒为 1。 |
| **D(L, E, S)** | 已弃用的旧日衰减。现行 U 下降见〇节。`stasisAccel=clamp((undrainedDays−0.5)·0.5, 0, 1.5)` 仍用于加快 U 下降 |
| **双池** | 左乳/右乳多对独立池，总满度=所有乳池之和。**结构**：GetBreastPoolEntries 按「每个 hediff = 一对乳房」生成条目：每个 RJW 乳房 hediff 产生 key_L、key_R 两条，同一对共享 PairIndex。**容量**：每个 hediff 的容量 = 该 hediff Severity×容量系数×容量基因倍率，**同时计入左池与右池**（开启 `enableBreastAsymmetry` 且开启 `rjwBreastSizeEnabled` 时左右按种子拆分，左权重∈[0.85,1.15]、右=2−左，总仍≈2×；`loadID < 0` 时用 `StableSeed`；关尺寸时保持每对 0.5+0.5）；未开不对称时左池总容量 = 右池总容量 = 所有 hediff 容量之和，总容量 = 2×该和（与 maxFullness 同源）。人形泌乳时健康页挂非 SexPart 侧状态 `BodyFluid_BreastSide*`；乳腺炎罚流按 `mastitisInflamedSides`。**流速**：按 `breastFlowSizeMode`（默认 SoftSqrt：Def×partFluid×√；Full：完整 Comp.FM、不乘 √）；每个 hediff 的流速分量**同时计入左、右**。关 `rjwBreastSizeEnabled` 时每对固定容量 0.5、流速×1。**进水**：每 60 tick 按对分组，每对用 LactationPoolState.TickGrowth 进水；**压力 P、喷乳反射 R、状态 Conditions 均按「该乳该侧」**：P_侧 = 该侧满度/该侧撑大容量，R 按 sideKey 存于 letdownReflexByKey，Conditions：有 `mastitisInflamedSides` 时只罚命中侧，否则回退 GetMilkFlowMultiplierFromConditions(该对 Part)。**撑大按对**：仅当该对两侧都达基础容量后，该对才允许向 1.2× 撑大。**挤奶/吸奶**：与吸奶共用 DrainForConsume，按对总满度从高到低、每对选较满一侧（相同时先左）扣量，**扣量后仅对被扣的池侧**调用 OnGatheredLetdownByKeys(drainedKeys) 提升该侧 R。**无乳房 hediff 时不建池**（关尺寸仍建池，见 要点.md）。 |
| **吸收延迟** | 服药后延迟 tick = 基准 2500 × Lerp(1.5→0.5, BodyResourceGrowthSpeed 钳 0.25～2 上归一)，到点后才挂 Lactating 并进水（ADR-002） |
| **L 结束阈值** | 已弃用。现行在 U 降到 0 且不是永久旁路时结束泌乳，见〇节 |
| **变量与公式** | R（喷乳反射）、P（压力比例）、I（炎症）、D_eff、PressureFactor、H(L) 等定义与公式见**第十二节**。 |

---

## 二、端到端逻辑链（总览，已实现）

```mermaid
flowchart LR
    A[服药/分娩] --> B[吸收延迟或立即]
    B --> C[写入 Severity 与 U]
    C --> D[每 200 tick: 维持或下降 U]
    D --> E{U ≤ 0 且非永久?}
    E -->|是| F[移除 Lactating，清双池]
    E -->|否| G[每 60 tick: Severity 驱动双池进水]
    G --> H[挤奶/吸奶从双池取]
    H --> D
```

**数据流简述：**

- **服药** → outcomeDoers 加 Lactating + 耐受 → 已在泌乳则立即写入 Severity 与 U；否则移除刚加的 Lactating，入队或立即生效。每剂按自己的 toleranceBefore 与豁免标记计算 ΔU 后相加。Severity 增量用 XML severity × 份数，钳到 3.0。→ **每 200 tick** 在维持窗口内保持 U；超过窗口没有有效排空时 U 下降。U≤0 且非永久 → 移除 Lactating、清双池。→ **双池每 60 tick 由 `0.5 × yieldMult(Severity)` 进水**。挤奶/吸奶达到有效排空时刷新维持，不抬 Severity。

---

## 三、触发与进水阶段（已实现）

```mermaid
flowchart TB
    subgraph 触发["触发阶段"]
        A[吃药] --> B[吸收延迟]
        B --> C{水池开启}
        D[分娩] --> C
    end

    subgraph 进水["进水阶段"]
        C --> E[每次吃药: 写入 Severity 与 U]
        E --> F[按对分组 PairIndex]
        F --> G[每侧流速 = …×Conditions_侧×PressureFactor(P_侧)×R_侧倍率]
        G --> H[每对 TickGrowth 进水；撑大仅当该对两侧都达基础容量]
        H --> L[各左池水位↑]
        H --> R[各右池水位↑]
    end

    subgraph 容量["容量（每个 hediff = 一对）"]
        I[每个 hediff 容量 = Severity×容量系数，同时计入左与右]
        J[左池总容量 = 右池总容量 = 所有 hediff 容量之和]
        K[总容量 = 2×该和]
        I --> J --> K
    end
```

- **流速公式**：每侧流速 = 该侧条目的 FlowMultiplier × flowPerTickScale × **Conditions_侧** × **PressureFactor(P_侧)** × **R_侧 倍率**；flowPerTickScale = (drive×饥饿×Genes×月经×雌激素×流速倍率×**环境**)/日 × (deltaTicks/60000)，当前地图 deltaTicks=60，LOD=300。月经在卵泡、排卵、黄体和怀孕时略降流速，出血和恢复期为 1。Gonadz 雌激素按 `1.10 − 0.20 × t` 调整，雌激素越高流速越低。**环境** = `GetEffectiveEnvironmentFlowMultiplier`（退奶平均值/应激/Cum/泵/产后曲线/昼夜/失血 × Dubs 口渴），进水、悬停、额外饥饿三处同调。各侧再乘该侧退奶系数相对平均值的比例。产后未满 1 天流速 ×0.6，满 1 天且未满 3 天 ×1.3，之后 ×1.0。睡眠 ×1.12，醒着且当地 22:00 至 6:00 ×1.06，其余 ×0.95。`BloodLoss` 严重度不超过 0.30 时为 1，之后平滑降到严重度 1.00 时的 0.30。drive = `0.5 × yieldMult(Severity)`，激素饱和不再改 drive。**P_侧** = 该侧满度/该侧撑大容量（适应后基础×1.2）。**Conditions_侧**：有侧炎集合则仅命中侧受罚；否则 GetMilkFlowMultiplierFromConditions(该对 Part)。**R_侧**：按 sideKey 存于 letdownReflexByKey；吸奶/挤奶**仅对被扣量的侧**抬 R，随池步进衰减。公式与参数见第十二节。



---

## 四、存在时间（U 驱动）与泌乳结束（已实现）

```mermaid
flowchart LR
    U[每次吃药: 写入 Severity 与 U] --> V[每 200 tick: 维持或下降 U]
    V --> W{U ≤ 0 且非永久?}
    W -->|是| X[停止进水、清双池、移除 Lactating]
    W -->|否| V
```

- **剩余天数**：显示回乳储备 U。维持窗口内也显示停止排空后还剩多少 U。永久显示永久。
- **吸吮刺激度 S**：完整挤奶/吸奶会话 `OnGathered`→`NotifySuckStimulus(0.35)`，便携泵开着每 Rare `0.06`；每 200 tick 指数衰减（时间常数约 12h / 30000 tick）。S 只参与喷乳和显示。
- **实现**：每 200 tick 更新 U 与 Severity。维持、下降、恢复和结束的完整规则见〇节。

---

## 五、挤奶/吸奶与选侧

```mermaid
flowchart TD
    A[开始吸奶/挤奶] --> B[按「该对总满度」从高到低排序]
    B --> C[取当前最满的一对]
    C --> D{比较该对左乳与右乳水位}
    D --> E[选最满的一侧]
    E --> F[从该侧取奶]
    F --> G{需求满足?}
    G -->|是| H[结束]
    G -->|否| I{该侧还有奶?}
    I -->|否| J[同对另一侧 或 下一满的对]
    I -->|是| F
    J --> D
```

- **双库**：Charge = 原版保底槽（容量 `fullChargeAmount`、灌速原版×`BodyResourceGrowthSpeed`，不吃胸型/压力/Severity）；乳池 = 乳房/激素扩展槽。取奶（吸奶/挤奶/泵/外部基类 fullness 对账）一律 `DrainDualStore` 按存量比例扣两库；胸锁在入口拦截。`NotifyCountedDrain` 用合计池当量。
- **挤奶（Gathered）**：`DrainDualStore`（池当量）→ 池侧仍按「哪对最满」优先扣；Charge 份额摊到各侧供分瓶。有效排空刷新维持，不抬 Severity。
- **吸奶（GreedyConsume）**：`DrainDualStore`（营养）；drainedKeys 传入 OnGatheredLetdownByKeys。不再 SyncChargeFromPool。
- **两侧水位相同时**：**先左**（与性别/变性/无性别种族无关）。代码：`preferLeft = true`。
- **PreferHealthy**：多对时健康对优先；**同对内**亦优先健侧（再比满度）。**吸奶**路径（亲喂 / 便携泵 / 伴侣协助等带 `PreferHealthySides()`）走 PreferHealthy；**挤奶**默认 `DrainSideOptions` 不带 PreferHealthy，同对内**先扣更满一侧**（满度相同仍先左）。指定窗 `preferPairIndex` 将该对两侧列入 PriorityKeys。
- **月经/漏奶**：`Clamp01(合计池当量/(maxFullness+Charge池当量容量))`。**RJW 视觉**只读乳池 `Fullness/maxFullness`（保留 1.0..1.2 撑大区），不吃 Charge。

---

## 六、满池处理（撑大与溢出）

- **压力软抑制**（当前实现）：**按侧**计算，每侧流速乘 **PressureFactor(P_侧)**，**P_侧 = 该侧满度/该侧撑大容量**（适应后基础×StretchCapFactor）。默认 **Pc=0.85、k=6、f_min=0.02**（可在设置调陡）；UpdateMilkPools 每侧用 GetPressureFactor 抑制该侧流速，不截断 L。撑大、胀满 hediff、满池计数仍正常；回缩随池步进（当前地图 60 tick，LOD 合并）。
- **回缩吸收**：回缩时超出基础容量的部分（未溢出）视为被身体吸收。`UpdateMilkPools` 按本步 `reabsorbedThisStep` 直接加回饱食度（×效率×basis），并缓存实测日速率供悬停；可设置开关与效率（0~1）。有 DBH 口渴桥时对称返还口渴。
- **饥饿应急回吸收**：同一步内，若 `CurCategory ≥ UrgentlyHungry` 或 `CurLevel ≤ 0.15`，从池再抽刚好把 `CurLevel` 托到 **0.20** 所需量（仍受效率折损），累加进同一 `reabsorbedThisStep`。不喂满、不抢食堂；极度饥饿时 `BodyResourceGrowthSpeed=0` 已停产，无边产边吸循环。远行/囚禁/倒地均走池步进，无额外 Job。
- **撑大（按对）**：每对独立判定。仅当**该对两侧都达到基础容量**（左≥左基础容量且右≥右基础容量）后，该对才允许总水位超过基础总容量，向撑大上限（单侧 1.2×基础容量）继续进水；否则该对只填到基础容量，富余流速填入该对另一侧或溢出。实现：UpdateMilkPools 按 PairIndex 分组，每对调用 LactationPoolState.TickGrowth。
- 撑大后超出基础容量的部分，排水后每 60 tick 乘 `1 − clamp(ShrinkPerStep/健康度, 0, 0.2)`（健康作用于步长，低健康回缩更快），约 1 游戏日回缩到基础容量。
- **饥饿停产**：`hungerFactor≤0` 时 `flowPerTickScale=0`，**不**早退；回缩/喷乳衰减/耐受/满池计时/炎症/退奶仍跑。
- **溢出**：超过撑大上限的部分计入溢出，累计达 `OverflowFilthThreshold`（**0.10**）生成 1 格污物（不扣水位）。人奶污物回收 `filthNecessaryForOneUnit=12` → 约 1.2 瓶溢出最多回收 1 瓶（≈83%），防刷营养。`OverflowSensitivity` 只放大污物量；营养和口渴按实际溢出结算。自动停流侧丢掉的溢出不计营养。`AutoStopWithoutOverflow` 侧到达硬顶后该侧流速为 0；全部有效侧都是自动停流且各自到硬顶时，即使开着压力也视为停产、不再扣粮。
- **乳垫**：`DepositOverflowFilth` 先经密封/乳垫吸收，**未外泄**部分不叠湿衣、不落地污物；被动胸前洇湿在垫未满时不表现外漏。吸收按**左右分储**（各半总容量），溢奶灌垫按本 tick 分侧漏量分配；更满侧先显深色/鼓起。垫吸满后与未穿垫相同（湿衣/走路滴渍/污物）。`OnOverflow` 湿衣叠层按本 tick 分侧漏量累加 `ShirtWetLeft/Right`；无分侧漏量时仍同步双侧重试。
- **单乳/单侧**：某对仅一侧有容量时，该对按单侧进水（SingleBreastTickGrowth）；单侧满到基础容量后即可撑大。
- **一侧满（未达两侧都满）**：该侧不再进，本 tick 流速全部加到同对另一侧；仅当另一侧也填到基础容量后，才允许该对撑大。
- **满池口径**：舒适线仍为 **0.95**（口径不变）。`ticksFullPool` 与炎症满池压力的 **P** 改看**更满侧**：该侧聚合满度 ÷ 该侧聚合基础容量（适应后）；达线才累加满池 tick；**回落滞后**：任一聚合侧仍 ≥0.95 时不清零 `ticksFullPool`（线不变）。胀满 hediff / 心情等仍以总满度 `ComfortFullThreshold = 0.95×maxFullness` 为辅助口径。停耗粮用撑大硬顶 `GetStretchTotalCapacity`（关压力时）。全部有效侧都是自动停流且各自到硬顶时，开压力也停耗粮。硬顶截断按**各侧** clamp，勿总比例 `SetFullness`（多对缩小时否则会误扣未超限对）。
- **池间隔更新**：60-tick 内 `GetBreastPoolEntries` / adaptMult 只取一次，透传 UpdateMilkPools / DecayLetdownReflex。额外饥饿按本步毛产量结算并缓存日速率；悬停优先读该缓存，步进间隙仍显示上次实测值。
- **分娩哺育型预灌**：`EnsureMaxFullnessFromEntries` 后 `SetFullness`；空池按各侧 Capacity 比例写入（勿因 total≤0 直接 return）。
- **乳房悬停**：`entries.capacity` 已含适应；撑大 = capacity×StretchCapFactor；流速/DevMode 共用一次 `GetFlowPerDayBreakdown`。

---

## 七、UI 显示

| 位置 | 显示内容 | 实现 |
|------|----------|------|
| **哺乳期 hediff 悬停**（Lactating） | 全身：状态与停流口径一致（撑大中≠池满）；周期行并入耐受/吸收；风险≈0 不展开块；修正含饥饿（不含默认 Setting）；不列左右明细 | CompTipStringExtra、MilkRiskTipHelper |
| **健康页 RJW 乳房 hediff 悬停**（一对） | 对总览：总奶量/容量/满度/撑大上限 · 对总流速 · 左/右各一行（偏离 1.0 的喷乳/压迫/状态短注）· 非默认胸型特性；**DevMode** 才附完整乘数拆解 | `BreastPoolTooltipHelper.BuildBreastPairBlock`；撑大 = 容量×StretchCapFactor（entries 已含适应） |
| **健康页左/右乳状态悬停** | 仅本侧：奶量/容量/满度/撑大上限 · 本侧流速 · 本侧修正 · 炎侧提示；**DevMode** 仅本侧乘数 | `BreastPoolTooltipHelper.BuildBreastSideTip` |

- 哺乳期不展示各乳/各对明细，避免信息过载；悬停 RJW「一对乳房」看对总览；悬停左/右乳状态只看本侧。

---

## 八、数据流总览（输入→计算→输出）

```mermaid
flowchart LR
    subgraph 输入
        X1[回乳储备 U 与 Severity]
        X2[耐受 t]
        X3[种族]
        X4[乳房大小]
    end

    subgraph 计算
        Y0[E_tol = max(1−t, 0.05)；可选^exponent]
        Y1[吃药: 写入 Severity 与 U]
        Y2[每 200 tick: 维持或下降 U]
        Y3[容量 = 种族×乳房大小]
    end

    subgraph 输出
        Z1[左池水位]
        Z2[右池水位]
    end

    X1 --> Y1
    X1 --> Y2
    X2 --> Y0
    Y0 --> Y1
    Y0 --> Y2
    X3 --> Y3
    X4 --> Y3
    Y1 --> Z1
    Y1 --> Z2
```

- 流速 = 按侧求和：每侧 = drive×饥饿×Genes×流速倍率×**Conditions_侧**×**PressureFactor(P_侧)**×**R_侧 倍率**。R/P/Conditions 均按「该乳该侧」，变量与公式见**第十二节**。drive 见〇节。

---

## 九、吃药到生效的两种路径

```mermaid
flowchart TB
    Start[服用催乳药物] --> Doers[outcomeDoers: 加 Lactating + 耐受]
    Doers --> Postfix[Harmony Postfix: 移除刚加的 Lactating]
    Postfix --> TBefore[算 t_before, rawSeverity]
    TBefore --> Branch{有 World?}
    Branch -->|是| Queue[入队 WorldComponent，挂 BodyFluid_AbsorptionDelay]
    Branch -->|否| Immediate[立即 Δs=raw×E_tol×种族倍率, 加 Lactating, AddFromDrug, 心情]
    Queue --> Tick[到点: 移除延迟 Hediff]
    Tick --> Apply[ApplyDelayedLactating: Δs=raw×E_tol×种族倍率, AddFromDrug, 心情]
    Apply --> Done[Severity 与 U 写入完成]
    Immediate --> Done
```

---

## 十、心情与 Hediff 联动（时机）

| 时机 | 行为 |
|------|------|
| 药物生效时（延迟到点 / 立即） | ApplyProlactinMoodEffects：仅 marksDrugInduced 发 BodyFluid_Prolactin_Joy；兴奋门槛对照合并后 Lactating.Severity（补药）或到点后 parent.Severity（延迟），≥药扩展门槛则挂 High |
| 挤奶时 | 若药物诱发泌乳且存在 BodyFluid_Prolactin_Joy，给生产者 TryGainMemory(BodyFluid_Prolactin_Joy) |
| 每 60 tick | ApplyDrugInducedLactationEffects：药物泌乳时挂 BodyFluid_DrugLactationBurden；BodyFluid_LactatingGain 仅设置开启时挂 |
| 长期药物泌乳心情 | `drugLactationAccumulatedTicks`：药物诱发时每 tick +1；非药物或泌乳结束清零。**不**用 hediff.ageTicks（补药合并会重置）。≥900000（约 15 日）→ ThoughtWorker_LongTermDrugLactation |
| 久未挤奶心情 | Fullness/maxFullness ≥ 0.3 且距上次挤奶 ≥2 日；须有乳池条目，且 AllowEngorgedHediff 容量占比达到一半 |
| 满池心情 | Fullness ≥ 0.95×maxFullness；须有乳池条目，且 AllowEngorgedHediff 容量占比达到一半 |
| 高耐受低储备心情 | 人形、正在泌乳、非永久、催乳素耐受 ≥ 0.5，且回乳储备低于 `baselineMilkDurationDays × 0.5`，或 Severity ≤ 0.35 |
| 近溢出警报 | 满度≥90% / 胀满 /（满度≥50% 且溢出累计量≥阈值一半）/ 炎症风险≥0.55；没有会溢出的有效侧时不报溢出项；没有易感乳腺炎的侧时不报炎症风险，已有乳腺炎仍提示；挤奶后满度&lt;50% 清零 OverflowAccumulator，否则按本次 drained 扣减；Alert 的 overflow 项另要求 ratio≥0.5 |

---

## 十一、公式与常数

| 符号/名称 | 值 | 说明 |
|-----------|-----|------|
| baselineMilkDurationDays | 默认 7 | 没有有效排空时，单次普通催乳素写入的回乳储备天数 |
| k | 0.01 | 已弃用的旧 L 负反馈系数 |
| E_min | 0.05 | 耐受系数下限；E_tol = max(1−t, E_min) |
| E_tol 指数 / 开关 | 可选 | 实现支持 E_tol = [max(1−t, 0.05)]^exponent（toleranceFlowImpactExponent）；allowToleranceAffectMilk 关闭时 E_tol 恒为 1 |
| C_dose | 1 | 已弃用的剂量转 L 系数 |
| Prolactin 耐受/次 | 0.044 | XML，人类体型 |
| Lucilactin 耐受/次 | 0.176 | XML |
| 耐受日衰减 | -0.015 | XML severityPerDay |
| Prolactin rawSeverity | 0.5 | XML |
| Lucilactin rawSeverity | 2.0 | XML |
| 吸收延迟基准 | 2500 tick（≈1 游戏小时） | 基准 × Lerp(1.5→0.5, BodyResourceGrowthSpeed 钳 0.25～2 归一)；见 ADR-002 |
| LactationEndEpsilon | 1E-5 | 已弃用的旧 L 结束阈值。现行在 U 降到 0 时结束 |
| BaseValueTBirth | 10 | 已弃用的旧 L 重置值。永久旁路现行规则见〇节 |

- **给药**：ΔU 与 Severity 的完整规则见〇节。t_before = 吃药前耐受（本剂在 XML 中于 Lactating 之后加耐受，故 postfix 里用当前耐受即 t_before）。`TryMergeWith` 只合并 Severity，不加 U。
- **动物常开**：`IsAdultFemaleAnimalOfColony` 只表示殖民地成年可生育正常雌性动物（不含 Severity）。永久旁路的 U 与 Severity 规则见〇节。
- **双池流速**：**每个 hediff 表示一对乳房**。设置 `breastFlowSizeMode`（默认 SoftSqrt）：
  - **SoftSqrt（写实）**：`FlowMultiplier = Clamp(Def.fluidMultiplier × partFluidMultiplier) × √(基因前单侧容量/(0.5×容量系数))`（√ 钳 0.5～2）。**不要**用完整 `Comp.FluidMultiplier`（RJW 已在其中乘过 Severity）。
  - **FullFluidMultiplier（玩法）**：`FlowMultiplier = Clamp(Comp.FluidMultiplier)`，**不再**乘 √（避免尺寸双重计算）。
  左/右汇总见 GetMilkFlowMultipliersFromRJW。**左池流速** = FlowMultiplier_左 × drive × 饥饿 × Conditions_左 × Genes × 设置倍率 × 月经周期 × Gonadz雌激素 × R_左 × Pressure_左（按侧）；右同理。drive = `0.5 × yieldMult(Severity)`，见〇节。无乳房 hediff 时不建池。关 `rjwBreastSizeEnabled` 时仍建池：每对容量 0.5、流速×1。
- **双池容量**：**每个 hediff 表示一对**。开启尺寸时：容量 = Clamp(Severity×容量系数, 0, 10)×**容量基因倍率**（与流速基因分离；√尺寸用基因前），**同时计入左池与右池**。左池总容量 = 右池总容量 = 所有 hediff 容量之和；总容量 = 2×该和（= maxFullness 基础，不含组织适应）。关尺寸时：每对左/右各 0.5（×容量基因）。无乳房 hediff / 列表为空时不建池（Active=false；见 要点.md）。
  - **Conditions**：**优先侧炎集合**（`mastitisInflamedSides` 含该 sideKey 才罚）；否则按 Part（GetMilkFlowMultiplierFromConditions）；无问题=1，最低 0.5。该侧 `ImmuneToMastitis` 时为 1。新挂炎时 Clear+只绑最满侧；已有炎只抬 Severity 不扩集合。
  - **Genes**：rjw-genes 基因加成（如大胸/多乳），无=1，Clamp 0.5～1.5。
  - **流速倍率**：设置滑块 defaultFlowMultiplierForHumanlike，范围 0.25～2，默认 1（BaseDrive 0.5 → 双侧约 1 瓶/天）。挤奶上限 `MilkAmount`：关尺寸时每对 ×1；开尺寸时与流速模式同口径（SoftSqrt 乘 Def×partFluid；Full 乘完整 FM）。FM 钳 0～3（0=无流体，可触发 Alert）。
- **耐受**：完全由原版 ChemicalDef + outcomeDoers + SeverityPerDay 控制，代码只读 t 并算 E_tol。E_tol 可实现为 [max(1−t, 0.05)]^exponent（设置 toleranceFlowImpactExponent），allowToleranceAffectMilk 关闭时恒为 1。
- **R（按侧）、P（按侧）、Conditions（按部位）、I、PressureFactor、η、H(L)、D_eff、MilkQuality、组织适应**等常数与公式见**第十二节**。

---

## 十一（补）、能耗 / 产量 / 哺乳期效率 系数与属性

| 名称 | 是什么 | 在哪里用 | 实际作用 |
|------|--------|----------|----------|
| **泌乳额外营养系数（能耗消耗系数）** | 设置 `lactationExtraNutritionBasis`，滑块 0～300，150=1:1 | **只乘扣粮、不乘灌速**。三路：① `AddedNutritionPerDay`（Postfix：`base×basis`；双满/`basis≤0`/停产→0）经 Need_Food 常驻；② `TickIndependentCharge`：`foodCost=actualGain×basis`；③ `SettleNutritionFromProduction`：池产量×PerPoolUnit×basis。`pendingAddedNutritionCredit` 先冲 Charge 再冲 Settle，只扣净额。常驻营养当日有效值为 0 时保留已预扣额度，等后续产奶结算冲抵；`ClearPools` 清空该额度。该额度随当前键入档。机械体无 pending，能量全额扣池账。 | **全局扣粮倍率**。150=1:1；0=不扣但仍可灌 Charge/池；300=扣两倍。悬停三行（常驻/Charge净/池净）合计=真实掉饿。 |
| **池↔奶↔营养** | `MilkNutrition.PerPoolUnit` | Gathered：大乳只扣整瓶；产瓶 `gatherCarryover` 累计取整（无 RoundRandom）；吸奶：扣池 nutrition/PerPoolUnit，返回 drained×PerPoolUnit | UI 预计件数 = 当前总满度（不乘 milkAmount）；milkAmount 仅为单次可排上限。1 瓶人奶 ≈ 0.85 营养；分装原版牛奶 1→17。 |
| **泌乳胃扩容** | `LactationFoodMaxBonus` | `Need_Food.MaxLevel` += clamp(maxFullness×PerPoolUnit, 0, 5)；饥饿线锚 0.40、极度饥饿锚 0.15（防倒挂）；连吃最多 4 份且仅正餐（非药、一次 1 份、营养≥0.45） | 不含撑大 1.2×；只随基础容量+组织适应刷新。悬停显示「泌乳胃容量」。 |
| ~~产量属性乘数（MilkAmount / BodyFluid_Milk_Amount_Factor）~~ | **已删除**。原为种族 milkAmount × Stat 倍率 | — | 产出已 1 池单位→1 份奶；仅保留种族 milkAmount 作为每次挤奶可排池单位上限（ResourceAmount），不再有 Stat 乘数。 |
| ~~哺乳期效率属性乘数（MilkGrowthMultiplier / BodyFluid_Lactating_Efficiency_Factor）~~ | **已删除**。原仅用于悬停「倍率」显示 | — | 池子流速已用 BodyResourceGrowthSpeed + Conditions/Genes，无需单独效率 Stat。 |

---

## 十二、变量定义与公式参考（四层模型）

本节集中定义第二～十一节所用变量与公式（R、P、I、PressureFactor 等），**均已实现**；新档「简单」预设下压力/喷乳/炎症等默认关闭，写实预设开启，亦可在健康页单独开关。现行长期状态是 U 与 Severity，见〇节。R/P/I 为快/中速状态，时间尺度分离，无循环发散。下面仍把 L 写成主状态的条目属于已弃用的旧模型。

### 12.1 模型概览

| 层次 | 含义 |
|------|------|
| L | 已弃用。现行驱动是 `drive = 0.5 × yieldMult(Severity)`，见〇节 |
| P | **按侧**压力比例 P_侧 = 该侧满度/该侧撑大容量；PressureFactor(P_侧) 软抑制该侧流速 |
| R | **按侧**喷乳反射（letdownReflexByKey[sideKey]）；仅被挤奶/吸奶的池侧受刺激升高，各侧独立衰减 |
| C（Conditions） | **优先侧炎集合**，否则按 Part；GetConditionsForSide |
| I | 炎症负荷；动态累积，触发乳腺炎并参与 L 衰减（η·I）|

### 12.2 变量定义

| 类型 | 变量 | 范围/定义 | 时间尺度 |
|------|------|-----------|----------|
| **慢变量** | L(t) ≥ 0 | 已弃用。现行慢变量是 U 与 Severity，见〇节 | 天 |
| **中速变量** | I(t) ≥ 0 | 炎症负荷 | 小时 |
| **快变量** | R_侧(t) ∈ [0, 1] | 喷乳反射敏感度，**按 sideKey 存储**（letdownReflexByKey） | 分钟 |
| **派生变量** | P_侧(t) = F_侧(t) / F_侧_max | **按侧**压力比例；F_侧 = 该侧满度，F_侧_max = 该侧撑大容量（1.2×基础容量） | 分钟 |
| **按侧 / 回退按部位** | C_侧 | 侧炎集合命中或 Part 有乳腺炎 | 分钟 |

### 12.3 激素层（Hormone Layer，已实现）

产量、驱动和 Severity 回落的完整规则见〇节。

### 12.4 反射层（Let-down Reflex）

- **连续衰减**  
  **dR/dt = −λ·R**。  
- **离散实现**  
  **R_{t+Δt} = R_t · exp(−λ·Δt)**。建议 λ = 0.02～0.05（每分钟）。  
- **加成模式**（**letdownReflexBoostMultiplier** &gt; 1，默认 2）  
  - 吸奶/挤奶时 **R 升高**（+ΔR，R ≤ 1）；之后 R 随时间衰减，**可衰减到 0**（R 无下限）。  
  - **进水流速倍率** = **1 + R×(boost−1)**：**R=0 时倍率为 1**（正常进水），R=1 时为 boost 倍（如 1.5～2.5）。**倍率最低为 1，不会变成 0**。  
  - **效果**：被吸奶/挤奶后，进水量在 boost 倍水平维持一段时间（由 λ 决定衰减快慢），随后逐渐回到 1 倍。  
- **旧模式**（boost ≤ 1）  
  流速 × R，R 有下限 **letdownReflexMin**（默认 0.25），避免无刺激时产奶归零。  
- **事件触发**  
  挤奶/吸奶：DrainForConsume 记录 **drainedKeys**（本次被扣量的池侧），**仅对这些 sideKey** 调用 AddLetdownReflexStimulus(sideKey)，**R_侧 ← R_侧 + ΔR**，Clamp 至 1。建议 ΔR = 0.3～0.6。未受刺激的侧 R 不变。
- **促排药** `BodyFluid_OxytocinSpray` → `BodyFluid_OxytocinLetdown`：不涨耐受、不开奶；持有期间 ΔR ×1.65。仪式 `BodyFluid_RitualLetdownBoost` ×1.5。
- **停药退奶联动**（**仍泌乳**时触发）：① 增产 `Cumpilation_ActiveMammaries` 消退。断奶后不开窗。**分娩清诱导标志不触发**（`AcknowledgeDrugInducedClearedWithoutWithdrawal`）。效果：`AddCapacityAdaptation(适应上限×0.35)`（默认约 +7% 基础容量，受硬顶钳制）；各侧 R×0.45；淤积 +0.6；炎症脉冲 0.08；约 1 日窗内 ΔR×0.55、抽吸效率 0.85、排空门槛 0.50（否则再淤积）、MTB×0.65、满池堵塞压力×1.35；偏满可进护理。

### 12.5 压力层（Pressure Model）

- **软抑制**（替代当前满池硬停；**仅写实预设 / enablePressureFactor**）  
  代码实现为带下限 Logistic：  
  **f(P) = f_min + (1−f_min) / (1 + exp(k·(P − Pc)))**  
  **现行默认（BodyFluidSettings）**：**Pc = 0.85**，**k = 6**，**f_min = 0.02**（曲线较缓，满池约保留 2% 流速）。  
  简单预设关闭压力：撑满后硬停（倍率 0）。  
- **压力因子下限**  
  **pressureFactorMin**（默认 **0.02**）：满池时不低于此值，撑大与溢出仍可发生。若想要更「陡降 + 满池仍明显微产」，可调 Pc≈0.9、k≈25～40、f_min≈0.05～0.15。  
- **性质**：约 Pc 前影响小，之后下降；满池不低于 f_min。  
- **P_侧**：**P_侧(t) = F_侧(t) / F_侧_max**，F_侧_max = 该侧撑大容量（基础×StretchCapFactor）。

### 12.6 乳汁生成流速方程

- **总流速**  
  **Flow(t) = Σ_侧** [ base × **C_侧** × **PressureFactor(P_侧)** × **R_侧 倍率** × FlowMultiplier_侧 ]，base = drive × H_hunger × G × 流速倍率（含 Setting）。  
  - **C_侧**：GetConditionsForSide（侧炎集合优先，否则按 Part）。  
  - **R_侧 倍率**：加成模式（boost&gt;1）时为 **1 + R_侧×(boost−1)**，用**原始 R、不抬 minR**，R≈0（或 key 已清）时倍率=1；旧模式时为 **R_侧**（含 letdownReflexMin 下限）。  
- **按侧分配**：实现上**每条目（每侧）独立**——该侧流速 = FlowMultiplier × flowPerTickScale × C_侧 × PressureFactor(P_侧) × R_侧 倍率。同对左右共享该 hediff 的 FlowMultiplier，但 P_侧、R_侧、C_侧（若该对 Part 有乳腺炎）可不同。多对时各对条目同上，总流速为所有侧之和。

### 12.7 池子更新方程

- **F(t+Δt) = F(t) + Flow·Δt − Drain**  
  限制 **0 ≤ F ≤ F_max**。  
- **若 F ≥ F_max**：不截断 L，仅由 PressureFactor 自然抑制流速（软停流）。

### 12.8 炎症动态模型（Inflammation）

- **累积**  
  **dI/dt = α·P²·FullGate + β·Injury + γ·BadHygiene − ρ·I**  
  其中：α = 压力影响，β = 伤口系数，γ = 卫生系数，ρ = 自然恢复率。  
  **P** 为更满侧聚合满度 ÷ 该侧聚合基础容量；**FullGate**：连续满池 tick（更满侧 ≥0.95、回落时任一侧仍 ≥0.95 则计数不清零）≥ **60000** 时为 1，否则为 0。伤/卫生项不受此门控。  
- **离散**  
  **I_{t+Δt} = I_t + Δt·(α·P²·FullGate + β·Injury + γ·BadHygiene − ρ·I_t)**，限制 I ≥ 0。步进在当次满池计时更新之后。  
- **乳腺炎触发**  
  **if I ≥ 有效 I_crit ⇒ Mastitis**。有效 I_crit = inflammationCrit ×（enableMilkQuality 时 ×(1+milkQualityProtectionFactor×MilkQuality)）× max(0.01, GetMastitisMtbGeneMultiplier)，代码统一走 `GetEffectiveInflammationCrit()`（触发 + EstimateRisk01 / BuildRiskTipBlock）。

### 12.9 回乳储备（已实现）

维持、下降、断奶和 S 的完整规则见〇节。

### 12.10 挤奶真实化

- 挤奶/吸奶时：**仅对被扣量的池侧提高 R_侧**（OnGatheredLetdownByKeys(drainedKeys) → AddLetdownReflexStimulus(sideKey)）；**降低 P_侧**（Drain 减该侧池）；**抬 S**（0.35）。有效排空刷新维持，不抬 Severity。便携泵开着 Rare 抬 S（0.06）且抽到奶时 `MarkGatheredNow`。
- **挤奶台强度**（`Building_Milking.intensityMode`）：标准 / 温和 / 强力。温和：速度×0.75、产量×0.9、I 脉冲 −0.02、喷乳×1.35；强力：速度×1.25、产量×1.1、I 脉冲 +0.05、喷乳×0.75。Gather 后写炎症脉冲与喷乳倍率；**自挤机格**会话偏置组织适应 θ（强力更抑）；他人近台贴身手挤仍走手挤 θ。
- **Gathered 按侧出货**：总件数仍按产量公式取整，再按各侧扣量比例分摊（最大余额法）；**每侧独立盖章**（病对只压该侧堆）。与便携泵按侧分瓶同口径。
- **哺乳垫** `BodyFluid_NursingPad`：`OnSkin`+Torso，可与 `BeltsOnSkinBondage` 文胸/泵叠穿。
- **便携吸奶泵**（`BeltsOnSkinBondage`+Torso；与乳饰/泵互斥；原版 OnSkin 衬衫与 Middle/Shell 外套可盖；密封=带锁泵关）：
  - **无锁** `BodyFluid_PortableBreastPump`：穿戴者**自管**开/关，**无权限门**；可自穿脱。
  - **带锁** `BodyFluid_LockedPortableBreastPump`：Hololock 不可自脱；**开关**只认配对 Holokey（名单管意愿，不管锁）。
  - **开着**：RareTick 持续抽；`DrainForConsume` 按侧记账 → **各侧独立缓冲**，满 1 出该侧一瓶并按该侧品质盖章（侧内跨 tick 仍取最差样；病对侧压劣质）。**空吸**促泌（×1.25）；饥饿停产不抬 S，抽奶抬 0.06 / 空吸 0.03；抽到奶时刷 `lastGatheredTick`（不刷工单残量窗）。Gentle；不走 `Gathered`。
  - **嘴吸/亲喂/乳腺护理不并行**：Job 开始时 `TryStopPumpForAccess` 关泵（无锁任何人可关；带锁开着须 Holokey）。关后若带锁则密封，再走临时开锁。人类 `CanMomBreastfeedBabyNow` 预检密封与「能否关泵」。
  - **关着**（无锁/带锁均）：奶留在罩内；**不走** `HandleOverflow` 对外喷衣、湿衣、落地污物；`NearMilkOverflow` 不按「没戴罩」报对外溢出；罩/缓冲满靠现有 `BodyFluid_BreastsEngorged`；开泵仍 `DrainDualStore` 装瓶并清空罩内缓冲；带锁关仍挡他人吸挤（`IsBreastChastityLocked`）。
  - **无锁关着**：只停本泵抽取 → 涨奶链（其它吸/手/机通道仍可）。
  - **带锁关着**：**胸部全局密封**（`IsBreastChastityLocked` / `CanAccessBreasts`）——拦一切吸/挤/护理，直至持钥开泵或 Job 内临时开锁；闷渗/失控渗漏不再对外喷污（罩内胀痛）。
  - **不与罩叠穿**（同贴肤层互斥）；罩与泵二选一。
### 12.11 扩展机制（简单预设默认关；写实一键全开）

- **耐受动态**：dE/dt = μ·L − ν·E；mod 维护有效耐受 E，用于流速/衰减的 E_tol。代码默认关，写实预设开；**enableToleranceDynamic**；μ、ν 为 **toleranceDynamicMu/Nu**（每游戏日）。  
- **组织适应**：长期高 P 时 dF_max/dt = θ·max(P−0.85, 0) − ω·(1−P)；适应量摊入各侧进水/撑大容量。代码默认关；写实/`SetFourLayerEnabled(true)` 一并开；**enableTissueAdaptation**。外部乘子（`TissueAdaptationExternalMods`）：Boobitis θ×2.5；束胸类服装 θ×0.25、ω×2；机/手挤短时 θ 偏置。**不写** FluidMultiplier。  
- **MilkQuality**：MilkQuality = f(Hunger, I)；影响乳腺炎阈值、悬停、挤奶盖章（`CompShowProducer.milkQuality`）、食用心情（劣 &lt;0.5 / 优 ≥0.85 / 极优 ≥0.95）、配方产物取原料最低质量；病对抽奶压到 ≤0.35；人形婴儿（`IsBabyForNursing`，约 0～2 岁）禁劣质（`CanConsumeMilkProduct` + `FoodUtility.WillEat`，含瓶喂）；亲喂用 `lastSuckleMilkQuality` 与挤奶同口径；**保育瓶喂**（Baby/Child）`FoodOptimality` 按盖章质量加权；`BodyFluid_PasteurizeHumanMilk` 产物质量至少 0.55；管网出液盖中性 0.65。代码默认关；写实/`SetFourLayerEnabled(true)` 一并开；**enableMilkQuality**。乳腺炎挂最满乳对 Part，新挂时 `mastitisInflamedSides` 只绑该侧；Conditions 优先按侧；Drain 健康对优先。病侧压质只看本次乳池实扣侧（`DrainForConsume` 写入，含直接扣池）；Charge 分摊到各侧的 key 不参与。只扣 Charge 时实扣侧为空。

### 12.12 系统时间尺度分离

| 变量 | 时间尺度 |
|------|----------|
| R_侧 | 分钟（按 sideKey 独立） |
| P_侧 | 分钟（派生，按侧） |
| C_侧 | 分钟（按部位，随 hediff 状态） |
| I | 小时 |
| U、Severity | 天 |
| F_max | 天（若做组织适应） |

保证：无振荡、无数值爆炸、无自激循环。新增约 3 个 float，每 60 tick 更新，性能影响极小。

### 12.13 实现与参数

上述公式与变量均已实现。**代码默认值**（未套预设时）压力/反射/炎症多为关；「写实」会一键打开四层外围，「简单/牧场」保持关。健康页可再单独开关。预设与其它约定见 [mechanics-notes.md](mechanics-notes.md)。

### 12.14 生理与品质闭环（LactationPhysiologyHelper）

- **初乳窗**：分娩入口（原版 `DoBirthSpawn` Postfix / RJW `PostBirth`）写 `lactationBirthTick`；之后 **3×60000** tick 内产出盖 `CompShowProducer.isColostrum`，质量保底 ≥ **0.85**。人形婴儿（`IsBabyForNursing`）亲喂或饮用初乳 → `BodyFluid_ColostrumImmunity`（约 3 日，`ImmunityGainSpeed` ×1.10）。动物仍只给婴儿阶段。
- **温和退奶**：按侧计算。该侧满度 ≥0.85 且（束胸 `WearingBreastBinding` 或上次挤/抽为 `Gentle`，含便携泵）连续未充分排空 → 该侧 `weaningFactor` 逐日 −0.2（约 5 日平滑退完，下限 0.05）。充分排空（`drainRatio = drained/maxFullness ≥0.35`，与泵同口径；完整亲喂会话按 1.0）只清被扣到的侧的 `undrained`/`hardEngorge`；**仅非 Gentle** 时该侧 `weaningFactor += 0.05`。硬憋约第 0.5～2 日炎症开时脉冲抬 I；硬憋路径该侧 `undrained≥1` 时亦 −0.12/日（常驻淤积退奶）。
- **退奶恢复**：`(泵开着 || S≥0.5) && 该侧 fill&lt;0.85` → 该侧 `weaningFactor += 0.15/日`（上限 1）；涨满淤积时不回升，避免与 −0.2/−0.12 同 tick 打架。
- **催产素**：完整亲喂结束时，`combatStress` 降低 0.06；若有 `PostpartumExhaustion`、`PostpartumExhaustionRJWMR` 或 `PostpartumExhaustionAnimalRJWMR`，剩余消失时间缩短 1500 tick，严重度降低 0.05，并保留不低于 0.001。只在剩余时间到 0 时移除。喷乳反射平均值 ≥0.6 时，应激每游戏日额外衰减 0.4。
- **饮食/作息塑质**：`GetMilkQuality` 在 Hunger×I 基础上加 `GetQualityOffset`（高心情+休息充足 +0.08；奢华餐记忆 +0.05；酒精/烟叶等高药效 −0.12；低心情 −0.1）与 `combatStress` 惩罚；初乳再保底。
- **战乱应激**：战斗/极低心情/精神崩溃/剧痛抬 `combatStress`（0~1），压流速与喷乳；卧床/舒适室内与伴侣互动（`GotSomeLovin`）加速衰减。
- **Cum×Milk**（`enableCumMilkPhysiologyLoop`，默认开）：Cumflation / Cumstuffed 吸收期微促流速与喷乳；胀满发情：`P=Fullness/撑大顶`，P∈[0.5,1] 每日最多约 −0.06 Need_Sex（更易发情；`rjwLustFromNursingEnabled`）。
- **视觉涨乳**（`enableRjwBreastVisualSync`）：按对该对满度/该对基础容量；30%→100% Severity 增量 0→+0.10，100%→撑大上限再叠至约 +0.28；撑大上限 ≤1 时停在蓄奶段 +0.10。该对基础容量接近 0 时该对涨乳增量为 0。可逆 `ForceSize`；Δ≥0.01 才 Dirty；关开关/断奶 Unforce。容量始终 `baseSize/BodySize`(+0.15)。
- **性爱泄撑大**（`enableSexStretchMilkRelief`）：Aftersex 一次按侧扣撑大余量×`amountMult`（塞子 `GetSexReliefDrainMult`，恶魔胸接触再 ×1.15；&gt;1 可切入基础容量）；不算完整排空；抬 R；恋乳 quirk 略 +Need_Sex。胸部接触：`Boobjob` + sexType/交互键含 Breast·Boob·Tit·乳；RJW 无左右接触轴，**只泄更满侧±0.05**（`onlyKeys`）；恶魔胸接触可短时抬奶质。
- **按侧流速退奶**：仅机制 `UpdateWeaningAndEngorge`（胀满淤积降 `weaningFactorBySide`、排空/吸吮回升）；整段结束见 `weaningReserveDays`→`ResetAndRemoveLactating`。无玩家断奶按钮。
- **初乳盖章**：`ApplyColostrumStamp(force)`；劣质（`MilkQualityHelper.IsPoor`）不抬到 0.85；便携泵缓冲已标初乳时 `force: true`。
- **会话扣量**：开始用 `BeginSessionDrain`，扣池时用 `RecordSessionDrain`，按侧结算用 `NotifyGatherIntensity`，结束用 `EndSessionDrain`。泵 `NotifyGatherIntensity` 用本次累计会话扣量 `/ maxFullness`，比例低于 0.35 时保留会话扣量；满 1 单位再报一次。一次性挤奶、手动排空和亲喂在开始时清掉上一段，结算后结束本段。便携泵在关掉或为接触让路而停时结束会话。泵关着时的 Rare tick 只清促泌窗口，不清会话扣量，因为亲喂会先停泵，再跨 tick 记录扣量。昼夜在没有地图时，若小人有有效地块，仍按当地小时计算。

### 12.15 AI 社交与房间氛围（LactationSocialHelper）

总开关 **`enableLactationSocial`**（默认开）。

| 机制 | 要点 |
|------|------|
| 温馨 vs 工业 | Cozy：室内+干净≥0+Beauty≥0.5+挤奶台≤1（**不**用空 exclude 查隐私；旁观者隐私由 `FindPrivateNursingSpot` 负责）；Industrial：同房 ≥2 台或脏且有台。Cozy 抬喷乳×1.1、减 I、+`BodyFluid_CozyNursingAmbience`；Industrial 产量×1.08、羞耻记忆、牲畜感阈值 0.85/48000。`FindPrivateNursingSpot` 对 Cozy 格加分。 |
| 伴侣陪护 | `JobGiver_ComfortLactatingPartner` 只 `CanReach` 不预约伴侣；Driver 不预约、`FailOn` 不调 `CanOfferComfort`；结算在 Wait 后的独立 `Do`（不扣池）。 |
| 伴侣协助排奶 | `JobGiver_PartnerEmptyAssist` + 右键；真爱伴侣、胀满/停药窗；Gentle 扣池留婴儿奶；社交 `PartnerEmptyAssistBond`。 |
| 奶牛伦理 | 囚犯/奴隶完整亲喂殖民地自由婴儿 → `DairyWetNurseGuilt` + 生父母/同房殖民者 `ColonyBabyFedByDairy`；乳母阈值升档；牧场戒律豁免。 |
| 紧急代哺 | `allowEmergencyWetNursing`；生母不可哺时关系良好泌乳者走 `BodyFluid_ForcedBreastfeed`；`BodyFluid_EmergencyWetNurse` 用 `TryGainSocial(..., other)`。 |
| 妈妈茶话 | 同房 ≥2 泌乳者同时哺乳/吸奶/自挤 → `BodyFluid_MomTeaChat`（地图 `lastTick` 冷却，防读档 TicksGame 回退锁死）。 |
| 乳腺护理 | `WorkGiver_BreastCare`（Doctor）+ 自护 JobGiver；走 `AccessExecutor.PreparePortToils`（束臂/密封/关泵 + 临时开口）；减 I、轻度 Mastitis、排淤积不产出；伴侣额外 `BodyFluid_BreastCarePartner`；结算在 Wait 后 `Do`。 |
| 认奶 | `GameComponent_MilkFlavorMemory`；熟悉/挑食记忆。 |
| 偷喝 | `enableMilkTheft` + `JobGiver_StealMilk`；跳过伴侣/直系血亲/`allowedConsumers`；补营养；暗爽或撞见羞耻；结算在 Wait 后 `Do`。 |
| 依恋 | 底层 `(feeder,baby)` 积分多对不归零；`BodyFluid_NursingAttachment` 三档（3/8/15）**stackLimit=1** 只展示当前主依恋（积分最高的宝宝），主易主时换 Thought 对象。 |
| 哺乳伦理尴尬 | `TryMilkEthicsAwkward`：姻亲/远亲；乳母关系且被哺方已成年；**未经授权**的成人吸奶；成人直系/同胞仅在**未勾**吸奶/吃制品名单时尴尬（勾了即知情同意）。豁免：牧场戒律、伴侣、未成年↔生父母养育。 |
| 主题崩溃 | `BodyFluid_UncontrolledVent`：水位&lt;25% 自愈；**胸部锁** → 不强派 Milk，原地罩内闷胀渗漏（少量泄压+污渍+`BodyFluid_LockedBraVentMuffled`）；否则机挤或角落排空。`BodyFluid_RefuseMilking` ~30000 tick：**只拒他人三类**——手挤、机挤、主动吸奶（`WorkGiver_BodyFluidMilk` + `JobGiver`/`Menu` ActiveSuckle）；自挤/泵/亲喂婴儿不拦。 |

### 12.16 羁绊与奶制品特化（Batch 3）

- **哺乳伦理尴尬**：见 §12.15 `TryMilkEthicsAwkward`（含姻亲远亲 + 成年直系/同胞 + 成年乳亲 + 未授权成人吸奶）。
- **乳母/乳兄弟姐妹**：同一 `GameComponent_MilkFlavorMemory` 记 `(wetNurse,baby)→nurseCount`（非生母完整亲喂递增）；≥10 确立乳母。同乳母确立的孩子互为乳兄/乳姐妹。社交称谓 `AppendMilkKinshipLabels`；情境社交 `BodyFluid_WetNurseBond` / `BodyFluid_MilkSiblingBond`。
- **异种风味**：`CompShowProducer.flavorOrigin`（0/1/2/3）；真菌/植人/异常奶挤出或入奶酪酸奶配方时继承。Fungoid：腐败增速×0.5（挂 `CompRottable.TickInterval`，覆盖 Rare/背包/远行队）+ 食用减少量 ToxicBuildup；Phytokin：+Rest + `BodyFluid_PhytokinDairyRefresh`；Alien：市价×1.15 + `BodyFluid_AlienDairyEerie`（牧场戒律免负面）。
- **配方盖章**：`GenRecipe.MakeRecipeProducts` Postfix 直接遍历本轮产物盖产主/种族/初乳/风味/质量（巴氏保底 0.55）；勿在 `Notify_IterationCompleted` 扫格（产物尚未落地，会漏盖或覆写旧件）。
- **冻存母乳**：`BodyFluid_FrozenBreastMilk`（`daysToRotStart=60`）；`BodyFluid_PackFrozenBreastMilk` 可接受人奶/异种奶（Fungoid/Phytokin/Alien），仅优质及以上（质量开时，选料 `Bill.IsFixedOrAllowedIngredient` + `RecipeProductProducerPatch` 的 MakeRecipeProducts Prefix 退料）；`BodyFluid_ThawFrozenBreastMilk` 还原人奶并继承盖章。袋可直接饮用/瓶喂，走 `NotifyMilkConsumed` / 初乳免疫。无产主异种奶加工靠 `FlavorFromDef` 早扫。无盖章不与不同 `craftedAtTick` 堆叠。
- **会话静态字典**：`EmTransientCache.PruneIfDue`（`GameComponent_MilkFlavorMemory` 每 ~2500 tick）修剪房间氛围/代哺冷却、偷喝冷却、拘束临时开锁与泄漏冷却、`LactatingStateCache`；按记录 tick 年龄与回退清理，不入档。

### 12.17 RJW 拘束 / Hololock 胸部与生殖器锁具（Batch 4）

核验基线：RJW 用 Ed86 **`master`**（编译 DLL 在 `1.6/Assemblies`）。配对 = `CompHoloCryptoStamped.key` + `matches()`；上锁 = 服装有该 Comp（`has_lock()`）；`Hololock` 是配方原料。`Genital_Helper.hands_blocked` / `genitals_blocked` 扫 `bondage_gear_def.blocks_*`。拘束类型命名空间为 `rjw`（非 `rjw.Modules.Bondage`）。

**三模块权限（事实 / 裁决 / 执行）：**

| 层 | 职责 | 典型 API |
|----|------|----------|
| 事实 | 开口、锁、持钥、口部、束臂 | `BodyPortResolver`（`GetPortFacts` / `IsPortBlocked` / `IsMouthBlocked` / `IsAuthorizedKeyholder`） |
| 裁决 | 轻路径与身体路径是否放行 | `AccessPolicy.EvaluateConsumable` / `AccessPolicy.Evaluate`；纯计算在 `AccessPolicyCore` |
| 执行 | 临时开口、手术保开口、走近改设置、结束复原 | `AccessExecutor.PreparePortToils` / `TryBeginPortSession` / `Restore` / `TryDispatchPartControl` |
| 状态 | 是否密封、谁持钥、临时开锁窗 | `RjwBondageHelper`（`IsBreastChastityLocked` / `WearingGenitalChastity` / `CanAccessBreasts` / …） |
| 硬件 | 改 `autoPump`、关泵动作 | Comp `TryStop*ForAccess` / `CanActorStop*ForAccess`（接触关泵=Holokey即可） |
| 旧入口 | 部分菜单/工单仍走意愿三关 | `AccessGate.Can` / `CanReachBreasts`；锁事实已转调 `BodyPortResolver` |

带锁泵开关在体液权限弹窗走 `AccessExecutor.TryDispatchPartControl`（**仅持钥人**；名单管意愿不管锁）。Job 读条用 `PreparePortToils`；无 Wait 用 `TryBeginPortSession`（亲喂 / 抽精手术）。开口 Toil **必须在运行时 collect**（先关泵 Toil，再 gather），不可在 `MakeNewToils` 枚举阶段采样——否则「带锁泵开着」时尚不密封，会漏掉开口 Toil，关泵后扣池被封死为 0。`TryStop*ForAccess` 为临时让路（`wasOn`）；Job 结束时 `AccessExecutor.Restore` 关回本次打开的开口并保留原锁。`Recipe_ExtractCum.AvailableOnNow` 只拦「非 Holokey 锁具」账单可见性，执行仍走 `TryBeginPortSession(..., keepOpenAfter: true)`。

| 机制 | 要点 |
|------|------|
| 贞操封精 | `WearingGenitalChastity`（含**带锁吸精泵关**；认临时开锁）。统一入口 **`AccessPolicy` + `AccessExecutor`**（`Vagina` / `Penis` 端口）：密封钥→关吸精泵→临时开口。默认禁泄精/漏精；漏精仅 Severity≥0.95 临界渗；脱下排出部分 Cumflation + 污渍。`Comp_SealCum.CanStartDeflateJob` 查未封堵 + `AccessPolicy.Evaluate` 的 `Vagina` 端口 |
| 便携吸精泵 | 共用 `Comp_PortableGenitalPumpBase`：开着从器官**库存**（上限=`FluidAmount`×1，1 日自然补满，高潮清零）抽取装瓶，取空或无阴茎时显示空吸；**Oscillation 开启时**抽精每游戏时释放 0.15 `Cumpilation_BlueBalls` 严重度（`OnPumpingTick`）；BlueBalls/Drained 的产能倍率已由 RJW `partFluidMultiplier` 体现，不再二次乘；无锁自管；带锁开关在体液权限弹窗走 `AccessExecutor.TryDispatchPartControl`；带锁仅 `blocks_penis`（关=`IsLockedGenitalPumpSealed`）；泄精 `PreparePortToils` / 手术 `TryBeginPortSession` 会先关泵。Def 仅 `Integrations/RJW`；**BeltsOnSkinBondage**+Genitals/Legs；其它层贞操件 `IsOtherGenitalChastityBlocking` 兜底 |
| 便携吸阴泵 | 共用 `Comp_PortableGenitalPumpBase`：开着抽阴道 `GirlCum` 库存装 `BodyFluid_GirlCum`，并按泵速同步扣 **Cumflation** 装精液瓶（`HediffComp_SourceStorage` 流体）；无锁自管；带锁仅 `blocks_vagina`（关=`IsLockedGenitalPumpSealed`）；`AccessExecutor` 关泵/临时开口一并覆盖。同层互斥吸精泵；贴图 `PortableVaginaPump` + `ApparelBodyParts/BodyFluid_*VaginaPump`（仅 `Vagina_*`）。SAR 见 `Base_*` 会拆掉原版 worn 节点；泵不是 `bondage_gear_def`，须让 SAR `CanDrawNow` 放行便携泵，否则身上空白。`Vagina_*` 用身上泵图居中，不能只留小白点。 |
| 束臂 | `hands_blocked` → `AllowSelfHand=false`（他人/机挤/便携泵仍可） |
| 胸部密封 | 带锁吸奶泵关着 → `IsBreastChastityLocked`。统一入口 **`AccessGate.CanReachBreasts` + `AccessExecutor.PreparePortToils`**：名单→束臂→密封/钥→关泵；Job 临时开口；指定窗灰勾看持钥。带锁开关在体液权限弹窗走 `AccessExecutor.TryDispatchPartControl`。闷渗 / 涨奶 Thought 仍认密封。`DrainForConsume` 兜底；持钥 Wait~100t；`P≥0.85` θ×1.4 |
| 带锁吸奶泵 | Hololock + 泵 Comp；`BeltsOnSkinBondage` 与乳饰/泵互斥（不顶 OnSkin 衬衫）；`ForcesLivestockThought`；**开关**=仅 Holokey（选中持钥者或穿戴者，不扫全图）；**开**=强制抽/空吸；**关**=上表胸部密封（≠无锁泵关） |
| 指定窗锁具 | 单行灰勾保留白名单；表头全选/清空对无钥匙行跳过；悬停拼「无钥匙」+「白名单保留」 |
| 钥匙专属 | 伴侣/`BodyFluid_ExclusiveNursingBond` + 胸部临时开锁 → `BodyFluid_KeyholderExclusiveRelief`；**仅**当前 Job 为 `Milk`/`BodyFluid_ActiveSuckle` 且不在对应意愿名单时跳过安抚（护理/亲喂/精侧开锁照发）。强吸结算（ActiveSuckle）只发 `BodyFluid_ForcedMilking`，不发正面哺乳/文化加分。憋胀 `BodyFluid_LockedEngorgedRestless`；公共渗漏 `BodyFluid_LockedLeakPublicShame`（`ExemptsLivestockShame` 豁免） |
| 持钥能力 | **胸部**：配对钥 → 接触/开关；Job 内临时开锁。**持钥强行**：有胸部锁具门禁且持钥时，右键强制挤/吸可跳过意愿名单；囚犯/奴隶挤奶 AI 亦可自动强挤；自由殖民者不自动。不在名单则产主 `BodyFluid_ForcedMilking`。**精液**：配对钥 → 泄精/手术临时开锁与泵开关。罩与泵不同时穿（贴肤互斥）；各自 stamp。 |

---

## 十三、相关文档

| 文档 | 内容 |
|------|------|
| [settings-params.md](settings-params.md) | 设置参数的影响 |
| [vanilla-rjw-owned.md](vanilla-rjw-owned.md) | 原版/RJW 已接管、不要重写的量 |
| [mechanics-notes.md](mechanics-notes.md) | 无乳房、权限、信息卡、预设、营养口径 |
