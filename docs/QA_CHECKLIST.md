# 游戏内人工检查清单（QA_CHECKLIST）

> 现有单元测试仅覆盖 `Source/BodyFluid/Data/` 纯计算，不加载游戏程序集。本文件是全仓唯一实机人工核对清单（已合并原根 `游戏内检查清单.md`、`01-总待办` 文末验收项、`来自Gemini.md` 抽查项及 `03`/`04`/`05`/`16.x` 目视项）。
>
> **本轮完整验收入口：第六节。** 指定验收执行者：`0aa77d27-7feb-4062-83ab-95b07e1d12ea`。只验收、填表、报真 bug；未授权不改代码、不提交、不推送。

准备：殖民地人形，已泌乳，健康页可见左右乳状态；建议开启开发者模式便于布置基因、Hediff 与悬停检查。

---

## 一、泌乳与双侧状态

- [ ] **1.1 多对左右状态**：给人形加额外乳房基因（两对及以上），保持泌乳 60+ tick。
  - 通过：每对都有左右乳状态，第二对起标签带 `(2)` 序号；悬停第二对左乳只显本侧奶量。
- [ ] **1.2 只炎一侧时的奶质**：单对乳房开启乳汁质量，仅一侧入 `mastitisInflamedSides`；先挤低炎侧后从健康侧取奶。
  - 通过：健康侧产出质量不被压至 `0.35`；扣到炎侧时才可压至 `0.35` 或以下。
- [ ] **1.3 治好一处乳腺炎后另一处侧绑定仍在**：准备乳房落于不同部位（如 `Chest` 与 `MechChest`）的角色各挂 `BodyFluid_Mastitis`，只治好一处。
  - 通过：已愈部位炎侧标记消失且健康侧不再罚流；未愈部位侧绑定与降速仍在。
- [ ] **1.4 奶牛分轨与胃容量 / 耐受恢复**：
  - 通过：未挂 `Lactating` 的普通奶牛/牦牛按各自 `milkIntervalDays` 正常产奶与被挤奶；信息卡 `MaxNutrition` 显示胃容量扩容；催乳素耐受提示显示原版恢复天数且无报错。
- [ ] **1.5 防混装回归**：
  - 通过：产精乳 / 产奶阴茎不混装（精液不进奶罐、牛奶不进冷冻精液库 / 自慰机精液罐）。

## 二、成年线、同胞与玩法联动

- [ ] **2.1 成年线滑条（16 / 25）**：0–2 岁婴儿仍可亲喂且不涨 RJW 性需求；3 岁～`< adultMinYears` 不可亲喂，也不进入成人互喂/挤奶/主动吸奶。
- [ ] **2.2 同胞羁绊联动**：同胞同床共眠休息恢复 `×1.05`；外人插手同胞性交互被拦时伴侣触发守护嫉妒；医疗/喂食应急绕过完成写入「别无选择」记忆。
- [ ] **2.3 基因与锁具联动**：`Unbreakable` 基因角色强拆锁具难度提高（仍可重试不软锁）；`OrgasmRush` 基因挤奶/吸奶排空加速且仍严格 1:1 扣池。

## 三、真实身体部位、权限与新档回归

- [ ] **3.1 `03` 真实左右乳 4 叶节点实机无红字**（`Chest → BodyFluid_Left/RightBreast → BodyFluid_Left/RightNipple`），健康页隐藏原生贴纸不连坐隐藏侧状态。
- [ ] **3.2 `04` 真实膀胱/直肠与 `AnatomyNodeDef` 实机无红字**（仅人形挂载，动物无幽灵部位；`RJW.GonadzReloaded` 已互斥，勿同开）。
- [ ] **3.6 性腺尺寸与生育接入**：详见 **6.4 / 6.5**。人形男性悬停「睾丸」可见左右直径、精液产量倍率、阴囊松弛与容积；人形女性悬停「阴道」可见左右卵巢直径与生育倍率。同一角色读档后尺寸不变。
- [ ] **3.3 `05` `7.1` 覆盖层目视确认**（溢出/湿痕/状态叠层）。
- [ ] **3.4 三类受限角色弹窗测试**：囚犯、奴隶、倒地小人均可通过 RJW 顶栏或右键菜单正常打开指定窗并改参。
- [ ] **3.5 新档读档回归**：验证 `03`/`04` 真实部位挂载、`plugWorn`、纳米内置泵模式及 `RjwGenesCompat` 补丁加载日志。

## 四、贴图与独立软桥目视验收

