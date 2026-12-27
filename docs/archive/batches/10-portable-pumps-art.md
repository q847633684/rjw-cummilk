> **归档说明**：本文为历史只读快照，**严禁**当作活跃待办执行。现行真源见 `docs/PROGRESS.md`、`docs/reference/` 与根目录 `AGENTS.md`。

HEAD: 2c8cf7e4 | 更新时间: 2026-12-26 00:38

# 10 · 便携泵贴图统一与吸阴泵实现方案

> **适用范围**：`01-总待办与执行顺序.md` 中的 **`16.1`**（无 SAR 吸奶泵穿戴图）、**`16.2`**（无 SAR 吸精泵穿戴图）、**`16.3`**（吸阴泵 SAR 身体图）、**`16.4`**（吸阴泵物品图）、**`16.5`**（无 SAR 吸阴泵穿戴图）；同步修复实查发现的 **C# 无 SAR 贴图路径劫持 Bug** 及 **SAR `Vagina` 层级抬升缺口**。  
> **执行方式**：本文为可直接照做的设计方案与施工流程。三泵无 SAR 穿戴已按 SAR 器官蒙版落到官方原版躯干；吸奶泵物品图已提亮。待进游戏看贴合。  
> **唯一总进度入口**：施工完毕后按 `00-协同.md` 同步勾选 `01-总待办与执行顺序.md` 与 `STATUS.md`。

---

## 0. 目标

让三款便携泵（**便携吸奶泵 / 便携吸精泵 / 便携吸阴泵**）在三个渲染端彻底统一为已验收的同一套设计语言：

- **设计语言**：**贴合器官轮廓的半透明冰蓝玻璃吸罩 + 极简吸嘴/抽气口**（透明着色器 `ShaderDatabase.Transparent`）。
- **三端统一**：
  1. **Sized Apparel（SAR）分器官分尺寸穿戴图**（`Textures/SizedApparel/ApparelBodyParts/`）；
  2. **无 SAR 原版穿戴图**（`Textures/Things/Pawn/Humanlike/Apparel/`）；
  3. **地上/物品栏图标**（`Textures/Things/Item/Apparel/`，256×256 透明底）。

---

## 1. 现状盘点与实查问题

### 1.1 已验收视觉标杆（像素实测数据）

| 资产 | 路径 | 画布 | 实测填充色 / 透明度 | 实测描边色 | 备注 |
|---|---|---|---|---|---|
| SAR 吸奶泵 | `Textures/SizedApparel/ApparelBodyParts/MilkCum_PortableBreastPump/Breasts_Female_3_south.png` | `512×512` | `RGB(203, 223, 243) @ a≈83` | `RGB(61, 76, 94)` | 贴合胸型；`north` 在 `3..6` 档保留体侧探出边缘 |
| SAR 吸精泵（茎） | `Textures/SizedApparel/ApparelBodyParts/MilkCum_PortableCumPump/Penis_Male_3_south.png` | `512×512` | `RGB(195, 210, 225) @ a≈100` | `RGB(55, 65, 78)` | 贴合阴茎轮廓 |
| SAR 吸精泵（囊） | `Textures/SizedApparel/ApparelBodyParts/MilkCum_PortableCumPump/Balls_Male_3_south.png` | `512×512` | `RGB(195, 210, 225) @ a≈100` | `RGB(55, 65, 78)` | 贴合阴囊轮廓 |
| 物品图 · 吸精泵 | `Textures/Things/Item/Apparel/PortableCumPump.png` | `256×256` | `RGB(194, 210, 225) @ a≈114` | `RGB(56, 66, 79)` | 12-25 已更新，透明底清晰度适中 |
| 物品图 · 吸奶泵 | `Textures/Things/Item/Apparel/PortableBreastPump.png` | `256×256` | `RGB(76, 83, 91) @ medA=37` | `RGB(61, 76, 94)` | 12-25 已切为纯双乳罩，但**罩体偏淡**，建议提亮透明度对齐吸精泵 |

> **关键发现**：`PortableBreastPump.png` 当前 `medA=37`，在浅底和深底物品栏里都比 `PortableCumPump.png`（`medA=114`）明显发虚。统一时顺手把吸奶泵图标透明度提到 `a≈95–110`。

### 1.2 便携吸奶泵双轨割裂（`16.1`）

