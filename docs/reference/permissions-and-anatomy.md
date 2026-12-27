# 真实身体部位、XML 器官树与统一权限（终版架构口径）

> 本文件汇总原 `03` / `04` / `06` 的已拍板终版口径，作为现行按需真源。完整历史施工单见 `docs/archive/batches/`。
> **已纠偏记录**：① `RJW.GonadzReloaded` 已在 `b36bbec4` 解除互斥，改走 `Compat/GonadzCompat.cs` 软反射桥共存；② 男女尿道实现为 XML `AnatomyNodeDef`（`MilkCum_Node_UrethraMale/Female`），非真实 `BodyPartDef`。

---

## 1. 部位架构：6 个男女通用真实 `BodyPartDef` + 22 个 XML `AnatomyNodeDef`

### 1.1 真实 `BodyPartDef` 层（`Defs/BodyPartDefs/`，0 异性幽灵部位）

- **胸部（`BodyParts_Breasts.xml`，直挂 RJW 原生 `Chest`，无冗余中间父壳）**：
  - `Chest` → `MilkCum_LeftBreast`（8 HP, 40%）→ `MilkCum_LeftNipple`（4 HP, 20%）
  - `Chest` → `MilkCum_RightBreast`（8 HP, 40%）→ `MilkCum_RightNipple`（4 HP, 20%）
  - 挂载补丁用 `PatchOperationConditional`；奶量细账唯一口径 `(parentBreastLoadID, Side)`；单侧支持大小/奶种/胸型/倍率 4 项覆盖。
- **腔室（`BodyParts_Chambers.xml`，仅人形 `defName="Human"` 挂载）**：
  - `Pelvis` → `MilkCum_Bladder`（唯一膀胱，无双膀胱、无连坐删膀胱）
  - `Anus` → `MilkCum_Rectum`（唯一直肠）
- **原生贴纸隐藏防死锁**：在 `Hediff.get_Visible` Postfix 隐藏原生 `Breasts`/`Penis`/`Vagina`/`Anus` 时，`BreastSideSync.IsSideVisible` 与 `GenitalStateSync.IsGenitalStateVisible` 必须带线程重入守卫跳过自身 Postfix。

### 1.2 XML `AnatomyNodeDef` 精细器官树（`Defs/AnatomyNodeDefs/AnatomyNodes_Reproductive.xml`，共 22 节点）

由 `Comp_PawnAnatomy` 按角色实际持有的 RJW `Penis` / `Vagina` / `Anus` Hediff 的 `parentLoadID` 动态实例化：
- **男性线**：`MilkCum_Node_Penis`、`MilkCum_Node_UrethraMale`、`MilkCum_Node_Prostate`、`MilkCum_Node_Scrotum`、`MilkCum_Node_LeftTestis`、`MilkCum_Node_RightTestis`、`MilkCum_Node_VasDeferens`、`MilkCum_Node_SeminalVesicle`
- **女性线**：`MilkCum_Node_LabiaMajora`、`MilkCum_Node_LabiaMinora`、`MilkCum_Node_Vagina`、`MilkCum_Node_Hymen`（`canRegrow = false`）、`MilkCum_Node_Cervix`、`MilkCum_Node_Uterus`、`MilkCum_Node_LeftFallopianTube`、`MilkCum_Node_RightFallopianTube`、`MilkCum_Node_LeftOvary`、`MilkCum_Node_RightOvary`、`MilkCum_Node_UrethraFemale`、`MilkCum_Node_ClitoralHood`、`MilkCum_Node_Clitoris`
- **肛周线**：`MilkCum_Node_AnalSphincter`

双性尿道路由：有阴茎走 `MilkCum_Node_UrethraMale`，仅阴道走 `MilkCum_Node_UrethraFemale`，**均连向唯一 `MilkCum_Bladder`**。

### 1.3 模组互斥与共存口径

- **互斥（`About.xml` `<incompatibleWith>`）**：`teheeitsme525.rjwgenderorgansmod`（RJW Balls and Ovaries）、`rimworld.ekss.rjwex`、`ROBTRG.RJWGirlCumPlus`、`kcd.piercings`、`Euclidean.s16.core`、`Slug.GIY` 等（以 `About/About.xml` 为准）。
- **已改共存**：`RJW.GonadzReloaded` 已移至 `<loadAfter>`，通过 `Source/MilkCum/Compat/GonadzCompat.cs` 软反射桥对接。

---

## 2. 三模块解耦统一权限（`Source/MilkCum/Milk/Permissions/`）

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
