# Source 目录结构梳理

以 **Source/索引.md** 为基准，对项目目录层级与代码结构做系统对照后的结论与约定。  
**框架原则**：本 mod 为**流体系统**，包含**精液、乳汁**（母乳/奶）、**妹汁**（阴道分泌液）三大系统；**一个系统对应一个目录**（见 [domain/mod定位-流体系统三大系统](../domain/mod定位-流体系统三大系统.md)）。

**当前实现**：Fluids 下 Lactation、Cum、Nectar、MilkingApparel、Shared；另有独立玩法子系统 **CattleConditioning**；Core / Integration / Harmony / UI。

---

## 一、三大系统与目录对应

| 系统 | 目录 | 命名空间/说明 |
|------|------|----------------|
| **乳汁**（母乳/奶） | `MilkCum/Fluids/Lactation/` | 泌乳、双池、挤奶/吸奶、耐受、喷乳反射 |
| **精液** | `MilkCum/Fluids/Cum/` | Cumflation、Gathering、Leaking、Bukkake、SemenPool 等 |
| **妹汁**（阴道分泌液） | `MilkCum/Fluids/Nectar/` | 兴奋薄层 P0（ADR-011）；非大池 |
| **共享** | `MilkCum/Fluids/Shared/` | FluidPoolState/Entry/FluidTag、流速/压力/营养模型占位、Helper |
| **穿戴挤奶** | `MilkCum/Fluids/MilkingApparel/` | 乳房/阴茎穿戴式定时采集（跨乳汁与精液） |
| **畜化调教** | `MilkCum/CattleConditioning/` | 独立玩法层（Hediff/Ideo/手挤/需求），挂接乳池扣量 |

---

## 二、当前目录层级

| 路径 | 职责 | 命名空间 |
|------|------|----------|
| `MilkCum/Core/` | 模组入口、DefOf、建筑 | `MilkCum.Core` |
| `MilkCum/Core/Settings/` | 全局设置（**MilkCumSettings** partial） | `MilkCum.Core.Settings` |
| `MilkCum/Core/Utils/` | EventHelper、Lang、VersionDiffHelper | `MilkCum.Core.Utils` |
| `MilkCum/Core/Constants/` | Constants、PoolModelConstants | `MilkCum.Core.Constants` |
| `MilkCum/Core/Stats/` | StatWorker_PawnOnlySafe | `MilkCum.Core.Stats` |
| `MilkCum/Fluids/Lactation/` | Comps、Hediffs、Data、Helpers、Jobs、Givers、Thoughts、World | `MilkCum.Fluids.Lactation.*` |
| `MilkCum/Fluids/Shared/` | Data（FluidPool*）、Models、Helpers、Comps | `MilkCum.Fluids.Shared.*` |
| `MilkCum/Fluids/Cum/` | Bukkake、Cumflation、Leaking、SemenPool 等 | 多为 `Cumpilation.*` / `MilkCum.Fluids.Cum.*` |
| `MilkCum/Fluids/Nectar/` | 妹汁兴奋薄层（Comps/Common/Harmony） | `MilkCum.Fluids.Nectar.*` |
| `MilkCum/Fluids/MilkingApparel/` | 穿戴挤奶装备 | `MilkCum.Fluids.MilkingApparel` |
| `MilkCum/CattleConditioning/` | Harmony、Ideo、Jobs、Needs | `MilkCum.CattleConditioning.*` |
| `MilkCum/Harmony/Lactation/` | 乳汁相关补丁 | `MilkCum.Harmony` |
| `MilkCum/Harmony/Compatibility/` | 兼容性补丁 | `MilkCum.Harmony` |
| `MilkCum/Integration/` | C# 第三方联动（见 Integrations索引） | `MilkCum.RJW` / `MilkCum.PipeSystem` / `MilkCum.Integration.*` |
| `MilkCum/UI/` | Tables、Widgets、Windows、Dialogs、FloatMenu、Cum | `MilkCum.UI` |

**说明**：

- 模组入口为 **ModInit**（`Core/ModInit.cs`）；设置类名为 **MilkCumSettings**（非旧称 EqualMilkingSettings）。
- Def 引用经 **MilkCumDefOf**（非旧称 EMDefOf）。
- 池类型为 **FluidPoolState**、**FluidPoolEntry**（`PoolIndex`；旧文档 PairIndex 已演进）。
- **无** `Debug/`、`Data/Records`、`Data/Models` 目录（旧设计未落地）。
- **`Source/MilkCum/Build/`** 若出现则为编译残留，已 gitignore，勿当源码。
- 仓库根 **`Integrations/`**（复数）为 LoadFolders 资源包，与 C# 的 `Integration/` 分工见 [Integrations索引](../docs/Integrations索引.md)。

---

## 三、目标结构与当前实现对照

| 目标 | 当前实现 |
|------|----------|
| Core/ | ✅ |
| Fluids/Lactation/ | ✅ |
| Fluids/Cum/ | ✅（子目录更细） |
| Fluids/Nectar/ | ✅ P0 兴奋薄层（ADR-011） |
| Fluids/Shared/ | ✅ Data、Models、Helpers、Comps |
| Fluids/MilkingApparel/ | ✅（2026-04 新增） |
| CattleConditioning/ | ✅（2026-04 新增） |
| Integration/ | ✅（单数；含 Onahole、VNPE、Ballz 等） |
| Harmony/、UI/ | ✅ |
| Debug/、Data/Records | ❌ 不存在，勿再写入索引 |

---

## 四、后续新增文件约定

1. **放哪**：按上表；新流体系统在 `Fluids/` 下新建平级目录；新集成在 `Integration/` 下新建子文件夹；资源分包放仓库根 `Integrations/`。
2. **索引**：在 **Source/索引.md** 对应章节补一行。
3. **命名空间**：与目录一致（RJW/PipeSystem 历史例外除外）。

---

## 五、相关文档

- **Source/索引.md**
- [Integrations索引](../docs/Integrations索引.md)
- [架构原则与重组建议](架构原则与重组建议.md)
- [系统结构总览](系统结构总览.md)
- [CattleConditioning 设计摘要](CattleConditioning子系统.md)
- [MilkingApparel 设计摘要](MilkingApparel穿戴挤奶.md)

**最后与代码核对**：2026-07-14