- **无 SAR 原版穿戴图**（`Textures/Things/Pawn/Humanlike/Apparel/PortableBreastPump/`，共 `120` 张）：
  - 仍是旧脚本画的「**双圆吸罩 + 悬挂小奶瓶 + 绿灯小控制器**」，与已验收的 SAR 双乳罩和 12-25 物品图分裂。
  - 全部 `40` 张 `*_north.png`（`1097 B`）均为全透明空图，导致朝北背面看不见泵。
- **动态效果已经纯 C# 化**：
  - `Source/MilkCum/Milk/Helpers/PortablePumpCupOverlayHelper.cs` 已用程序化胶囊纹理绘制**半透明奶液液面填充**和 **`1.2 Hz` 抽吸微脉动**（跳过 `Rot4.North`）。
  - 因此无 SAR 原版贴图里再画静态悬挂奶瓶不仅风格分裂，还会与动态液面叠出违和感。
- **旧切换口径错位**：
  - `Source/MilkCum/Milk/Helpers/RealisticVisualPatches.cs:113-136` 中 `PortablePumpVisualHelper.BottleFillLevel(apparel)` 仍按「瓶内液位 `0..6`」挑图，而不是按 **RJW 乳房尺寸档 `0..6`** 挑图。

### 1.3 实查隐藏 P0 渲染 Bug（连带影响 `16.2` 与 `16.5`）

- 位置：`Source/MilkCum/Milk/Helpers/RealisticVisualPatches.cs:37-47` 与 `:121-136`。
- 问题：
  - `Patch_ApparelGraphic_RealisticVisuals.ApplyPostfix` 用 `PortablePumpTransparentShaderPatch.IsPortablePump(apparel.def)` 拦截了**吸奶、吸精、吸阴三款泵**。
  - 但随后调用的 `PortablePumpVisualHelper.ResolvePumpGraphicPath(...)` **硬编码了吸奶泵根目录**：
    ```csharp
    string root = "Things/Pawn/Humanlike/Apparel/PortableBreastPump/PortableBreastPump";
    ```
  - 并且 `BottleFillLevel` 对非吸奶泵返回 `0`。
- **后果**：在**未安装 SAR** 时，小人穿上**便携吸精泵**或**便携吸阴泵**，运行时会被强行替换成 `PortableBreastPump_{body}_0`（**吸奶泵贴图**）！

### 1.4 便携吸阴泵尚未实现（`16.3` / `16.4` / `16.5`）

| 端 | 路径 | 现状 | 问题 |
|---|---|---|---|
| **SAR 身体图**（`16.3`） | `Textures/SizedApparel/ApparelBodyParts/MilkCum_PortableVaginaPump/` | 共 `111` 张：`Base_{south,east,north}`（`146 B` 占位）、`Vagina_{0..5}`（`12-11` 旧透明小罩）、`Vagina_{Female,Thin,Fat,Male,Hulk}_{0..5}`（`12-24` 旧腰带+粉环+红盖奶瓶） | ① `12-24` 的 **90 张体型图优先级高于无体型兜底图**，全部仍是腰带+奶瓶简笔且 `0..5` 雷同、位置错位；② `Vagina_0..5_east.png` 几乎为空；③ `Base_*` 仅保留作 SAR 移除原版 worn 节点的占位符 |
| **物品图标**（`16.4`） | `Textures/Things/Item/Apparel/PortableVaginaPump.png` | `256×256`，`medA=255`，12-19 AI 写实粉杯+软管+瓶+主机 | 与 12-25 已统一的半透明玻璃罩图标（吸奶/吸精）完全不搭 |
| **无 SAR 穿戴图**（`16.5`） | `Textures/Things/Pawn/Humanlike/Apparel/PortableVaginaPump/` | 仅 `15` 张无尺寸档旧腰带+奶瓶简笔（`PortableVaginaPump_{Body}_{dir}.png`） | ① 画在小腹而非阴部；② 无 `0..5` 阴道尺寸档；③ 运行时还被 `RealisticVisualPatches.cs` 劫持成吸奶泵 |
| **SAR 渲染层级** | `Source/MilkCum/Milk/HarmonyPatches/PortablePumpTransparentShaderPatch.cs:376` | `bool lift = partName == "Penis" || partName == "Balls";` | 缺少 `|| partName == "Vagina"`，吸阴泵罩子可能与肉体阴道 Z 顺序贴面闪烁或被盖住 |

