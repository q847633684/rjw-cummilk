# 设置 UI · RJW 风格对齐（2026-07-24）

将 Equal Milking 模组设置的**控件观感**对齐 RJW，**不**替换现有 TabDrawer 主/子 Tab 与简易/专业模式。

## 对标 RJW 的模式

| RJW | MilkCum 落地 |
|-----|----------------|
| `UiScope.title`（Medium + 黄） | `MilkCum.UI.UiScope` + `SettingsWidgets.SectionHeading` |
| `BeginSection` 嵌套子项 | `SettingsWidgets.BeginNested` / `EndNested` |
| `CheckboxLabeled(label, ref, tip)` | `CheckboxLabeledWithTip` / `CheckboxLabeledText` |
| Label + `listing.Slider` | `SettingsWidgets.SliderLabeled` |
| 双栏 `ColumnWidth = w/2.05` + `NewColumn` | `SettingsWidgets.BeginListing(..., twoColumn: true)` |
| 自定义图标 Tab | **保留** vanilla `TabDrawer`（信息架构更适合多子页） |

## 已改页面

- 精液 `Widget_CumpilationSettings`：双栏 + 黄标题 + 父开关 BeginSection
- 妹汁 `Widget_NectarSettings`：同上
- 哺乳 `Widget_BreastfeedSettings`：手写 y 偏移 → Listing 双栏
- 健康风险：双栏（乳腺炎 | 溢出）+ **全部 Label+Slider**
- 权限菜单：双栏
- 联动：双栏（桥接 | RJW）+ **全部 Label+Slider / BeginSection**
- 乳池数值页（核心 / 拟真 / 导管与模型 / 殖民者加成）：**全部 Label+Slider**；父开关嵌套子滑条
- 畜牧调教（Cattle）：Label+Slider + BeginSection
- 数据表（可挤奶/标签/基因）：保持表格布局，不对齐 Listing 双栏

## 第三批（2026-07-24）：导航外壳

- **主 Tab**：RJW 式等宽 `DrawOptionBackground` + 图标 + `LabelFit`（`SettingsTabChrome.DrawMainTabs`）。
- **子 Tab**：次级芯片条（Tiny 字、无图标、单行等分），替代第二层 `TabDrawer`，减少叠压与过挤。
- **记忆**：切换主 Tab 时记住各自主页上次子下标。

### 子 Tab 还可继续做的（未全做）

1. **分组**：泌乳专业页把「拟真 / 导管 / 殖民者」收成下拉或折叠组，芯片只留日常项。
2. **换行**：中文长标签极窄时改两行芯片（当前靠 LabelFit 截断）。
3. **快捷**：专业模式默认落在「核心」而非总是记住上次（可设置）。
4. **图标**：仅为 2～3 个高频子页加小点缀（不宜七个都上图标）。

## 相关文件

- `Source/MilkCum/UI/UiScope.cs`
- `Source/MilkCum/UI/SettingsWidgets.cs`
- `Widget_CumpilationSettings` / `Widget_NectarSettings` / `Widget_BreastfeedSettings`
- `Widget_AdvancedSettings*.cs`（Heading 转发 + 若干页双栏）