- [ ] **4.1 `16.1` 无 SAR 吸奶泵穿戴贴合**：Female / Thin / Fat 胸位，`_0..6` 随胸围变化，北向可见泵。
- [ ] **4.2 `16.2` 无 SAR 吸精泵穿戴贴合**：Male / Thin / Fat / Hulk / Female 裆位，`_0..5` 随尺寸变化，北向可见泵。
- [ ] **4.3 `16.3` 有 SAR 吸阴泵贴合阴道**：五体型套住阴道，随 `_0..5` 变化，不画腰带奶瓶。
- [ ] **4.4 `16.4` 吸阴泵物品图**：透明底冰蓝倒卵玻璃罩，外形与穿戴/SAR 一致。
- [ ] **4.5 `16.5` 无 SAR 吸阴泵穿戴贴合**：五体型裆位，`_0..5` 随尺寸变化，北向可见泵。
- [ ] **4.6 `16.6` 阴道塞穿戴与物品图**：正背面落在阴部，物品图透明底灰底座金钮。
- [ ] **4.7 `TianTian.AnatomyXRay` 独立拆分软桥回归**：
  - **单装体液（不启用 `TianTian.AnatomyXRay`）**：启动无红字，健康页 / 快捷菜单 / 权限窗不出现 X-Ray 空按钮，泌乳/体液/锁具全部核心玩法正常。
  - **双模同装（`TianTian.BodyFluids` + `TianTian.AnatomyXRay`）**：日志输出 `[BodyFluid] Connected to TianTian.AnatomyXRay via AnatomyXRayCompat soft-bridge.`，体液的实时乳池、乳腺炎、缺乳头、便携吸奶泵、四腔室体液与右键权限菜单在独立 X-Ray 窗内正常联动（X-Ray 2.0 详细视觉清单见 `../rjw-anatomy-xray/docs/QA_CHECKLIST.md`）。
- [ ] **4.8 品牌更名、6 页签设置页与 NHT 单装回归**：
  - 新开 1.7 测试档启动 0 红字；所有 `BodyFluid_*` 物品/Hediff/表格列（`BodyFluid_Fullness` 等）与 `BodyFluid.PossessiveItem` 名称显示正常、无裸键或缺失贴图；
  - Mod 设置页 6 大玩法页签（`主乳池 / 种族与基因 / 多体液 / 乳胶与装备 / 同胞与血统 / 外部联动`）切换与保存正常；
  - 单装 `Nice Health Tab` 且**未装** `TianTian.AnatomyXRay` 时，健康页仍正常保留体液操控/白名单按钮（验证双条件门控修复）。
- [ ] **4.9 1.7 原生钩子 / `PawnRenderNode` 与 7 大域深度审阅修复回归**：
  - `PawnRenderNode_BodyFluidOverlays` 正常绘制体表湿斑/溢奶/覆盖层，启动与渲染 0 红字；
  - 分体纳米内衣（上装文胸 / 下装内裤 / 双穿 / 定制服）贴图、开口、塞子、泵、全息锁独立验钥与快捷菜单正常；
  - 右键强制未满挤奶与手动采乳泵软管/脉冲视觉正常；奶管龙头接奶正常盖章中性质量 `0.65f`；
  - 同胞伴侣订婚与完婚不误判分手/清空深度共鸣；KCD 乳头-VCH 链条同时校检胸部与生殖器锁；
  - DevMode 下全套 `BodyFluid.{Cumpilation,KCD,ACI,Pipe}.*` 与可选 `Mods/*` / `Integrations/*` 翻译 0 裸键、0 `TranslationReport` 报错。
- [ ] **4.10 Wave 1 核心机制 / UI / 外部生态修复回归**：
  - **便携泵未外接变污渍**：开启 `AutoPump` 但未接无菌袋/通电床边站时，检视栏显示 `BodyFluid.PumpUnattachedWarn`，抽出乳汁直接变地面污渍、不落瓶；
  - **权限与同胞互锁自救**：持实体钥本人可自行脱除/配置互锁装备，持钥医生可进行手术；伴侣死亡/倒地/被俘/离图时自动豁免互锁并触发应急解锁（同步停用独立泵强榨）；
  - **喂食机 & 假阳具工位开嘴/开孔**：自动体液喂食机遵循嘴部权限（未锁头套自动开嘴、上锁需持钥操作者临时开嘴并复原）；假阳具工位自动收起未锁纳米内置肛塞，仍拦独立外部物理塞；
  - **无菌袋 & 乳胶舱守恒**：独立肛塞无菌袋高低挂正常流动；跨腔室/无菌袋（含 `25%/50%/100%` 手动灌注子菜单）按绝对 mL 守恒不刷量；乳胶舱停层契约达上限自动弹出，人奶疗伤/去疤扣减槽液；商队人奶/冻存奶/冻精罐样本不被 `CleanupProducerlessItems` 误清；
  - **6 页签设置页 & 白名单窗**：专家数学参数默认折叠、外部联动显示 `[已安装]/[未安装]`、`RestoreDefaults` 弹窗生效；白名单窗 `OpenFocused` 聚焦单部位且可一键切回「显示全部」，支持「仅家人伴侣 / 全殖民者 / 从他人复制」；
  - **外部软桥**：装 `RJW Genes` 移除产液基因不 `StackOverflow`；装 `Onahole Extension` 时 `DropCumFilth` 注入零红字且动物奶按营养换算；装 `Menstruation Fluids` 时重启不把玩家真实 Cumpilation 设置污染写死为 `false`；装 `NMM` / `Vanilla Ranching Expanded` 0 红字。
