# BodyFluid 兼容空壳（Compat Stubs）

本模 `packageId` 为 `TianTian.BodyFluids`（品牌：乳井 / BodyFluid），已内置泌乳主干与 **Cumpilation**。  
其它模组若在 About 里写死依赖 `vegapnk.cumpilation` / `akaster.equalmilking`，模组管理器仍会报缺依赖。

空壳**只占 packageId**，**不**恢复旧 `EM_*` Def，也**不**提供 Equal\* 类型 API。月经 Fluids 等应继续认稳定的 `Cumpilation_CumBucket` 等旧名（由主模提供）。
注意：`BodyFluid.Stub.Cumpilation` 必须排在 `TianTian.BodyFluids` **之前**（`loadBefore`），以免与 `RJW.GonadzReloaded`（加载在 `TianTian.BodyFluids` 之前、且可选排在 `vegapnk.cumpilation` 之后）形成 `vegapnk.cumpilation -> RJW.GonadzReloaded -> TianTian.BodyFluids -> vegapnk.cumpilation` 循环依赖。修改后请重新复制到上级 `Mods` 目录。

## 用法

把下面两个文件夹**原样复制**到 RimWorld 的 `Mods` 目录（与 `rjw-cummilk-main` 同级），并在游戏里勾选：

| 文件夹 | packageId | 作用 |
|--------|-----------|------|
| `BodyFluid.Stub.Cumpilation` | `vegapnk.cumpilation` | 满足「需要 Cumpilation」的硬依赖 / ModLister |
| `BodyFluid.Stub.EqualMilking` | `akaster.equalmilking` | 满足「需要旧 Equal Milking packageId」的硬依赖 / ModLister |

空壳**不含逻辑**（仅 `RulePackDef` 占位，避免「未加载任何内容」；勿用裸 `<Def>`，无 DefDatabase）；真实功能全在主模 `TianTian.BodyFluids`。

## 注意

- **不要**再装真正的独立 Cumpilation（带 DLL）。主模 About **未**把 `vegapnk.cumpilation` 列入 `incompatibleWith`，以便空壳可勾选；真·独立包由运行时检测打 Error。
- **不要**把 stub 当成 Human Cattle；Human Cattle 是另一套玩法，不能冒充。
- 运行时 `ModsConfig.IsActive("vegapnk.cumpilation")` / `akaster.equalmilking` 已由主模 Harmony 伪装；stub 主要解决模组列表红字，以及用 `ModLister.GetActiveModWithIdentifier` / About 硬依赖检测的扩展（主模**不**伪装 ModLister）。

PowerShell 一键复制到上级 Mods：

```powershell
$dest = "C:\Program Files (x86)\Steam\steamapps\common\RimWorld\Mods"
Copy-Item -Recurse -Force ".\BodyFluid.Stub.Cumpilation" $dest
Copy-Item -Recurse -Force ".\BodyFluid.Stub.EqualMilking" $dest
```
