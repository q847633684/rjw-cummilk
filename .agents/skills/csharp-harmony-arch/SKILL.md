---
name: csharp-harmony-arch
description: Apply Body Fluids (体液 / TianTian.BodyFluids) C# and Harmony architecture conventions when editing .cs files in Source/. Covers namespaces, BodyFluidDefOf, PatchBootstrap order, Comp_*/Patch_* naming, NHT+AnatomyXRay dual-guard, DLL-reflection XML verification, and build/test commands.
---

# C# 与 Harmony 架构规范（Body Fluids / 体液）

编辑 `Source/` 下 C# 代码时按本 Skill 执行。需要定位某行为对应的源码文件时，**按需查阅** [references/code-entry-map.md](references/code-entry-map.md)。

## 1. 工程与命名空间映射

解决方案：`Source/BodyFluid.sln`（**4 个工程**，仅 `1.7` / `net10.0` / `TreatWarningsAsErrors=true`）。统一使用 **file-scoped namespace**（`namespace X;`），自有源码全部采用 **2 段式扁平命名空间**。

| 目录（`Source/` 下） | 命名空间 | 输出程序集 |
|---|---|---|
| `BodyFluid/Core` | `BodyFluid.Core` | `Versions/1.7/Assemblies/BodyFluid.dll` |
| `BodyFluid/UI` | `BodyFluid.UI` | 同上 |
| `BodyFluid/Compat` | `BodyFluid.Compat` | 同上（外部软桥，零对方 DLL 引用、不进 Scribe） |
| `BodyFluid/Data` | `BodyFluid.Data`（30 个零运行时纯公式） | 同上 |
| `BodyFluid/Lactation/**` | `BodyFluid.Lactation`（主乳池核心、泌乳/哺乳、泵/挤奶机、权限底座） | 同上 |
| `BodyFluid/Gameplay/{Fluids,Latex,Bond,Gear}/**` | `BodyFluid.{Fluids,Latex,Bond,Gear}`（4 大玩法纵向切片） | 同上 |
| `BodyFluid/Modules/Cumpilation/**` | **`Cumpilation.*`**（唯一外部生态例外：`vegapnk.cumpilation` 空壳兼容） | 同上 |
| `BodyFluid/Modules/RJW` | `BodyFluid.RJW`（含 `FuckMachine/`、`HarmonyPatches/`；`RjwEx` 已归入 `BodyFluid.Gear`） | 同上 |
| `BodyFluid/Modules/ACI/**` | `BodyFluid.ACI`（Keyed 统一 `BodyFluid.ACI.*`） | 同上 |
| `BodyFluid/Modules/KCD/**` | `BodyFluid.KCD` | 同上 |
| `PipeSystem` | `BodyFluid.PipeSystem` | **独立** `Versions/1.7/Integrations/PipeSystem/Assemblies/BodyFluid_PipeSystem.dll` |
| `OnaholeIntegration` | `BodyFluid.OnaholeIntegration` | **独立** `Versions/1.7/Integrations/Onahole/Assemblies/BodyFluid_Onahole.dll` |
| `BodyFluid.Tests` | `BodyFluid.Tests` | 仅链接 `Source/BodyFluid/Data/` 纯计算，禁引 RimWorld 运行时 |

外部兼容目录边界：软桥 C# 只放 `Source/BodyFluid/Compat/<Mod>Compat.cs`；纯 XML 兼容放顶层 `Mods/`；自带大模块放 `Integrations/`（详阅 `docs/reference/mod-compat.md`）。

## 2. Def 引用、命名与设置/存档

- **必载的本 mod Def**：一律走 `BodyFluid.Core.BodyFluidDefOf`。
- **可选集成例外**：条件加载的 `BodyFluid_` Def（`Mods/`、`Integrations/`、VRE、PipeSystem、GirlCum 等）可用 `GetNamedSilentFail` 或 `[MayRequire]` 字段。
- **原版 / 其他 mod Def**：用 `DefOf` 或 `DefDatabase<T>.GetNamed`。
- **类名风格**：组件统一 `Comp_*`，顶层 Harmony 补丁类与文件名统一 `Patch_*`。
- **设置与存档**：设置集中于 `BodyFluidSettings`，存档键 `"BodyFluid.XXX"`；**禁止**旧存档迁移/双写旧键/读档回填。

## 3. Harmony 注册规范（唯一主入口）

唯一主入口：`BodyFluid.Core.PatchBootstrap.ApplyAll`（由 `BodyFluidBootstrap` 调用）。**禁止**全程序集盲扫 `PatchClassProcessor`；**禁止**为 RJW / VME / KCD 等另起 Harmony ID（仅独立 `BodyFluid_PipeSystem.dll` 可自挂）。