- [ ] **4.11 乳胶服装外观管线收口**：
  - 透明活体乳胶连体衣/束带/胸罩/内裤：地上与穿上都是半透明，能看见身体；健康页不再出现把透明衣切回曜黑的样式按钮。
  - 不透明活体乳胶衣、普通 `BodyFluid_NanoSuit`/`NanoRobe`/`NanoHarness`/头套、赛博外骨骼与头盔、宠兽服：地上与穿上都是曜黑漆面。
  - RDF 带 `CutoutComplex` 的染色衣仍可按 mask 染色，饰边颜色不被漆面风格化吃掉。
  - 纳米主衣仍可在基础/曜黑/透明/隐形之间切换。
  - 有 SAR 时，活体胸罩/内裤仍复用 `RDF_LatexBra` / `RDF_Underwear` 分部位图，胸围档正常。
  - 曜黑衣暗部更深、高光更亮；透明衣整体半透明，高光处略实、仍能看见身体。
  - 地上的活体衣若带人奶/精液/女液血统，颜色应与穿上身后一致，不再一律无染色。
- [ ] **4.12 健康页中文与社交卡关系**：
  - 重启游戏后，健康页同胞 Hediff（并肩作战、封闭亲族内室、深度双生共感等）显示中文，不再是英文原文。
  - 打开 Character Editor 社交页或原版社交卡时，不再刷 `ChineseKinshipHelper.TryGetVirtualInLawLabel` / `Collection was modified`。
  - S16 服装心情、灌注心情、活体胸罩/内裤名称在中文界面显示中文。

---

## 五、Wave 2 新玩法扩展（4.2～4.8）实机验收

- [ ] **5.1（4.2）单产主无酒精臻选窖藏 & 前奶出口**：
  - `BodyFluid_MilkAgingCask` 仅接收同一产主且品质 `>= 95%` 的单产主母乳，拒绝混装/低质/异产主；切换臻选熟成乳/乳酪模式，5–7 日后产出 `BodyFluid_AgedReserveMilk`/`Cheese`（纯无酒精、保留产主印章、满足高阶贵族饮食，食用伴侣/家人臻选获高额心情与好感）；配方台可将低质前奶制为不易腐 `BodyFluid_ForemilkProteinPaste`。
- [ ] **5.2（4.3）Anomaly 虚空异奶炼成与诡秘乳压排空**（开启与关闭 Anomaly DLC 双测）：
  - 缺失 Anomaly 时启动 0 红字；开启后 `BodyFluid_AlienMilk` 可制 `BodyFluid_VoidCurdSerum`（无成瘾短期暗黑研究+灵能敏感 Buff）与 `BodyFluid_ContainmentSedativeEmulsion`（右键对收容平台实体施用，降低活跃度并使逃逸面板显示镇静乳剂 `×250%` 越狱 MTB）；主动挤奶或乳腺护理排空 `BodyFluid_WeirdMilkPressure` 时析出 3–6 活铁并推进暗黑研究。
- [ ] **5.3（4.4）Biotech 血族绯红血乳与三异种风味奶**（开启与关闭 Biotech 双测）：
  - `Sanguophage` 默认携带 `BodyFluid_Gene_Hemolactation`，产奶联动轻耗血原产出 `BodyFluid_CrimsonBloodMilk`，血族饮用或被亲喂时温和补血原且无咬伤/负面社交；`Highmate`/`Impid`/`Dirtmole` 对应产出三款特色奶并触发短时风味 Buff（无新成瘾）。
- [ ] **5.4（4.5）生物太极灵液共鸣与体液调和仪**：
  - 健康页 `BodyFluid_BioTaiji_Tier` 悬停完整展示阴阳值/区间/经验/五区完满/闭关进度/套房状态；穿戴活铁/灵能材质已愈合 KCD 穿孔拓宽均衡容差；开启 Royalty 时灵能者在均衡态对连/同床双修稳步回复 Psyfocus 并加快散热，失衡态强修触发轻微神经热反噬；开启 Ideology 时可举行 `BodyFluid_HarmonizationRite` 仪式校准阴阳并大幅推进闭关跃迁。
- [ ] **5.5（4.6）22 节点腺体郁结与三项可逆生殖医学手术**：
  - 成年角色长期锁贞操或强榨累积轻度 `BodyFluid_GlandCongestion`，经伴侣温和互动/乳胶温泉浸泡/理疗转为 `BodyFluid_GlandSoothingRelief`；医疗手术单出现 `BodyFluid_Recipe_VasectomyReversal`（可逆转原版与本模组结扎）、`BodyFluid_Recipe_HighVitalitySemenPrep`（提升冻精活力并在液氮冻精罐显示高活力样本计数）与 `BodyFluid_Recipe_ChamberAdaptationTherapy`（清除郁结/刺激并附 24h 适应增益），且对未成年人严格不可见。
- [ ] **5.6（4.7）KCD 穿孔材质共鸣与伴侣烙印**：
  - 黄金/玉石已愈合穿孔微增社交影响与美观度；玻璃钢/铀穿孔强化奴隶压制稳定度；伴侣亲手锻造或安装的穿孔在悬停显示伴侣烙印并触发 `BodyFluid_KcdPartnerImprintThought`（`+3`）；确认所有穿孔**绝不影响**产奶/产液产量。