---

## 2. 总体技术与美术统一方案

### 2.1 三泵统一视觉规范表

| 规范项 | 便携吸奶泵（Breasts） | 便携吸精泵（Penis / Balls） | 便携吸阴泵（Vagina） |
|---|---|---|---|
| 穿戴画布 | `512×512` RGBA 透明底 | `512×512` RGBA 透明底 | `512×512` RGBA 透明底 |
| 物品图标画布 | `256×256` RGBA 透明底（居中留边 `~10%`） | `256×256` RGBA 透明底 | `256×256` RGBA 透明底（居中留边 `~10%`） |
| 罩体主色（半透明） | `RGB(203, 223, 243)`，穿戴 `a≈82–95` / 图标 `a≈98–112` | `RGB(195, 210, 225)`，穿戴 `a≈95–105` / 图标 `a≈110–118` | `RGB(205, 214, 232)`（可选极淡冰粉折射 `RGB(218, 206, 222)`），穿戴 `a≈88–102` / 图标 `a≈102–116` |
| 外描边 | `RGB(61, 76, 94)`，`a≈225–240` | `RGB(55, 65, 78)`，`a≈220–235` | `RGB(58, 70, 86)`，`a≈225–240` |
| 高光 | 罩体左上弧形纯白柔光带（`a≈180–230`） | 罩体左上竖向高光 | 罩体左上弧形高光 + 内缘柔和折射边 |
| 特征吸嘴 | 左右乳头位各 1 个小圆吸阀 + 极短微管口 | 顶部圆弧罩帽 + 底部收口 | 下端紧凑微阀口 / 浅环吸嘴（与吸精泵圆柱剪影明显区分） |
| 物品栏剪影区分 | **左右对称双水滴乳罩** | **竖向修长套筒 + 阴囊托轮廓** | **紧凑倒卵/心形贴合罩 + 下端微阀口** |
| 动态叠加层 | 保留 `PortablePumpCupOverlayHelper`（奶液液面 + `1.2 Hz` 抽吸微脉动） | 无（可选后续） | 无（可选后续加极淡 `1.2 Hz` 抽吸高光脉动） |

> **着色器要求**：所有穿戴端（SAR 与无 SAR）继续由 `PortablePumpTransparentShaderPatch` 强制切到 `ShaderDatabase.Transparent`，严禁走默认 `Cutout`（否则半透明罩会被裁成不透明实心块）。

### 2.2 自动化轮廓驱动生成管线

- **严禁重跑旧脚本**：
  - `tools/generate_adult_wear_art.py`（会用旧简笔覆盖正式物品图 `PortableCumPump.png` / `PortableVaginaPump.png` 与穿戴图）。
  - `tools/generate_wearable_textures.py`（会写回旧圆杯+奶瓶简笔）。
- **新建专用安全脚本**：`tools/generate_portable_pumps_unified.py`。
- **坐标与轮廓来源**：
  1. **裸体身形基准**：`协同工作/纳米衣贴图/身形/Naked_{Body}_BaseBody_{south,east,north}.png`（已对齐 512×512）。
  2. **器官轮廓源**：本机已安装的 `../sized-apparel-zero/`（或对应 SAR 扩展目录）中的裸体 `Breasts_*`、`Vagina_*`（及可选 `Penis_*` / `Balls_*`）PNG Alpha 掩膜；同时吸奶泵直接以仓库已验收的 `Textures/SizedApparel/ApparelBodyParts/MilkCum_PortableBreastPump/Breasts_*` 为基准。
  3. **轮廓算法**：读取器官 Alpha 掩膜 → 轻微膨胀（`2~4 px`）生成玻璃罩体 → 内缩绘制细描边与双层高光 → 根据器官几何中心/下缘叠加极简吸嘴微阀 → 对 `east` 朝向做侧视贴合裁切 → 保存为 RGBA PNG（并确保不生成任何 `.dds`）。
  4. **输出安全约束**：支持 CLI 参数 `--only vagina` / `--only breast` / `--only cum` / `--previews`，**绝不触碰**乳垫、乳饰、阴道塞、内裤、湿地污渍等其他目录。

### 2.3 朝北（North）与无 SAR 坐标对齐策略

