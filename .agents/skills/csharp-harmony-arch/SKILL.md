---
name: csharp-harmony-arch
description: Apply rjw-cummilk (BodyFluid / 乳井) C# and Harmony architecture conventions when editing .cs files in Source/. Covers namespaces, BodyFluidDefOf, PatchBootstrap order, Toil/cache pitfalls, and build/test commands.
---

# C# 与 Harmony 架构规范（rjw-cummilk）

编辑 `Source/` 下 C# 代码时按本 Skill 执行。需要定位某行为对应的源码文件时，**按需查阅** [references/code-entry-map.md](references/code-entry-map.md)。

## 1. 工程与命名空间映射

解决方案：`Source/BodyFluid.sln`（**4 个工程**，仅 `1.7` / `net10.0` / `TreatWarningsAsErrors=true`）。统一使用 **file-scoped namespace**（`namespace X;`）。

| 目录（`Source/` 下） | 命名空间 | 输出程序集 |
|---|---|---|
| `BodyFluid/Core` | `BodyFluid.Core` | `Versions/1.7/Assemblies/BodyFluid.dll` |
| `BodyFluid/UI` | `BodyFluid.UI` | 同上 |
| `BodyFluid/Compat` | `BodyFluid.Compat` | 同上（外部软桥，零对方 DLL 引用、不进 Scribe） |
| `BodyFluid/Data` | 保持历史命名空间 **`BodyFluid.Milk.Data`**（30 个零运行时纯公式） | 同上 |
| `BodyFluid/Lactation/**` | 保持 **`BodyFluid.Milk.*`**（主乳池核心、泌乳/哺乳、泵/挤奶机、权限底座） | 同上 |
| `BodyFluid/Gameplay/{Fluids,Latex,Bond,Gear}/**` | 保持 **`BodyFluid.Milk.*`**（4 大玩法纵向切片：多体液 / 乳胶 / 同胞双修 / 锁具装备） | 同上 |
| `BodyFluid/Modules/Cumpilation/**` | **`Cumpilation.*`**（历史例外：Def 类名依赖） | 同上 |
| `BodyFluid/Modules/RJW` | `BodyFluid.RJW`（含 `FuckMachine/`、`HarmonyPatches/`） | 同上 |
| `BodyFluid/Modules/RJW/RjwEx` | **`rjwex`**（例外：与上游 rjw-ex Def 类型名互斥） | 同上 |
| `BodyFluid/Modules/ACI/**` | `BodyFluid.ACI.*`（Keyed 文案键保持 `ACI.` 前缀） | 同上 |
| `BodyFluid/Modules/KCD/**` | **`KCDsPiercings`**（例外：收编 KCD Def 类型名依赖） | 同上 |
| `PipeSystem` | `BodyFluid.PipeSystem` | **独立** `Versions/1.7/Integrations/PipeSystem/Assemblies/BodyFluid_PipeSystem.dll` |
| `OnaholeIntegration` | `BodyFluid.OnaholeIntegration` | **独立** `Versions/1.7/Integrations/Onahole/Assemblies/BodyFluid_Onahole.dll` |
| `BodyFluid.Tests` | `BodyFluid.Tests` | 仅链接 `Source/BodyFluid/Data/` 纯计算，禁引 RimWorld 运行时 |

外部兼容目录边界：软桥 C# 只放 `Source/BodyFluid/Compat/<Mod>Compat.cs`；纯 XML 兼容放顶层 `Mods/`；自带大模块放 `Integrations/`（详阅 `docs/reference/mod-compat.md`）。

## 2. Def 引用与设置/存档

- **必载的本 mod Def**：一律走 `BodyFluid.Core.BodyFluidDefOf`。
- **可选集成例外**：条件加载的 `BodyFluid_` Def（`Mods/`、`Integrations/`、VRE、PipeSystem、GirlCum 等）可用 `GetNamedSilentFail` 或 `[MayRequire]` 字段。
- **原版 / 其他 mod Def**：用 `DefOf` 或 `DefDatabase<T>.GetNamed`。
- **设置与存档**：设置集中于 `BodyFluidSettings`，存档键 `"BodyFluid.XXX"`；**禁止**旧存档迁移/双写旧键/读档回填。

## 3. Harmony 注册规范（唯一主入口）

唯一主入口：`BodyFluid.Core.PatchBootstrap.ApplyAll`（由 `BodyFluidBootstrap` 调用）。**禁止**全程序集盲扫 `PatchClassProcessor`；**禁止**为 RJW / VME / KCD 等另起 Harmony ID（仅独立 `BodyFluid_PipeSystem.dll` 可自挂）。