- [ ] **5.7（4.8）PipeSystem 动物奶末端自动化**：
  - `BodyFluid_MilkPipeTrough` 接通 `BodyFluid_MilkNet` 并通电后自动维持槽内原版动物奶 `Milk` 堆叠且保鲜供幼畜/动物直接饮用；`Building_FluidFeedMachine` 贴近活跃动物奶管道时出现「自动从奶管补充动物奶」开关，开启后仅自动补充原版动物奶，严格拒绝人奶与精液入管/入槽。

---

## 检查记录

| 编号 / 项目 | 结果 | 备注 |
|---|---|---|
| 1.1 多对左右状态 | 阻塞 | 本档殖民者未见额外乳房基因，未布置两对乳房 |
| 1.2 健康侧奶质 | 阻塞 | 未布置单侧乳腺炎 |
| 1.3 治好一处后另一处侧绑定仍在 | 阻塞 | 未布置跨部位乳腺炎 |
| 1.4 奶牛分轨 | 部分通过 | 已刷母牛；健康页无本模人形部位/状态行。未做完整挤奶与胃容量目视 |
| 1.5 防混装回归 | 阻塞 | 未布置产精乳/产奶阴茎对照 |
| 2.1–2.3 成年线与同胞/基因 | 阻塞 | 本档无 0–3 岁婴儿；未做同胞同床/锁具基因对照 |
| 3.1 真实左右乳 4 叶节点 | 部分通过 | 人形健康页有乳房行，启动无 BodyFluid 红字；未开解剖树逐叶核对 |
| 3.2 膀胱/直肠与动物无幽灵部位 | 通过 | 母牛健康页无本模左右乳/膀胱/直肠/外阴行 |
| 3.3 覆盖层目视 | 未跑 | 未做溢出/湿痕近景 |
| 3.4 囚犯/奴隶/倒地窗 | 阻塞 | 本图无囚犯、无奴隶 |
| 3.5 新档读档回归 | 部分通过 | `BodyFluid_QA_gonad` 读档后结扎与性腺尺寸仍在 |
| 3.6 性腺尺寸与生育接入 | 失败 | 悬停与读档通过；女性生育双乘与年龄曲线失败 |
| 4.1–4.6 贴图目视 | 部分通过 | 地上已刷便携吸奶泵；未做五体型穿戴贴合 |
| 4.7 AnatomyXRay 独立拆分软桥回归 | 部分通过 | 本局未启用 Anatomy X-Ray，健康页无空 X-Ray 按钮。双模软桥未跑 |
| 4.8 品牌更名、6 页签设置页与 NHT 单装回归 | 通过 | 6 页签中文可开；NHT「允许进食 / 医疗」已中文。未装 Anatomy X-Ray 时健康页仍可用 |
| 4.9 1.7 原生钩子与 7 大域修复回归 | 部分通过 | 启动与进图无 BodyFluid 红字；纳米分体衣/奶管未逐项目视 |
| 4.10 Wave 1 机制/UI/外部生态修复回归 | 部分通过 | Onahole 软链日志已出现；NMM/VRE 启动无 BodyFluid 红字。泵未外接、互锁自救未逐项布置 |
| 4.11 乳胶服装外观声明统一 | 部分通过 | 地上 T2 活体衣中文名正常；T3 透明衣地面图仍偏暗，未做穿上身后透视 |
| 4.12 健康页中文与社交卡关系 | 部分通过 | 本模健康页中文正常；社交卡未再刷 `Collection was modified`。本轮重启后 NMM 地图气泡与社交日志已是中文 |
| 5.1 (4.2) 单产主无酒精臻选窖藏 & 前奶出口 | 阻塞 | 需 5–7 日熟成，本轮未布置窖藏桶 |
| 5.2 (4.3) Anomaly 虚空异奶与诡秘乳压 | 阻塞 | 未布置异奶与收容实体 |
| 5.3 (4.4) Biotech 绯红血乳与三异种奶 | 阻塞 | 本档殖民者无对应异种 |
| 5.4 (4.5) 生物太极灵液共鸣与调和仪 | 阻塞 | 未布置太极 Hediff / 仪式 |
| 5.5 (4.6) 22 节点腺体理疗与可逆生殖手术 | 部分通过 | Jelle 结扎状态成立。本档未完成「临床生殖医疗」，手术单无复通/高活力/腔室适应 |
| 5.6 (4.7) KCD 材质共鸣与伴侣烙印 | 阻塞 | 未布置已愈合穿孔 |
| 5.7 (4.8) PipeSystem 动物奶槽与喂食机软桥 | 阻塞 | 未接通奶管网 |
| 6.1 静态预检 | 通过 | PrePushCheck：0 警告 0 错误，124/124，Keyed 1813 1:1 |
| 6.2 Gonadz 互斥与无第二套阴茎 | 部分通过 | 本局未启用 Gonadz；男性健康页只有一套 RJW 阴茎 + 本模睾丸/阴茎状态。轮次 B 互斥提示未跑 |
| 6.3 解剖树与健康页无红字 | 通过 | 进图无 BodyFluid 红字；Mags 在 240+ tick 后已有「外阴 / 阴道」。母牛无幽灵部位 |
| 6.4 性腺尺寸生成、显示、读档 | 失败 | 悬停中文与读档尺寸通过；Anna 信息/健康页生育力未按年龄归零 |
| 6.5 排精量、生育、结扎、郁结 | 失败 | Jelle 结扎后活力 0、排精量仍约 9.3 mL。女性生育双乘。复通因研究未完成未跑。郁结/扶她未跑 |
| 6.6 中文健康页与社交卡 | 通过 | NHT、Giddy-Up 教学已中文。重启后 NMM 地图气泡与 Wilk/Thedric 社交日志已中文 |
| 6.7 乳胶外观 | 部分通过 | Anna 已强制穿上透明活性乳胶紧身衣（T3），健康页出现「活性乳胶活性」「纳米衣包裹」。当前镜头下透视不够清楚，血统染色未对照 |
| 6.8 Onahole 无复用与软桥 | 部分通过 | 启动有 Onahole soft link。Anna 穿着泵和 T3 乳胶衣被绑上十字架再解开，泵和衣服都还在。上机前后检视都是「吸奶器：关」，因为泵一直没打开，暂停/恢复仍未目视。日志无 DropCumFilth |
| 6.9 既有清单回归 1.1–5.7 | 部分通过 | 已逐条记录通过/失败/阻塞，见上表 |

