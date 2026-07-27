# Integrations 索引

本 mod 与其它 mod/系统的集成入口一览。

**两套路径勿混用**：

| 路径 | 用途 |
|------|------|
| **`Source/MilkCum/Integration/`**（单数） | 主程序集内 **C# 联动源码**（同一 `MilkCum.dll`） |
| **`Integrations/`**（仓库根，复数） | LoadFolders 分包的 **Defs/Patches/Textures/Assemblies**（RJW、PipeSystem、VME 等） |

命名空间：多数为 `MilkCum.Integration.*`；**勿按目录猜 namespace**——历史例外 **`MilkCum.RJW`**、**`MilkCum.PipeSystem`**（目录在 `Integration/`，命名空间未改为 `Integration.*`）。权威对照见本表与 `.cursor/skills/rjw-cummilk-source`。

**架构层面（哪些数据跟 RJW、第三方怎么接）**：见 [RJW数据对齐清单与第三方集成.md](RJW数据对齐清单与第三方集成.md)。

**产品边界（写死）**：**无 RJW = 不支持**；`About` 硬依赖 `rim.job.world` 有意保持。`ModIntegrationGates.RjwModActive` 仅安全闸/列表检测，不是无 RJW 产品模式。热点补丁 / 写面 / 冒烟：[RJW热点补丁登记.md](RJW热点补丁登记.md)、[RJW写面清单.md](RJW写面清单.md)、[RJW版本冒烟清单.md](RJW版本冒烟清单.md)。有意保持：不做 PartFluidState 大一统；妹汁薄层；畜化可选。

**第三方读/排池**：请用 `MilkCum.Integration.EqualMilkLactationApi`（读 Comp、设总量、导管式 `TryDrainPoolForConsume`）；勿直接写 `fullness`/`Charge`（除非依赖 Legacy 桥接）。

---

## 一、C# 集成模块列表（`Source/MilkCum/Integration/`）

| 集成对象 | 路径 | 命名空间 | Harmony / 入口 | 说明 |
|----------|------|----------|----------------|------|
| **RJW** | `Integration/RJW/` | `MilkCum.RJW` | 独立 Harmony：`…equalmilking.rjw` | 奶量/奶 Def、分娩、性行为后泌乳、生育力、胸形、Lust、进水耦合启发式等 |
| **PipeSystem (VEF)** | `Integration/PipeSystem/` | `MilkCum.PipeSystem` | 独立 Harmony：`…equalmilking.pipe` | 奶管道/龙头/容器 Def+逻辑；`GetNamedSilentFail`；无 Pipe DLL 时 csproj 剔除；闸 `PipeSystemActive`（VEF Core） |
| **Dubs Bad Hygiene** | `Integration/DubsBadHygiene/` | `MilkCum.Integration.DubsBadHygiene` | 无独立 Harmony | 有 Hygiene 时乳腺炎/堵塞风险跟卫生；吸奶/瓶饮 C# 解 Thirst；`Mods/DBH` 另给 `EM_HumanMilk`/`Partial` 挂 WaterExt（XML）；静态探测 + Gates |
| **Onahole** | `Integration/Onahole/` | `MilkCum.Integration.Onahole` | `ModInit` → `ApplyIfPossible` | **扣池归对方**；本模只 **API 同步 Charge**、瓶产主、畜化/`NotifyPoolDrained` 与心情；闸 `OnaholeActive`；反射目标缺失 → Warning 早退 |
| **VNPE** | `Integration/VNPE/` | `MilkCum.Integration.VNPE` | `ModInit` → `ApplyIfPossible` | 营养膏龙头从 `EM_HumanMilkNet` 分发时补产主；闸 `VnpeActive`；管网 Def SilentFail + 反射目标缺失 → Warning 早退；不接管产奶量 |
| **RjwBallsOvaries (Ballz)** | `Integration/RjwBallsOvaries/` | `MilkCum.Integration.RjwBallsOvaries` | 设置总闸 + SilentFail Def | 精池容量/回充；泌乳进水弱乘子 |
| **公开 API** | `EqualMilkLactationApi.cs` | `MilkCum.Integration` | — | 第三方**读池 / 设总量 / 导管排空**的推荐入口（需 RJW 闸 + Comp） |
| **Gates** | `ModIntegrationGates.cs` | `MilkCum.Integration` | — | 统一 packageId 闸：RJW / Menstruation / Genes / Ballz / DBH / Onahole / VNPE / VEF / UnleashedGastronomy；业务与调试列表同源 |

> **Gastronomy / Unleashed**（`rjw.unleashed.gastronomy`）：无专用 C# `Integration/`。主包 `Patches/Integrations.xml` 把 `EM_HumanMilk` 加入 `RJW_Gastronomy_Humilk`；`Integrations/UnleashedGastronomy/`（LoadFolders）补对方因 `MayRequire=rjw.milk.humanoid` 未加载的粉末/炼乳与复水→`EM_HumanMilk`。闸 `UnleashedGastronomyActive`（调试列表）。
> **Menstruation Fluids × LikesCumflation**：`Patches/MenstruationFluids_LikesCumflation.xml`（`MayRequire=eltoro.rjw.menstruation.fluids`）给 MF 负面胀精/塞满 Thought 的 `nullifyingTraits` 挂上本模 `Cumpilation_LikesCumflation`，对齐 Lite；MF 本体原 `MayRequire=vegapnk.cumpilation` 在本模互斥原版 Cumpilation 时不会生效。
>
> **脆点边界**：Onahole / VNPE / Pipe 的业务 Apply 与调试「可选模组」同源读 `ModIntegrationGates`；反射目标或本 mod 管网 Def 缺失时 Warning 并跳过，不硬 `GetNamed` 炸启动。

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
| `Integrations/UnleashedGastronomy/` | Humilk 粉末/炼乳 Def+配方、Pemmican 炼乳过滤（IfModActive gastronomy） |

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

**最后与代码核对**：2026-07-24：补「无 RJW=不支持」与热点/写面/冒烟文档链；2026-07-23：API/Onahole、VNPE/Pipe、Gastronomy、DBH、MF×LikesCumflation。
