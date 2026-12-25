---
name: rjw-cummilk-source
description: Apply rjw-cummilk (MilkCum / 乳井) C# source conventions when editing Source folder—namespaces, MilkCumDefOf, translations, Harmony patches, settings, and Docs-driven design. Use when editing .cs files in rjw-cummilk/Source or when the user asks for mod code style or architecture for this project.
---

# rjw-cummilk Source 代码规范

在编辑 rjw-cummilk 的 `Source/` 下 C# 代码时，按下列规范检查与实现。

## 0. 先找入口

改代码前先打开 `协同工作/记忆库/要点.md` 的「代码位置」表，按要改的行为进入对应文件。公式仍看 `协同工作/记忆库/逻辑.md`。改了 `Milk/Data` 里的纯计算后，运行 `dotnet test Source/MilkCum.Tests/MilkCum.Tests.csproj -c 1.7`。

## 1. 命名空间与目录

- **命名空间**与文件夹一一对应，使用 **file-scoped namespace**（`namespace X;`，无花括号包裹）。
- 映射：
  - `Source/MilkCum/Core` → `MilkCum.Core`
  - `Source/MilkCum/UI` → `MilkCum.UI`
  - `Source/MilkCum/Compat` → `MilkCum.Compat`
  - `Source/MilkCum/Milk/...` → `MilkCum.Milk.*`
  - `Source/MilkCum/Cumpilation/...` → 历史命名空间 **`Cumpilation.*`**（Def 类名依赖；目录在 MilkCum 下）
  - `Source/MilkCum/RJW` → `MilkCum.RJW`（**收编主 DLL**，勿再顶层 `Source/RJW`）
  - `Source/MilkCum/RJW/RjwEx` → **`rjwex`**（例外：与上游 rjw-ex Def 类型名互斥）
  - `Source/MilkCum/ACI/...` → `MilkCum.ACI.*`（收编主 DLL；Keyed 文案键仍用 `ACI.*` 前缀）
  - `Source/PipeSystem` → `MilkCum.PipeSystem`（**独立** `MilkCum_PipeSystem.dll`）
- 解决方案：`Source/MilkCum.sln`；配置仅 `1.7` / `net10.0`；`TreatWarningsAsErrors`。
- **外部软兼容**只放 `Source/MilkCum/Compat/<Mod>Compat.cs`。XML 兼容放顶层 `Mods/`；本模大模块 Def 放 `Integrations/`。见 `协同工作/记忆库/兼容.md`「目录边界」。

## 2. Def 引用

- **必载的本 mod Def** 一律通过 **MilkCumDefOf**（`MilkCum.Core.MilkCumDefOf`）访问。
- **可选集成例外**：条件加载的 `MilkCum_` Def 可用 `GetNamedSilentFail` 或 `[MayRequire]`。
- **原版 / 其他 mod 的 Def** 使用 `DefOf` 或 `DefDatabase<T>.GetNamed`。

## 3. 翻译与文案

- **Keyed**：English 与 ChineseSimplified 同步；前缀 `MilkCum.`；ACI UI 键前缀保持 `ACI.`（与 `StringRepository` 一致）。
- Def label/description 走 `Lang` / DefInjected。

## 4. Harmony 补丁

- **唯一主入口**：`MilkCum.Core.PatchBootstrap.ApplyAll`（由 `MilkCumBootstrap` StaticConstructor 调用）。固定顺序：Milk HarmonyPatches → 手动 CompMilkable/Ingest/Prolactin → Cumpilation → Compat（含 Menstruation/Vme）→ RJW → ACI（Biotech）→ `HarmonyPatchSelfCheck.RunAll`。
- **禁止**全程序集盲扫 `PatchClassProcessor`；模块可用命名空间有界枚举。
- **禁止** RJW / VME 另起 Harmony id 自挂；PipeSystem 独立 DLL 可自挂（文档标明）。
- `[StaticConstructorOnStartup]` 仅用于非 Harmony（贴图、Lang、Def 覆写队列等）。
- 补丁壳极薄：守卫 + 转发 Helper；公式在 Helpers。

## 5. 设置与存档

- 设置在 **MilkCumSettings**；存档键 `"MilkCum.XXX"`。
- **不要**旧档迁移。只支持 RimWorld 1.7。

## 6. 与 Docs 的对应

- 已接管 → `协同工作/记忆库/已接管.md`；参数 → `协同工作/记忆库/参数.md`；公式 → `协同工作/记忆库/逻辑.md`；兼容 → `协同工作/记忆库/兼容.md`。

## 7. 检查清单（编辑后）

- [ ] 目录 = 命名空间（`rjwex` / `Cumpilation.*` 例外已文档化）
- [ ] Keyed EN/ZH 同步；ACI 键前缀勿误改成 `MilkCum.ACI.`
- [ ] Harmony 只经 Bootstrap；SelfCheck 覆盖新反射目标
- [ ] `dotnet build Source/MilkCum.sln -c 1.7` 零警告
- [ ] 改了纯计算后，`dotnet test Source/MilkCum.Tests/MilkCum.Tests.csproj -c 1.7` 通过

## 补充参考

- [reference.md](reference.md)
- Def/XML 规范见 **rimworld-def-xml** 技能（若已安装）。