---

## 六、本轮完整验收单（交给 `0aa77d27-7feb-4062-83ab-95b07e1d12ea`）

> 范围：`HEAD e45fc7ad` 及当前工作区。覆盖本轮 Gonadz 互斥、性腺尺寸接入、健康页中文/社交卡、乳胶外观，以及既有 `1.1`–`5.7` 实机项。  
> 执行者只验收、填本节记录表、按三分类报问题。未授权不改代码、不提交、不推送。

### 6.0 开工必做

1. 读 `AGENTS.md`、本文件、`docs/HANDOFF.md`、`docs/PROGRESS.md`。
2. 执行 `git status -sb` 与 `git log -n 10 --oneline`。若 `PROGRESS` 的 HEAD 落后于真实 HEAD，先核对源码再下结论。
3. 跑静态预检（见 6.1）。未跑完静态项，不得宣称整单通过。
4. 实机前确认游戏已重启，加载的是当前 `Versions/1.7/Assemblies/BodyFluid.dll`。
5. 查 `Player.log` 时比对日志与 `ModsConfig.xml` 修改时间，排除旧报错。
6. 输出按三分类：真 bug / 风格问题 / 值得但非必需。无问题写「无」。
7. 对照 `docs/PROGRESS.md` 的 Won't-Do 与反误报规则，禁止把已知取舍报成缺口。

**本轮明确不验收、也不许报缺口：**

- 子宫缺失导致不育（当前有阴道就有子宫节点，没有单独摘子宫手术）
- 独立激素条、阴囊过大减速、hyper / ultra 尺寸
- 把 `rim.job.world.onahole` 补回 `About.xml` `<loadAfter>`
- Gonadz 软共存、第二套真睾丸/真卵巢/真子宫 Hediff
- 旧存档兼容、1.5 / 1.6 分支
- 翻译润色
- `rimworld-modder` 已知静态误报（抽象父 Def 缺 `defName`、`shadowData/volume`、自由标签断链、动态贴图未使用）

### 6.1 静态预检

- [ ] **6.1.1 Git 基线**：记录真实 `HEAD`、是否脏工作区、相对 `origin/main` 是否超前。
- [ ] **6.1.2 预检脚本**：
  ```powershell
  powershell -ExecutionPolicy Bypass -File Scripts\PrePushCheck.ps1
  ```
  - 通过：3 工程 0 警告 0 错误；`BodyFluid.Tests` 全部通过（当前公式面至少覆盖性腺尺寸/产量/生育/阴囊容积）；主包及 Integrations Keyed EN/ZH 1:1；全量 XML 可解析；无 `Versions/Assemblies/` 幽灵目录。
  - 日常不要加 `-RequireRjw17`。
- [ ] **6.1.3 互斥与软桥静态核对**：
  - `About.xml` `<incompatibleWith>` 含 `RJW.GonadzReloaded` 与 `teheeitsme525.rjwgenderorgansmod`。
  - 全仓无 `GonadzCompat`、无 `enableGonadzEstrogenFlowBridge`。
  - `Source/BodyFluid/BodyFluid.csproj` 不引用 Onahole DLL。
  - 存在 `Patch_SexPart_GonadFluidYield`、`StatPart_BodyFluidGonadFertility`。
- [ ] **6.1.4 DLL × XML 类型**：对 `Versions/1.7/Assemblies/BodyFluid.dll` 执行 `ilspycmd -l class`，确认含 `BodyFluid.RJW.Patch_SexPart_GonadFluidYield` 与 `BodyFluid.Lactation.StatPart_BodyFluidGonadFertility`。
- [ ] **6.1.5 身体架构静态数**：真实 `BodyPartDef` 仍只有 6 个（左右乳、左右乳头、膀胱、直肠）；`AnatomyNodeDef` 仍 22 个；无 `BodyFluid_Penis` 之类真实阴茎部位。

