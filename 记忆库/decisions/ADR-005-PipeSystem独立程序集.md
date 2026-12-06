# ADR-005：PipeSystem 联动拆成独立程序集

- **status**: 已采纳
- **date**: 2026-12-06

## Context

审查 3.3：`MilkCum.dll` 在编译期引用 `PipeSystem` 并把联动源码合并进主程序集后，未安装 Vanilla Expanded Framework 的玩家仍会在扫描 `[StaticConstructorOnStartup]` 时尝试解析 `PipeSystem` 类型 → 启动红字。XML 已按 `LoadFolders` 条件加载，但 DLL 是无条件的。

## Options

1. 继续合并进主 DLL，静态构造里 `ModsConfig.IsActive` 早退 —— **不行**：类型引用在加载类型时就会解析依赖程序集。
2. 主 DLL 内纯反射、零编译期引用 —— 可行但管道补丁代码量大、难维护。
3. **独立 `MilkCum_PipeSystem.dll`**，输出到 `Integrations/PipeSystem/Assemblies`，仅 VEF 启用时由 LoadFolders 加载。

## Decision

采用选项 3：`Source/PipeSystem` 单独编译为 `MilkCum_PipeSystem.dll`；主 `MilkCum.csproj` 不再引用/Compile PipeSystem。构建：`dotnet build -c 1.7 Source/PipeSystem/PipeSystem.csproj`。

## Consequences

- 无 VEF：主 DLL 不再依赖 PipeSystem，无相关启动红字。
- 有 VEF（1.7）：LoadFolders 加载根 `Integrations/PipeSystem`（XML）+ `Versions/1.7/Integrations/PipeSystem`（`MilkCum_PipeSystem.dll` net10）。
- 1.6：仅加载 XML，不加载 PipeSystem C#（本机无法用 1.7 游戏程序集编 net481；复审 N3/N4）。
- VME：`VmeBridge` 在主 DLL；已删除 `Source/VME_Patch` 与旧 VME DLL。
