# 真实身体部位、XML 器官树与统一权限（终版架构口径）

> 本文件汇总原 `03` / `04` / `06` 的已拍板终版口径，作为现行按需真源。完整历史施工单见 `docs/archive/batches/`。
> **已纠偏记录**：① `RJW.GonadzReloaded` 已回到 `<incompatibleWith>`，软桥 `GonadzCompat` 已删除；② 男女尿道实现为 XML `AnatomyNodeDef`（`BodyFluid_Node_UrethraMale/Female`），非真实 `BodyPartDef`。

---

## 1. 部位架构：6 个男女通用真实 `BodyPartDef` + 22 个 XML `AnatomyNodeDef`

### 1.1 真实 `BodyPartDef` 层（`Defs/BodyPartDefs/`，0 异性幽灵部位）

- **胸部（`BodyParts_Breasts.xml`，直挂 RJW 原生 `Chest`，无冗余中间父壳）**：
  - `Chest` → `BodyFluid_LeftBreast`（8 HP, 40%）→ `BodyFluid_LeftNipple`（4 HP, 20%）
  - `Chest` → `BodyFluid_RightBreast`（8 HP, 40%）→ `BodyFluid_RightNipple`（4 HP, 20%）
  - 挂载补丁用 `PatchOperationConditional`；奶量细账唯一口径 `(parentBreastLoadID, Side)`；单侧支持大小/奶种/胸型/倍率 4 项覆盖。
- **腔室（`BodyParts_Chambers.xml`，仅人形 `defName="Human"` 挂载）**：
  - `Pelvis` → `BodyFluid_Bladder`（唯一膀胱，无双膀胱、无连坐删膀胱）
  - `Anus` → `BodyFluid_Rectum`（唯一直肠）
- **原生贴纸隐藏防死锁**：在 `Hediff.get_Visible` Postfix 隐藏原生 `Breasts`/`Penis`/`Vagina`/`Anus` 时，`BreastSideSync.IsSideVisible` 与 `GenitalStateSync.IsGenitalStateVisible` 必须带线程重入守卫跳过自身 Postfix。

### 1.2 XML `AnatomyNodeDef` 精细器官树（`Defs/AnatomyNodeDefs/AnatomyNodes_Reproductive.xml`，共 22 节点）

由 `Comp_PawnAnatomy` 按角色实际持有的 RJW `Penis` / `Vagina` / `Anus` Hediff 的 `parentLoadID` 动态实例化：
- **男性线**：`BodyFluid_Node_Penis`、`BodyFluid_Node_UrethraMale`、`BodyFluid_Node_Prostate`、`BodyFluid_Node_Scrotum`、`BodyFluid_Node_LeftTestis`、`BodyFluid_Node_RightTestis`、`BodyFluid_Node_VasDeferens`、`BodyFluid_Node_SeminalVesicle`
- **女性线**：`BodyFluid_Node_LabiaMajora`、`BodyFluid_Node_LabiaMinora`、`BodyFluid_Node_Vagina`、`BodyFluid_Node_Hymen`（`canRegrow = false`）、`BodyFluid_Node_Cervix`、`BodyFluid_Node_Uterus`、`BodyFluid_Node_LeftFallopianTube`、`BodyFluid_Node_RightFallopianTube`、`BodyFluid_Node_LeftOvary`、`BodyFluid_Node_RightOvary`、`BodyFluid_Node_UrethraFemale`、`BodyFluid_Node_ClitoralHood`、`BodyFluid_Node_Clitoris`
- **肛周线**：`BodyFluid_Node_AnalSphincter`

双性尿道路由：有阴茎走 `BodyFluid_Node_UrethraMale`，仅阴道走 `BodyFluid_Node_UrethraFemale`，**均连向唯一 `BodyFluid_Bladder`**。

性腺尺寸接入现行系统，不另造第二套器官：
- 左右睾丸直径按角色稳定掷出普通 6 档（`1.5 / 3.0 / 4.5 / 6.5 / 9.0 / 12.0 cm`），平均 `4.5 cm` 对应精液产量 `×1.0`。RJW `GetFluidAmount` 仍算基础液量，本模只在阴茎结果上乘产量倍率。
- 左右卵巢直径普通 6 档（`1.0 / 2.0 / 3.0 / 4.5 / 6.5 / 9.0 cm`），平均 `3.0 cm` 对应生育 `×1.0`。完好度沿用单侧 `0.65`。倍率写入原版 `Fertility` StatPart、RJW `PawnCapacityWorker_Fertility` 与供精受孕。
- 阴囊松弛默认 `1.3`，容积 = 完好睾丸球体积之和 × 松弛；松弛偏低时腺体郁结加快。
- 健康页「睾丸 / 阴道」悬停显示直径、产量或生育倍率、阴囊容积。结扎仍只让精子活力归零，不改排精量。
`BodyFluid_Node_Penis` 只是挂在 RJW `Penis` Hediff 上的解剖节点，本模不另造真实阴茎 `BodyPartDef` 或第二套 RJW 性器官。

### 1.3 模组互斥与共存口径

- **互斥（`About.xml` `<incompatibleWith>`）**：`teheeitsme525.rjwgenderorgansmod`（RJW Balls and Ovaries）、`RJW.GonadzReloaded`、`rimworld.ekss.rjwex`、`ROBTRG.RJWGirlCumPlus`、`kcd.piercings`、`Euclidean.s16.core`、`Slug.GIY` 等（以 `About/About.xml` 为准）。

---

## 2. 三模块解耦统一权限（`Source/BodyFluid/Lactation/Permissions/`）

旧权限 5 文件（`BreastAccess.cs`、`GenitalAccess.cs`、`PartAccessUtility.cs`、`CatheterControlDispatch.cs`、`BondageMilkingToils.cs`）已全部删除，统一改走 `[Flags] UnifiedBodyPort`（7 端口：左乳 / 右乳 / 阴茎 / 阴道 / 统一尿道 / 肛门 / 头部口）：

```mermaid
flowchart LR
    E0["入口分流"] --> L0["轻路径 EvaluateConsumable\n(瓶装奶/精液/偷喝: 只查产主成品名单+饮用者口部)"]
    E0 --> L1["BodyPortResolver (纯只读物理事实)\n7统一端口 / 多衣叠加 / 持钥与双生互锁"]
    E0 --> L2["DefModExtension_SurgeryAccess\n(XML 手术总闸)"]
    L1 --> P["AccessPolicy (纯裁决·零副作用·可单测)\n能力姿势(束臂) / 意愿身份 / 锁与远程门槛"]
    L2 --> P
    P --> X["AccessExecutor (唯一副作用)\nUse(用后关回) / Surgery(术后保持开) / Configure(远程或走1.5s)"]
```

- **核心原则（使用看开口、改设置看锁）**：
  - 开口已打开时，日常进出/使用操作不再重复查钥匙。
  - 关闭开口、改锁态、切内置泵档位/强榨、脱全身衣等操作，仍必须校验对应部位锁钥匙或总锁钥匙。
  - 外部独立带锁设备由其自身钥匙管辖，不能借全身衣已开口强摘。
  - 部位未完全同化时**仅拦远程开闭口**；本人、持钥人走近 1.5s 手动开闭及 AI 生存/急救放行。
  - 束臂拦截自操作/操作挤奶机/挂摘袋/用 Holokey 开锁。
