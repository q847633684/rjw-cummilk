# RJW Genes 与 Menstruation 深集成

- **status**: 代码侧已落地（2026-07-17）；月经 Gizmo「不显示」仍待实机
- **tags**: #RJW #genes #Menstruation #进水
- **产品**：无 RJW = 不支持；月经/genes 均为可选子模。耦合策略：不大解耦，加固收口（见 `docs/RJW热点补丁登记.md`）。

## 月经：继续反射，不硬引用 DLL

- **约定（写死）**：对 RJW Menstruation **只反射**（`RjwMenstruationCoreReflection` / `MenstruationFluidsReflection` 等 `AccessTools.TypeByName`），**不**在 csproj 硬引用对方 DLL、不把对方类型写进公开 API 签名。
- 对方缺包或 API 漂移 → 探测失败则 skip / 启发式回退，不炸启动。
- 闸：`ModIntegrationGates.RjwMenstruationPackActive`（列表是否有包）；业务子闸见下。

## 月经进水

- 优先 `RjwMenstruationCoreReflection.TryGetVisibleStageName` → `RjwCouplingInflowHeuristics.StageInflowFactor`
- 阶段名与妹汁 `NectarUtility.GetCycleWetnessFloor` 同源（Ovulatory / Follicular / …）
- Comp 无阶段时回退 Severity `PhaseBandTilt`；再回退松散 Cycle Hediff 启发式
- 子闸 `rjwCouplingMenstruationInflowEnabled` 默认 **关**

## rjw-genes 进水

### 流程（维护必读）

1. **默认 denylist（或等价「不计」）**：新出现的 rjw-genes / 第三方 gene，**默认不进进水加权**（尺寸/改流体类型已由容量三档与 `GetFluidMultiplier` 体现）。
2. **要进水加权 → 显式白名单**：仅当玩法需要「额外进水 hit」时，在 `RjwCouplingInflowHeuristics.RjwGenesInflowWeights` 增加 `defName → hit`，并更新下表。
3. **只改胸尺寸或流体类型**：保持 denylist / 勿加白名单；勿靠关键词兜底误计。
4. 门控：`ModIntegrationGates.RjwGenesActive`（无包则只计本 mod `milkType_*`）。

| 档 | defName | hit |
|----|---------|-----|
| 白名单 | `rjw_genes_much_fluid` | +1 |
| 白名单 | `rjw_genes_very_much_fluid` | +2 |
| 白名单 | `rjw_genes_udder` / `extra_breasts` | +1 |
| 本 mod | `milkType_*` | 各 +1 |
| 不计 | big/small/no/featureless 胸、fluid_* 改类型、no_fluid 等 | denylist |
| 兜底 | 其它含 milk/lact/breast 的 defName | 仅白名单与 milkType 皆 0 时 |

- 尺寸基因不叠进水（容量/流速已体现）；多流体基因此前被关键词漏计，现已补

## 月经 Gizmo

静态审计：本 mod **无** `Pawn.GetGizmos` / `ShouldShowWombGizmo` 补丁，不会抑制子宫图标。  
实机步骤见 `docs/Menstruation实机核对清单.md`。

## 挤奶心情

主路径已完成（`EM_AllowedMilking` / Forced / Joy、满池/久未挤、溢出、畜化 MC_* 双轨、伴侣食用）。非本条缺口。

## 相关代码

- `RjwCouplingInflowHeuristics.cs`
- `RjwExtendedCouplings.GetGeneKeywordInflowFactor` / `GetMenstruationHeuristicInflowFactor`