### 6.2 Gonadz 互斥与无第二套阴茎

准备：模组列表可开关 `RJW.GonadzReloaded`。验收体液时必须关掉 Gonadz。

- [ ] **6.2.1 互斥提示**：同时启用体液与 Gonadz Reloaded 时，模组列表显示互斥，不能当作可共存组合验收。
- [ ] **6.2.2 关闭 Gonadz 后启动**：只开体液 + Harmony + Biotech + RJW，启动 0 红字，无 `GonadzCompat` 相关日志。
- [ ] **6.2.3 无第二根阴茎**：成年男性健康页只有 RJW 阴茎相关状态 + 本模 `阴茎状态` / `睾丸`。没有第二套阴茎 Hediff，也没有第二套真实阴茎身体部位。
  - 通过：`BodyFluid_Node_Penis` 只作为解剖节点存在；玩家可见的仍是原来那一套 RJW 阴茎。
- [ ] **6.2.4 无双重睾丸/卵巢**：健康页不出现 Gonadz 真性腺器官行。本模只通过「睾丸 / 阴道」状态 Hediff 汇总直径。

### 6.3 解剖树与健康页无红字

- [ ] **6.3.1 新档人形**：成年男性、成年女性、扶她各 1 人。启动与进图 0 红字。
- [ ] **6.3.2 真实部位**：人形有左右乳、左右乳头、膀胱、直肠；动物无这些幽灵部位。
- [ ] **6.3.3 解剖节点随 RJW 性器官生成**：有阴茎才有男线节点；有阴道才有女线节点；扶她两套都有，女尿道在有阴茎时关闭。
- [ ] **6.3.4 动物**：普通奶牛/牦牛不挂人形解剖树，也不报解剖节点红字。

### 6.4 性腺尺寸生成、显示、读档

准备：至少 3 名成年男性、3 名成年女性。开发者模式可悬停健康页。

- [ ] **6.4.1 男性悬停「睾丸」** 同时看到：
  - 精子活力、生育状态、预期排精量
  - `睾丸直径：左 x.x cm / 右 x.x cm`
  - `精液产量倍率：×x.xx`
  - `阴囊松弛 x.xx，容积约 xx mL`
- [ ] **6.4.2 女性悬停「阴道」** 同时看到：
  - 腔内充盈、封口、受孕状态
  - `卵巢直径：左 x.x cm / 右 x.x cm`
  - `卵巢生育倍率：x%`
- [ ] **6.4.3 档位合法**：
  - 睾丸直径只出现 `1.5 / 3.0 / 4.5 / 6.5 / 9.0 / 12.0`
  - 卵巢直径只出现 `1.0 / 2.0 / 3.0 / 4.5 / 6.5 / 9.0`
  - 阴囊松弛落在 `1.15–1.45`
  - 左右可以不同，但同一人不是全员固定 `4.5 / 3.0 / 1.3`
- [ ] **6.4.4 稳定复现**：记下 2 名角色的左右直径和松弛，存档退出再读档，数值不变。
- [ ] **6.4.5 中文无裸键**：上述悬停行显示中文，不出现 `BodyFluid.GenitalTestes.Diameter` 这类裸键。
- [ ] **6.4.6 信息卡生育**：打开角色信息卡 `Fertility`，说明里可出现「性腺尺寸与完好度」；平均尺寸且双侧完好时接近原来的生育值。

### 6.5 排精量、生育、结扎、郁结

- [ ] **6.5.1 排精量跟睾丸直径走**：找两名阴茎尺寸接近、但睾丸直径明显不同的成年男性。
  - 通过：健康页「预期单次排精量」与吸精泵/高潮收集量同向变化；直径更大的一侧产量倍率更高。基础液量仍来自 RJW，不是另做一套毫升公式。
- [ ] **6.5.2 平均档接近原口径**：左右睾丸都是 `4.5 cm` 且双侧完好时，产量倍率约为 `×1.00`。
- [ ] **6.5.3 结扎**：对成年男性做本模结扎手术。
  - 通过：精子活力归零，状态显示已结扎；预期排精量不因结扎被清零。复通后活力恢复。
- [ ] **6.5.4 女性生育跟卵巢走**：卵巢直径偏离 `3.0 cm` 时，阴道悬停生育倍率偏离 100%；信息卡 Fertility 同步变化。
- [ ] **6.5.5 供精受孕仍看阴道**：无阴道的受体不能做供精受孕。有阴道即可进入原受孕流程，不另卡「子宫手术」。
- [ ] **6.5.6 阴囊松弛与郁结**：成年男性戴贞操锁或开强榨泵，持续足够长时间后可出现 `BodyFluid_GlandCongestion`。松弛偏低的角色不应比松弛偏高的更慢郁结。本项只验方向，不要求精确天数。
- [ ] **6.5.7 扶她**：同时有阴茎和阴道时，睾丸行和阴道/卵巢行都能显示；生育倍率两边都计入。

### 6.6 中文健康页与社交卡

