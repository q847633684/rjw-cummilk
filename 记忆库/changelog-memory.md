# 记忆库变更记录

本文件记录**记忆库本身**的新增、废弃与重要修订，便于追溯。格式：日期 + 变更类型 + 条目/说明。

---

## 2026-12

- **进水三修**：容量→流速改为开方弱同比（防大乳日耗粮暴涨）；喷乳加成模式衰减回 1×；压力文档对齐 Pc=0.85/k=6/f_min=0.02。
- **可挤判定**：`ActiveAndFull` 按容量/残量，不再绝对 ≥1（小乳可挤、大乳残量可挤完）。
- **营养对齐**：`MilkNutrition.PerPoolUnit`；1 池=1 件=CachedNutrition（默认 0.05）；吸奶 1:1；UI 预计件数不乘 MilkAmount。更新灌满双乳能量消耗模拟、代码常量、逻辑图能耗节、待办清单。
- **玩法预设**：默认「简单」；设置顶栏「简单 / 写实」一键切换。写实 = 四层模型 + 耐受动态；Oscillation / 细粒度食用心情默认关且写实不强制开。见 domain/快速参考。

## 2025-03（续） / 2026-03

- **迁移**：将项目根目录 `Docs/` 全部迁入 `记忆库/docs/`，规格文档与记忆库统一存放；更新 README、架构说明、schema、index、domain/design/decisions 及规则中对 Docs 的引用为 `记忆库/docs/`；**删除**原 `Docs/` 下所有已迁移文件，仅保留 `Docs/README.md` 作重定向。约定写入规则与 conventions：迁移后须删除旧文件，不保留双份。

## 2025-03

- **新增**：记忆库初始结构（README、架构说明、schema、index、design/conventions/domain/decisions 及 00-概览）。
- **新增**：design/双池与PairIndex；conventions/EMDefOf与代码位置；domain/代码常量与公式对应、domain/快速参考；decisions/ADR-001～ADR-003。
- **新增**：.cursor/rules/use-memory-bank.mdc（AI 使用记忆库指令）。
- **约定**：重要条目增加「最后与代码核对」；schema 增加废弃与替代约定；index 增加推荐标签表。
- **约定**：README/架构说明注明「当前记忆默认针对 1.6」；README 增加检索入口句（先看 index + domain/00-概览）。
- **新增**：本 changelog-memory.md。
