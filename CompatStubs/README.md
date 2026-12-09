# MilkCum 兼容空壳（Compat Stubs）

本模 `packageId` 为 `TianTian.MilkCum`，已内置 **Cumpilation** 与 **Equal Milking**。  
其它模组若在 About 里写死依赖 `vegapnk.cumpilation` / `akaster.equalmilking`，模组管理器仍会报缺依赖。

## 用法

把下面两个文件夹**原样复制**到 RimWorld 的 `Mods` 目录（与 `rjw-cummilk-main` 同级），并在游戏里勾选：

| 文件夹 | packageId | 作用 |
|--------|-----------|------|
| `MilkCum.Stub.Cumpilation` | `vegapnk.cumpilation` | 满足「需要 Cumpilation」的硬依赖 |
| `MilkCum.Stub.EqualMilking` | `akaster.equalmilking` | 满足「需要 Equal Milking」的硬依赖 |

空壳**不含逻辑**（仅 `RulePackDef` 占位，避免「未加载任何内容」；勿用裸 `<Def>`，无 DefDatabase）；真实功能全在主模 `TianTian.MilkCum`。

## 注意

- **不要**再装真正的独立 Cumpilation（带 DLL）。主模 About **未**把 `vegapnk.cumpilation` 列入 `incompatibleWith`，以便空壳可勾选；真·独立包由运行时检测打 Error。
- **不要**把 stub 当成 Human Cattle；Human Cattle 是另一套玩法，不能冒充。
- 运行时 `ModsConfig.IsActive("vegapnk.cumpilation")` 已由主模 Harmony 伪装；stub 主要解决模组列表红字，以及用 `ModLister.GetActiveModWithIdentifier` / About 硬依赖检测的扩展（主模**不**伪装 ModLister）。

PowerShell 一键复制到上级 Mods：

```powershell
$mods = Split-Path (Get-Location) -Parent   # 若在 CompatStubs 内执行则再上一级
# 更稳妥：直接指定
$dest = "C:\Program Files (x86)\Steam\steamapps\common\RimWorld\Mods"
Copy-Item -Recurse -Force ".\MilkCum.Stub.Cumpilation" $dest
Copy-Item -Recurse -Force ".\MilkCum.Stub.EqualMilking" $dest
```
