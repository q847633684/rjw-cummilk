# RJW 版本冒烟清单

RJW（或本模）大版本升级后，对热点 API / Harmony 做一次抽检。细表见 [RJW热点补丁登记.md](RJW热点补丁登记.md)。

**环境**：RimWorld 1.6 + Biotech + `rim.job.world`（硬依赖）+ 本模；可选再开 Menstruation / rjw-genes 各测一轮。

---

## API / 入口存在性

| # | 抽检项 | 通过 |
|---|--------|------|
| 1 | `SexFluidDef` 类型可解析（RJW 过旧则独立 Harmony 会 abort） | ☐ |
| 2 | `Pawn.GetLewdParts()` / 本模乳房列表入口可用（无 NRE） | ☐ |
| 3 | `GetBreastList` / `GetBreastListOrEmpty` 返回可泌乳乳房 | ☐ |
| 4 | 乳房 / 精液相关 `SexFluidDef`、`HediffDef_SexPart.Fluid` 可读 | ☐ |
| 5 | `SexUtility.TransferFluids` / `SatisfyPersonal` / `IngestFluids` 签名未破（补丁能贴上） | ☐ |
| 6 | `JobDriver_Sex.SexTick` / `Orgasm` 可被本模补丁命中 | ☐ |
| 7 | `HediffComp_SexPart.GetFluidAmount` / `GetFluidMultiplier` 可调用 | ☐ |

---

## 行为冒烟（短测）

| # | 场景 | 期望要点 | 通过 |
|---|------|----------|------|
| A | 泌乳小人高潮（`produceFluidOnOrgasm` 胸） | 乳池有小幅 `AddMilkToKeys`，**无**双份暴涨 | ☐ |
| B | 开性交吸奶：SexTick 节流吸、可选 Orgasm 突发 | 扣池 + Lust；心情不刷屏 | ☐ |
| C | TransferFluids（内射等） | Dispatch 四 handler 无刷屏 Warning；虚精池开时台账 Begin/Clear 成对 | ☐ |
| D | SatisfyPersonal（高潮） | 收集器可灌；Oscillation 不重复刷同一 Hediff | ☐ |
| E | IngestFluids + 虚精池开 | 池量下降与展示量一致，无「标称全扣」 | ☐ |
| F | 妹汁开：Orgasm 后 GirlCum 量随湿润缩放 | 仅女穴流体变，精液虚池路径不被妹汁误乘 | ☐ |
| G | 分娩（RJW PostBirth） | Lactating 存在、池初始化；Severity 兜底合理 | ☐ |
| H | （可选）月经进水开 + Menstruation | 进水乘子变化；**无**硬 DLL；Gizmo 仍显示 | ☐ |
| I | （可选）rjw-genes 流体基因 | 白名单 gene 进水加权；纯尺寸 gene 不叠进水 | ☐ |

---

## 回归注意

- [ ] 日志无「Patch … failed」/ 目标方法找不到  
- [ ] 未同时开互斥模组（见 [冲突矩阵与载入策略.md](冲突矩阵与载入策略.md)）  
- [ ] `RjwModActive` 调试页为 true（无 RJW 本模本就不支持）

**最后整理**：2026-07-24