实际注册顺序（对照 `Source/BodyFluid/Core/PatchBootstrap.cs`）：
1. `PackageIdAlias`（`BodyFluidMod` 构造期 `ApplyEarly`）
2. `Milk` 命名空间有界枚举：`BodyFluid.Milk.{HarmonyPatches,Comps,Helpers,SiblingBond}`（跳过 `Patch_CompMilkable`）+ 手动 `Patch_Bill_PawnAllowedToStartAnew_WornLatexUpgrade`、`Patch_CompMilkable`、`JobDriver_Ingest_MilkProductCheck`、`Patch_ProlactinAddiction`
3. `Cumpilation.*` + `CumpilationIntegration.ApplyPatches`
4. `BodyFluid.Compat` 属性补丁 + 显式 `ApplyPatches`（`Menstruation`、`Vme`、`NiceHealthTab`、`DurAftermathVisuals`、`Onahole`、`RimworldAnimations`、`DubsBadHygiene`、`RjwGenes`、`SiblingGenes`、`Sexperience`、`Gonadz`、`AnatomyXRay`）
5. `RjwPatchBootstrap.Apply`（`BodyFluid.RJW` + `rjwex`）
6. `KCDsPiercings` 有界枚举（`5b`）
7. `AciPatchBootstrap.Apply`（仅 `ModsConfig.BiotechActive`）
8. `HarmonyPatchSelfCheck.RunAll`

补充规则：`[StaticConstructorOnStartup]` 仅用于非 Harmony（贴图、Lang、Def 覆写队列等）；补丁壳极薄，只做守卫与转发，公式放 `Milk/Data` 或 Helpers。

## 4. 高频防踩坑清单

1. **Toil 枚举期 vs 运行期**：`MakeNewToils()` 在 Job 启动时会一次性枚举完。凡依赖前序 Toil 修改状态的判断（如先关泵再收集待解锁项），**禁止**在枚举期静态采样；必须放进 Toil 委托里运行期判断，配合 `Toils_Jump.JumpIf`。
2. **UI `OnGUI` 热路径缓存**：禁止在 `OnGUI` / 绘制回调中每帧做字符串插值 + `ContentFinder<Texture2D>.Get`，须用静态字典/字段缓存贴图引用。
3. **切档清缓存**：新增任何按 `thingIDNumber` / `loadID` / `Pawn` 的静态瞬态字典时，必须在 `StartedNewGame` / `LoadedGame` 清理入口复位，禁止保存长期 `Pawn` 硬引用防内存泄漏。
4. **隐藏原生贴纸防死锁**：在 `Hediff.get_Visible` Postfix 隐藏原生 `Breasts`/`Penis`/`Vagina`/`Anus` 时，`BreastSideSync` / `GenitalStateSync` 必须带线程重入守卫跳过自身 Postfix。
5. **权限三模块**：身体交互一律走 `BodyPortResolver` → `AccessPolicy` → `AccessExecutor`（`[Flags] UnifiedBodyPort`），禁在业务/UI/建筑中再写私有锁或开口判定。
6. **UI / 跨 Mod 交互约定（先定案再编码，防重复造轮子）**：
   - 改动 NHT / X-Ray / 右键菜单布局或跨 Mod 替换策略前，须先输出方案或原型预览，**等用户拍板后再改代码**。
   - 既定交互分工：**地图右键**（`FloatMenuOptionProvider_NanoControl`）仅放折叠锁具管理（含自持钥匙自解锁，白名单留在 RJW 菜单）；**X-Ray 右键**（`NiceHealthTabQuickMenu`，`fromXRay: true`）走折叠子菜单，已锁仅提示持钥者解锁、未锁直控；**NHT 纸娃娃**不重复绘制液体进度条（仅保留异常状态提示）。
   - **未成年门控**统一复用本 Mod 全局门控，禁止在 UI / Compat 中各自写私有年龄判断。
6. **Harmony 迭代器 Postfix 透传**：补丁目标返回 `IEnumerable<T>`（如 `GenRecipe.MakeRecipeProducts`）时，Postfix 必须写成透传迭代器 `static IEnumerable<T> Postfix(IEnumerable<T> __result, ...)` 并逐项 `yield return`，严禁在 `static void` Postfix 中消费 `__result` 导致重复执行。
7. **核实 Harmony 目标参数名与原版属性前置守卫**：编写原版或 `Compat/` 外部软桥补丁前，须通过 `rimsage:read_csharp_symbol` 或目标程序集核对精确参数名与类型（例如原版 `CompArt.JustCreatedBy(Pawn pawn)` 参数名为 `pawn` 而非 `creator`、`RJW_Genes` 的 `TransferFertilin(SexProps props, ...)` 接收 `SexProps`）；读取 `CompArt.Title` 等带内部断言的原版属性前须先校验 `__instance.Active && __instance.CanShowArt`。

## 5. 编辑后验证

- [ ] 命名空间与目录 1:1（例外仅 `Cumpilation.*` / `rjwex` / `KCDsPiercings`）
- [ ] Harmony 只经 `PatchBootstrap`；新增反射目标同步更新 `HarmonyPatchSelfCheck`
- [ ] `dotnet build Source/BodyFluid.sln -c 1.7 -m:1` 零警告零错误（日常沿用 RJW 1.6 回退）
- [ ] 改了 `Milk/Data/` 纯计算后，运行 `dotnet test Source/BodyFluid.Tests/BodyFluid.Tests.csproj -c 1.7` 全部通过
