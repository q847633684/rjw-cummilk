---
name: rimworld-xml-defs
description: Validate and edit RimWorld Mod XML files (Defs, Patches, Mods, Integrations, LoadFolders.xml, About.xml) following rjw-cummilk conventions. Use when adding or modifying Defs, XPath patches, apparel layers/bodyPartGroups, or conditional load folders.
---

# RimWorld XML / Def / Patch 规范（rjw-cummilk）

编辑 `Defs/`、`Patches/`、`Mods/`、`Integrations/`、`About/About.xml`、`LoadFolders.xml` 时按本 Skill 执行。Def 常用字段速查见 [references/def-cheatsheet.md](references/def-cheatsheet.md)。

## 1. 通用 XML 硬规矩

- **编码与格式**：UTF-8、4 空格缩进、属性值一律双引号、所有标签闭合；文档路径使用正斜杠 `/`。
- **目录与文件命名（官方规范）**：`Defs/` 根目录**零散落文件**，所有 Def XML 必须归入 `Defs/<DefType>Defs/` 子目录，文件名遵循 `<Category>_<Topic>.xml`（不加冗余 `BodyFluid_*.xml` 前缀）。
- **Def 命名防撞名**：根节点 `<Defs>`；每个 Def 必须有唯一 `<defName>`（按 DefType 唯一），所有自有/新增本模 Def 带 `BodyFluid_` 前缀（PascalCase；禁止裸 `Milk`、`Lactating_*`、`Mote_*`、`Milk_*` 或冗余 `Chemical_BodyFluid_*`）；复用继承用 `ParentName`。
- **C# 重命名交叉核验**：C# 编译器不检查 XML `<*Class>` / `Class="..."` 字符串；凡涉及类或命名空间改名，必须对编译产物 `Versions/1.7/**/BodyFluid*.dll` 执行 `ilspycmd` 类型清单交叉核验。
- **可见文本**：英文写在 `Defs/`，中文在 `Languages/ChineseSimplified/DefInjected/`，避免玩家看到裸 `defName`。
- **跨 Mod 引用防红字（必查）**：`Defs/` 根目录**禁止**裸引用 RJW / DLC / 外部 Mod 的 `ApparelLayerDef`、`ThingDef` 或 `BodyPartDef`；必须加 `MayRequire`，或放进对应 `Integrations/*/` / `Mods/*/`。

## 2. 身体部位与器官树边界

- 真实 `BodyPartDef` **仅保留 6 个男女通用节点**（`Defs/BodyPartDefs/`）：
  - `Chest` 下：`BodyFluid_LeftBreast` / `BodyFluid_RightBreast` → `BodyFluid_LeftNipple` / `BodyFluid_RightNipple`
  - 人形 `Pelvis` 下：`BodyFluid_Bladder`；`Anus` 下：`BodyFluid_Rectum`
- 精细生殖/肛周器官一律走 XML **`AnatomyNodeDef`**（`Defs/AnatomyNodeDefs/AnatomyNodes_Reproductive.xml`，目前 22 个节点），禁止再向 `Human` `BodyDef` 硬塞性别互斥 `BodyPartDef`。
- **挂载 Patch**：向 `BodyDef` 追加 `<parts>` 时必须使用 `PatchOperationConditional` 先判断 `<parts>` 是否已存在，并确保各层子 `coverage` 合计 ≤ 100%；`BodyFluid_Bladder` / `BodyFluid_Rectum` 补丁 XPath 必须限定 `defName="Human"` 避免误伤动物。

## 3. 服装层（`<layers>`）与部位组（`<bodyPartGroups>`）

- `<layers>` 管深浅：仅贴身/插入层（`BeltsOnSkinBondage`、`Bondage`、`AnalInsertableBondage`、`VaginalInsertableBondage`、`BodyFluid_UrethralInsertable`）参与内置设备/开口机制。`BeltsOnSkinBondage` 由 RJW 定义，本模只引用。
- `<bodyPartGroups>` 管穿戴互斥覆盖，内部零件（前列腺/子宫/膀胱等）不单建覆盖组；声明了 `openings` 的部位以开口门禁为准。
- 新增 `PatchOperation*` 前核对目标 `defName` 是否真实存在，防止静默空跑的死 XPath。
- **严禁混用 `<layers>` 与 `<thingCategories>`**：`<layers>` 只填 `ApparelLayerDef`（如 `BeltsOnSkinBondage`），`<thingCategories>` 只填 `ThingCategoryDef`（如 `S16_Underwear`）；误将层级名写入 `<thingCategories>` 会直接触发游戏启动交叉引用红字。

## 4. `LoadFolders.xml` 与 `About.xml` 对齐

- `LoadFolders.xml` 只保留 `<v1.7>`，根目录 + `Versions/1.7` + `Mods/*`（外部纯 XML）+ `Integrations/*`（自带模块）。
- `About.xml`：
  - `supportedVersions` 仅 `1.7`。
  - `loadBefore` 注意循环依赖：`eltoro.rjw.menstruation.fluids`、`Vegapnk.rjw.genes`、`rjw.parasite`。
  - **`RJW.GonadzReloaded` 与 `teheeitsme525.rjwgenderorgansmod` 均在 `<incompatibleWith>`**（本模已有完整 `AnatomyNodeDef` 树，不与真性腺扩展同开）。
  - **Won't-Do**：绝不在 `About.xml` 的 `<loadAfter>` 补回 `rim.job.world.onahole`。

## 5. 编辑后快速校验命令（PowerShell 5.1）

```powershell
# 全量 XML 解析校验
Get-ChildItem -Recurse -Filter *.xml | Where-Object { $_.FullName -notmatch '\\Build\\|\\obj\\|\\\.git\\' } | ForEach-Object { try { [xml]$null = Get-Content -LiteralPath $_.FullName -Raw -Encoding UTF8 } catch { Write-Host "ERR: $($_.FullName) :: $($_.Exception.Message)" -ForegroundColor Red } }
```

- [ ] 根标签正确（`<Defs>` / `<Patch>` / `<LanguageData>`）
- [ ] `defName` 在同类型内唯一
- [ ] 无裸跨 Mod 引用（已加 `MayRequire` 或放入 `Mods/` / `Integrations/`）
- [ ] XML 全量解析零报错
