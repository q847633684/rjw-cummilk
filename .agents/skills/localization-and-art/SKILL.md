---
name: localization-and-art
description: Maintain rjw-cummilk Keyed/DefInjected localization files, textures, SAR body-part overlays, and Python art/audit scripts in tools/. Use when editing Languages/, Textures/, or tools/*.py.
---

# 本地化、贴图与 SAR 资源规范（rjw-cummilk）

> 注意：按团队共享禁区，**不做翻译润色/翻译审阅任务**；本 Skill 仅用于代码联动时的键名对齐、XML 结构合规与资源路径维护。

## 1. Keyed 文件规范

- **主包 Keyed**（`Languages/{English,ChineseSimplified}/Keyed/`，当前共 **5 个文件 / 1677 键**）：
  - `lang.xml`
  - `Mod_Settings.xml`
  - `UI_Elements.xml`
  - `Keyed_LatexFacilities.xml`
  - `Keyed_LatexFurniture.xml`
- **集成模块 Keyed**：`Integrations/ACI`、`Integrations/KCD`、`Integrations/PipeSystem`（`PipeLang.xml`）。
- **硬规矩**：
  - 根节点 `<LanguageData>`，占位符 `{0}`、`{1}` 与 C# 参数顺序一致；`<`、`>`、`&` 必须 XML 转义。
  - 所有自有 Keyed 统一前缀 `BodyFluid.`（含 `Integrations/ACI` 的 **103 键** `BodyFluid.ACI.*`，**零例外裸键**）；严禁使用会劫持原版翻译的裸键（如曾冲突的 `SomeonesRoom`）。批量改名时须保护外部反射方法名（如 Menstruation 的 `"MilkFullness"`）。
  - English 与 ChineseSimplified **键集合必须 1:1 一致**（不得缺键或出现合集 `Keyed.xml` 导致重键）。

## 2. DefInjected 现状口径

- **中文**：统一放在 `Languages/ChineseSimplified/DefInjected/<DefType>/*.xml`（以及 `Integrations/*/Languages/`）。
- **英文**：新增非乳胶 Def 英文直接写在 `Defs/` 中；**现状说明**：`Languages/English/DefInjected/` 下仍存有 21 个乳胶系 XML（不要盲目新增或误报，也不要在无指令时批量删除）。
- 路径格式：`DefName.field` 或 `DefName.stages.0.label`（0-based）。

## 3. 贴图、SAR 与 XRayV2 资产规范

- **通用贴图**：物品、基因、Gizmo、职务图标须**透明底**（禁纯黑/灰方底）。**无锁/带锁同外形**，**不做组合泵**。
- **便携泵与 SAR（`OTYOTY.SizedApparel`）**：
  - 维护 BM（`PortableBreastPump`）、PM（`PortableCumPump`）、VM（`PortableVaginaPump`）。
  - BM 必须加 `SizedApparel_IgnorBreastSize`；PM/VM 加 `SizedApparel_ShowPrivateCrotch`。
  - 无 SAR 时三泵按各自根目录与尺寸档回退（BM `_0..6`，PM/VM `_0..5`）。
- **X-Ray 2.0 资产与管线**：已独立拆出至 `../rjw-anatomy-xray`（见 `../rjw-anatomy-xray/docs/XRAYV2_MASTER_PLAN.md`），本仓仅保留体液本体贴图与 SAR 穿戴层。
- **原始素材**：未入包的源图/视频/GIF 暂存在 `协同工作/{RawXRay,xray,图库}/`（含 `图库/纳米衣贴图/说明.md`），勿放入运行时 `Textures/`。
- **挂起贴图清单**：详见 `docs/ART_BACKLOG.md`。

## 4. `tools/` 常用脚本

- `tools/_audit_tex_paths.py`：审计贴图路径引用
- `tools/_audit_zh_apparel.py`：审计中文服装本地化
- `tools/_extract_def_labels.py`：提取 Def 标签
- `tools/generate_portable_pumps_unified.py` / `generate_vag_plug_art.py` / `generate_wearable_textures.py` / `generate_adult_wear_art.py` / `generate_fluid_wear_textures.py` / `generate_overflow_visual_textures.py`：贴图生成脚本

## 5. Keyed 1:1 校验命令（PowerShell 5.1）

```powershell
$en = Select-String -Path "Languages\English\Keyed\*.xml" -Pattern '<([^/>\s]+)>' -AllMatches | ForEach-Object { $_.Matches } | ForEach-Object { $_.Groups[1].Value } | Where-Object { $_ -notin @('LanguageData','?xml') } | Sort-Object -Unique
$cn = Select-String -Path "Languages\ChineseSimplified\Keyed\*.xml" -Pattern '<([^/>\s]+)>' -AllMatches | ForEach-Object { $_.Matches } | ForEach-Object { $_.Groups[1].Value } | Where-Object { $_ -notin @('LanguageData','?xml') } | Sort-Object -Unique
Compare-Object $en $cn
```
