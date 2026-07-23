# RJW Genes 与 Menstruation 深集成

- **status**: 代码侧已落地（2026-07-17）；月经 Gizmo「不显示」仍待实机
- **tags**: #RJW #genes #Menstruation #进水

## 月经进水

- 优先 `RjwMenstruationCoreReflection.TryGetVisibleStageName` → `RjwCouplingInflowHeuristics.StageInflowFactor`
- 阶段名与妹汁 `NectarUtility.GetCycleWetnessFloor` 同源（Ovulatory / Follicular / …）
- Comp 无阶段时回退 Severity `PhaseBandTilt`；再回退松散 Cycle Hediff 启发式
- 子闸 `rjwCouplingMenstruationInflowEnabled` 默认 **关**

## rjw-genes 进水

| 档 | defName | hit |
|----|---------|-----|
| 白名单 | `rjw_genes_much_fluid` | +1 |
| 白名单 | `rjw_genes_very_much_fluid` | +2 |
| 白名单 | `rjw_genes_udder` / `extra_breasts` | +1 |
| 本 mod | `milkType_*` | 各 +1 |
| 不计 | big/small/no/featureless 胸、fluid_* 改类型、no_fluid 等 | denylist |
| 兜底 | 其它含 milk/lact/breast 的 defName | 仅白名单与 milkType 皆 0 时 |

- 门控：`ModIntegrationGates.RjwGenesActive`（无包则只计 `milkType_*`）
- 尺寸基因不叠进水（容量/流速已体现）；多流体基因此前被关键词漏计，现已补
- **新 gene / 容量档维护**：只改胸尺寸或流体类型 → **勿**进进水白名单（池容量看设置 `rjwBreastPoolCapacityMode` 三档；流速看 RJW `GetFluidMultiplier`），必要时入 denylist；需额外进水加权 → 在 `RjwCouplingInflowHeuristics.RjwGenesInflowWeights` 加 `defName→hit` 并更新上表

## 月经 Gizmo

静态审计：本 mod **无** `Pawn.GetGizmos` / `ShouldShowWombGizmo` 补丁，不会抑制子宫图标。  
实机步骤见 `docs/Menstruation实机核对清单.md`。

## 挤奶心情

主路径已完成（`EM_AllowedMilking` / Forced / Joy、满池/久未挤、溢出、畜化 MC_* 双轨、伴侣食用）。非本条缺口。

## 相关代码

- `RjwCouplingInflowHeuristics.cs`
- `RjwExtendedCouplings.GetGeneKeywordInflowFactor` / `GetMenstruationHeuristicInflowFactor`