实际注册顺序（对照 `Source/BodyFluid/Core/PatchBootstrap.cs`）：
1. `PackageIdAlias`（`BodyFluidMod` 构造期 `ApplyEarly`）
2. `BodyFluid.{Lactation,Fluids,Latex,Bond,Gear}` 有界枚举（跳过 `Patch_CompMilkable`）+ 手动 `Patch_CompMilkable`、`JobDriver_Ingest_MilkProductCheck`、`Patch_ProlactinAddiction`
3. `Cumpilation.*` + `CumpilationIntegration.ApplyPatches`
4. `BodyFluid.Compat` 属性补丁 + 显式 `ApplyPatches`（`Menstruation`、`Vme`、`NiceHealthTab`、`DurAftermathVisuals`、`Onahole`、`RimworldAnimations`、`DubsBadHygiene`、`RjwGenes`、`SiblingGenes`、`Sexperience`、`Gonadz`、`AnatomyXRay`）
5. `RjwPatchBootstrap.Apply`（`BodyFluid.RJW`）
6. `BodyFluid.KCD` 有界枚举（`5b`）
7. `AciPatchBootstrap.Apply`（`BodyFluid.ACI`，仅 `ModsConfig.BiotechActive`）
8. `HarmonyPatchSelfCheck.RunAll`

补充规则：`[StaticConstructorOnStartup]` 仅用于非 Harmony（贴图、Lang、Def 覆写队列等）；补丁壳极薄，只做守卫与转发，公式放 `Data/` 或 Helpers。

## 4. 高频防踩坑清单

1. **Toil 枚举期 vs 运行期**：`MakeNewToils()` 在 Job 启动时会一次性枚举完。凡依赖前序 Toil 修改状态的判断（如先关泵再收集待解锁项），**禁止**在枚举期静态采样；必须放进 Toil 委托里运行期判断，配合 `Toils_Jump.JumpIf`。
2. **UI `OnGUI` 热路径缓存**：禁止在 `OnGUI` / 绘制回调中每帧做字符串插值 + `ContentFinder<Texture2D>.Get`，须用静态字典/字段缓存贴图引用。
3. **切档清缓存**：新增任何按 `thingIDNumber` / `loadID` / `Pawn` 的静态瞬态字典时，必须在 `StartedNewGame` / `LoadedGame` 清理入口复位，禁止保存长期 `Pawn` 硬引用防内存泄漏。
4. **隐藏原生贴纸防死锁**：在 `Hediff.get_Visible` Postfix 隐藏原生 `Breasts`/`Penis`/`Vagina`/`Anus` 时，`BreastSideSync` / `GenitalStateSync` 必须带线程重入守卫跳过自身 Postfix。
5. **权限三模块**：身体交互一律走 `BodyPortResolver` → `AccessPolicy` → `AccessExecutor`（`[Flags] UnifiedBodyPort`），禁在业务/UI/建筑中再写私有锁或开口判定。
6. **NHT × `AnatomyXRayCompat` 双条件门控**：健康页让位给纸娃娃叠层时必须同时检查 `NiceHealthTab.Installed && AnatomyXRayCompat.IsActive`（禁止单查 `Installed`），确保单装 NHT 但未装 `TianTian.AnatomyXRay` 的玩家保留体液按钮。
7. **`Comp_*` / `Patch_*` 与引导谓词同步**：新增或移动 Harmony 补丁/命名空间时，必须同步核对 `PatchBootstrap.cs`、`RjwPatchBootstrap.cs`、`AciPatchBootstrap.cs` 的命名空间字符串谓词。
8. **Harmony 迭代器 Postfix 透传**：补丁目标返回 `IEnumerable<T>`（如 `GenRecipe.MakeRecipeProducts`）时，Postfix 必须写成透传迭代器 `static IEnumerable<T> Postfix(IEnumerable<T> __result, ...)` 并逐项 `yield return`，严禁在 `static void` Postfix 中消费 `__result` 导致重复执行。
9. **核实 Harmony 目标参数名与原版属性前置守卫**：编写原版或 `Compat/` 外部软桥补丁前，须通过 `rimsage:read_csharp_symbol` 或目标程序集核对精确参数名与类型；读取 `CompArt.Title` 等带内部断言的原版属性前须先校验 `__instance.Active && __instance.CanShowArt`。

## 5. 编辑后验证

- [ ] 命名空间与目录 1:1（全部自家 2 段式 `BodyFluid.*`，唯一例外 `Cumpilation.*`）
- [ ] Harmony 只经 `PatchBootstrap`；新增反射目标同步更新 `HarmonyPatchSelfCheck`
- [ ] C# 类名/命名空间重命名后，对 `Versions/1.7/**/BodyFluid*.dll` 执行 `ilspycmd -l class,struct,enum,interface` 交叉比对全量 XML `<*Class>` / `Class="..."` 引用，确认 **0** 缺失类型
- [ ] `dotnet build Source/BodyFluid.sln -c 1.7 -m:1` 零警告零错误（日常沿用 RJW 1.6 回退）
- [ ] 改了 `Source/BodyFluid/Data/` 纯计算后，运行 `dotnet test Source/BodyFluid.Tests/BodyFluid.Tests.csproj -c 1.7` 全部通过
