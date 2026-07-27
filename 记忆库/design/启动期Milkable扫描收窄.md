# 启动期 Milkable 扫描收窄

- **标签**：#性能 #启动 #Milkable #设置

## 背景

`UpdateMilkCumSettings`（PostLoadLong / 新游戏 / 读档 / 写设置）会调用 `UpdateEqualMilkableComp`，向种族 Def **保证并写入** `CompProperties_Milkable`。旧实现：`GetMilkablePawns` = 全部有 `race` 的 ThingDef，并对该全集逐一物化——大模组表下启动成本高，且会向 `namesToProducts` 灌入大量「默认不可挤」条目。

## 现行分工（2026-07）

| API | 用途 | 范围 |
|-----|------|------|
| `GetMilkablePawns` | 设置页种族列表（排序仅服务 UI） | Humanlike / Animal / Mechanoid，或已有 Milkable，或 `namesToProducts` / 种族覆盖表已有键 |
| `GetPawnDefsNeedingMilkableCompEnsure` | 启动/写设置时 `UpdateEqualMilkableComp` | 已有 `CompProperties_Milkable`，或设置映射/AlwaysLactate 已有键，或 **全部 Humanlike**（奶表格需要；仅 Human 会导致异种族列表空） |

行为保持：

- UI 仍可列出常见可配置种族；勾选后写入 `namesToProducts`，下次 `UpdateMilkCumSettings` 会物化 Comp。
- 默认可挤（Human）、原版/已有 Milkable 动物、用户已配置种族仍正确；`IsMilkable` 对缺键仍为 false（与旧「写入 isMilkable=false」等价）。
- 存档键 `MC2.EM.NamesToProducts` 不变。

## 附录：纹理

- 有 dds 不保留同名 png：见 [conventions/纹理资源](../conventions/纹理资源.md)。
- `MilkPipes_Atlas` / `MilkPipes_Blueprint_Atlas` 为 640×640，**暂缓**改 2ⁿ（避免破坏 Linked UV）。

## Comp 运行时注入收窄（2026-07-24）

- `InitializeComps` Postfix / `ExtensionHelper.CompEquallyMilkable`：**仅当** `GetCompProperties<CompProperties_Milkable>() != null` 时才确保或惰性补建 Comp。
- 禁止向无 Milkable 的 Pawn 强塞 Comp（旧行为与 Dev 进图原生硬崩同窗可疑）。

**最后与代码核对**：2026-07-24（`MilkCumSettings.Data.cs` / `UpdateMilkCumSettings` / `MilkingPatch.CompSwap` / `ExtensionHelper`）
