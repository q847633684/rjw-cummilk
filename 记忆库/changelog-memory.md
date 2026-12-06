# 记忆库变更记录

本文件记录**记忆库本身**的新增、废弃与重要修订，便于追溯。格式：日期 + 变更类型 + 条目/说明。

---

## 2026-12

- **RJW 耦合修复**：`MilkCum.RJW` 全量注册 Harmony（性爱→R/哺乳性欲等此前未挂）；泌乳涨乳改虚拟容量不写 Severity；流体倍率统一读 Comp；关尺寸→0.5+0.5 对称双池；Oscillation 与 `rjwSexBoostLetdown` 防双抬 R。双池 L/选侧/进水公式未改。
- **跨模组联动批**：厨酿酸奶/mash、tradeTags、Achievements、Outposts 挤奶前哨、VRE 异种产物、Ideology 挤奶戒律、Privacy/Menstruation/Sexperience/Quirks/温泉软桥、人奶 SpecialThingFilter。见 domain/兼容矩阵。
- **玩法批（全都开始）**：奶质量写入产物/市价/食用心情；濒临溢出 Alert；催乳素说明对齐双池；悬停产主名单摘要；第三预设「牧场」；性爱→只抬 R；Oscillation 卫星文案+高潮抬 R；动物乳腺炎开关；挤奶台未接通管道 Alert。见 domain/快速参考。
- **Cumpilation 1.2.7 移植**：`DefModExtension_BlocksLineOfSight` + `SightBlockerCache`；泄精隐私视线尊重该扩展；DBH `ToiletStallDoor` 补丁挡视线。见 domain/兼容矩阵。
- **进水三修**：容量→流速改为开方弱同比（防大乳日耗粮暴涨）；喷乳加成模式衰减回 1×；压力文档对齐 Pc=0.85/k=6/f_min=0.02。
- **进水审阅修复**：容量基因写入 `GetBreastPoolEntries.Capacity`（√尺寸仍用基因前）；Conditions UI 加权分母不含自身；因子行补月经/雌激素；逻辑图十二节默认开关对齐简单/写实预设。
- **进水细节修**：LOD `UpdateMilkPools(300)` 等比步进；ThoughtWorker 相对满池；适应封顶+摊入各侧；扣粮/悬停对齐撑大硬顶；炎症 2500tick 小时；TickGrowth 同 tick 可撑大。
- **启动崩溃根因**：`EM_MastitisSalve` costList 误写 `HerbalMedicine`（应为 `MedicineHerbal`）→ RecipeDefGenerator NRE → 游戏重置 ModsConfig；成就 XML `thingDef`/`hediffDef` 改为 `def`。
- **启动红字**：Cumpilation `HandleFluidGatherer` 补丁参数改为 `numberOfBuildings`；`CompMilkable_Patch` 改手动挂接；人奶/药贴图补 `_a/_b/_c`。请禁用独立 `cumpilation` 文件夹（与 stub 同 packageId）。
- **再修启动红字**：`Gathered` 改 patch `CompHasGatherableBodyResource`；`EM_HumanMilkMash`（VBrewE MayRequire）`Graphic_Single` 改用 `HumanMilk_a`；恢复 `Cumpilation_CumBucket` Def 供 Fluids 补丁；`AssemblyResolve` 把程序集名 `Cumpilation` 转到 MilkCum。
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
