# 设置 UI：RJW 风格导航

## 结论

设置窗默认进「常规」选项页（Listing），产奶表挪到「按种族」；主导航用图标 Tab + 顶栏搜索；健康/联动取消子 Tab，页内 GapLine 分组。

## 结构

| 主 Tab | 内容 | 子导航 |
|--------|------|--------|
| 常规（默认） | 上方：预设/乳房与池/身份菜单；下方：角色默认（独立区域，不嵌滚动） | 无 |
| 按种族 | 产奶表 / 标签 / 种族覆盖 / 体液 | 芯片 |
| 哺乳 | 总览 + 三类 | 芯片 |
| 健康与风险 | 乳腺炎、耐受溢出、DBH、从 Def 加载 | 无（一页滚） |
| 联动与扩展 | RJW、基因、Dev（DBH 在健康页） | 无 |

## 实现要点

- `SettingsUi`：图标 Tab、芯片、可搜索 Checkbox/Slider
- `EqualMilkingSettings.DoWindowContents`：`QuickSearchWidget` + `DrawIconTabs`
- `Widget_AdvancedSettings`：`DrawGeneralPage` / `DrawHealthPage` / `DrawModsPage`

## 刻意不做 / 选型

| 形态 | 适合 | 为何不用在产奶配置 |
|------|------|-------------------|
| **Listing**（RJW 设置页） | 开关/滑条「一行一项」 | 每行要：勾选 + 选物品 + 数字，Listing 会挤成竖排，扫不动 |
| **自研配置表**（当前） | 多列异构控件、按 Def 批量改 | **最合适**：表头固定、列对齐、过滤即可 |
| **PawnTable**（RJW 游戏内主 Tab） | 地图上的活着的 Pawn 列 | 绑的是地图实例与 `PawnColumnWorker`，不是 ThingDef 设置；搬过来成本高、语义不对 |

产奶表增强：类型芯片（默认人形）+ 名字搜索 + 命中计数。

## 清理备忘（2026-12）

已删：空 `HarmonyInit`、`Widget_BreastfeedSettings.Draw`、`DrawRow_Delegate`、`#if v1_5` 旧补丁、`VersionDiffHelper.ResizeTo`。  
已去重：健康页不再重复预设按钮；DBH 仅健康页；PostLoadInit 不再预建 Widget。  
已接线：`Cumpilation_GlobalBukkakeModifier` → `BukkakeUtility` 严重度。
