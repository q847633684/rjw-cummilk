# UI 审阅结论

对 rjw-cummilk 的 UI 层（Widgets、Windows、Dialogs、Tables、FloatMenu、设置入口、健康页悬停、精液 Gizmo）的代码审阅摘要。

**最近审阅**：2026-07-17（覆盖 `Source/MilkCum/UI/` 全部 26 个文件及相关设置/Harmony）。对照：`记忆库/docs/UI文案前后对照`、`列表滚动与固定contentHeight`、`一张图读懂-泌乳与设置`。

**2026-07-24**：设置页观感对齐 RJW（黄 Medium 标题、双栏 Listing、`BeginSection`、Label+Slider）。见 `记忆库/design/设置UI-RJW风格.md`。主/子 Tab 仍用 `TabDrawer` + 简易/专业。

---

## 1. 结构概览（现行）

| 类型 | 位置 | 说明 |
|------|------|------|
| 主设置入口 | `MilkCumMod.DoSettingsWindowContents` → `MilkCumSettings.DoWindowContents` | **简易/专业**：默认简易仅 泌乳/权限/联动；专业补 精液/妹汁/数据及泌乳专家子页 |
| 高级设置块 | `Widget_AdvancedSettings.DrawSection` | 按 MainTabIndex + 子 Tab 常量分发；滚动高度已改为按内容动态测量 |
| 产奶者表格 | `MainTabWindow` + `Milk_PawnTable` + `PawnColumnWorker_*` | 主界面筛选按钮 + 列 |
| 弹窗 | `Window_Search`、`Window_ProducerRestrictions`、`Dialog_GeneConfig`、`Dialog_SelectBedForBucket` | |
| 浮动菜单 | `FloatMenuOptionProvider_InjectLactationDrug`、`FloatMenuOptionProvider_Breastfeed` | |
| 健康页悬停 | `MilkingPatch.Tooltips`、`HediffComp_EqualMilkingLactating.UI` | 乳房/哺乳期/虚拟精池 |
| 精液 Gizmo | `CompCumBucketLink`、`Comp_SealCum`、`Comp_DeflateClean`、`Comp_DeflateBucket` | |

旧「4 主 Tab」描述已过时；以本表与「一张图读懂」为准。

---

## 2. 已做得好的点

- 主体 file-scoped `MilkCum.UI`；设置文案多用 Keyed，Tooltip 缺失时有 key 回退。
- 7 Tab 导航基本对齐「一张图读懂」。
- `Widget_AdvancedSettings` 已用动态 contentHeight（旧固定 2400f 截断风险已消）。
- `Window_Search` / 奶表首行裁切、ProducerRestrictions 窄窗宽度、列 GetHeaderTip、窗口 optionalTitle 等历史修复仍有效。
- 主设置引用的主要 `EM.*` 键在 English / ChineseSimplified 双侧存在。

---

## 3. Important（未修 / 新发现）

> **2026-07-17 修复批次**：§3.1～3.7 中下列项已落地——精液/妹汁/默认页滚动（`SettingsScrollHelper`）、Cumpilation Desc Tooltip、Deflate/冒号/天数/上限关闭走 Keyed、伪禁用复选框、MilkableTable 写回、过期翻译三处、Gene 失效占位、MainTab 换图、ProducerRestrictions 去重标题。悬停隐式创建精池组件仍未改（业务侧另议）。

### 3.1 设置页无滚动 → 底部控件可能不可达 — **已修**

- `Widget_CumpilationSettings`、`Widget_NectarSettings`、`Widget_DefaultSetting` 已用 `SettingsScrollHelper.DrawScrollable`。

### 3.2 精液设置有 Desc 键但不显示 Tooltip — **已修**

- `CheckboxLabeledWithTip` / `LabelValueWithTip` 已接 `*_desc`。

### 3.3 硬编码文案 / 冒号 — **已修（本批范围）**

- `Comp_DeflateClean` / `Comp_DeflateBucket` → `EM.DeflateInto*`
- 设置标签冒号 → `EM.LabelValue`
- 剩余天数 → `EM.DaysShort`；泌乳上限关闭 → `EM.LactationLevelCapOff`

### 3.4 过期/误导翻译 — **已修**

