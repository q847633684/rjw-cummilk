# RimWorld Def / Patch 速查表

## 常用 Def 类型字段

| Def 类型 | 必选/常用字段 | 说明 |
|---|---|---|
| `HediffDef` | `defName`, `label`, `description`, `hediffClass` | `comps`, `stages`, `maxSeverity`, `initialSeverity`, `isBad`；继承用 `ParentName` |
| `ThoughtDef` | `defName`, `stages` (`label`, `description`, `baseMoodEffect`) | `thoughtClass` 或 `workerClass`；`durationDays`（记忆类）；`hediff`（Hediff 驱动） |
| `ThingDef` | `defName`, `label`, `description` | `category`, `thingClass`, `statBases`；建筑/家具需 `graphicData`, `size`, `building` |
| `JobDef` | `defName`, `driverClass`, `reportString` | 由 Mod 代码引用，`reportString` 可 Keyed |
| `RecipeDef` | `defName`, `label`, `jobDef`, `workAmount` | `ingredients`, `products`, `targetCount` |
| `NeedDef` | `defName`, `label` | `needClass`, `baseLevel`, `fallPerDay` |
| `ChemicalDef` | `defName`, `label` | 化学物质定义，成瘾/耐受用 |
| `PawnColumnDef` | `defName`, `label`, `workerClass` | 表格列 |
| `AnatomyNodeDef` | `defName`, `label`, `parentPart`, `canRegrow` | 本模精细生殖/肛周器官树（`Comp_PawnAnatomy` 实例化） |

## 常用 PatchOperation

- **`PatchOperationAdd`**：`xpath` 指向父节点，`value` 为新增片段。
- **`PatchOperationRemove`**：`xpath` 指向要删除的节点。
- **`PatchOperationReplace`**：`xpath` 指向被替换节点，`value` 为替换内容（注意保留外层容器标签）。
- **`PatchOperationConditional`**：先判断节点是否存在（如 `parts`），分 `match` / `nomatch` 安全追加。
- **`PatchOperationSequence`**：`operations` 下多个 `<li>` 按序执行。
- **`PatchOperationFindMod`**：仅当目标 Mod 启用时执行补丁。

## 药品 / 泌乳 Def 联动

- 药品 Def 字段（`CompProperties_Drug`、`BodyFluidLactatingDrugExtension`、`outcomeDoers`）详见 `docs/reference/drugs.md` 与 `docs/reference/vanilla-rjw-owned.md`。
- 权限与部位终版口径详见 `docs/reference/permissions-and-anatomy.md`。