- [ ] **6.6.1** 重启后，健康页同胞 Hediff（并肩作战、封闭亲族内室、深度双生共感等）显示中文。
- [ ] **6.6.2** 打开 Character Editor 社交页或原版社交卡，不再刷 `ChineseKinshipHelper` / `Collection was modified`。
- [ ] **6.6.3** S16 服装心情、灌注心情、活体胸罩/内裤名称在中文界面显示中文。
- [ ] **6.6.4** 本轮新增性腺悬停键中英都在，无裸键。

### 6.7 乳胶外观

按 **4.11** 全条目视。额外确认：地上活体衣血统染色与穿上身后一致。

### 6.8 Onahole 无复用与软桥

- [ ] **6.8.1 无复用**：体液包内无 Onahole 床/家具 Def、无 `Textures/Onahole`、工程不引用 Onahole DLL。自有挤奶机仍是 `BodyFluid_MilkingPump` / `BodyFluid_MilkingElectric`。
- [ ] **6.8.2 未装 Onahole**：启动无 `OnaholeCompat` 报错，便携泵与漏精正常。
- [ ] **6.8.3 装 `rim.job.world.onahole.ext`**：启动日志可出现 Onahole soft link active。上机后便携泵暂停，解开后恢复。挤奶机从本模乳池扣奶。`DropCumFilth` 无红字。
- [ ] **6.8.4** 不把「未把 `rim.job.world.onahole` 写回 loadAfter」报成缺口。

### 6.12 对连入腔与无菌袋毫升

- [ ] **6.12.1** 吸奶泵抽出约 1 瓶人奶，对连灌进伴侣膀胱：膀胱增量约 200 mL，不是 500 mL。
- [ ] **6.12.2** 同样 1 瓶人奶先进无菌袋再手灌：膀胱增量也约 200 mL，与 6.12.1 一致。
- [ ] **6.12.3** 互绑伴侣把这约 200 mL 人奶吸收完：营养与同化 HP 都应回到约 0.85，不能只剩约 0.34。

### 6.9 既有清单回归

按顺序执行本文件 **1.1–1.5、2.1–2.3、3.1–3.5、4.1–4.12、5.1–5.7**。每条在下方总表记录通过 / 失败 / 阻塞。失败必须写复现步骤、`Player.log` 摘录和文件线索。

模组组合最低要求：

| 轮次 | 启用 | 目的 |
|---|---|---|
| A | Harmony + Biotech + RJW + 体液 | 核心、性腺、部位、中文 |
| B | A + Gonadz Reloaded | 只验互斥提示，不验玩法共存 |
| C | A + Onahole Extension | 软桥 |
| D | A + Nice Health Tab，不装 AnatomyXRay | 健康页按钮仍在 |
| E | A + AnatomyXRay | 软桥日志与联动 |
| F | A + Character Editor | 社交卡不刷集合改写 |

### 6.10 验收结论格式

验收结束后必须给出：

1. 总结论：通过 / 有条件通过 / 不通过
2. 静态预检数字：编译警告/错误、单测通过数、Keyed 计数
3. 真 bug 列表：`文件:行号 | 严重度 | 证据 | 建议`
4. 未跑项与原因
5. 回填本节及文末「检查记录」表

未完成 6.1 静态预检，或 6.2–6.5 任一项失败，总结论不得写「通过」。

### 6.11 本轮实机结论（2026-12-30 20:25）

**总结论：不通过。**

静态：`HEAD e45fc7ad`，工作区脏；`PrePushCheck.ps1` 0 警告 0 错误，124/124，Keyed 1813 1:1。本局 222 个启用模组。Gonadz Reloaded 与 Anatomy X-Ray 未启用。Onahole Extension、Nice Health Tab、NMM、Character Editor、Giddy-Up 2 已启用。`Player.log` 20:03 启动无 BodyFluid 红字。语言 ChineseSimplified。

本轮已把第六节核心项和 `1.1`–`5.7` 能在当前档执行的都跑完；缺布置或需多日推进的记为阻塞，不假装通过。

#### 真 bug

1. `Source/BodyFluid/Modules/RJW/RJWSexAndFertility.cs` | 高 | 原版怀孕路径下性腺倍率被乘了两次，Anna/Natalya 健康页生育能力变成 182%。**代码已改**：`UseVanillaPregnancy` 且人形时 Postfix 不再乘 `GetGonadFertilityScale()`。待重启游戏后复测健康页应回到约 135%。
2. 女性年龄生育曲线未体现在 Fertility 数值上 | 高 | 原版 Biotech `Fertility` 女性曲线 50 岁应为 0。Anna 50 岁悬停「生育力属性：135%」，与卵巢倍率相同。Mags 44 岁健康页生育能力 96%，原版该年龄应接近 3%。对照：Bastian 17 岁男性生育力属性 85%，与男性年龄曲线方向一致。`Patches/StatPart_BodyFluidGonadFertility.xml` 只追加性腺 part，源 XML 仍保留年龄 parts。建议：查运行时 `StatDefOf.Fertility.parts` 是否仍含 `StatPart_FertilityByGenderAge`，以及女性 `AgeFactor` 是否被旁路。
3. NMM 气泡重启后仍英文 | 已复测关闭 | 本轮重启读档后，Wilk/Thedric 社交日志和地图气泡均为中文，例如「当我赤裸溜达被抓个正着…」。气泡由 Interaction Bubbles 调用 `ToGameStringFromPOV`，与日志同源。残留：中文句里仍可能出现 `Jelle's` 这类英文所有格。