- **吸奶泵（`PortableBreastPump`）**：
  - 以 `Naked_{Body}_BaseBody_north.png` 的 Alpha 掩膜裁去背部遮挡区，仅保留 `3..6` 档从体侧探出的罩缘（与已验收 SAR `north` 完全一致）。
  - 对无 SAR 中原本全透明的 `0..2` 小胸档与无后缀默认档，在体侧/肩胛低位补极淡半透明侧固定环或微露罩缘（非全空），确保满足 `16.1`「北向能看见泵」。
- **吸阴泵（`PortableVaginaPump`）**：
  - **SAR 侧**：保持 `Patch_SizedApparel_PortablePumpHideNorth`（`PortablePumpTransparentShaderPatch.cs:138-145`）朝北跳过绘制（正对臀部遮挡，避免正面罩浮在背面臀部上方）。
  - **无 SAR 侧**：裆位按同体型 SAR 身体画出的阴部比例，落到原版躯干。北向在该覆盖位留极淡微露罩缘（不画腰带奶瓶）。

### 2.4 C# 最小改动方案

#### A. 修复 `Source/MilkCum/Milk/Helpers/RealisticVisualPatches.cs`
1. **去掉 `BottleFillLevel` 液位映射**，改用 RJW 器官尺寸档映射：
   - `MilkCum_PortableBreastPump` → `0..6`（调用 `PartSizeCalculator` 或读对应乳房 `Hediff` 档位）；
   - `MilkCum_PortableCumPump` → `0..5`（读阴茎尺寸档位）；
   - `MilkCum_PortableVaginaPump` → `0..5`（读阴道尺寸档位）。
2. **修复 `ResolvePumpGraphicPath` 硬编码吸奶泵根目录的 Bug**：
   - 按 `apparel.def` 分流到对应根目录：
     - `MilkCum_PortableBreastPump` → `Things/Pawn/Humanlike/Apparel/PortableBreastPump/PortableBreastPump`
     - `MilkCum_PortableCumPump` → `Things/Pawn/Humanlike/Apparel/PortableCumPump/PortableCumPump`
     - `MilkCum_PortableVaginaPump` → `Things/Pawn/Humanlike/Apparel/PortableVaginaPump/PortableVaginaPump`
   - 解析顺序：`{root}_{body}_{sizeTier}` → 若不存在回退 `{root}_{body}` → 再回退 `currentPath`。
   - 体型名归一化保留现有 5 种成人体型（`Female` / `Thin` / `Male` / `Fat` / `Hulk`，其他回退 `Thin`）。
3. **检查点**：无 SAR 时必须能看到三款泵各自正确的透明罩贴图，绝不再出现吸精/吸阴泵变成吸奶泵的情况。

#### B. 补齐 `Source/MilkCum/Milk/HarmonyPatches/PortablePumpTransparentShaderPatch.cs`
- 第 `376` 行：
  ```csharp
  // 原代码：
  bool lift = partName == "Penis" || partName == "Balls";
  // 改为：
  bool lift = partName == "Penis" || partName == "Balls" || partName == "Vagina";
  ```
- 确保 SAR 渲染 `Vagina` 吸阴泵罩子时稳定位于肉体阴道上方 `+0.05f` 层级。

#### C. `Source/MilkCum/Milk/Helpers/PortablePumpCupOverlayHelper.cs`
- 保持现状：吸奶泵继续叠加动态半透明奶液液面与 `1.2 Hz` 抽吸微脉动。
- **可选后续**：若实机觉得吸阴泵静止太低调，可在同一 helper 或独立轻量方法里为 `MilkCum_PortableVaginaPump` 增加极淡的 `1.2 Hz` 吸嘴高光脉动（不占 PNG，不阻塞本轮贴图交付）。

---

## 3. 分步骤施工流程（Phase 1 → Phase 5）

### Phase 1：修复 C# 渲染路由 Bug 与 SAR `Vagina` 层级抬升
1. 修改 `Source/MilkCum/Milk/Helpers/RealisticVisualPatches.cs`：
   - 替换 `BottleFillLevel` 为按 `apparel.def` 读取 RJW 器官尺寸档的方法（乳房 `0..6`、阴茎 `0..5`、阴道 `0..5`）。
   - 修改 `ResolvePumpGraphicPath`，消除硬编码 `PortableBreastPump` 根目录 Bug，改为三泵独立根目录。
