# Integrations 索引

本 mod 与其它 mod/系统的集成入口一览。

**两套路径勿混用**：

| 路径 | 用途 |
|------|------|
| **`Source/MilkCum/Integration/`**（单数） | 主程序集内 **C# 联动源码**（同一 `MilkCum.dll`） |
| **`Integrations/`**（仓库根，复数） | LoadFolders 分包的 **Defs/Patches/Textures/Assemblies**（RJW、PipeSystem、VME 等） |

命名空间：多数为 `MilkCum.Integration.*`；历史保留 **`MilkCum.RJW`**、**`MilkCum.PipeSystem`**（目录在 Integration 下，命名空间未改）。

**架构层面（哪些数据跟 RJW、第三方怎么接）**：见 [RJW数据对齐清单与第三方集成.md](RJW数据对齐清单与第三方集成.md)。

---

## 一、C# 集成模块列表（`Source/MilkCum/Integration/`）

| 集成对象 | 路径 | 命名空间 | Harmony / 入口 | 说明 |
|----------|------|----------|----------------|------|
| **RJW** | `Integration/RJW/` | `MilkCum.RJW` | 独立 Harmony：`…equalmilking.rjw` | 奶量/奶 Def、分娩、性行为后泌乳、生育力、胸形、Lust、进水耦合启发式等 |
| **PipeSystem (VEF)** | `Integration/PipeSystem/` | `MilkCum.PipeSystem` | 独立 Harmony：`…equalmilking.pipe` | 奶管道、龙头、容器；无 PipeSystem DLL 时 csproj 剔除编译 |
| **Dubs Bad Hygiene** | `Integration/DubsBadHygiene/` | `MilkCum.Integration.DubsBadHygiene` | 无独立 Harmony | 卫生风险系数（乳腺炎等）、吸奶解渴；静态探测 |
| **Onahole** | `Integration/Onahole/` | `MilkCum.Integration.Onahole` | `ModInit` → `ApplyIfPossible` | 机器挤奶社交钩子（与畜化总闸联动）；反射目标类型 |
| **VNPE** | `Integration/VNPE/` | `MilkCum.Integration.VNPE` | `ModInit` → `ApplyIfPossible` | 营养膏管网产主回溯；反射 + 启发式 |
| **RjwBallsOvaries (Ballz)** | `Integration/RjwBallsOvaries/` | `MilkCum.Integration.RjwBallsOvaries` | 设置总闸 + SilentFail Def | 精池容量/回充；泌乳进水弱乘子 |
| **公开 API** | `EqualMilkLactationApi.cs` | `MilkCum.Integration` | — | 第三方读写乳池（优先导管排空） |
| **Gates** | `ModIntegrationGates.cs` | `MilkCum.Integration` | — | 统一 packageId 闸：RJW / Menstruation / Genes / Ballz / DBH / Onahole / VNPE / VEF；业务与调试列表同源 |

---

## 二、主 mod Harmony 与手动 Apply

主 mod 使用 `MilkCumMod.Harmony`（ID: `com.akaster.rimworld.mod.milkcum`），在 `ModInit` 静态构造中：

1. 扫描当前程序集所有带 `[HarmonyPatch]` 的类型并应用；
2. 再依次调用可选/条件 Apply（如消费过滤、成瘾、Cumpilation、Onahole、VNPE 等，以 `ModInit` 源码为准）。

RJW / PipeSystem 各自持有独立 Harmony 实例，在各自 `[StaticConstructorOnStartup]` 中执行。

---

## 三、仓库根 `Integrations/`（资源分包）

| 子目录 | 内容 |
|--------|------|
| `Integrations/RJW/` | Patches、README、Assemblies 说明 |
| `Integrations/PipeSystem/` | Defs、Patches、Languages、Textures |
| `Integrations/VME_HarmonyPatch/` | 预编译 DLL（无对应 C# 源在本树） |

---

## 四、RJW 子目录文件清单（C#）

- `RJW.cs`, `RJWSexAndFertility.cs`, `RJWLactatingBreastSize.cs`, `RJWLustIntegration.cs`, `RJWVersionDiffHelper.cs`, `Alert_FluidMultiplier.cs`
- 进水耦合：`RjwExtendedCouplings.cs`, `RjwAdditionalInflowFactors.cs`, `RjwCouplingInflowHeuristics.cs`, `RjwCouplingFallbackLog.cs`
- 月经/流体反射类在 Lactation Helpers / Cum 子系统中（非本目录独占）

---

## 五、相关文档

- [HarmonyPatch主题清单.md](HarmonyPatch主题清单.md)
- [冲突矩阵与载入策略.md](冲突矩阵与载入策略.md)
- [design/代码审阅-集成模块-2026-07.md](../design/代码审阅-集成模块-2026-07.md)
- [design/Source目录结构梳理.md](../design/Source目录结构梳理.md)

**最后与代码核对**：2026-07-14
