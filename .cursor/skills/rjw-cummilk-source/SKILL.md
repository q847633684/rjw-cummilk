---
name: rjw-cummilk-source
description: Apply rjw-cummilk (Equal Milking) C# source conventions when editing Source folder—namespaces, MilkCumDefOf, translations, Harmony patches, settings, and memory-bank-driven design. Use when editing .cs files in rjw-cummilk/Source or when the user asks for mod code style or architecture for this project.
---

# rjw-cummilk Source 代码规范

在编辑 rjw-cummilk 的 `Source/` 下 C# 代码时，按下列规范检查与实现。

## 1. 命名空间与目录

- **命名空间**与文件夹一一对应，使用 **file-scoped namespace**（`namespace X;`，无花括号包裹）。
- 主映射：
  - `Source/MilkCum/Core` → `MilkCum.Core`（含 Settings / Utils / Constants / Stats）
  - `Source/MilkCum/Fluids/Lactation/*` → `MilkCum.Fluids.Lactation.*`
  - `Source/MilkCum/Fluids/Shared/*` → `MilkCum.Fluids.Shared.*`
  - `Source/MilkCum/Fluids/MilkingApparel` → `MilkCum.Fluids.MilkingApparel`
  - `Source/MilkCum/CattleConditioning/*` → `MilkCum.CattleConditioning.*`
  - `Source/MilkCum/Harmony/*` → `MilkCum.Harmony`
  - `Source/MilkCum/UI/*` → `MilkCum.UI`
  - `Source/MilkCum/Integration/RJW` → **`MilkCum.RJW`**（历史命名空间，目录在 Integration）
  - `Source/MilkCum/Integration/PipeSystem` → **`MilkCum.PipeSystem`**
  - 其它 Integration 子目录 → `MilkCum.Integration.*`
  - **勿按目录猜 namespace**：RJW/Pipe 是例外；对照 `记忆库/docs/Integrations索引.md`
- 目录结构权威摘要：`记忆库/design/Source目录结构梳理.md`、`Source/索引.md`。
- 仓库根 **`Integrations/`**（复数）是 LoadFolders 资源包，不是 C# 源码目录。

## 2. Def 引用

- **本 mod 的 Def** 一律通过 **MilkCumDefOf**（`MilkCum.Core.MilkCumDefOf`）访问。新增 Def 时在 `MilkCumDefOf.cs` 增加静态字段，并保证 Defs 中有同名 defName。
- **原版 / 其他 mod 的 Def** 使用 `DefOf` 或 `DefDatabase<T>.GetNamed` / `GetNamedSilentFail`。
- 不在 C# 中手写本 mod defName 字符串重复引用；统一走 MilkCumDefOf。

## 3. 翻译与文案

- **Keyed**：`"KeyName".Translate()`；新增键同步 **English** 与 **ChineseSimplified**。
- Def label/description 可用 `Lang` 工具；集中默认文案在 `MilkCum.Core.Utils.Lang`（或现行 LoadDefTranslations 入口）。
- 不手写硬编码多语言长句。

## 4. Harmony 补丁

- 主 mod 补丁：`MilkCum/Harmony/Lactation/`、`Harmony/Compatibility/`。
- 集成补丁：对应 `Integration/` 子目录；RJW/Pipe 可有独立 Harmony 实例。
- 优先**挂接**原版/RJW，避免重写已接管逻辑（见《游戏已接管变量与机制清单》）。
- 对本程序集类型打补丁优先 `typeof(T)`，避免 `TypeByName` 静默失败。

## 5. 设置与存档

- 设置集中在 **MilkCumSettings**（`MilkCum.Core.Settings`，可 partial）。
- 存档键保持稳定（常见前缀 `EM.` / `MC2.EM.`）；改键需迁移或注释。
- UI 文案用 Keyed，不写死长句。

## 6. 与记忆库/docs 的对应

- 规格权威：`记忆库/docs/泌乳系统逻辑图.md`（文首摘要：SeverityPerDay / 60tick / PoolIndex；改公式前先对代码与 2026-07 审阅）。
- 参数：`参数联动表.md`；已接管机制清单；Integrations索引。
- 设计摘要：`记忆库/design/`；目录约定见 Source目录结构梳理。

## 7. 检查清单（编辑后）

- [ ] 命名空间与文件路径、MilkCumDefOf 使用正确
- [ ] 新增/修改的 Keyed 键在 English 与 ChineseSimplified 中已同步
- [ ] Harmony 仅做必要挂接，未重复实现游戏已接管逻辑
- [ ] 设置与 Scribe 键稳定
- [ ] 重要设计决策在注释中引用记忆库/docs 或 design

## 补充参考

- 命名空间与类型分布见 [reference.md](reference.md)（若仍含旧 `Milk/` 路径，以本 SKILL 与 Source目录结构梳理为准）。
- Def/XML 规范见 **rimworld-def-xml** 技能。
- 约定摘要：`记忆库/conventions/EMDefOf与代码位置.md`（文件名历史保留，内容为 MilkCumDefOf）。