2. 修改 `Source/MilkCum/Milk/HarmonyPatches/PortablePumpTransparentShaderPatch.cs:376`，将 `Vagina` 加入 `lift` 判定。
3. **验收命令**：
   ```powershell
   dotnet build Source\MilkCum\MilkCum.csproj -c 1.7 --no-restore
   dotnet test Source\MilkCum.Tests\MilkCum.Tests.csproj --no-restore
   ```
   必须 **0 warnings / 0 errors**，测试全绿。

### Phase 2：新建安全专用生成脚本 + 防误跑保护
1. 新建 `tools/generate_portable_pumps_unified.py`：
   - 支持 CLI：`--only vagina|breast|cum|icons|previews`（默认 `all`）。
   - 内置参数校验：若目标器官源 PNG 缺失，立即报错退出，**绝不写入空透明图**。
   - 自动清理输出同名 `.dds`（如有）。
2. （可选但推荐）在 `tools/generate_adult_wear_art.py` 与 `tools/generate_wearable_textures.py` 的 `main()` 开头加一行 `--force-legacy` 保护，防止后续 AI 或脚本误跑覆盖正式图。

### Phase 3：便携吸阴泵完整落地（收口 `16.3` / `16.4` / `16.5`）
1. **3.1 重建 SAR 身体图（`16.3`）**：
   - 目标目录：`Textures/SizedApparel/ApparelBodyParts/MilkCum_PortableVaginaPump/`
   - 保留 `Base_{south,east,north}.png`（`146 B` 透明占位，用于让 SAR 接管并拆掉原版 worn 节点）。
   - 重建 **90 张体型档**：`Vagina_{Female,Thin,Fat,Male,Hulk}_{0..5}_{south,east,north}.png`。
   - 重建 **18 张无体型兜底图**：`Vagina_{0..5}_{south,east,north}.png`（修复原本 `Vagina_0..5_east.png` 几乎为空的问题）。
   - 全部贴合真实阴道轮廓，随 `0..5` 尺寸档缩放变化，彻底移除旧版腰带+红盖奶瓶。
2. **3.2 生成无 SAR 穿戴图（`16.5`）**：
   - 目标目录：`Textures/Things/Pawn/Humanlike/Apparel/PortableVaginaPump/`
   - 生成 **90 张体型+尺寸档**：`PortableVaginaPump_{Female,Thin,Fat,Male,Hulk}_{0..5}_{south,east,north}.png`。
   - 生成 **15 张默认档**：`PortableVaginaPump_{Female,Thin,Fat,Male,Hulk}_{south,east,north}.png`（取 `3` 号档作为无器官尺寸兜底）。
   - 对齐裆部/阴部真实坐标，`north` 朝向按第 2.3 节保留臀下缘微露细节。
3. **3.3 重绘/导出物品图标（`16.4`）**：
   - 目标文件：`Textures/Things/Item/Apparel/PortableVaginaPump.png`（`256×256` RGBA 透明底）。
   - 采用与 `PortableCumPump.png` / `PortableBreastPump.png` 完全一致的冰蓝（或极淡冰粉折射）半透明玻璃描边风格，轮廓为**紧凑倒卵/心形贴合罩 + 下端微阀口**。
4. **3.4 输出验收对照图**：
   - 生成 `协同工作/吸阴泵统一验收对照.png`：
     - 顶栏：物品图标浅底 + 深底预览（与吸奶/吸精并排）；
     - 主体：`Female / Thin / Fat / Male / Hulk` × `0..5` 档，三列对比 `nude | +SAR | +worn`。

### Phase 4：便携吸奶泵双轨统一与图标提亮（收口 `16.1`）
1. **4.1 重生成无 SAR 原版穿戴图（`16.1`）**：
   - 目标目录：`Textures/Things/Pawn/Humanlike/Apparel/PortableBreastPump/`
   - 保持 `120` 张命名结构不变：`5` 体型 × (`0..6` 档 + 默认档) × `3` 朝向（`south,east,north`）。
   - 视觉直接复用/对齐已验收的 SAR `MilkCum_PortableBreastPump` 半透明双乳罩样式，彻底移除旧版静态悬挂奶瓶与绿灯控制器。
   - **修复全部 `40` 张 `*_north.png`**：`3..6` 档保留体侧探出罩缘，`0..2` 档与默认档补极淡侧固定环/微露罩缘，不再使用 `1097 B` 全透明空图。
