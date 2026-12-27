> **归档说明**：本文为历史只读快照，**严禁**当作活跃待办执行。现行真源见 `docs/PROGRESS.md`、`docs/reference/` 与根目录 `AGENTS.md`。

HEAD: a6a2b1ae | 更新时间: 2026-12-25 14:38

# 04 · 真实生殖系统与 XML 器官树待办（独立专项）

> **定位**：与 `01-总待办与执行顺序.md`、`03-真实左右乳叶节点待办.md` 同级的纯技术独立专项，专管「2 个通用真实腔室 `BodyPartDef` ＋ XML `AnatomyNodeDef` 精细器官树」与模组互斥架构。  
> **交付要求**：直接修改本地源码，**不要生成 `.patch` 文件**；每步完成后跑 `dotnet build Source/MilkCum/MilkCum.csproj -c 1.7`（`TreatWarningsAsErrors=true`）。  
> **权威审阅底稿（严禁删除）**：[rjw-cummilk 深度审阅总清单（b257d03d）](https://docs.google.com/document/d/1LCHlAFJ5qMYkX1en2ULQ20XJyz1x95D3heIGnHx49x8/edit)  
> **更新时间**：2026-12-25 09:40（已拍板定稿：放弃向 `Human` `BodyDef` 硬塞 23 个性别互斥部位，改为「2 个 100% 男女通用真实 `BodyPartDef` + XML `AnatomyNodeDef` 动态器官树」）

---

## 一、定位与依赖

- **前置依赖**：独立于 `12.0`（`03-真实左右乳叶节点待办.md`），**排在 `12.0` 跑通稳定后再照抄模板施工**。
- **范围边界**：仅做纯技术 / 器官状态架构与数据挂载规范，不涉及任何额外玩法扩展设计。
- **为什么改为「2 个通用真实部位 + XML `AnatomyNodeDef`」**：
  - RimWorld 所有人类共用同一份静态 `Human` `BodyDef`；若强塞 23 个性别互斥 `BodyPartDef`（及双膀胱/双尿道），会产生大量异性幽灵部位，必须拦截随机命中/冻伤/疾病/机械液/雕塑舱/乳胶管再生/CE/HAR/纸娃娃，且割阴茎/小阴唇会连坐删膀胱。
  - 新方案只增加 **2 个男女通用真实 `BodyPartDef`**（连同 `03` 的 4 个胸部节点共 **6 个通用真实部位**），其余 20+ 精细生殖/肛周器官全部定义为 **XML `AnatomyNodeDef`**，由轻量组件 `Comp_PawnAnatomy` 按角色实际持有的 RJW `Penis / Vagina / Anus` Hediff 的 `parentLoadID` 动态实例化——**0 异性幽灵部位、无双膀胱、无父子连坐删膀胱、天然兼容多器官/双性/CE/HAR**。

---

## 二、模组互斥（已拍板）

- 在 `About/About.xml` 的 `<incompatibleWith>` 中明确声明与以下两个模组**互斥**：
  - *RJW Balls and Ovaries*
  - *Gonadz Reloaded*
- **开工前核对**：准确核实两个模组的真实 `packageId` 后再写入 `<incompatibleWith>`；同时核验是否与 *Dubs Bad Hygiene* 等已有膀胱功能的模组冲突。
- **绝对红线**：绝不在 `About.xml` 中添加 `rim.job.world.onahole`。

---

## 三、架构模板（已最终拍板：2 个通用真实 `BodyPartDef` ＋ XML `AnatomyNodeDef`）

### 3.1 真实 `BodyPartDef` 层（仅 2 个 · 100% 男女通用 · 严格仅人形 XPath）

- **严格限定人形 XPath（加载顺序需晚于 RJW；不再误伤动物！）**：
  - 膀胱分支：`Defs/BodyDef[defName="Human"]/corePart/parts/li[def="Pelvis"]`（实查 RJW 动物也挂有 `Genitals/Anus`，严禁再写无 `defName="Human"` 过滤的通用 XPath；开工前先核对 `Human` `Pelvis` 剩余 `coverage` 额度，并统一使用 `PatchOperationConditional` 处理 `<parts>` 是否已存在）
  - 直肠分支：`Defs/BodyDef[defName="Human"]/corePart/parts/li[def="Anus"]`（同样使用 `PatchOperationConditional` 先判 `<parts>` 是否存在再追加）

```text
骨盆（Pelvis，原版 100% 男女通用）
 └─ MilkCum_Bladder       （唯一真实膀胱，Inside，15 HP，C=25%，0–1000 mL；绝不挂阴茎/小阴唇下，绝不连坐删除）

肛门（Anus，RJW 原生，保留底层数据，隐藏原标签并留设置开关）
 └─ MilkCum_Rectum        （唯一真实直肠，Inside，16 HP，C=55%，舒适 150–300 mL / 上限 400–500 mL）
```

- **内部器官默认属性**：`depth = Inside` 统一设 `skinCovered = false`、`frostbiteVulnerability = 0`、`beautyRelated = false`，防止内部冻伤或留疤扣魅力。
- **彻底消灭双膀胱与双尿道 `BodyPartDef`**：无论男、女、双性角色，全角色恒定只有唯一 1 个 `MilkCum_Bladder`（挂 `Pelvis` 下），切阴茎不会连坐删膀胱，扶她也不需要在两套膀胱之间搬运存液数据。

### 3.2 精细生殖/肛周器官层（XML `AnatomyNodeDef` ＋ `Comp_PawnAnatomy`）

- 将全部 20+ 精细生殖与肛周器官定义为 **XML `AnatomyNodeDef`**（不占 `BodyPartDef`，不写死 C#），每个节点在 XML 声明：
  - `parentNode`（父子同化推进树）
  - `requiredSexPart`（`Penis` / `Vagina` / `Anus` / `Breast`）
  - `hostBodyPart`（对应挂载的宿主真实部位，如 `Genitals` / `Anus` / `MilkCum_Bladder` / `MilkCum_Rectum`）
  - `maxHp`（供 `1:1:1` 统一同化分母与进度计算）
  - `sensitivity`（基础敏感度，供 KCD 穿孔与 S16 振动器刺激倍率读取）
  - `bleedMult`（手术/损伤流血倍率）
  - `flowCoeff`（通道流速系数，供尿道/阴道/子宫颈/括约肌计算通量）
  - `capacityMl` / `comfortMl` / `maxStretchMl` / `pregnancyMaxMl`（仅储液腔室填写）
  - `acceptedFluids`（可接受液体类型白名单）
  - `canRegrow`（`处女膜` 明确设 `false`，其余默认 `true`）
- **动态实例化组件 `Comp_PawnAnatomy`**：
  - 按 `parentLoadID`（所属 RJW `Penis / Vagina / Anus` Hediff 的 `loadID`）动态挂载与维护子器官树。
  - **多器官天然独立**：角色有几根阴茎/几个阴道就自动长出几套完全独立的子器官树；没有对应 RJW 器官的分支根本不会被创建（**0 幽灵部位**）。
  - **状态防合并**：相关状态 Hediff 重写 `TryMergeWith` 返回 `false`。
  - **双性人单尿道路由**：统一由 `AnatomyNodeDef` 路由连向唯一 `MilkCum_Bladder`——**同时有 `Penis` 与 `Vagina` 的双性角色仅激活男性尿道通量节点（`flowCoeff = 0.8`）；仅拥有 `Vagina` 时激活女性尿道通量节点（`flowCoeff = 1.0`）**；手术切除阴茎后自动切回女性尿道节点，膀胱存液原地无损保留。

```text
[requiredSexPart = Penis]（按每根阴茎 parentLoadID 动态生成）
 ├─ 阴茎（直读 RJW LabelCap）
 │   └─ 尿道(男)（通道节点，flowCoeff=0.8，逻辑连向唯一 MilkCum_Bladder）
 │       └─ 前列腺（含后台数据：尿道球腺）
 └─ 阴囊（含后台数据：温控）
     ├─ 左睾丸（含后台数据：左附睾）
     ├─ 右睾丸（含后台数据：右附睾）
     └─ 输精管（承载结扎/复通状态）
         └─ 精囊

[requiredSexPart = Vagina]（按每个阴道 parentLoadID 动态生成）
 ├─ 大阴唇
 │   └─ 小阴唇
 │       ├─ 阴道（通道节点，flowCoeff=1.2，支持扩张与回缩）
 │       │   ├─ 处女膜（canRegrow=false，与子宫颈平级）
 │       │   └─ 子宫颈（flowCoeff=0.7）
 │       │       └─ 子宫（储液腔室：非孕 35–90 / 上限 100 mL，孕期至 5000 mL）
 │       │           ├─ 左输卵管 → 左卵巢
 │       │           └─ 右输卵管 → 右卵巢
 │       └─ 尿道(女)（通道节点，flowCoeff=1.0；双性有阴茎时不激活，逻辑连向唯一 MilkCum_Bladder）
 └─ 阴蒂包皮
     └─ 阴蒂

[requiredSexPart = Anus]（按肛门 parentLoadID 动态生成）
 └─ 括约肌（通道/开关节点，flowCoeff=1.2，逻辑连向唯一 MilkCum_Rectum）
```

### 3.3 非破坏式保留父节点 + 隐藏原生贴纸（防连坐死锁）

- 保留 RJW 原有 `Genitals` / `Anus` 部位及原生 `Penis` / `Vagina` / `Anus` Hediff **不删不改**。
- 通过 Harmony Postfix（`Hediff.get_Visible`）**在健康面板隐藏原生贴纸**并保留模组设置开关方便排查/查看（改为自定义折叠总结行）。
- **代码实查防死锁（必做）**：`GenitalStateSync.IsGenitalStateVisible`（`Source/MilkCum/Milk/Helpers/GenitalStateSync.cs:31-42`）当前直接读取原生器官 `h.Visible`，必须加线程重入守卫跳过自身隐藏 Postfix（或直接读 RJW 隐私配置），否则我们自己的 4 个生殖状态 Hediff 会连坐隐身！

---

### 三·一、真实 `BodyPartDef` 数值表（仅 2 个）

| 部位（按父子层级） | 深度 (`depth`) | 血量 (`hitPoints`) | 覆盖率 C (`coverage`) | 备注 |
| --- | --- | --- | --- | --- |
| `骨盆`（原版）→ **`MilkCum_Bladder`（膀胱）** | 内部 | `15` | `25%` | 100% 男女通用；开工前核对 `Pelvis` 剩余额度，用 `PatchOperationConditional` 补 `<parts>`；绝不连坐删除 |
| `肛门`（RJW 原生）→ **`MilkCum_Rectum`（直肠）** | 内部 | `16` | `55%` | 100% 男女通用；用 `PatchOperationConditional` 补 `<parts>` |

### 三·二、腔体 `mL` 容量扩展与统一体液基准（XML 配置，不写死在 C#）

| 腔室部位 | 存储载体 | 容量参数 (`mL`) | 说明 |
| --- | --- | --- | --- |
| **`膀胱`（`MilkCum_Bladder`）** | 真实 `BodyPartDef` | `0 – 1000 mL` | 对照卫生系统 `0–100` 尿意（`1 尿意 = 10 mL`） |
| **`直肠`（`MilkCum_Rectum`）** | 真实 `BodyPartDef` | 日常舒适 `150 – 300 mL` ｜ 缓慢扩张上限 `400 – 500 mL` | 区分舒适容量与扩张上限；与 `Cumpilation_Stuffing` **共享同一份上限** |
| **`子宫`** | XML `AnatomyNodeDef` | 非孕期正常 `35 – 90 mL`（偏小参考 `< 25–30 mL`，非孕上限 `100 mL`） | 妊娠期按独立容积曲线估算（约 `20–30 mL` 至足月 `5000 mL`）；与 `Cumpilation_Cumflation` / `SemenInjectionHelper` **共享同一份上限** |

**统一体液 `mL` 基准（全仓唯一口径，已拍板与 `01` 中 `13.7` 对齐）**：
- **1 瓶奶（`HumanMilk`）= `500 mL`**
- **1 单位精液（`Cum`）= `10 mL`**（**同步修改 `Source/MilkCum/Milk/Helpers/GenitalStateSync.cs:23` 的旧 `FluidToMlFactor = 0.17f` / `3.4 mL` 口径！**）
- **1 单位高潮液（`GirlCum`）= `5 mL`**
- **供能与催化分工**：`mL` 直接按对应 `ThingDef.Nutrition` 折算同化 HP（`1 营养 = 1 HP`）；奶类为主力供能（支持共享池 / 互传），精液与潮吹液定位为限时「活性催化剂」（累计吸收满 `10 mL` → `12h`、`+15%` 同化速率、可刷新不叠层，不动原版 `Nutrition`）。

### 三·三、`AnatomyNodeDef` 精细器官扩展参数表（XML 配置，不写死在 C#）

| 节点 | `requiredSexPart` | 角色类型 | `maxHp`（同化用） | 基础敏感度 | 流血倍率 | `canRegrow` | 可接受液体 / 流速与弹性说明 |
| --- | --- | --- | --- | --- | --- | --- | --- |
| 阴茎 | `Penis` | 通道 / 敏感节点 | `10` | `1.5` | `0.6` | `true` | 不存液，通量系数 `1.0` |
| 尿道（男） | `Penis` | 只过不存的通道 | `6` | `1.2` | `0.2` | `true` | 仅过尿液 / 精液 / 灌入液，基础通量系数 `0.8`，连向 `MilkCum_Bladder` |
| 前列腺 | `Penis` | 敏感 / 中转节点 | `10` | `1.8` | `0.8` | `true` | 不存液（后台含尿道球腺） |
| 阴囊 | `Penis` | 外层父节点 | `8` | `0.8` | `0.4` | `true` | 不存液（后台含温控） |
| 左睾丸 / 右睾丸 | `Penis` | 产液源 | `8` | `1.6` | `0.6` | `true` | 产精液（后台含附睾） |
| 输精管 | `Penis` | 只过不存的通道 | `5` | `0.8` | `0.3` | `true` | 仅过精液，通量系数 `0.6`；承载结扎/复通状态 |
| 精囊 | `Penis` | 产液源 / 暂存 | `6` | `0.7` | `0.5` | `true` | 产 / 暂存精液辅助分泌物 |
| 大阴唇 | `Vagina` | 外层父节点 | `10` | `0.9` | `0.4` | `true` | 不存液 |
| 小阴唇 | `Vagina` | 外层 / 敏感节点 | `6` | `1.3` | `0.3` | `true` | 不存液 |
| 阴道 | `Vagina` | 只过不存的通道 | `14` | `1.4` | `0.6` | `true` | 不存液，通量系数 `1.2`，支持扩张与回缩 |
| 处女膜 | `Vagina` | 脆弱叶节点 | `2` | `0.8` | `0.2` | **`false`** | 不存液；破损不随再生自动长回，仅支持手术修复 |
| 子宫颈 | `Vagina` | 敏感 / 开关节点 | `8` | `1.7` | `0.8` | `true` | 通量系数 `0.7`，控子宫进出口 |
| 子宫 | `Vagina` | 储液腔室 | `16` | `1.0` | `1.2` | `true` | 非孕 `35–90 mL`（上限 `100`），孕期至 `5000 mL`；收精液 / 奶 / 乳胶 / 潮吹液 |
| 左输卵管 / 右输卵管 | `Vagina` | 只过不存的通道 | `4` | `0.6` | `0.5` | `true` | 不存液 |
| 左卵巢 / 右卵巢 | `Vagina` | 产液 / 生殖源 | `8` | `0.8` | `1.0` | `true` | 后台生殖周期数据 |
| 尿道（女） | `Vagina` | 只过不存的通道 | `5` | `1.2` | `0.2` | `true` | 仅过尿液 / 灌入液，基础通量系数 `1.0`，双性有阴茎时不激活，连向 `MilkCum_Bladder` |
| 阴蒂包皮 | `Vagina` | 外层保护节点 | `4` | `1.0` | `0.2` | `true` | 不存液 |
| 阴蒂 | `Vagina` | 敏感节点 | `4` | `2.2` | `0.2` | `true` | 不存液 |
| 括约肌 | `Anus` | 开关 / 敏感节点 | `10` | `1.3` | `0.4` | `true` | 通量系数 `1.2`，支持扩张与回缩，连向 `MilkCum_Rectum` |

---

## 四、分层汇总（真实 `BodyPartDef` vs XML `AnatomyNodeDef` vs 后台数据字段）

| 层级 | 包含项 |
| --- | --- |
| **真实 `BodyPartDef`（2 个，仅人形、100% 男女通用）** | `Pelvis → MilkCum_Bladder`（膀胱，`0–1000 mL`）；`Anus → MilkCum_Rectum`（直肠，`150–300 / 400–500 mL`） |
| **XML `AnatomyNodeDef`（`Comp_PawnAnatomy` 按 `parentLoadID` 动态挂载）** | **男性分支（`Penis`）**：`阴茎 → 尿道(男) → 前列腺`；`阴囊 → 左睾丸 / 右睾丸 / 输精管 → 精囊`<br>**女性分支（`Vagina`）**：`大阴唇 → 小阴唇 →（阴道 → 处女膜 / 子宫颈 → 子宫 → 左/右输卵管 → 左/右卵巢；尿道(女)）`；`阴蒂包皮 → 阴蒂`<br>**肛门分支（`Anus`）**：`括约肌` |
| **后台数据字典 / 轻量状态**（不占 `BodyPartDef` 也不单建节点） | `尿道球腺`（挂 `前列腺` 节点数据）、`温控`（挂 `阴囊` 节点数据）、`左/右附睾`（挂 `左/右睾丸` 节点数据） |

---

## 五、施工步骤

- [~] **步骤 1 · 模组互斥与兼容核验**：核对 *RJW Balls and Ovaries* 与 *Gonadz Reloaded* 的准确 `packageId`，写入 `About.xml` 的 `<incompatibleWith>`（严禁添加 `rim.job.world.onahole`）；核验 *Dubs Bad Hygiene* 等膀胱类模组兼容性及 `Human` `Pelvis` 剩余 `coverage` 额度。
- [~] **步骤 2 · 2 个真实 `BodyPartDef` ＋ 20+ `AnatomyNodeDef` XML 定义、翻译与 `DefOf`**：新增 `MilkCum_Bladder` 与 `MilkCum_Rectum`（仅限 `BodyDef[defName="Human"]`，用 `PatchOperationConditional` 处理 `<parts>`），新增 `AnatomyNodeDef` XML 配置全部精细器官树与腔室 `mL` 参数；补齐简中翻译与 `MilkCumDefOf` 静态引用。
- [~] **步骤 3 · `Comp_PawnAnatomy` 动态挂载、状态迁移与防隐藏死锁**：按 RJW `Penis / Vagina / Anus` Hediff 的 `parentLoadID` 实例化/销毁子器官树；实现双性单尿道通量路由（统一连向唯一 `MilkCum_Bladder`）；迁移 `GenitalStateSync.cs`（含 `IsGenitalStateVisible` 防死锁 + **`FluidToMlFactor` 统一改 `1 单位精液 = 10 mL`**）、`Hediff_MilkCumGenitalStates.cs` 及 `Recipe_Vasectomy.cs`（结扎/复通绑至 `输精管` 节点）。
- [~] **步骤 4 · 统一权限与腔室共享上限衔接**：对接 `05` 模块一（`FluidInfusionUtility` 与 `Cumpilation_Cumflation` / `Stuffing` / `SemenInjectionHelper` 共享 XML `mL` 腔室上限）与模块三（`BodyPortResolver` 统一尿道端口 + `DefModExtension_SurgeryAccess` 手术总闸）。
- [~] **步骤 5 · 清理联动与验证**：代码侧已补齐器官摘除清理腔室残液（`Comp_PawnAnatomy.SyncFromRjwParts`）、读档失效 `parentLoadId` 清理与 `FindNextRegrowablePart` / `HandleTubeRegrowthTick` 尊重 `canRegrow = false` 不再生处女膜；仅余人形/动物/双性/多器官游戏内实机验证。
  - 现状（`2acfe5da`）：`CanAnatomyNodeRegrow` 已跳过不可再生节点。人形/动物/双性实机回归未做。

---

## 六、实现与风险备注

1. **零幽灵部位，无需屏蔽黑科技**：20+ 性别互斥器官全部在 `Comp_PawnAnatomy` 动态实例化，角色无对应 RJW 器官时节点根本不存在——**无需**为战斗随机命中、冻伤、生日疾病、机械液或雕塑舱编写性别分支屏蔽补丁。
2. **唯一膀胱绝不连坐删除**：`MilkCum_Bladder` 挂在男女通用的 `Pelvis` 下，切阴茎或损伤小阴唇不会连坐删除膀胱；双性角色切除阴茎后自动切回女性尿道通量节点，膀胱存液无损保留。
3. **仅人形挂载**：`MilkCum_Bladder` / `MilkCum_Rectum` 的 XPath 严格限定 `BodyDef[defName="Human"]`，`Comp_PawnAnatomy` 生殖细树仅对人形（`Humanlike`）生效，跳过动物、机械体与异象实体（动物仅沿用 `03` 产奶体系）。
4. **处女膜不随再生恢复**：`AnatomyNodeDef` 中 `处女膜` 设 `canRegrow = false`，`HediffComp_LatexAssimilation.HandleTubeRegrowthTick` 显式跳过，仅支持显式手术修复。
5. **仿生 / 机械器官边界**：机械/仿生器官默认不触发自然乳腺炎、自然分泌与活体乳胶同化；摘除器官时同步清理其 `parentLoadID` 对应的子器官节点与腔室残液。
6. **显示名称与健康面板防刷屏**：器官类型直读 RJW 原生 `hediff.LabelCap`（多器官带序号区分）；健康面板对精细子器官同化进度与状态默认折叠/汇总展示，避免刷屏。**不做旧档迁移**。