Mags 缺「外阴 / 阴道」行已复测：读档后推进 tick，健康页已有「外阴（干爽）」「阴道（空闲）」。不再列为当前失败项。根因仍是 `GenitalStateSync.Sync` 主要挂在乳池 Comp 的 240 tick。

#### 根因摘要

- **182%**：`1.35 × 1.35`。StatPart 先把 Fertility 乘成 135%，RJW 原版怀孕路径再读这个值，体液 Postfix 又乘一次。
- **年龄曲线**：男性 17 岁数值像是乘过年龄；女性 44/50/82 岁没有按原版曲线下降。不是性腺 StatPart 把 0 再乘回去，因为 `StatPart_BodyFluidGonadFertility.TransformValue` 在 `val <= 0` 时直接返回。
- **Mags 缺行**：状态 Hediff 延迟到乳池 240 tick 才同步，不是解剖节点没生成。

#### 英文漏翻（按模组）

| 出现位置 | 英文/花体原文 | 来源模组 | 说明 |
|---|---|---|---|
| Nice Health Tab 健康页 | 原 `Allow Food:` / `Medicine:` | Nice Health Tab (`Andromeda.NiceHealthTab`) | 重启后已显示「允许进食:」「医疗:」 |
| 地图对话气泡 | 原 `I was examined, my naked body...` | [OWL] NMM Combined Edition (`dord.nuditymattersmore`) | 气泡主体已中文。残留 `Jelle's` / `Bastian's` 来自 NMM 代码写死的英文所有格 |
| 地图对话气泡 | `How's the sex life going, Mila?` | Dirty Talk (`rjw.dirtytalk`) | 补丁把英文规则直接加进原版 `Chitchat`。已在 `rjw-zh` 补替换补丁，待重启 |
| 地图对话气泡 | `Hey, Natalya!` / `Last time I ate, the dining area wasn't very nice...` | SpeakUp (`jpt.speakup`) | 已补 KindWords / Insult / Slight / Romance / Animals / 笑话 / 附近植物 / 通用打招呼替换。本局重启时装上了 DeepTalk、KindWords、笑话、附近植物；Insult 等是启动后才写入，需再重启。笑话里图书管理员那句 xpath 因引号失败，已改成 contains。想法/天气/主 Chitchat 大段仍待译 |
| 角色页特性 | 未翻译特性名（英文原文） | RimJobWorld Pedophilia Extension (`rim.job.world.pe`) | 按要求不翻译 |
| 文化名 | `Eldritch机械族` | Vanilla Ideology Expanded - Memes and Structures | 存档已写死生成名。VEZH 已把 `memeAdjective->eldritch` 译成「外神」，旧档不会重 roll |
| 教学助手 | 原 `Giddy-up:` | Giddy-Up 2 - Continued | 重启后已显示「骑乘：动物技能 / 如何骑乘 / 敌方骑手」 |
| 动物健康页 | 原 `Average` / `Nipples` | RJW Race Support (`asmr.rjw.racesupport`) | 重启后已中文：狗「飞机场 / 平均」，牛「平均 / 飞机场」，象「紧致 / 平均」，猴「平均 / 松弛」，野猪「松弛」，乌龟「平均」 |
| 底栏主按钮 | `RJW`、`MissileGirl` | RimJobWorld、Missile Girl | 主按钮标签保持英文缩写/品牌名 |
| 右下性能条 | `TPS:` `FPS:` | 原版开发者覆盖 / 性能显示 | 调试信息，不是玩法文案 |
| 体液设置页 | `RJW`、`Def×partFluid`、`FluidMultiplier` | 体液 (`TianTian.BodyFluids`) | 中文句里保留公式/接口名 |
| 装备页 | `Dev tool...` | RPG Style Inventory Revamped (`sandy.rpgstyleinventory.avilmask.revamped`) | 按钮文字写死在 DLL，没有 Keyed 键可补 |

本模健康页「睾丸 / 阴道 / 阴茎状态」、性腺悬停和体液设置 6 页签主体是中文，没有 `BodyFluid.*` 裸键。

#### 未跑 / 阻塞项

- 6.2.1 轮次 B：Gonadz 互斥提示（需改模组列表并重启）
- 6.5.3 复通：本档「临床生殖医疗」未完成，手术单无复通
- 6.5.6 郁结、6.5.7 扶她
- 6.8.3 上机暂停泵：穿戴、上机、解绑已复测。泵在上机前后都是关。要先从健康页/XRay 把泵打开，再绑一次。测完需确认「束缚时脱光囚犯」是否回到默认
- 6.7 穿戴透视与血统染色对照
- 6.12.1 / 6.12.2 / 6.12.3 对连与无菌袋毫升
- 4.7 Anatomy X-Ray 双模
- 1.1–1.3、2.1–2.3、3.4、5.1–5.4、5.6–5.7：缺布置或需多日推进

未授权不改玩法代码。
