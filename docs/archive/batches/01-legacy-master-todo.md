> **归档说明**：本文为历史只读快照，**严禁**当作活跃待办执行。现行真源见 `docs/PROGRESS.md`、`docs/reference/` 与根目录 `AGENTS.md`。

HEAD: c6ca38e1 | 更新时间: 2026-12-26 01:20

# 01 · rjw-cummilk 总待办与执行顺序（唯一总执行清单）

> **怎么用**：**从上到下直接照着做**；只保留真正未做的活跃项，已核验完成的条目已收口至文末「已核验完成归档」。  
> 核验基准：GitHub `main` @ **`2c8cf7e4`**。`[~]` = 代码已推送、待 Gemini 核验；`[x]` = 已核验通过；`[ ]` = 仍开口。  
> 交付要求：直接修改本地源码，**不要生成 `.patch` 文件**；每阶段改完跑 `dotnet build Source/MilkCum/MilkCum.csproj -c 1.7`（`TreatWarningsAsErrors=true`）。  
> 权威审阅底稿（**严禁删除**）：[rjw-cummilk 深度审阅总清单（b257d03d）](https://docs.google.com/document/d/1LCHlAFJ5qMYkX1en2ULQ20XJyz1x95D3heIGnHx49x8/edit)  
> 活跃条目总览：主清单仍保留原编号。现行部位与权限口径以 `03` / `04` / `06` 为准：6 个通用真实 `BodyPartDef` + XML `AnatomyNodeDef` + `BodyPortResolver` / `AccessPolicy` / `AccessExecutor`。`07` / `08` / `09` 是已完成施工记录。`02-设计提案与待办\` 是历史方案。**代码侧待办已全部收口**（`13.9` 按方案 B 收口，`05` 的 `3.2` / `6.2` / `7.1` 已补齐）；仅余 `03` 步骤 4、`04` 步骤 5、`05` `7.1` 覆盖层目视及文末 4 项实机验收。`14.3` 世代公式已统一；同胞判断两处重复暂不合并。`15.1`–`15.13` 已核验 `[x]`。

---

## 〇、执行总纲（已重排：先做真实身体部位，避免返工）

> **最新仓内进度同步（`origin/main@a6a2b1ae`）**：
> - **已核验 `[x]`**：`10.9`、`10.12`、`11.1`、`11.2`、`12.8`、`12.9`、`12.10`、`14.1`、`14.4`。`a6a2b1ae` 已修 `ResolveWearActor` 回退本人、`IsKeyholderForPart` 独立锁、列宽 `136`、便携泵 `byKeyholder`、`CompJewelryInstall` 开口/持钥、`JobGiver_PumpAutonomy` 避让已关胸部开口、`Building_FluidFeedMachine` 转调 `BodyPortResolver.IsMouthBlocked`、`PairKey` 统一。`要点.md` 已改为保留原 `Chest`、直挂 4 个胸部叶节点。
> - **已推送待核验 `[~]`**：`10.1–10.8`、`10.10`、`10.11`、`11.3`、`11.4`、`12.0–12.7`、`12.11–12.13`、`13.1–13.8`、`14.2`、`14.5`。Batch 1–5、旧权限 5 文件删除、指定窗 UI 重做与两档互绑均已入 `main`。
> - **仍开口**：仅余 `03` 步骤 4 实机、`04` 步骤 5 实机、`05` `7.1` 覆盖层目视，以及文末 4 项实机回归（代码侧待办已全部收口，`13.9` 按方案 B 收口，`05` 的 `3.2` / `6.2` / `7.1` 已补齐）。`14.3` 世代公式已统一。`15.1`–`15.13` 已全部核验 `[x]`。

> **推荐执行顺序（先建 6 通用真实部位 + XML `AnatomyNodeDef` 地基，再一次落地三模块统一权限/UI/同化）**：
> - **批次 1（真实部位地基 · 最优先）**：`12.0`（`03` 去中间壳，直挂 `Chest` 下 4 个通用真实胸部节点 + 隐藏防死锁 + 产奶细账 → 进游戏实测无红字）→ `04`（仅 2 个通用真实腔室 `Pelvis → MilkCum_Bladder` + `Anus → MilkCum_Rectum`，其余精细器官走 XML `AnatomyNodeDef` + `Comp_PawnAnatomy`；全仓精液统一 **`10 mL`**）+ `05` 模块〇（统一解析器，0 幽灵部位）
> - **批次 2（三模块解耦统一权限、XML 手术总闸与旧权限删除一次到位）**：按 `05` 模块三与 `06` 落地 **`BodyPortResolver`（纯事实）→ `AccessPolicy`（纯裁决）→ `AccessExecutor`（唯一副作用）** + **`DefModExtension_SurgeryAccess` XML 手术总闸**，**删除旧权限 5 文件**（含 `BondageMilkingToils.cs`）并迁移全仓调用方；同步收口 `10.10` + `11.1–11.4` + `14.4` + `13.8`、`12.1` + `12.7` + `12.8` + `12.11` + `12.12` + `12.13` + `12.9` + `12.10` + `14.2` + `12.6` → 收尾 `12.2 / 12.3 / 12.4`
> - **批次 3（UI 弹窗一次收口）**：`10.1–10.8` 与 `10.11`，顺手并入 `13.7` 第 2 条头套补传 `Head` + `05` 模块九（直接按激活部位、`AnatomyNodeDef` 与 `mL` 水位绘制）
> - **批次 4（腔室共享上限、通用同化与 SiblingBond）**：`05` 模块一/二/六/七/八 + `13.4` + `13.5` + `13.7`（含 `13.8` 第 4 条，通用同化覆盖 6 通用真实部位 + 全部激活 `AnatomyNodeDef`）+ `13.6` + `13.9` + `14.1`
> - **与部位解耦、随时可顺手做**：`12.5`、`13.1`、`13.2`、`13.3`、`14.3` + `14.5`；**低优/可选不卡主线**：`10.9`、`10.12`、`13.3` 第 3 条开关、`18.8`

### 〇·零、UI 深度复盘与泵锁漏洞明细（`main@735e454` · 12 项 · 按上方批次 2/3 执行）

- [~] **10.1 [P0] 多件活性衣焦点错位**  
  - 位置：`Window_ProducerRestrictions.Cards.cs:421, 510, 559, 731`  
  - 内容：胶囊、总锁预留高度和控制栏改为统一读取 `WearFocusNano(s)`，不再固定读 `s.Nano`。
- [~] **10.2 [P1] 挂袋穿戴条动态换行**  
  - 位置：`Window_ProducerRestrictions.Cards.cs:208, 218`  
  - 内容：去掉固定 `70px` 高度，改为按实际行数动态计算高度防底部灰标溢出裁切。
- [~] **10.3 [P1] 无菌袋状态行防重叠**  
  - 位置：`Window_ProducerRestrictions.Cards.cs:1230-1283`  
  - 内容：「当前无输入源」与高低挂按钮分层留出安全间距防英文长串挤压（保留全弹窗唯一高低挂切换）。
- [~] **10.4 [P1] 英文状态子串误染绿**  
  - 位置：`Window_ProducerRestrictions.Cards.cs:1901-1927`  
  - 内容：`DetailValueColor` 对 `"On"` 改为词边界匹配，避免 `Action` / `Condition` / `Session` 等词误染安全绿。
- [~] **10.5 [P1] 双性拆卡作用域标签**  
  - 位置：`Window_ProducerRestrictions.cs:240-248`  
  - 内容：`scopeName` switch 补齐 `GenitalsSemen` 与 `GenitalsVagina`（已重排至批次 3：直接读取 `05` 模块〇统一部位解析器，不在 UI 层重复拼装器官判定）。
- [~] **10.6 [P1] 强力/控制栏三态禁用 Tooltip 与 `HasPenis` 一致性**  
  - 位置：`Window_ProducerRestrictions.Cards.cs:844-845, 917-918, 1721, 1728`  
  - 内容：补齐禁用原因 Tooltip，统一 `PartControlBarNeedsSecondRow()` 与 `Visible` 的激活部位判定（已重排至批次 3：改读 `05` 模块〇统一部位解析器）。
- [~] **10.7 [P1] 总览页双性/兼产单锁胸锁一致性**  
  - 位置：`Window_ProducerRestrictions.cs:405-413`  
  - 内容：与实际奶消费拦截规则对齐（已重排至批次 3：按 `03`/`05` 统一部位解析器与锁门入口读取）。
- [~] **10.8 [P1] 建筑 Gizmo 占位/缺失图标**  
  - 位置：`Building_FuckMachine.cs:192-240` 等 5 个文件  
  - 内容：补齐真实图标替换 `BaseContent.BadTex` 与临时借用图标。
- [x] **10.9 [P3] 顺带记录（本地化 / 滚动条隔离 / 默认列宽 · 低优/不卡主线）**  
  - 位置：`FluidAccessSnapshot.cs:222`、`Window_ProducerRestrictions.Cards.cs:77-80`、`Milk_ProducerRestrictions`  
  - 内容：`"再生：..."` 硬编码中文收口；展开三栏滚动条改按小人/状态隔离；`Milk_ProducerRestrictions` 默认列宽 `110` 适度加宽。
- [~] **10.10 [P0] 后端跨部位钥匙越权绕过（上锁开关泵）**  
  - 位置：`Source/MilkCum/Milk/Fluids/CatheterControlDispatch.cs:16-21, 50-65`  
  - 内容：`IsAuthorizedKeyholder(actor, target, part)` 调用 `HasAnyMatchingHolokey(actor, target)` 时未传或过滤 `part` 参数，导致持有任意另一把锁钥匙（如导尿管锁）即可开关内置胸泵/生殖器泵。改法：补上 `part` 过滤，对非纳米衣锁具用 `AccessGate.GearBelongsToPart(ap, part)` 校验，仅对 `NanoBodysuitUtility.IsNanoSuit(ap)` 总锁钥匙放行。
- [~] **10.11 [P1] 内置纳米泵前端锁住未置灰**  
  - 位置：`Window_ProducerRestrictions.Cards.cs:823-854, 896-927`（对比独立便携泵 `:1478, 1483-1487` 已有置灰）  
  - 内容：补上 `bool canControl = !partLocked || CatheterControlDispatch.IsAuthorizedKeyholder(actor, producer, part);`，无权时 `enabled: false` 置灰并挂 `MilkCum.FluidAccessLockedNeedKeyholder` Tooltip。
- [x] **10.12 [P3] 便携泵底层防御性兜底（低优/可选，不卡主线）**  
  - 位置：`Comp_PortableBreastPump.cs:60-88`、`Comp_PortableGenitalPumpBase.cs:60-73`  
  - 内容：`SetAutoPump` / `SetForcedMode` 补上 `bool byKeyholder = false` 校验（`!byKeyholder && IsLockedPump` 时直接 return）。

---

## 〇·一、专项漏洞排查新增 P1（`main@735e454` · 共 9 项：0 P0 / 4 P1 / 4 P2 / 1 P3）

- [x] **11.1 [P1] `AccessGate.IsKeyholderForPart` 忽略独立锁具与跨件钥匙误放行**  
  - 位置：`AccessGate.cs:192-194, 209-214`  
  - 内容：穿戴已上锁活体衣时忽略同时穿戴的独立锁具，非活体衣指定部位时只要命中任意一件钥匙就放行。
- [x] **11.2 [P1] `Patch_NanoSuitExclusiveGear.ResolveWearActor` 未知来源回退本人**  
  - 位置：`Patch_NanoSuitExclusiveGear.cs:69-82, 133-157`  
  - 内容：非原版穿戴 Job 的未知来源默认回退为 `wearer`，可能借本人身份剥离冲突锁具。
- [~] **11.3 [P1] `Patch_NanoSuitExclusiveGear` 剥离冲突锁具接受脑波钥匙（静态推断）**  
  - 位置：`Patch_NanoSuitExclusiveGear.cs:74`  
  - 内容：剥离冲突锁具调用 `HoldsLockedGearKey`，底层接受脑波钥匙而非仅限物理钥匙。
- [~] **11.4 [P1] `Patch_SiblingBondHooks.MutualLockUnlockGate` 跳过本人互锁门与空引用风险**  
  - 位置：`Patch_SiblingBondHooks.cs:34, 59`  
  - 内容：`actor == target` 直接跳过互锁门，且 `initiator.IsColonistPlayerControlled` 缺空引用守卫。
- **其余 4 项 P2 + 1 项 P3**（含跨存档静态缓存未清理等）：完整明细与精确行号见 Canvas 报告 `rjw-cummilk 专项代码漏洞排查（main@735e454）`。

---

## 〇·二、架构收口待办（`12.0` 真实部位已升至批次 1 最优先，其余按批次 2 一次落地）

> **硬性验收约束 · 服装与建筑身体部位对齐（贯穿 `03` / `04` / `12.x`）**：必须严格按下方「三层解耦」分层对齐——**服装 / 穿戴物**仅绑定需穿戴互斥的 `BodyPartGroupDef`（覆盖/槽位/互斥组，内部零件前列腺/精囊/处女膜/子宫颈/输卵管/卵巢/膀胱**不**单建覆盖组）；**交互 / 接触建筑与底层交互**（吸奶、导尿、灌注、喂食、排泄、拘束等）必须指向 `03` 与 `04` 定稿的 **6 个通用真实 `BodyPartDef`**（左右乳/左右乳头、`Pelvis → MilkCum_Bladder`、`Anus → MilkCum_Rectum`）或对应 XML **`AnatomyNodeDef`**（如男/女尿道通量节点、`阴茎`、`阴道`、`子宫`、`括约肌` 等）；**开口/锁与权限判定**统一经唯一映射入口翻译为 7 统一端口（男/女尿道通量节点在权限层统一收敛为单个「统一尿道」端口，直连唯一 `MilkCum_Bladder`），**严禁**继续硬编码混用旧的笼统父部位或把不同部位的建筑/服装绑错。
>
> **三层解耦与统一权限映射规则（已拍板终版）**：
> 1. **部位架构（6 通用真实 `BodyPartDef` ＋ XML `AnatomyNodeDef`）**：**底层真实 `BodyPartDef`** 仅加 6 个 100% 男女通用节点（`Chest → 左乳/右乳 → 左乳头/右乳头`、`Pelvis → 唯一膀胱`、`Anus → 唯一直肠`，**0 异性幽灵部位、无双膀胱、无连坐删膀胱**）；其余精细生殖/肛周器官全走 XML **`AnatomyNodeDef`**（`Comp_PawnAnatomy` 按 `parentLoadID` 动态挂载）；**中间层**（`BodyPartGroupDef` 仅拆需穿戴互斥的细分组）；**顶层权限**（7 统一端口：`左乳`、`右乳`、`阴茎`、`阴道`、`统一尿道`、`肛门`、`头部/口`）。
> 2. **唯一映射与防隐藏死锁**：进入统一权限前经唯一映射翻译为 7 端口；隐藏 RJW 原生贴纸时 `BreastSideSync.IsSideVisible` 与 `GenitalStateSync.IsGenitalStateVisible` 须加线程重入守卫跳过自身 Postfix。
> 3. **唯一膀胱与双性单尿道路由**：权限层只保留单个「尿道」端口；`AnatomyNodeDef` 中双性有阴茎走男性尿道通量，仅阴道走女性尿道通量，均连向唯一 `Pelvis → MilkCum_Bladder`。
> 4. **三模块解耦统一权限 ＋ XML 手术总闸（完整树见 `06-统一权限与全流程思维导图树.md`）**：拆分为 **`BodyPortResolver`（纯只读物理事实）→ `AccessPolicy`（纯函数裁决，含第 0 层轻路径）→ `AccessExecutor`（唯一副作用）**；新增 **`DefModExtension_SurgeryAccess`** 一次性锁死手术与注射；**束臂衣拦截自操作/押送他人上挤奶机**；**偷奶归第 0 层轻路径**；**精液统一 `1 单位 = 10 mL`**。
> 5. **左右独立拉链衣物**：权限层即日起内置 `左乳`/`右乳` 独立开口（普通衣自动合并整胸）；独立拉链衣物的 **UI 分侧开关与视觉贴图**列为未来待办。
> 6. **旧权限层删除与重构清单**：统一三模块落地后**直接删除 5 个旧文件**（`BreastAccess.cs`、`GenitalAccess.cs`、`PartAccessUtility.cs`、`CatheterControlDispatch.cs`、`BondageMilkingToils.cs`），并迁移全仓调用方（详见 `05` 模块三）。

- [~] **12.0 [P1/前置架构 · 独立专项指针]** 真实左右乳 4 叶节点挂载迁移  
  - **详见独立施工清单**：`03-真实左右乳叶节点待办.md`（去冗余中间壳，直挂 `Chest → MilkCum_LeftBreast/RightBreast → MilkCum_LeftNipple/RightNipple`；含 `BreastSideSync.IsSideVisible` 防死锁与 `Recipe_TreatMastitis` 单侧精准治疗）。
  - **后续独立专项指针**：`04-真实生殖系统叶节点待办.md`（仅人形挂载 2 个通用真实腔室 `Pelvis → MilkCum_Bladder` + `Anus → MilkCum_Rectum`，其余精细器官走 XML `AnatomyNodeDef` + `Comp_PawnAnatomy`；含精液 `10 mL` 对齐、`IsGenitalStateVisible` 防死锁、与 *RJW Balls and Ovaries* / *Gonadz Reloaded* 互斥声明）。
  - 现状（`a6a2b1ae`）：6 个真实部位、`AnatomyNodeDef`、`Comp_PawnAnatomy`、互斥 `packageId` 已在仓内。`要点.md` 已同步。`03` 步骤 4 实机未做。
- [~] **12.1 [P2/架构] 内置模块 XML 勾选清单收口（零存档破坏，严格区分层与覆盖部位）**  
  - **核心思路**：不拆分 16 个独立 `ThingComp`；在只读 `CompProperties_NanoBodysuit` 上提供 4 组 `[Flags]` 枚举做「菜单勾选」，由统一规则（`NanoBodysuitUtility` / `AccessGate` / `PartAccessUtility` / UI）按清单干活，以后加新服装只改 XML。
  - **4 组勾选清单**：
    - `pumps`：`None / Breast / Cum / Vagina`（吸乳 / 吸精 / 吸阴液；工作档位继续复用 `NanoPumpMode`）
    - `plugs`：`None / Mouth / Anus / Vagina`（口 / 肛门 / 阴道）
    - `infusions`：`None / Mouth / Vagina / Anus / Bladder / Breasts`（口 / 阴道 / 肛门 / 膀胱 / 乳房）
    - `openings`：`None / Head / Breasts / Genitals / Urethra / Anus`（**`Genitals` 与 `Urethra` 为独立开关**，便于双性/兼产角色独立控制）
    - **分层统一 UI 文案原则**（底层代码标识符 `Urethra`、`Genitals` 等保持不变，仅改 UI 文案与轻量显示判断）：
      1. **开口列表与开口状态文案**（`NanoSlit*`、`当前开口：{0}`、如 `MilkCum.FluidAccessCathHiddenUrethraOpen`）：统一使用外口词——**口 / 乳孔 / 下体开口（动态）/ 尿道口 / 肛门**（替换旧的「胸口」「后庭/塞」「尿道」）。
      2. **下体开口按实际器官动态显示**（避免男性穿活体衣显示「阴道口」穿帮）：根据 `HasVagina` / `HasPenis` 动态渲染（有阴道显示 **阴道口**，仅阴茎显示 **阴茎开口** 或 **私处口**，双性兼有显示 **阴道口/阴茎开口**；无对应器官时回退 **私处**）。
      3. **卡片标题、锁名与右键菜单**：保留系统词 **乳房（乳汁）/ 私处 / 下泌尿道 / 后庭**；锁名统一为 **胸锁 / 私处锁 / 尿道锁 / 后庭锁**（顺手把 `lang.xml:581` 的「胸部锁」统一改为「胸锁」）。
      4. **四个开口切换按钮**（`MilkCum.FluidAccessOpenShortOn/Off`）：维持简短的 **已开口 / 未开口**，不塞部位名以免英文挤压。
    - **外口与内腔灌入对照备注**：外口对应内腔灌入（`口 / 乳房 / 子宫·阴道 / 膀胱 / 后庭·肛门`），导尿管经**尿道口**进入**膀胱（泌尿系统）**；底层代码字段名不变。
  - **生效与互斥规则（严格分开 `<layers>` 与 `<bodyPartGroups>`）**：
    - **`<layers>`（管深浅位置）**：仅认 RJW / rjw-ex / MilkCum 的**贴身层**（`BeltsOnSkinBondage`、`Bondage`、S16 对应层）和**插入层**（`AnalInsertableBondage`、`VaginalInsertableBondage`、`MilkCum_UrethralInsertable`）。外层（`Middle` / `Shell`）不生效，不留外层强制生效后门，重型外骨骼同理。
    - **`<bodyPartGroups>`（管覆盖部位）**：按「三层解耦」规则，优先读取新拆出的穿戴互斥细分组（左/右乳、阴茎、阴道、尿道、括约肌等，兼顾旧 `ChestBPG` / `GenitalsBPG` / `AnusBPG` 回退）推断对应管辖部位，替代 `defName` 白名单；显式 XML `pieceScope` 与 4 组 `[Flags]` 枚举清单（`pumps / plugs / infusions / openings`）优先于自动推断。
    - **生效与互斥**：只有「处于上述贴身/插入层 ＋ 覆盖了对应部位组」功能才生效；只有「同一 `<layers>` ＋ `<bodyPartGroups>` 重叠」才互相互斥，不同层可正常叠穿。**例外/优先级**：声明了 `openings` 的部位以 **`12.7` 开口门禁**为准（避免按旧话术保留补丁死互斥）。
  - **迁移前必做核对（已实查更正）**：此前写“尚未挂齐部位层”不够准确，实查运行时**已被两份 XML 补丁静态加满**：
    - `Patches/MilkCum_RjwApparelLayers.xml:7-20` 已给 8 件全身衣补加 `ChestBPG`、`GenitalsBPG`、`AnusBPG` 与 `BeltsOnSkinBondage`、`AnalInsertableBondage`、`VaginalInsertableBondage`。
    - `Patches/MilkCum_ApparelLayersFull.xml:50-53` 已给 8 件全身衣补加 `MilkCum_UrethralInsertable`。
    - **补丁过渡提示**：上述静态加层补丁仅作当前运行时现状核对；**迁至 `12.7` 后，声明了 `openings` 的部位须以 `12.7` 开口门禁为准，对应旧死互斥补丁应同步撤除或退居兜底**，切勿继续按旧静态互斥写死。
  - **分步落地（旧档零风险）**：① 加只读枚举字段（不进 `PostExposeData`）；② 统一让泵、鉴权与 UI 读清单；③ **确定必做**：补齐 `openMouth` 与内置 `vaginalPlugWorn` 运行时字段（旧档默认 `false`，对齐 `04` 真实 `阴道` 部位与「使用看开口、改设置看锁」统一状态）。
- [~] **12.2 [P2/必做] 核心鉴权矩阵纯逻辑自检**  
  - 内容：在修完 `10.10` 和 `11.1–11.4` 后，将「总锁 / 部位锁 / 独立锁 / 物理钥匙 / 脑波钥匙」核心放行判断抽成纯函数并配场景自检清单（如：持导尿管钥→开胸泵必拒；未知穿戴来源→剥离锁具必拒），护航「三层解耦 + 唯一映射入口 + 统一尿道入口」，防止后续加部位或装备时映射写错回归。
- [~] **12.3 [P2/必做] `CompProperties_NanoBodysuit.ConfigErrors` XML 防呆校验**  
  - 内容：启动加载时检测矛盾配置（如 `pieceScope` 显式为 `Upper` 却在 `pumps / plugs / infusions / openings` 清单中勾选了下身/生殖器项，或声明内置功能却漏挂对应 `<comps>`），并校验新 `BodyPartGroupDef` / `BodyPartDef` 引用无误，启动时及时报错提醒。
- [~] **12.4 [P2/必做] 统一切档清缓存入口**  
  - 内容：在 `GameComponent` 的 `StartedNewGame` / `LoadedGame` 中集中复位 `wearFocusThingId`、弹窗滚动位置及各处临时静态字典（含 `03`/`04` 新 `(loadID, L/R)` 与 `parentLoadID` 缓存），防止切换存档串状态/串数据。
- [~] **12.5 [P2/必做] 移除自定义颈饰层 `MilkCum_NeckAccessory`，保留 `MilkCum_UrethralInsertable`**  
  - 将 `RDF_DollCollar`（`Defs/ThingDefs/Apparel_RDF.xml:1857`）与 `Integrations/RJW/Patches/Patch_HolokeyNecklace.xml:3,33` 从 `MilkCum_NeckAccessory` 迁至 `BeltsOnSkinBondage`（保持 `Neck` 部位组，避免与连体衣/乳罩/贞操具冲突）。
  - 删除 `Defs/ApparelLayerDefs/MilkCum_ApparelLayers.xml:4-8` 及 `Languages/ChineseSimplified/DefInjected/ApparelLayerDef/MilkCum_ApparelLayers.xml:3` 中 `MilkCum_NeckAccessory` 定义与翻译。
  - 保留 `MilkCum_UrethralInsertable`（导尿管专用，防止与贞操笼/底裤/生殖器泵互斥）。
- [~] **12.6 [P2/清理] 移除活体衣各处重复特判（依赖 `12.1` 落地后执行）**  
  - 清理 `NanoBodysuitUtility`、`AccessGate`、`CatheterControlDispatch`、`PartAccessUtility` 及 UI 中分散的「是不是活体衣 / 写死衣服名 / 上下装判定」等重复分支（包括退役 `IsFullBodyNanoApparel` / `IsUpperPieceNano` / `IsLowerPieceNano` 的硬编码分支，统一改为读取 `12.1` 的 XML 勾选清单 + 层与覆盖部位）；活体衣自身仅保留独有特色逻辑（同化度、头套形态、活体修补）。
- [~] **12.7 [P1/玩法与规则] 只要有开口功能的部位统一由开口门禁放行**  
  - **统一适用范围**：不再只针对 3 个插入层做局部特例，而是**只要衣服在 `openings` 清单里声明了某个部位有开口功能**（口 / 乳孔 / 阴道口 / 尿道口 / 肛门），该部位对应的贴身/插入层互斥（含 `BeltsOnSkinBondage`、`AnalInsertableBondage`、`VaginalInsertableBondage`、`MilkCum_UrethralInsertable`）均交由**开口门禁**统一判定，避免乳贴、乳环、便携泵、导尿管、塞子各走各的规则。
  - **开/关统一行为**：
    - 开口**打开** → 该部位内置设备（塞、管、泵）统一收起停工让位，允许直接穿/插/贴对应部位的外部独立设备。
    - 开口**关闭** → 若仍有外部独立设备占用则**禁关口/禁上锁**（提示先取下）；确认外部独立设备已清空后关口，内置塞/管恢复，**内置泵统一回到待机（关）**（不自动恢复强榨档）。
  - **核心原则（使用看开口、改设置看锁）**：
    - **日常使用（走开口放行，不需再要钥匙）**：当对应部位开口已打开时，允许直接执行插/拔独立导尿管或塞子、穿/贴外部设备、挤奶、灌液、排空等进出操作。
    - **修改设置与锁态（必须过第 3 层钥匙校验）**：关闭开口、更改锁状态、切换内置泵档位/强榨、解锁或脱掉全身衣与锁具等动作，即使开口处于打开状态，依然必须校验对应部位锁钥匙或全身总锁钥匙。
    - **外部独立设备锁与全身衣部位锁各管各的**：开口打开后穿戴/插入的**带锁外部独立设备**（如带锁便携泵、贞操笼等），摘除/解锁必须校验该外部设备**自身的钥匙**，不能借“全身衣开口已打开”强摘；全身衣部位锁仅管全身衣自身的开/关口、内置设备和脱全身衣。
  - **脱掉全身衣善后**：持总锁钥匙脱掉全身衣时，正在佩戴/插入的**独立外部设备**（如独立导尿管、塞子、乳贴、便携泵等）与 **KCD 穿孔**继续留在小人身上，仅全身衣自己的内置设备跟着移除（无菌袋按原规则安全卸下、不吞液体）。
  - 顺手将漏列的 `MilkCum_PortableBreastPump` 补入 `Patch_NanoSuitExclusiveGear.cs:109-116`（避免跳过紧身衣锁检查）。
- [x] **12.8 [P2/穿孔与开口协同] 统一穿孔（KCD Hediff 手术穿孔）与 Apparel 乳饰接入 `12.1 / 12.7`**  
  1. **KCD 穿孔（`Hediff`）日常共存**：已打好的 `KCD_Piercing_*` 穿孔留在皮肉上、不占穿戴槽、不参与互斥，开/关口均无需取下；继续只在 `KcdPiercingFluidAccessHelper.cs:11-23` 与 `FluidAccessSnapshot` 做乳腺炎修正与详情提示。
  2. **手术穿孔与饰品装卸校验开口**：穿着全身衣时，执行 KCD 穿孔手术或通过 `CompJewelryInstall` 装卸饰品的瞬间，对应部位必须**开口已打开**（或已脱衣），与「使用看开口」总原则对齐。关口状态下，不仅禁止新打/安装穿孔，同样**禁止更换、取下或手术操作已有的穿孔饰品**（必须先开口；若上锁则持钥医生自动先开口再操作，无钥直接拦截）。
  3. **S16 乳饰一步到位对齐真实乳头**：将 `S16_HeavyNippleRings` 与 `S16_WiredNippleVibrators` 的补丁（`Patches/MilkCum_S16ApparelLayers.xml:51-55`）从 `Torso` 一步到位对齐至 `03` 真实左右乳头 / 胸部穿戴细分组（与 `MilkCum_Nipple*` 保持一致，不再先迁旧 `ChestBPG` 再返工）。
  4. **Apparel 乳饰接入 `12.7` 开口门禁**：`MilkCum_Nipple*` 与 `S16` 乳饰属于外部胸部穿戴物，胸部开口打开时可穿/戴/贴，关口时提示先取下。
  - **持钥手术自动开开口 & 术后保持打开**：若目标被锁且执行手术的医生（小人 B）持有对应部位钥匙或全身总锁钥匙，允许自动先执行开开口再做穿孔手术；若医生无钥匙则拦截并提示需持钥人开启开口或脱衣。**手术完成后开口保持打开**（不自动关回）。
  - **新鲜穿孔愈合联动与轻提示**：若穿孔伤口尚未愈合时强行关闭开口并开启该部位泵，穿孔伤口**暂停/不会愈合**，并在卡片或消息里给一句**轻提示**（“检测到未愈合穿孔，关口开泵将暂停愈合”），避免玩家误以为卡 bug。
- [x] **12.9 [P2/AI 配合] 自主 AI 与干活队列衔接 `12.7 / 12.8`**  
  1. **干活前开口分流（防卡队列）**：挤奶、灌液、插/拔导尿管或塞子、穿孔手术等任务统一走三分支——**已开口** → 直接干活（无需查钥匙）；**关着＋没锁** → 顺手先开开口再干；**关着＋锁着** → 手里有钥匙就自动先开再干，没钥匙直接跳过任务（不反复接单空跑）。
  2. **关口前先验权再连贯取下未锁外部设备**：收到关开口指令时，**必须先校验操作者是否有权关口（持钥匙或未上锁）**；无权直接拒绝，避免没钥匙的小人误扒别人乳贴/导尿管后却关不上口。确认有权后，若对应部位占着**未上锁**的外部独立设备，再自动连贯执行「先取下 → 再关口」；若外部设备带锁且操作者无钥匙，直接提示放弃。
  3. **新鲜穿孔避开自主开泵**：当穿孔伤口尚未愈合且**未上锁**时，自主 AI 不主动关口开泵（防止自己卡死不愈合）；已上锁则听持钥人安排，AI 不乱动。
  4. **自主 AI 统一读开口状态**：`JobGiver_PumpAutonomy` 等自主开泵/穿戴 AI 接入 `12.1 / 12.7` 统一状态，防止与玩家刚打开口准备外部设备的操作打架。
- [x] **12.10 [P2/建筑与开口锁门协同] 接触部位的建筑统一接入 `12.1 / 12.7`**  
  1. **统一入口**：直接接触人体部位的建筑（`Building_FluidFeedMachine`、`Building_FuckMachine`、挤奶站等）在使用前统一调 `PartAccessUtility.Get(pawn, part)` 判断开口（遵循「使用看开口」），删除各自重复的 `IsMouthBlockedByApparel` / `VaginaBlocked` / `AnusBlocked` 判断与写死头套 `defName`；改建筑运行模式/绑定/强制解锁等设置统一走 `AccessGate`。
  2. **修复炮机放行冲突**：删掉 `FuckMachineOrifice.cs:155` 把“运行中的带锁吸精/吸阴泵”当成不封孔放行的豁免；只有开口已打开且无占用设备时炮机才能接入。
  3. **移除喂食机软管穿透豁免**：移除 `Building_FluidFeedMachine.cs:35` 的软管穿透豁免，喂食机与其他接触部位的建筑完全一致——必须经 `PartAccessUtility.Get(pawn, Head)` 确认嘴部已开口才能接入（封口/关口一律拦截；若上锁则须持钥人先开口）。
  4. **乳胶床切回统一鉴权**：`Building_LatexBed.cs:105-144,254,264` 停止自己遍历 `SelectedPawns` 调 `IsKeyholderFor`，改为调用统一的 `AccessGate` / `CatheterControlDispatch` 鉴权入口。
- [~] **12.11 [P2/设备与部位语义纠偏] 对齐现实与玩法语义（按 `03`/`04` 真实部位一步到位）**  
  1. **闭口贞操带（`ChastityBelt`）**：覆盖并封堵 **阴道 ＋ 肛门 ＋ 尿道（泌尿）**（男性另配阴茎），补齐尿道封堵语义（`Items_Bondage_ChastityBelt.xml:41-58`）。
  2. **开口贞操带（`ChastityBeltO`）**：定位为**下体全留空**，不应封堵阴道/肛门/尿道，并移除误挂的 `Anus` 部件标签（`Items_Bondage_ChastityBeltOpen.xml:41-56`），仅保留腰胯框架与自身锁。
  3. **贞操笼（`ChastityCage`）**：补充 **尿道（泌尿）** 关联（`Items_Bondage_ChastityCage.xml:44-57`），语义为 **阴茎 ＋ 尿道**。
  4. **便携吸精泵（`MilkCum_PortableCumPump`）**：移除多余的 `Legs`（`Apparel_PortableCumPump.xml:46`），并明确**算作挡住尿道口**。
  5. **便携吸阴泵（`MilkCum_PortableVaginaPump`）**：移除多余的 `Legs`（`Apparel_PortableVaginaPump.xml:46`），覆盖 **阴道 ＋ 挡住尿道口**（与便携吸精泵对称）。
  6. **吸收/乳胶内裤（`*Underwear`）**：补齐尿道/泌尿语义关联（清理 `RDF_Underwear` 源定义的 `Legs`）。
  7. **拆开全身衣导管锁连坐**：`Comp_NanoBodysuit.cs:74` 将 `UrethraLocked || GenitalsLocked` 拆开为独立判定，与 `12.1` 中 `Genitals` / `Urethra` 独立开关保持一致。
- [~] **12.12 [P2/权限门漏识别补齐] 打通 `AccessGate` 与 RJW 原生封堵开关及锁组件字段**  
  1. **`Anus` 补认 RJW `blocks_anus`**（`Source/MilkCum/Milk/Helpers/AccessGate.cs:228-230`）：按肛门查钥匙时，除了肛塞与 `blocksAnusWhenLocked`，补认 RJW `bondage_gear_def.blocks_anus`（解决闭口贞操带 `ChastityBelt` 未挂 `Comp_LockableApparel` 导致肛门查钥匙漏认）。
  2. **`Head` 补认 RJW `blocks_oral`**（`AccessGate.cs:233-234`）：按嘴部查钥匙时补认 `bondage_gear_def.blocks_oral`（解决 RJW / 第三方口塞漏认）。
  3. **`Urethra` 统一入口认法**（`AccessGate.cs:231-232`，基于 `04` 真实双分支尿道与「三层解耦唯一映射入口」一步到位，不分死男女）：
     - **插在尿道里的（男女通用）**：独立尿道层（`MilkCum_UrethralInsertable` / `Comp_Catheter`）及未来第三方尿道塞/管；
     - **标了封尿道开关的（男女通用）**：全身衣尿道锁及带 `blocksUrethraWhenLocked`（或 `12.1` 尿道能力标记）的锁具；
     - **按身体实际挡住尿道口的**：通用（闭口贞操带、吸收/乳胶内裤）、有阴茎（贞操笼、便携吸精泵）、有阴道（便携吸阴泵）；双性命中任一即认。明确排除：开口贞操带（下体全留空）与 KCD 穿孔（PA/VCH/Albertina 纯 `Hediff` 皮表共存，不占槽）。
  4. **补齐 `CompProperties_LockableApparel` 封堵字段与漏标衣服**（`Source/MilkCum/Milk/Comps/Comp_LockableApparel.cs:15-19`）：已存在独立的 `blocksPenisWhenLocked` 与 `blocksVaginaWhenLocked`（见 `RjwBondageHelper.cs:219,226`），实际只缺 **`blocksUrethraWhenLocked`**（或直接与 `12.1` 四组能力枚举打通）；并给已挂锁但未标对应开关的衣服（如 `LL_LivingLatexBra`、`LL_LivingLatexUnderwear`、`RDF_DollCollar`、`RDF_DollMaskGag`、`MilkCum_NanoHarness`、`LL_LivingLatexHarness`）补齐对应开关。
- [~] **12.13 [P2/归属对称性与硬编码清理] 第二轮补漏 6 处新漏点**  
  1. **统一 `RjwBondageHelper` 与 `AccessGate` 归属锁态判定**：`RjwBondageHelper.cs:208-227` 要求 `IsLocked: true` 才认胸/阴归属，而 `AccessGate.cs:228-234` 查肛/口不看锁态，需统一规则避免未上锁时胸/阴与肛/口不一致。
  2. **修复双性角色内置生殖器泵偏侧漏认**：`Comp_PortableGenitalPumpBase.cs:113-118` 的 `GetCompOn` 顺序写死 `if (HasVagina) return vag; if (HasPenis) return cum;`，双性角色会永远漏认吸精泵，需改为支持双泵同时识别/按部位返回。
  3. **UI 查阴道塞改为兼容第三方 `SealCum` 塞具**：`Window_ProducerRestrictions.Cards.cs:1776,1787` 不要只写死 `Cumpilation_Apparel_Plug`，改为复用 `FluidInfusionUtility.HasVaginalPlug`（或同等组件检查）。
  4. **清理全息钥/全息锁右键菜单字符串硬编码**：`FloatMenuOptionProvider_Holokey.cs:26,30,41,61` 与 `FloatMenuOptionProvider_LockableApparel.cs:34,45` 改为走 `DefOf` 或组件接口，避免变体钥匙/新锁漏识别。
  5. **清理 S16 乳头跳蛋 `defName` 兜底**：`MilkCumNippleJewelryHelper.cs:29-31` 移除 `S16_WiredNippleVibrators` 硬编码兜底，统一走标签/组件声明。
  6. **清理死 XPath 补丁**：`Patches/NanoBodysuit_DLCStats.xml:8,19,31,43` 目标 `MilkCum_LockedNanoBodysuit` 在全仓已不存在，4 条补丁静默空跑，清理或改指现存 Def。

---

## 〇·三、SiblingBond 与互锁复盘修复（9 项）

- [~] **13.1 [P1/SiblingBond 数值] 修复 `HediffDefs_SiblingBond.xml` 属性正负号写反**  
  - 位置：`Defs/HediffDefs_SiblingBond.xml:11,76,113,117`  
  - 内容：`MilkCum_TwinContractMark`（`+0.04`）和 `MilkCum_SiblingTraitEcho`（`+0.03/+0.05`）把 `MentalBreakThreshold` 写成正值，实际会更容易精神崩溃；`MilkCum_SiblingCoSleepEase` 的 `restFallFactorOffset` 写成 `+0.05`，会让休息值掉得更快。均应改为负值。
- [~] **13.2 [P2/SiblingBond 事件] 修复 `ExitMap` Postfix 里离图提示失效**  
  - 位置：`Patch_SiblingBondExpansion.cs:85-86`  
  - 内容：`Pawn.ExitMap` 完成后 `__instance.Map` 通常已为空，导致 `partner.Map != __instance.Map` 提前返回，留在地图上的伴侣收不到心情与提示；改为在 Prefix 捕获原地图或仅判断 `partner.Spawned`。
- [~] **13.3 [P2/互锁与共感口径] 对齐 `DeepEmpathyEnabled` 开关与 `MutualLockUnlockGate` 豁免**  
  - 位置：`SiblingBondState.cs:70`、`Patch_SiblingBondHooks.cs:57-70`、`SiblingExclusivityHelper.cs:31`  
  - 内容：`DeepEmpathyEnabled` 恒返回 `rec.deepEmpathy || rec.twinContract`，契约后关开关仍判开启，需尊重用户开关；另外对齐 `MutualLockUnlockGate` 与 `SiblingExclusivityHelper` 对「互持全息钥放行医疗/脱衣」的豁免口径。
- [~] **13.4 [P2/腔室物理吸收与局部同化] 废除直接转饱食度的「互哺导流」，统一走物理路线（合并入 `05` 模块一/二同批实现）**  
  1. **废除直接转饱食度的「互哺导流」**：停用 `TryDivertMutualFeeding` 直接跳瓶补 `needs.food` 的逻辑；所有液体营养一律走物理路线——**经管子灌入对方腔室（膀胱 / 子宫 / 后庭）→ 通过腔室吸收营养加饱食度**。
  2. **谁吸收得多，谁同化得快**：同化推进不再走绕过部位的硬改，改为按腔室实际吸收量分配给**对应部位的同化进度**（非亲属/常规互绑下为**局部同化**）。
  3. **保留共建与入池顺序修复**：吸奶泵 ＋ 吸精泵（实际送出后，修复 `Comp_PortableBreastPump.cs:448-449` 先存后路由问题）仍可共同供给共振/同化加速池，但**不再从共鸣池重复支取饱食度**；同化推进统一收口（避免与 `CatheterLinkUtility.cs:131,519-524` 等多头叠加）。
- [~] **13.5 [P2/关系分层：非亲属 vs 兄妹] 3 档 ＋ 1 旁路（含兄妹追赶式同步同化）**  
  - **第 0 档 · 普通关系（未互绑）**：仅常规物理吸收（血肉只吸乳胶；完全乳胶化吸奶/精/潮吹，尿不吸）；无对连、无共鸣池。
  - **第 1 档 · 非亲属互绑（互穿对方脑内持钥的上锁活性衣）**：基础物理互联（导尿管对连灌腔室、腔室吸收加饱食度、**哪个部位吸收多哪个部位同化快**、基础伴侣体液吸收，**不含伴侣尿液吸收**）；**共鸣/同化加速池与 `13.4` 第 3 条对齐**（可按实际送出量共同入池加速同化，但**不从共鸣池重复支取饱食度**；第 2 档兄妹互绑共享该池并叠加以下 4 项增强）。
  - **第 2 档 · 兄妹互绑（成年同胞，`SiblingBond`）**：在物理灌入与吸收基础上独享 4 项质变增强＋高阶契约：
    1. **双方流速加快**（导管输液/吸收流速加成）；
    2. **改为全身同化推进**（不再局限于单个吸收部位）；
    3. **去除未完全同化阶段的负面效果**；
    4. **追赶式同步同化**：若两人进度不等（例：A=30%、B=50%），把双方原本各自的推进增量合并集中加给落后方（A +2，B +0）；追平后再恢复同步各自 +1 推进。
    - 同时保留兄妹独占：**伴侣尿液吸收**（`CatheterLinkUtility.cs:429`）、双生契约、双生互锁、深度共感、同源基因泌乳共振、外部医疗/亲密排他及夜谈/共工/救援冲动。
  - **旁路 · 纯亲属日常（`FamilyDaily`）**：全年龄、不看互绑、不碰体液和同化，独立存档。
- [~] **13.6 [P2/SiblingBond 健康联动增强] 补全成年同胞（`SiblingBond`）3 项健康交互（仅成年同胞 ＋ 尊重 `allowSiblings` 门控）**  
  1. **真正的痛感分担（补全深度共感）**：基于现有 `TwinBondUtility.cs:54-70` / `HediffComp_TwinBond.cs:7-13` 与 `13.3` 开关修复，当「深度共感」开启、同房且一方痛感明显偏高时，提供**可开关的痛感匀平**（将一小截剧痛分担给健康方，避免伤员直接痛晕），同时保留原有的情绪微调（信任/依恋）。
  2. **专属照护加成**：在现有救援冲动（`SiblingBondAdultExtrasHelper.cs:45-56`，移动 `+0.15`）之外，当伴侣倒地、失血或感染时，另一方亲自包扎/照护/喂液给予**小幅治疗质量或伤口愈合速度加成**。
  3. **同床恢复拉齐**：配合 `13.1` 修复 `MilkCum_SiblingCoSleepEase`（`HediffDefs_SiblingBond.xml:3-19`）休息消耗正负号后，增加轻量「健康版追赶」——两人同床睡着时，疲劳或轻伤较重的一方恢复速度小幅加快。
- [~] **13.7 [P2/未同化禁远程开闭口与部位映射] 明确远程门槛、头套传参漏点与 RJW 部位映射**  
  1. **只拦远程开闭口（自动避开生存死锁）**：复用 `CatheterControlDispatch.TryApplyPartControl` → `IsRemote`（`:68-77, 112-117`），部位未完全同化时**禁止远程开口与远程闭口**；本人操作、实体持钥人走近 1.5 秒手动开闭及 AI 生存/急救需求不受阻挡。**已拍板定版**：`:112` 当前 `!locked || IsRemote` 在**未上锁但未同化满时同样拦截远程开关**（统一按「未同化仅拦远程开关」，物理走近 1.5 秒手动开闭与 AI 生存/急救放行不变）。
  2. **修复头套/嘴部漏传 `AccessGatePart.Head`**：UI 的 `SetHoodForm` / `SetHoodStyle` 经 `ApplyWearChange`（`Window_ProducerRestrictions.Cards.cs:600-614, 1612-1620`）调用 `TryApplyPartControl` 时未传 `Head`（默认 `None` 导致 `IsRemote` 恒 `false`），补上可选 `AccessGatePart` 参数并传入 `AccessGatePart.Head`。
  3. **全真实部位独立同化与映射（`FluidInfusionUtility.cs:489-503` · 已拍板定版，联动 `13.8` 第 4 条）**：
     - **覆盖范围**：推翻先前「仅粗粒度拆分 头部/胸部/阴茎/阴道/肛门 同化条」的限制，**6 个通用真实部位与全部激活 `AnatomyNodeDef` 均支持各自独立同化**（左右乳/左右乳头、唯一膀胱、唯一直肠，以及阴茎/阴道/尿道通量/子宫/括约肌等动态器官节点，`Head` 作全身兜底）。
     - **实现约束（防维护爆炸）**：**不要手写二三十份重复 `HediffDef`**；改为使用**通用同化模板 / 按真实 `BodyPartRecord`（或部位键）记录独立进度**（替代当前 `Hediffs_LatexAssimilation.xml` 仅含 `Breasts` 与 `Genitals` 的静态写法）。
     - **权限判定不变**：保留统一权限层「未同化仅拦远程开关」规则；判定远程控制时**直接查目标部位自身的同化进度**。
     - **UI 防刷屏**：健康面板避免同时铺开十几二十条「XX 同化中」，**默认折叠/汇总显示或收进详情弹窗查看**；拆开原来共用的 `Genitals` / `Anus`，**取消 `Urethra` / `Bladder` / `Head` 回退查全身总进度**。
     - **核心统一口径（最终拍板 `1:1:1` 统一版）**：**`1 营养 = 1 同化血量 = 1 活性衣耐久`**（彻底去掉「精华」中间概念和「统一换算系数」；每个部位目标 = 原版最大健康值 `GetMaxHealth`；按身体树父→子顺序推进，父满 `99.9%` 解锁子部位，同级按剩余血量比例并行且溢出预算顺延到下一层；保留 `0.25` 稳固不退门槛，`>= 0.25` 不再衰减，`< 0.25` 未维持时每天掉 `0.04` 进度）。
     - **统一体液 `mL` 定义**：**`1 瓶奶（HumanMilk）= 500 mL`**、**`1 单位精液（Cum）= 10 mL`**、**`1 单位高潮液（GirlCum）= 5 mL`**（仓内 `Integrations/GirlCum/Defs/ThingDefs/Resource_GirlCum.xml` 已有 `MilkCum_GirlCum` 定义，仅在未启用该集成时做空值/兼容回退，不重复新建同名 `ThingDef`）。
       - **`mL` → 同化 HP 换算（A 方案 · 零新常数）**：`同化 HP = (mL ÷ 单单位 mL) × 对应 ThingDef.Nutrition`，严格遵循 `1 营养 = 1 同化 HP`；**奶类**为主力供能（支持殖民地共享池 / 互传），**精液与潮吹液**（`Nutrition=0.002`）定位为「活性催化剂」（质）——单次或累计吸收满 **`10 mL`** 即触发限时催化 Buff（持续 **`12 小时`**，同化速率 **`+15%`**，**可刷新不叠层**，与 `05` 模块一对齐），不直接改原版 `Nutrition`。
     - **互传流速与吸收效率（全部按每小时，替代原纯时间互绑/导管白嫖）**：
       - 默认：流速 **`100 mL/h`** ｜ 吸收 **`80 mL/h`**
       - 互绑（导管直连）：流速 **`300 mL/h`** ｜ 吸收 **`280 mL/h`**
       - 互绑 + 同床：流速 **`400 mL/h`** ｜ 吸收上限 **`480 mL/h`**（**禁止吸收自身液体**，仅吸收对方互传过来的液体；同仓 `CatheterLinkUtility.cs:429-431` 现行校验 `e.sourceProducer != partner`，超过互传流速的 `80 mL/h` 仅用于消化腔室内已有**对方**存液）
       - **删除**原「同床互绑被动 `1.7/h`」与原「双人导管被动白嫖 `0.16/天`」；**互绑（导管直连）与互挂对方乳胶袋仍为二选一互斥**（互绑占导管无法同时挂袋；互挂袋沿用 `1.5×`）。
     - **各渠道速率**：
       - 泡同化管：**`8.0/h`**（`192/天`，按含 `03`/`04` 后实际 `GetMaxHealth` 总和动态计算，不写死天数；注入状态 `1.15×`）
       - 乳胶池（仅涨躯干皮肤）：**`5.0/h`**（扣池内液体）
       - 双人互动脉冲：保持 **`8/次`**（冷却 1 天）
       - 活性衣掉耐久（**已拍板：彻底拆开「常规磨损维修」与「同化供能」**）：常规自然磨损（默认每天 `7%` / 满同化 `2.45%`）**仅管衣服耐久与维修**，不再折算成同化血量，并保留原有修复成本体系；穿戴活性衣推进同化时，**每天额外多掉 `1` 点耐久**，这 **`1` 点耐久直接转为 `1` 点同化血量**（展示舱 / 乳胶床 / 强共振等不掉耐久时不触发）。
     - **顺手修旧坑**：清理 `CatheterLinkUtility.TryNudgeAssimilation` 绕过规则直接改写 `cachedOverallProgress` 的旧写法，统一走正式推进接口。
  4. **与 `13.5` 协同**：兄妹互绑同样遵守未满禁远程开闭口，由 `13.5` 追赶式同步更快拉满即可。
- [~] **13.8 [P1/全链路审阅 4 项冲突收口] 打通便携泵×导管、真开真关、关口自动摘未锁设备与多部位分开查**  
  1. **外挂泵 × 独立导尿管互斥 & 尿道拆分重写**：**原“不拆尿道”规则已作废，统一并入 `04-真实生殖系统叶节点待办.md`：XML 拆分为`尿道（男）` / `尿道（女）`双分支 `BodyPartDef`（建议 `defName`：`MilkCum_UrethraMale` / `MilkCum_UrethraFemale`），C# 层通过统一尿道逻辑入口解析，并联动重构 `12.7` / `13.7` / `13.8` 的尿道开口/锁/导管/远程门禁逻辑**。互斥语义保持：`12.11` 中便携吸精/吸阴泵挡尿道口仅针对**外挂独立便携泵与独立导尿管互斥**（不能同时装备）；全身活性衣自带的**内置泵与内置导尿管走内部管路**，不受此互斥影响，不堵死互绑灌液通道。
  2. **去掉 `PartAccessUtility.Get` 的 `|| !*Locked`**：`PartAccessUtility.cs:55,62,72,80` 严格返回「真开 / 真关」（关着就是关着）；**没上锁时小人/AI 自主先开口再做事**，上锁时拦住（仅持钥人可开）。
  3. **补齐关口自动摘未锁外部设备 ＋ 头套补传 `Head`**：
     - `Comp_NanoBodysuit.cs:323-357` 关口（含关乳孔）时补齐：**先验权 → 自动摘掉未锁外部设备（如无锁乳贴）→ 再操作关口**（有带锁外部设备且无钥匙则拦截）→ 内置泵回待机；
     - 头套/嘴部 UI 补传 `AccessGatePart.Head`（详见 **`13.7` 第 2 条**，同批改动不重复计工）。
  4. **双性/多部位同化按对应真实部位分开查**：配合 `13.7`（`FluidInfusionUtility.cs:489-503, 505-516`），不再用粗合并的 `max`；**已拍板定版** `03`、`04` 所有新拆真实部位均通过通用同化模板 / 按真实 `BodyPartRecord`（或部位键）各自记录与查询独立进度（不手写几十份重复 `HediffDef`，健康面板默认折叠/汇总防刷屏），避免双性人或局部一侧满、另一侧未满时误放行远程开闭；最终拍板的 **`1:1:1` 统一版**（`1 营养 = 1 同化血量 = 1 活性衣耐久`、统一体液 `mL`、按小时互传流速与吸收效率、删除纯时间互绑/导管白嫖、各渠道速率（活性衣常规磨损维修与同化供能已拆开：常规磨损仅管维修、推进同化额外日掉 `1` 耐久→`1` 同化血量）及清理 `CatheterLinkUtility.TryNudgeAssimilation` 旧写法）均以 **`13.7` 第 3 条** 为唯一准绳。
- [~] **13.9 [P2/SiblingBond 血缘系数与基因健康联动]（已按方案 B 收口）** 保留已落地的亲缘梯度（修复 `HediffComp_TwinBond.ResolveKinWeight` 共同父母判定，全同胞 `1.0` / 半同胞 `0.65` / 其余 `0.35`）、同房抗体免疫加速、社交护短/降互骂；「人传人感冒 / 共同基因动态放大 / 成年稳态基因 / 新设置开关」裁入 `Won't-Do`。
  1. **亲缘系数梯度（全同胞最高）**：按血缘远近给出系数（**全同胞/兄妹系数最高、最为亲密**，半同胞/远亲递减），用于微调 `13.5` 追赶式同步同化、`13.6` 同床恢复拉齐与痛感分担效率。
  2. **免疫相似（双刃剑）**：一方已获得某疾病抗体/免疫时，同房另一方免疫进度小幅加快；平衡代价为更容易互相传染普通感冒/流感。
  3. **基因共性放大 vs 净化开关**：两人共同拥有的正面基因/特质（如耐痛、快速愈合、耐寒热）小幅叠加增强；共同携带的轻微负面特征也略微放大，可用成年可植入的**稳态基因**过滤负面部分（维持低优先级/可选 ModSettings 开关，不卡主线）。
  4. **亲缘识别（社交层）**：同胞之间更不易因日常小摩擦、环境丑陋或轻微创伤掉好感；面对外部陌生人挑衅时，排他与护短（配合救援冲动）更明显。

---

## 〇·四、架构合并去重与对账待办（5 项 · 经多角度无损核验）

- [x] **14.1 [P2/架构合并去重] 双份配对键与同房分离计时合并**  
  - **核验结论**：可无损合并，不丢玩法。  
  - **无损护栏**：保持配对键唯一且稳定（无序/有序语义一致），保留双方各自独立状态（未发布模组不做旧档迁移），补齐死亡/空引用/离图（`!Spawned || Dead`）清理与切档缓存复位（联动 `12.4`）。
- [~] **14.2 [P2/架构合并去重] 两套便携泵访问停机/恢复合并**  
  - **核验结论**：可无损合并，不丢玩法。  
  - **无损护栏**：保留胸泵与生殖器泵各自特有字段与停机后回到待机（关）行为（对齐 `12.7`）；双性角色必须保留阴茎/阴道双泵独立实例识别（联动 `12.13` 第 2 条），不可误合并成单泵。
- [~] **14.3 [P2/架构合并去重] 世代计算等价合并 ＋ 三处血缘判断共底座（不丢语义）**  
  - **核验结论**：两份世代计算完全等价可直接合并；三处血缘判断仅**共享带缓存底座，不强行压平语义**。  
  - **无损护栏**：
    - 世代公式统一为：`非血亲 -> 0`，`血亲 -> clamp(max(母, 父) + 1, 1, 3)`；
    - 底层保留 `allowSelf`、空引用与死亡有效性校验参数，兼容 Biotech / RJW 双模组亲缘数据与切档清缓存；
    - 全血亲与同胞（`SiblingBondUtility.IsSiblingRelation`，保留区分 `ByParents` / `ByDirectRelation` / `Either`）**拆开保持语义**，**严禁**拿 `ChineseKinshipHelper` 中文称谓反推底层逻辑。
- [x] **14.4 [P2/架构合并去重] 三处持钥扫描合并（与 `10.10 / 11.1` 同批收口）**  
  - **核验结论**：可无损合并，不丢玩法且顺带消除越权漂移。  
  - **无损护栏**：统一按部位过滤（仅总锁钥匙放行全套），**严格保留物理钥匙 vs 脑波钥匙区分**（如剥离冲突锁具仅认物理钥匙，联动 `11.3`），并保留空引用/死亡守卫与缓存一致性（联动 `12.2` 纯函数自检）。
- [~] **14.5 [P2/ACI 血统基因双补丁一致性] 已拍板：统一采用「保留第三代」规则**  
  - **范围**：对齐 RJW 路径（`Source/MilkCum/ACI/Compat/RimJobWorld/RJWGeneInheritancePatches.cs`）与 Biotech 路径（`Source/MilkCum/ACI/Patches/Harmony/GeneticPatches.cs`）。  
  - **具体要求**：
    1. 两边在清空旧血脉/近亲基因前，统一扫描完整基因列表，只要存在 `ACI_Strong_Blood_Gen3` 或 `ACI_Inbred_Gen3` 就直接保留并跳过重抽（一并修复 `RJWGeneInheritancePatches.cs:39` 只看第一个 `preexistingGene == null` 的漏判缺陷）。
    2. 仅在没有第三代基因时，调用 `InheritanceCalculator.GetBloodlineGeneToAssign(...)` 重新抽取（同时清理 `InheritanceCalculator.cs:45` 遗留的 TODO 注释）。
    3. 同步确保 RJW 路径也对齐组件字段写入逻辑（`HediffComp_ACI_Bloodline.inheritedBloodlineGene`，若存在对应 Comp）。

---

## 〇·五、全栈审计修复（`15.1`–`15.11`）

- [x] **15.1 [P0] 头套锁缺翻译键**  
  - 位置：`Window_ProducerRestrictions.ControlTab.cs:509`；`Languages/English/Keyed/lang.xml`；`Languages/ChineseSimplified/Keyed/lang.xml`  
  - 改动：补 `MilkCum.FluidAccessLockNameHood`，EN/ZH 同步。  
  - 验收：两份 Keyed 都有该键；头套锁按钮不再显示键名。
- [x] **15.2 [P0] 读档把 0 回乳储备改回基线**  
  - 位置：`HediffComp_MilkCumLactating.Hormone.cs:343-346`  
  - 改动：仅当 `ReserveInitialized` 为 false 时，缺 U 才写入基准储备。已初始化且 U 为 0 时保持 0。  
  - 验收：已初始化的 0 储备读档后不被改回 `baselineMilkDurationDays`。
- [x] **15.3 [P1] 去掉组织适应旧标量回填**  
  - 位置：`CompMilkCumMilkable.cs:526`、`:1104-1112`  
  - 改动：删除旧档迁移注释与按容量比例回填 `capacityAdaptationBySide` 的代码。只读写当前分侧字典。  
  - 验收：源码不再出现旧档迁移回填。
- [x] **15.4 [P1] `drugLactationApplyBurden` 缺省对齐**  
  - 位置：`HediffComp_MilkCumLactating.Hormone.cs:29`、`:341`  
  - 改动：字段初值改为 `true`，与 Scribe 缺键默认一致。  
  - 验收：新实例与缺键读档都按挂负担处理。
- [x] **15.5 [P1] 导尿管扫描不再每 45 tick 扫全世界 pawn**  
  - 位置：`CatheterLinkUtility.cs:28`、`:173-175`、`:948-953`  
  - 改动：索引改为当前地图 `AllPawns` 加存活世界 pawn，去掉 `AllMapsWorldAndTemporary_AliveOrDead`。  
  - 验收：对连扫描仍能找到地图、未生成与商队 pawn；重建索引不再走全世界含死亡枚举。
- [x] **15.6 [P1] 补 pawn / Map 空判断**  
  - 位置：`HediffWithComps_MilkCumLactating.cs:56,132`；`HediffComp_MilkCumLactating.cs:99,362`；`HediffComp_LeakCum.cs:39`；`HediffComp_ItemSpawner.cs:46`；`HediffComp_SexNeed.cs:26`；`Hediff_CoverageController.cs:33`；`PawnBodyUtilExtensions.cs:71-72`；`CompMilkCumMilkable.cs:23-25`；`CompMilkCumMilkable.Pool.cs:267`；`Breastfeed.cs:112,128`；`GameComponent_AnalSterileBag.cs:140`  
  - 改动：解引用前判空并早退。  
  - 验收：上述位置在 pawn 或 `Find.Maps` 为空时不抛空引用。
- [x] **15.7 [P2] 便携泵 Rare tick 去掉临时列表**  
  - 位置：`Comp_PortableBreastPump.cs:188`  
  - 改动：复用 scratch 列表遍历 `pendingMilk.Keys`。  
  - 验收：`CompTickRare` 不再 `new List<string>`。
- [x] **15.8 [P2] FamilyDaily 按 id 找人不扫全世界**  
  - 位置：`GameComponent_FamilyDaily.cs:120-126`  
  - 改动：按地图 `AllPawns` 与存活世界 pawn 查找。  
  - 验收：低频 tick 不再对每条记录枚举 `AllMapsWorldAndTemporary_AliveOrDead`。
- [x] **15.9 [P2] 核心 Def 改走 `MilkCumDefOf`**  
  - 位置：`MilkCumDefOf.cs`；`EcoSocialHelper.cs`；`Comp_PortableBreastPump.cs:479`；`CompProperties_ShowProducer.cs:116-117`；`CompMilkCumMilkable.Gather.cs:776`；`MilkQualityHelper.cs:149`；`BodyPortResolver.cs:341`；`JobDriver_LatexFurniture.cs:197`；`HediffComp_LatexAssimilation.cs:267`；`Building_LivingLatexTube.cs:573`；`RjwBondageHelper.cs:638`  
  - 改动：必载本模 Def 补进 DefOf 并改引用。VRE / GirlCum / Pipe / Biotech 可选 Def 仍可用 SilentFail。  
  - 验收：上列核心查找不再写死 `MilkCum_` 字符串。
- [x] **15.10 [P3] 空目录与 LoadFolders 注释**  
  - 位置：`Versions/Release`；`Versions/Integrations/RJW`；`Integrations/Onahole`；`LoadFolders.xml:15,36`  
  - 改动：删除空的 `Versions/Release` 与 `Versions/Integrations/RJW`。`LoadFolders.xml` 注明 `winderig.processor` 与 Onahole 双 packageId。不把 `rim.job.world.onahole` 写回 About `loadAfter`。  
  - 验收：加载仍只走 `Versions/1.7`；About 不补那条 Won't-Do。
- [x] **15.11 [P3] 泌乳 Hediff 类归入 `MilkCum.Milk.Comps`**  
  - 位置：`HediffComp_MilkCumLactating*.cs`；`HediffWithComps_MilkCumLactating*.cs`；`Patches/LactatingPatch.xml:6`  
  - 改动：补 file-scoped namespace；Patch 的 Comp Class 写全名。  
  - 验收：目录与命名空间一致；Lactating 补丁仍能挂上 Comp。
- [x] **15.12 [P1] RJW 开锁补丁补双生互锁**  
  - 位置：`LockableApparelPatches.cs` `Patch_CompUnlockBondageGear_DoEffect_Lockable`  
  - 改动：按持钥人判定互锁与束臂。同胞伴侣代开仍放行；束臂持钥人不能用钥匙开锁。  
  - 验收：互锁期间穿戴者不能自解；伴侣可用钥匙解开。束臂小人不能用 Holokey 开锁。
- [x] **15.13 [P1] Holokey 右键拦束臂**  
  - 位置：`FloatMenuOptionProvider_Holokey.cs`；Keyed `MilkCum.FailArmbinderHolokey`  
  - 改动：束臂时捡钥匙、取钥匙改为禁用项。  
  - 验收：束臂小人不能收起或取下 Holokey；开锁任务也会被拒绝。

---

## 〇·六、贴图待办

- [~] **16.1 [P2] 无 SAR 时吸奶泵穿戴图不贴合身体部位**  
  - 位置：`Textures/Things/Pawn/Humanlike/Apparel/PortableBreastPump/`  
  - 内容：装了 Sized Apparel 时仍走已验收的 `Textures/SizedApparel/ApparelBodyParts/MilkCum_PortableBreastPump/`。没装 SAR 时，已按 SAR 乳罩蒙版落到官方原版五体型胸位，`_0` 到 `_6` 随胸围变化；北向空档补体侧罩缘。物品图透明度已提到 `medA=105`。待进游戏看贴合。  
  - 验收：无 SAR 时穿戴图贴合 Female / Thin / Fat 胸位；有胸围档时随 `_0` 到 `_6` 变化；北向能看见泵。
- [~] **16.2 [P2] 无 SAR 时吸精泵穿戴图不贴合身体部位**  
  - 位置：`Textures/Things/Pawn/Humanlike/Apparel/PortableCumPump/`  
  - 内容：装了 Sized Apparel 时仍走已验收的 `Penis_*` / `Balls_*`。没装 SAR 时，已把 SAR 阴茎加阴囊套筒落到官方原版五体型裆位，`_0` 到 `_5` 随尺寸变化；北向留淡罩。待进游戏看贴合。  
  - 验收：无 SAR 时穿戴图贴合 Male / Thin / Fat / Hulk / Female 裆位；有阴茎档时随 `_0` 到 `_5` 变化；北向能看见泵。
- [~] **16.3 [P2] 吸阴泵 SAR 身体图不贴合阴道**  
  - 位置：`Textures/SizedApparel/ApparelBodyParts/MilkCum_PortableVaginaPump/`  
  - 内容：已按 SAR 阴道蒙版重画半透明玻璃罩，体型档 `Vagina_{Body}_{0..5}` 与无体型兜底都换成同一套罩。SAR 原版阴道蒙版 `_0` 到 `_5` 本身几乎同大，罩体按档轻微缩放。东向源图是空占位，改用侧视椭圆罩。`Base_*` 透明占位保留。待进游戏看贴合。  
  - 验收：有 SAR 时 Female / Thin / Fat / Male / Hulk 的泵图套住阴道；随 `_0` 到 `_5` 变化；不再画腰带奶瓶。
- [~] **16.4 [P2] 吸阴泵物品图和身上外形不一致**  
  - 位置：`Textures/Things/Item/Apparel/PortableVaginaPump.png`  
  - 内容：已改成透明底冰蓝倒卵玻璃罩加下端微阀口，和穿戴 / SAR 同一套。待进游戏看物品栏。  
  - 验收：物品图透明底，外形和最终穿戴 / SAR 图一致。
- [~] **16.5 [P2] 无 SAR 时吸阴泵穿戴图不贴合身体部位**  
  - 位置：`Textures/Things/Pawn/Humanlike/Apparel/PortableVaginaPump/`  
  - 内容：已按同体型 SAR 身体阴部比例，把 `_0` 到 `_5` 和默认档落到原版五体型裆位；罩子探出轮廓时收回身体内。北向在臀下缘留淡罩。无 SAR 路径不再被劫持成吸奶泵。待进游戏看贴合。  
  - 验收：无 SAR 时穿戴图贴合 Female / Thin / Fat / Male / Hulk 裆位；有阴道档时随 `_0` 到 `_5` 变化；北向能看见泵。
- [~] **16.6 [P2] 阴道塞穿戴图没落到阴部**  
  - 位置：`Textures/Things/Item/VagPlugLarge.png`，`Textures/Things/Pawn/Humanlike/Apparel/VagPlug/`  
  - 内容：已按同体型 SAR 身体阴部比例，把五体型南、东、北穿戴落到官方原版裆位；罩子探出轮廓时收回身体内。物品图改成同一套灰底座加金钮，透明底。待进游戏看贴合。  
  - 验收：正面、背面穿戴图都落在阴部；物品图透明底，外形和穿戴一致。
- [ ] **16.7 [P2] 吸奶垫穿戴图不随胸围变化**  
  - 位置：`Textures/Things/Item/Apparel/MilkCum_NursingPad.png`，`Textures/Things/Pawn/Humanlike/Apparel/NursingPad/`。Def `MilkCum_NursingPad` 的 `wornGraphicPath` 是 `NursingPad_Dry`。刺激蕾丝文胸也借用这套穿戴，见 16.14。  
  - 内容：物品图能看出两块垫和奶滴，但是 `128×128`，左上角和底边有浅灰不透明底，不是干净透明底。穿戴只有乾/湿和南、东、北，没有体型和胸围档。乾正面是两块发白方垫，湿正面是两块发灰方垫。侧面只剩一块椭圆，背面是两道浅弧。叠到 Female 身上：3 号胸还能盖住；0 号胸方垫过大；6 号胸只盖上半；Fat 3 号胸两侧露出。本项先挂起，不改这些图。以后按身体和胸围档重画穿戴，物品图改成透明底。  
  - 验收：Female / Thin / Fat 的 0 到 6 号胸都能盖住对应乳房；乾湿两套都在；物品图透明底，外形和穿戴一致。
- [ ] **16.8 [P2] 乳饰穿戴图不随胸围变化**  
  - 位置：`Textures/Things/Pawn/Humanlike/Apparel/NippleRing/`、`NipplePastie/`、`NippleClamp/`、`NippleBarbell/`、`NippleVibrator/`  
  - 内容：乳环在 Female 3 号胸能对上乳头；0 号胸环挂在颈侧；6 号胸环停在乳房上沿；Fat 3 号胸环偏小、偏上。乳贴、乳夹、乳钉、乳震同一套无尺码穿戴，问题相同。本项先挂起，不改这些穿戴图。以后按身体和胸围档重画。  
  - 验收：五件乳饰在 Female / Thin / Fat 的 0 到 6 号胸都落在乳头上。
- [ ] **16.9 [P2] 乳饰物品图带深色方底**  
  - 位置：`Textures/Things/Item/Apparel/MilkCum_NippleRing.png`、`MilkCum_NipplePastie.png`、`MilkCum_NippleClamp.png`、`MilkCum_NippleBarbell.png`、`MilkCum_NippleVibrator.png`  
  - 内容：五件物品图都带深色圆角方底。本项先挂起，不改这些图。以后改成透明底，外形和最终穿戴一致。  
  - 验收：五件物品图都是透明底。
- [ ] **16.10 [P2] 吸水内裤穿戴图和物品图不合格**  
  - 位置：`Textures/Things/Pawn/Humanlike/Apparel/AbsorbentBriefs/`，`Textures/Things/Item/Apparel/MilkCum_AbsorbentUnderwear.png`  
  - 内容：穿戴是一条弧，落在小腹，不像内裤。物品图很小。本项先挂起，不改这些图。以后按胯位重画穿戴，物品图改成正式透明底。  
  - 验收：穿戴图像内裤并落在胯上；物品图透明底，外形和穿戴一致。
- [ ] **16.11 [P2] 肛塞穿戴图错位或空白**  
  - 位置：`Integrations/RjwExBondage/Textures/Items/Plugs/`  
  - 内容：S/M/L 穿戴图画在画布左上角，叠到身上会跑到头顶。可膨胀肛塞正面、侧面是空图，背面绿点能落在臀缝。本项先挂起，不改这些图。以后把 S/M/L 挪到肛位，并补可膨胀肛塞正面和侧面。  
  - 验收：S/M/L 三向都落在肛位；可膨胀肛塞正面、侧面、背面都能看见塞子。
- [ ] **16.12 [P2] Fat 体型纳米衣、袍、束带、避孕套腰带是空图**  
  - 位置：`Textures/Things/Pawn/Humanlike/Apparel/MilkCum_NanoSuit/LatexBodySuit_Fat_*`、`MilkCum_NanoRobe/LatexBodySuit_Fat_*`、`MilkCum_NanoHarness/Harness_Fat_*`、`MilkCum_CondomBelt/CondomBelt_Fat_*`  
  - 内容：这四套 Fat 三向都是同一张空透明图。文件存在时游戏不会回退到 Female，胖体型穿上等于没画。本项先挂起，不改这些图。以后补 Fat 穿戴图。  
  - 验收：Fat 穿上这四件都能看见衣服，不再空白。
- [ ] **16.13 [P2] 导尿管没有穿戴图**  
  - 位置：`Defs/ThingDefs/Apparel_Catheter.xml`，`Textures/Things/Item/Apparel/MilkCum_Catheter.png`。Def 只有物品 `texPath`，没有 `wornGraphicPath`。  
  - 内容：物品图能看出导管、接头和阀，但是 `128×128`，左上角有浅灰不透明底，不是干净透明底。穿上后身上不会出现导管。本项先挂起，不改 Def 和贴图。以后补南、东、北穿戴图并接到 Def，物品图改成透明底。  
  - 验收：穿上后身上能看见导管；物品图透明底，外形和穿戴一致。
- [ ] **16.14 [P2] 刺激蕾丝文胸穿戴借用吸奶垫**  
  - 位置：`Defs/ThingDefs/Apparel_FluidCare.xml`，`Textures/Things/Item/Apparel/MilkCum_LactationStimBra.png`，`Textures/Things/Pawn/Humanlike/Apparel/NursingPad/`  
  - 内容：物品图是 `MilkCum_LactationStimBra.png`，图很小。穿戴仍走 `NursingPad_Dry`，穿上像吸奶垫。本项先挂起，不改这些图。以后单独画文胸穿戴，物品图改成正式透明底。  
  - 验收：穿上能看出是文胸；物品图透明底，外形和穿戴一致。
- [ ] **16.15 [P2] 湿痕不随胸围变化**  
  - 位置：`Textures/Things/Pawn/Humanlike/Apparel/WetStain/`。绘制在 `MilkCumMapVisualHelper.DrawWetStain`，胸前洇湿由 `BreastWetVisualHelper.DrawChestWetLayers` 调用；健康页娃娃叠层 `NiceHealthTabDollOverlay` 也读 `WetStain_south`。  
  - 内容：湿痕只有南、北、东、西四张，没有体型和胸围档。正面是两团深灰圆斑，侧面是一团椭圆，背面是两团深色椭圆。叠到 Female 身上：0 号胸湿圈比平坦胸部大很多；3 号、6 号能盖住。游戏里按左右胸各画一次同一张图，尺寸固定约 `0.22×0.26`，不跟胸围变。本项先挂起，不改这些图。以后按身体和胸围档重画。  
  - 验收：Female / Thin / Fat 的 0 到 6 号胸湿痕都落在对应乳房上，不再一套图硬套所有胸围。
- [ ] **16.16 [P2] KCD 穿刺饰品物品图是灰蓝方块**  
  - 位置：`Integrations/KCD/Textures/Things/Item/KCD_Jewelry.png`，根目录还有一份相同的 `Textures/Things/Item/KCD_Jewelry.png`。`Integrations/KCD/Defs/ThingDefs/Items_Jewelry.xml` 里饰钉、环、束腰套、链、坠、铃铛、负重、牵引环、探棒、扩孔塞都走 `Things/Item/KCD_Jewelry`。LoadFolders 在启用 RJW 时加载 `Integrations/KCD`。  
  - 内容：现在是一块灰蓝方块，看不出饰钉、环、链、铃铛。十件共用这一张，物品栏里分不出种类。本项先挂起，不改这些图。以后按饰品种类画正式透明底物品图。  
  - 验收：十件穿刺饰品物品图能互相区分，都是透明底。
- [ ] **16.17 [P2] 催乳素堆叠图 `_b` 与 `_c` 相同**  
  - 位置：`Textures/Things/Item/Ingestible/Prolactin/`。`Defs/LactatingItems.xml` 里 `MilkCum_Prolactin` 的 `texPath` 是 `Things/Item/Ingestible/Prolactin`，`graphicClass` 是 `Graphic_StackCount`，按堆叠数取 `_a` / `_b` / `_c`。  
  - 内容：`Prolactin_a.png` 是单支蓝管注射器。`Prolactin_b.png` 和 `Prolactin_c.png` 文件完全相同，都是三支注射器叠在一起，中堆和大堆看不出差别。本项先挂起，不改这些图。以后重画 `_c`，让大堆比中堆更多。  
  - 验收：`_a`、`_b`、`_c` 三档外形能分开。
- [ ] **16.18 [P2] 性爱机 X 光道具是两个白圆**  
  - 位置：`Integrations/RimworldAnimations/Textures/AnimationProps/Xray/MilkCum_FMXray_north.png`。Def 在 `Integrations/RimworldAnimations/Defs/AnimationPropDefs/MilkCum_FMXray.xml` 和 `Defs/AnimationDefs/MilkCum_FM_RideLoop.xml`。Hawk 软钩在 `Mods/HawksAnims/Patches/MilkCum_FM_HawkXrayOverlay.xml`。LoadFolders：启用 Rimworld Animations 和 RJW 时加载前者；再启用 Hawk Anims 时加载后者。  
  - 内容：图是两个白圆，看不出插入。`MilkCum_AnimationProp_FMXray` 用这张图，挂在身体节点上，动画 `MilkCum_Animation_FM_RideLoop` 把它画在骑乘循环里。装 Hawk Anims 时补丁会把这层 `visible` 改成 false，改跟 Hawk 的 `RenderNodeTag_XrayOy`。本仓库没有代码启动 `MilkCum_Animation_FM_RideLoop`。假阳具工位工单 `UseFM` 走 `JobDriver_UseFuckMachine`，只让小人坐下、画裸体、记抽插节拍，不播这段动画。所以这张图目前接在 Def 上，骑乘时不会主动画出来。本项先挂起，不改贴图和 Def。以后换成能看出插入的透视层；若要在骑乘时看见，还要把这段动画接到工位工单。  
  - 验收：未装 Hawk 时，假阳具工位骑乘若播出这段动画，透视层能看出插入，不再是两个白圆。
- [ ] **16.19 [P2] 放气允许图标不合格且已无引用**  
  - 位置：`Textures/UI/DeflateAllowed.png`。同目录还有 `DeflateForbidden.png`、`Plug.png`。旧按钮在 `Comp_SealCum.CompGetGizmosExtra`，图标路径是 `UI/Plug`、`UI/DeflateAllowed`、`UI/DeflateForbidden`。  
  - 内容：放气允许现在是灰白块加一只白鼠，看不出允许放气。放气禁止是灰人举着白圆。塞住是粉色箭头。`1d4d8908` 把塞住/放气改成装备机制，并去掉小人身上的塞住/放气按钮后，现行 `Comp_SealCum` 不再画 gizmo，也不再读这三张图。现在能不能泄精看阴道贞操带、塞子服饰和阴道权限，没有放气开关图标。现行代码和 Def 都没有引用这三张图。本项先挂起，不改这些图。以后若还要放气开关图标，重画允许/禁止两张；若不再用，从贴图目录拿掉。  
  - 验收：要么游戏里能看到合格的允许/禁止放气图标，要么这三张不再作为在用贴图留下。
- [ ] **16.20 [P2] X 光阴道性交插入/拔出双层拆层穿模与误抠男性身体（未来待做）**  
  - 位置：`Textures/UI/XRay/XRay_Pelvis_Female_SexVaginal_Cutout.png`、`Source/RawXRay/F6_Coitus_2000x1500.jpg`、`Source/MilkCum/UI/AnatomyXRayCanvas.cs`（`DrawTwoLayerRealCoitusOverlay`）  
  - 内容：双层多边形拆层验证（`verify_coitus_thrust_frames.png`）存在两处严重问题：① 多边形把男性躯干/阴囊部分区域误抠进前景并在女性层留出黑洞；② 拔出时阴茎下壁与阴道下壁在入口处严重穿模。**当前已删除 `XRay_Pelvis_Male_Insert_Overlay.png` 并恢复静态一体图 `XRay_Pelvis_Female_SexVaginal_Cutout.png`**（保持零黑洞、零穿模）。以后若要做插入拔出动画，改为专业分层重绘或逐帧序列图，不再硬拆单张合并图。  
  - 验收：插入/拔出全行程无黑洞、无误抠男性组织、阴茎与阴道壁全程零穿模。
- [~] **16.21 [P2] X 光膀胱撑大图（BladderFull1/2）与部分腔室抠图裁切缺角（已重抠待实机目视）**  
  - 位置：`Textures/UI/XRay/XRay_Pelvis_Female_BladderFull1_Cutout.png`、`XRay_Pelvis_Female_BladderFull2_Cutout.png`、`Source/RawXRay/膀胱撑大3.jpeg`、`膀胱撑大4.jpeg`、`Source/MilkCum/UI/AnatomyXRayCanvas.cs`  
  - 内容：已放宽 ROI 至 `(0.17, 0.22, 0.56, 0.74)` 并改用亮蓝内壁阻挡泛洪 + 闭运算重抠，膀胱顶穹窿与右下内壁轮廓已完整贴合亮蓝壁，并同步校准 `GetFemaleUvBoxes`。待进游戏实机目视。  
  - 验收：膀胱顶穹窿与右下内壁轮廓完整贴合亮蓝壁，无水平/竖直硬裁切缺角。
- [ ] **16.22 [P2] X 光剩余未生成状态图与外部体液/设备贴图（Drop-in 钩子已就绪，未来待补）**  
  - 位置：`Textures/UI/XRay/`（预留 `Fluids/`、`Overlays/`、`Frames/`、`Doll/`）、`Source/MilkCum/UI/AnatomyXRayTextures.cs`、`Source/MilkCum/UI/AnatomyXRayCanvas.cs`  
  - 内容：已从用户原图补齐 **男性膀胱撑大 3 档**（`XRay_Pelvis_Male_BladderFull1/2/3_Cutout.png`）并接入渲染；`XRay_Pelvis_Female_SexVaginal_Cutout.png` 与 `SexVaginal_Flaccid.png` 已用清晰原图重抠。本地 AI 生成的其余状态图（`F3`/`F7`/`F8`/`M2`/`M3`/`M4`）、体液贴图与设备叠层未达质量标准，已全部移除；C# 层保留了既有可用渲染回退与 `Fluids/`（强制 `Repeat`）/ `Overlays/` / `Frames/SexVaginal_F00..` / `Doll/` 外部 PNG 优先加载钩子，后续取得合格图源直接放入对应目录即可自动生效。  
  - 验收：补齐状态图无缝切换，各腔室液体与设备自然贴合真实内壁无硬矩形裁切。

---

## 一、P3 静态缓存优化（已收口）

- [x] **9.8** `VibratorPhysiologyMaintainHelper` 已改为 `MilkCumDefOf`（`18f0ed6f`）。

- [x] **9.9** `S16FoodIngestHelper` 已改为 `MilkCumDefOf`（`18f0ed6f`）。

---

## 二、翻译与文案（已收口）

- [x] **6.3** 翻译硬拼接改 XML `{0}` 占位符（`faca90cb`）。

---

## 三、后续可选备注（不计入活跃 bug）

- **`18.8` 剩余低优字符串匹配 / 缓存**：`FluidRecipeExtender` 已改用 `ThingDefOf.Kibble` + 惰性 `FoodMeals` 类别缓存；`MeditationCalculator` 建筑判定已加 `defName` 结果缓存。全仓其余 `GetNamedSilentFail` 维持低优/可选，按需顺带收口（不卡主线）。
- **`FamilyDaily` 纯亲属日常**：已按 `02-设计提案与待办/待办-FamilyDaily纯亲属日常模拟.md` 落地 Batch 1–3（`GameComponent_FamilyDaily` + 事件驱动 + 社交氛围行）；与 `SiblingBond` 数据隔离。
- **成年 `SiblingBond` 余项**：续做 #22/#24/#28/#31/#37/#38 等轻量成年机制；**#34、#48、#57–#62 生育/克隆/跨代基因由用户自行维护，本轮未改**。
- **`其他模组/` 参考目录**：根目录 `RFD 1.0.7 A` 与 `rjw-shiny-expansion-main`（15,000+ 文件）未接入 `LoadFolders.xml`，参考完毕后可移出主仓或加入 `.gitignore`。
- **成年同胞伴侣玩法（`0b5c28a3` 已落地核心架构 + 阶段一 + 阶段二部分 + 阶段六 `#32–#33` + 阶段八 `#49`）**：剩余分项详见 `02-设计提案与待办/待办-成年同胞伴侣专属玩法.md`。

---

## 统一编译与实机验收

```bash
dotnet build Source/MilkCum/MilkCum.csproj -c 1.7
```
（启用 `TreatWarningsAsErrors=true`；如编整个 `.sln` 请加 `-m:1` 串行编译。日常沿用 **RJW 1.6 程序集回退**；**待后续附属模组普遍支持 RJW 1.7 后**，再单独放入 RJW 1.7 DLL 跑一次 `-p:RequireRjw17=true` 做 API 断层探路，勿默认开启、勿为此改 `Directory.Build.props` 或业务代码。）

- [x] 直接修改本地源码，**未生成 `.patch` 文件**。
- [x] 编译零警告、零错误，且未改动 `rjw-cummilk 深度审阅总清单（b257d03d）`。
- [ ] 每完成一个独立阶段，已单独提交便于回滚排查。
- [ ] 阶段 2 完成后已实测 **囚犯、奴隶、倒地小人** 三类角色均可通过 RJW 顶栏或右键菜单正常打开弹窗并改参。
- [ ] 已完成 **新档读档回归测试**（未发布模组不做旧档迁移；验证 `03`/`04` 真实部位挂载、`plugWorn`、纳米内置泵模式及 `RjwGenesCompat` 补丁加载日志）。
- [ ] 已实测 **产精乳 / 产奶阴茎防混装**（精液不进奶罐、牛奶不进冷冻精液库 / 自慰机精液罐）。

---

## 四、已核验完成归档（`b257d03d..27d031bc`）

### 本轮新增闭环（`80351017..27d031bc`）
- **`9.1`–`9.5`（`de2f74fd`、`0e4a3332`）**：26 处 `PatchOperationReplace` 外层容器标签、S16 7 件 `@Name` xpath、`Patch_NanoSuitExclusiveGear` 独立装备换穿锁检与 `GameComponent_AnalSterileBag` 安全解绑、`VibratorPhysiologyMaintainHelper` 无阴茎仅维持 `MilkCum_Lubricated`、`Cumpilation_Apparel_Plug` 改为 `VaginalInsertableBondage` + `GenitalsBPG`。
- **`9.6`、`9.7`（`de2f74fd`）**：`RjwGenesCompat` 嘴抽 `0.10f` 折算、锁门与 `TransferFertilin` / `Sexual_Drainer` 权限校验；Fertilin 判重与吸管补丁。
- **`9.10`（`0a0373b4`）**：`KcdPiercingFluidAccessHelper.cs` 已改为静态缓存 `HediffDef`（`27d031bc` 源码检索 `GetNamedSilentFail` 0 残留）。
- **`9.8`、`9.9`（`18f0ed6f`）**：`VibratorPhysiologyMaintainHelper` / `S16FoodIngestHelper` 已改为 `MilkCumDefOf`。
- **`6.3`（`faca90cb`）**：翻译硬拼接改 Keyed `{0}` 占位符。
- **其他本轮同步落地**：`d2674339`（`0.9.2–0.9.4`、`RequireRjw17` 门禁、双性卡分设文案）、`0a0373b4`（`18.8` 缓存与关系/基因引用收口）、`70001eac` / `2a1f814d`（`Dialog_GeneConfig` 400×520 与 `DrainDualStore` 水位快照）、`f1847dc8` / `2a1f814d`（`BirthProcessorComponent` 出生队列去重与重试、KCD 穿孔扩展）、`0b5c28a3`（成年同胞伴侣核心架构与阶段一/二轻量玩法）。

### 前期归档（`b257d03d..80351017`，共 53 项）
- **阶段 1（3/3）**：`1.1 P0-1`、`1.2 P0-2`、`1.3 P0-3`。
- **阶段 2（13/13）**：`2.1 ~ 2.13`（8 处必删底栏 Gizmo 绕开 `P1-2`、3 项迁入精简、2 项核实）。
- **阶段 3（12/12）**：`3.1 P1-1`、`3.2 P1-3`、`3.3 P1-4`、`3.4 P1-5`、`3.5 P1-6`、`3.6 ~ 3.12`。
- **阶段 4（6/6）**：`4.1 ~ 4.6`。
- **阶段 5（5/5）**：`5.1 ~ 5.5`。
- **阶段 6（10/10）**：`6.1` ~ `6.10`（含 `6.3` · `faca90cb`）。
- **阶段 7（2/2）**：`7.1`、`7.2`。
- **阶段 8（3/3 组）**：`8.1`、`8.2`、`8.3`。
