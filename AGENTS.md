# AGENTS.md — 体液（rjw-cummilk / TianTian.BodyFluids）常驻总纲

> 本文件是唯一常驻上下文（严格 ≤ 150 行）。**只按需加载当前任务对应的 Skill 与专题参考文档，禁止通读全库。**

## 1. 项目定位与全局硬红线

- **模组**：`TianTian.BodyFluids`（体液），仅支持 **RimWorld 1.7 / `net10.0`**（`LoadFolders.xml`、`About.xml`、`Versions/1.7`）。**禁止**添加 1.5 / 1.6 兼容分支或 `#if`。
- **未发布模组，禁止旧存档兼容**：改存档、Scribe、Hediff 或设置时只读写当前键，缺键用默认值；**不**双写旧键、**不**读档回填、**不**替换旧 Hediff（跨 Mod 软桥与原版/RJW API 差异保留）。
- **不重复造轮子**：原版与 RJW 已接管的机制（耐受/成瘾/化学需求、分娩流程、普通动物 `CompMilkable` 分轨）只读或挂接，详见 `docs/reference/vanilla-rjw-owned.md`。
- **现行架构定锚**：
  - 部位：6 个男女通用真实 `BodyPartDef`（`BodyFluid_Left/RightBreast`、`Left/RightNipple`、`Bladder`、`Rectum`）+ 22 个 XML `AnatomyNodeDef`（`Comp_PawnAnatomy`）。
  - 权限：唯一三模块 `BodyPortResolver`（纯事实）→ `AccessPolicy`（纯裁决）→ `AccessExecutor`（唯一副作用）+ `DefModExtension_SurgeryAccess`。
  - Harmony：唯一主入口 `BodyFluid.Core.PatchBootstrap.ApplyAll`（禁全程序集盲扫、禁另起 Harmony ID；独立 `PipeSystem.dll` 除外）。
- **构建与交付**：
  - 直接修改本地源码，**不生成 `.patch` 文件**。
  - 编译：`dotnet build Source/BodyFluid.sln -c 1.7 -m:1`（`TreatWarningsAsErrors=true`，须零警告零错误）。
  - 日常编译沿用本机 RJW 1.6 程序集回退；**勿默认开启** `-p:RequireRjw17=true`（仅探路时显式传参）。
  - 修改 `Source/BodyFluid/Data/` 纯计算后，必跑 `dotnet test Source/BodyFluid.Tests/BodyFluid.Tests.csproj -c 1.7`。
- **共享禁区**：
  - 不做翻译审阅任务；不涉及未成年人相关议题；不编辑线上 `.gdoc`。
  - 不提出或实现 `docs/PROGRESS.md` 所列 Won't-Do 清单。

## 2. 目录与工程边界速查

| 路径 | 职责 / 产出 | 命名空间与约束 |
|---|---|---|
| `Source/BodyFluid/Core` | 启动引导、设置、DefOf、日志 → `Versions/1.7/Assemblies/BodyFluid.dll` | file-scoped namespace，`BodyFluid.Core` |
| `Source/BodyFluid/Data` | 30 个零运行时纯公式（`BodyFluid.Tests` 直链） | 保持历史命名空间 `BodyFluid.Milk.Data` |
| `Source/BodyFluid/Lactation` | **主核心**：主乳池、泌乳/哺乳、采乳泵/挤奶机、部位与权限底座 | 保持 `BodyFluid.Milk.*`（零 Def/存档风险） |
| `Source/BodyFluid/Gameplay/{Fluids,Latex,Bond,Gear}` | **4 大玩法纵向切片**：多体液三腔室 / 乳胶同化 / 同胞双修 / 锁具装备 | 保持 `BodyFluid.Milk.*`（零 Def/存档风险） |
| `Source/BodyFluid/UI` · `Compat` | 6 页签设置页、白名单窗、表格列、外部软桥（含 `AnatomyXRayCompat`） | `BodyFluid.UI` · `BodyFluid.Compat` |
| `Source/BodyFluid/Modules/Cumpilation` | 并入主 DLL 的 Cumpilation 模块（支撑 `Fluids`） | **例外**：历史命名空间 `Cumpilation.*`（Def 依赖） |
| `Source/BodyFluid/Modules/RJW` | 并入主 DLL 的 RJW 适配与 `RjwEx` / 性爱机 | `BodyFluid.RJW`；**例外**：`RjwEx` 保持 `rjwex` |
| `Source/BodyFluid/Modules/ACI` | 并入主 DLL 的 ACI（仅 Biotech 激活，支撑 `Bond`） | `BodyFluid.ACI.*`；Keyed 键保持 `ACI.` 前缀 |
| `Source/BodyFluid/Modules/KCD` | 并入主 DLL 的 KCD 穿孔（支撑 `Gear`） | **例外**：保持 `KCDsPiercings` |
| `Source/PipeSystem` | 独立 `BodyFluid_PipeSystem.dll`（VEF 隔离） | `BodyFluid.PipeSystem`，可自挂 Harmony |
| `Source/OnaholeIntegration` | 独立 `BodyFluid_Onahole.dll` | 输出至 `Versions/1.7/Integrations/Onahole` |
| `Source/BodyFluid.Tests` | 纯公式单元测试 | 仅链接 `Source/BodyFluid/Data/`，禁引 RimWorld 运行时 |
| `Defs/` · `Patches/` | 主干 Def 与原版/RJW 补丁 | 禁裸引用可选/外部 Mod 的 Def 或 Layer |
| `Mods/` | 外部 Mod / DLC 纯 XML 兼容层 | 由 `LoadFolders.xml` 按 `IfModActive` 加载 |
| `Integrations/` | 自带可插拔大模块（XML + 贴图） | 11 个模块（`RJW`/`S16`/`KCD`/`RjwExBondage` 等） |
| `Languages/` | `English` & `ChineseSimplified` 本地化 | 主包 5 Keyed EN/ZH 必须 1:1 对齐 |
| `CompatStubs/` | 旧 packageId 占位空壳（`vegapnk.cumpilation` / `akaster.equalmilking`） | `Stub.Cumpilation` 在主模前，`Stub.EqualMilking` 在后 |

