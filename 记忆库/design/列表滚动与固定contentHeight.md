# 列表滚动与固定 contentHeight

## 背景

RimWorld 的 `Widgets.BeginScrollView(viewRect, ref scrollPos, scrollContent, ...)` 要求调用方提供 `scrollContent` 的矩形，其中高度决定可滚动范围。若高度小于实际绘制内容，底部会被截断。

## 本 mod 中的用法

| 位置 | 内容高度来源 | 说明 |
|------|----------------|------|
| **Widget_AdvancedSettings** | 动态：上一帧 `Listing.MaxColumnHeightSeen` → `_advancedSectionScrollExtras` | `DrawSection` 内测量 |
| **Widget_CumpilationSettings / Nectar / DefaultSetting** | 同上，经 `SettingsScrollHelper.DrawScrollable` | 2026-07 起补滚动 |
| Window_Search | `searchResults.Count * Text.LineHeight` | 按条目数计算 |
| Widget_MilkTagsTable | `productsToTags.Count * UNIT_SIZE` | 按条目数计算 |
| Widget_MilkableTable | `pawnDefs.Count * UNIT_SIZE` | 按条目数计算 |
| Widget_GeneSetting | `gene_MilkTypes.Count * LINE_HEIGHT` | 按条目数计算 |
| Dialog_SelectBedForBucket | `(bedsInRoom + bedsElsewhere).Count * 32f + 64f` | 按床位数计算 |

## 当前策略

- **动态测量（推荐）**：`SettingsScrollHelper` / AdvancedSettings —— 首帧 `contentH = viewH`，绘制后用 `MaxColumnHeightSeen + padding - viewH` 写入 `scrollExtra`，次帧起可滚到底。见 `Source/MilkCum/UI/SettingsScrollHelper.cs`。
- 条目型列表仍按 `count × rowHeight` 计算即可。
- 若某页仍截断：检查是否未走 ScrollHelper、或 `Label(-1f)` 换行高度未被 Listing 计入。

## 参考

- UI 审阅结论：记忆库/design/UI审阅结论.md
- 实现：`Widget_AdvancedSettings.DrawSection`、`SettingsScrollHelper.DrawScrollable`