2. **4.2 提亮吸奶泵物品图标**：
   - 目标文件：`Textures/Things/Item/Apparel/PortableBreastPump.png`（`256×256`）。
   - 将罩体填充透明度由 `medA=37` 提亮至 `a≈98–112`，保持纯双乳罩剪影，对齐 `PortableCumPump.png`（`medA=114`）与新 `PortableVaginaPump.png`。
3. **4.3 输出验收对照图**：
   - 生成 `协同工作/吸奶泵统一验收对照.png`（`Female / Thin / Fat` × `0..6` 档，含 `south/east/north` 对比 `SAR | 新 worn`）。
   - 生成 `协同工作/三泵物品图标统一对照.png`（浅底 + 深底，三款泵并排检查辨识度与透明度一致性）。

### Phase 5：可选顺手项、静态检查与实机验收
1. **可选顺手项 — `16.2`（无 SAR 吸精泵穿戴图）**：
   - Phase 1 修复路径劫持 Bug 后，可顺手用同一脚本 `--only cum` 把 `Textures/Things/Pawn/Humanlike/Apparel/PortableCumPump/`（同样存在旧腰带+奶瓶简笔）重生成为 `5` 体型 × `0..5` 档透明阴茎/阴囊套筒，一次性实现**三泵彻底齐活**。
2. **明确边界（本轮不混改）**：
   - `MilkCum_LactationStimBra`（`16.14` 刺激蕾丝文胸）、`MilkCum_NursingPad`（`16.7`）、乳饰（`16.8` / `16.9`）、阴道塞（`16.6`）等不在此方案内改动。
3. **静态与资产健康检查**：
   - 确认改动目录下 **0 个 `.dds` 文件**。
   - 确认除 SAR `Base_{south,east,north}.png`（`146 B` 占位）外，**无全透明空图**。
   - `dotnet build Source\MilkCum\MilkCum.csproj -c 1.7 --no-restore` → **0 warnings / 0 errors**。
   - `dotnet test Source\MilkCum.Tests\MilkCum.Tests.csproj --no-restore` → 全绿。
4. **游戏内实机核对清单**：
   - **有 SAR 环境**：
     - 女体 / 瘦 / 胖 `0..5` 档穿 `MilkCum_PortableVaginaPump`：南向/东向贴合阴道、无腰带奶瓶、透明不挡死肉体、北向正常隐藏。
     - 双性角色同时观察 `Penis` / `Vagina` 层级无闪烁。
   - **无 SAR 环境**：
     - 穿吸奶泵：南/东/北三向显示纯双乳罩 + 动态奶液填充与 `1.2 Hz` 抽吸微脉动，无静态旧奶瓶。
     - 穿吸精泵 / 吸阴泵：确认不再串图变成吸奶泵，正确落于裆部/阴部且随器官尺寸档缩放。
   - **物品栏与地面**：三泵透明底图标并排易区分、透明度一致、无杂底色块。
5. **文档回写（执行完成后）**：
   - 在 `协同工作/01-总待办与执行顺序.md` 将验收通过的 `16.1` / `16.3` / `16.4` / `16.5`（及若做了 `16.2`）改为 `[x]` 或 `[~]`。
   - 按 `00-协同.md` 更新 `协同工作/STATUS.md` 的 `HEAD` 与摘要。

---

## 4. 风险与注意点

- **切忌误删 SAR `Base_*` 空图**：`MilkCum_Portable{Breast,Cum,Vagina}Pump/Base_{south,east,north}.png`（`146 B`）是专门用来让 SAR 接管并拆掉原版 worn 节点的占位符，**必须保留**。
- **RimWorld 透明着色器**：若新图在游戏内变成实心不透明块，优先检查 `PortablePumpTransparentShaderPatch.cs` 的 `ToTransparent` 与 `IsPortablePump` 是否命中该 Def。
- **不引入旧档兼容逻辑**：本模尚未发布，尺寸档映射直接走 RJW 现行器官 API，不做旧液位存档迁移。
- **未修改范围**：本方案文档创建时未改动任何 C#、XML 或 PNG；请确认方案与吸阴泵冰蓝/极淡冰粉折射偏好后再启动 Phase 1–4 施工。