## 3. 按需路由表（做哪块，只读哪一份）

| 当前任务 | 必读 Skill | 配套专题参考（按需） |
|---|---|---|
| 修改 `Source/**/*.cs`、Harmony、Comp、Compat | `.agents/skills/csharp-harmony-arch/SKILL.md` | `references/code-entry-map.md`、`docs/reference/mod-compat.md` |
| 修改 `Defs/`、`Patches/`、`Mods/`、`Integrations/` XML | `.agents/skills/rimworld-xml-defs/SKILL.md` | `references/def-cheatsheet.md`、`docs/reference/permissions-and-anatomy.md` |
| 修改泌乳/体液/耐受/同化/药品/权限数值或公式 | `.agents/skills/balance-and-mechanics/SKILL.md` | `docs/reference/{lactation-math,settings-params,drugs,vanilla-rjw-owned,mechanics-notes}.md` |
| 修改 `Languages/`、贴图、SAR、`tools/*.py` | `.agents/skills/localization-and-art/SKILL.md` | `docs/ART_BACKLOG.md` |
| 代码审阅、多 AI 交接、更新进度、推送预检 | `.agents/skills/multi-ai-handoff/SKILL.md` | `docs/PROGRESS.md`、`docs/HANDOFF.md`、`docs/QA_CHECKLIST.md` |

- **历史档案**：`docs/archive/` 仅作只读溯源，**严禁**当作活跃待办执行。
- **原始美术素材**：`协同工作/{RawXRay,xray,图库}/` 暂存未入包源图/视频，非文档目录。

## 4. 多 AI 协同与交接铁律

1. **代码优先于文档**：开工前先执行 `git status -sb` 与 `git log -n 5`；若 `docs/PROGRESS.md` 锚点落后于真实 `HEAD`，先核实代码再下结论。
2. **7 大 Domain 单写者原则**（并行派工时按域切分，跨区必经接口）：
   - **核心配置**：`Source/BodyFluid/Core/`、`Directory.Build.props`、`About/`、`LoadFolders.xml`
   - **纯计算**：`Source/BodyFluid/Data/`、`Source/BodyFluid.Tests/`
   - **部位与权限**：`Defs/BodyPartDefs/`、`Defs/AnatomyNodeDefs/`、`Lactation/Permissions/`、`Lactation/Helpers/Access/AccessGate.cs`
   - **业务玩法**：`Lactation/`、`Gameplay/{Fluids,Latex,Bond,Gear}/`、`Modules/{Cumpilation,ACI,KCD,RJW}/`
   - **UI 与软桥**：`Source/BodyFluid/UI/`、`Compat/NiceHealthTab*`、`Compat/AnatomyXRayCompat.cs`、`Textures/UI/`
   - **外部兼容与 XML**：`Source/BodyFluid/Compat/`、`Mods/`、`Integrations/`、`Patches/`、`PipeSystem/`、`OnaholeIntegration/`
   - **本地化与工具**：`Languages/`、`Integrations/*/Languages/`、`Scripts/`、`tools/`
3. **统一交接与收口**：
   - 每轮完成在 `docs/HANDOFF.md` 顶部追加标准交接块（仅保留最近 3 轮，更早滚入 Git 历史）。
   - 代码合并且编译/单测通过即在 `docs/PROGRESS.md` 标 `[x]`；仅缺进游戏目视的项直接转入 `docs/QA_CHECKLIST.md`，不堆积 `[~]`。