- `EM.RestrictionsFilterEmptyHint`、`EM.BreastfeedOverviewDesc`、虚拟精池 desc 已改写。

### 3.5 伪禁用复选框仍可点击 — **已修**

- `PawnColumnWorker_MilkProducer`：disabled 时仅展示，去掉 `ButtonInvisible`。

### 3.6 奶种族表首次改「可挤奶」可能丢失 — **已修**

- `TryGetValue` 缺失时 `GetDefaultMilkProduct` 并写回字典。

### 3.7 其它健壮性 — **部分已修**

- Gene 失效：`EM.GeneMissingDef` + 跳过 null ThingIcon；MainTab `PostOpen` 重取列表 + 无图保护。
- ProducerRestrictions：去掉内容区重复 Medium 标题。
- 健康页悬停隐式加精池组件：**仍未改**。

---

## 4. Suggestion

- 设置 Tab 列表每帧重建；示意曲线每帧分配列表/StringBuilder。
- `Widget_MilkableTable` 未使用的 `itemDefs` 查询；空列表 contentHeight=0。
- 部分 ScrollView 缺 `try/finally`（奶表已有）。
- `Dialog_SelectBedForBucket` 命名空间 `MilkCum.UI.Cum` 与其余不一致。
- Cum Comp 仍用 block-scoped namespace。

---

## 5. 与历史审阅差异

| 项 | 旧结论 | 现行 |
|----|--------|------|
| 主 Tab 数 | 4 | **7** |
| AdvancedSettings 高度 | 固定 2400f | **动态测量** |
| 搜索/奶表首行裁切 | 已修 | 仍有效 |
| 妹汁/精液泄漏 UI | 未覆盖 | 本次重点问题来源 |
| `EM.PoolBreastLabelSuffix` | 文档称已加 | 实际多用完整行 Keyed；文档描述需校正 |

---

## 6. 建议修复优先级

1. ~~精液 / 妹汁 / 默认行为页补滚动~~ **已做**
2. ~~`Comp_Deflate*` 与硬编码冒号/单位走 Keyed~~ **已做**
3. ~~伪禁用复选框~~ **已做**
4. ~~`Widget_MilkableTable` 首次映射写回~~ **已做**
5. ~~清理误导翻译 + Desc Tooltip~~ **已做**
6. ~~Gene 失效 / MainTab 换图~~ **已做**
7. （可选）健康页悬停勿隐式创建精池组件
8. （可选）Tab 列表每帧重建 / 示意曲线每帧分配

---

**最近审阅**：2026-07-17；**优化落地**：同日（权限窗/营养单入口/ScrollHelper 统一/父子灰显/搜索/AdvancedSettings partial 拆分）。

---

## 8. 2026-07-17 优化落地摘要

| 项 | 状态 |
|----|------|
| 权限窗规则摘要 + 继承/显式 + 恢复默认 | 已做 |
| 营养双入口 → 哺乳页唯一编辑；联动页删营养子 Tab（仅一行提示） | 已做 |
| 死 UI：`DrawOverview`、`PawnColumnWorker_MilkProducer`、普通页 Debug Logging | 已删 / 迁 Dev Debug |
| 权限子页改名「全局规则与菜单」；初乳迁生理拟真 | 已做 |
| 数据子页：种族可挤奶与奶型 / 基因奶类型 | 已做 |
| `SettingsWidgets` + 全设置滚动统一 | 已做 |
| Tab 元数据 `SettingsTabDefs` + scratch 列表 | 已做 |
| 生理拟真父子灰显 + 本页默认 | 已做 |
| 数据表搜索 / 仅覆盖 | 已做 |
| AdvancedSettings partial 拆分 | 已做 |
| 示意图点列缓存 + Dialog 命名空间统一 | 已做 |
| 健康页悬停隐式创建精池 | **未做**（业务侧） |

---

## 9. 设置繁琐：精简方向（已落地）

| 方向 | 状态 |
|------|------|
| 简易/专业模式（`settingsAdvancedMode`，默认简易） | **已做** |
| 乳腺炎 + 溢出 →「健康与风险」 | **已做** |
| Ballz 折叠进精液页 | **已做** |
| 数据 Tab 仅专业模式 | **已做** |
| 删营养子 Tab / 死 UI / Debug Logging 迁 Dev | **已做** |)
