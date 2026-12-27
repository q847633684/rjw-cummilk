# 美术与贴图挂起清单（ART_BACKLOG）

> 本清单承接原 `01-总待办与执行顺序.md` 中挂起的 `16.7–16.20`、`16.22` 及原 `要点.md` 的贴图 backlog。
> 纳米衣全包对照说明保留在 `协同工作/图库/纳米衣贴图/说明.md`；生成脚本见 `tools/generate_*.py`。

## 一、待重绘 / 补图挂起项（15 项）

- [ ] **16.7 [P2] 吸奶垫穿戴图不随胸围变化** — `Textures/Things/Item/Apparel/MilkCum_NursingPad.png`、`Textures/Things/Pawn/Humanlike/Apparel/NursingPad/`。物品图 `128×128` 角落带浅灰不透明底；穿戴无体型和胸围档。验收：Female/Thin/Fat 0–6 号胸贴合，干湿两套齐全，物品图透明底。
- [ ] **16.8 [P2] 乳饰穿戴图不随胸围变化** — `Textures/Things/Pawn/Humanlike/Apparel/{NippleRing,NipplePastie,NippleClamp,NippleBarbell,NippleVibrator}/`。验收：五件乳饰在 Female/Thin/Fat 0–6 号胸落在乳头上。
- [ ] **16.9 [P2] 乳饰物品图带深色方底** — `Textures/Things/Item/Apparel/MilkCum_Nipple{Ring,Pastie,Clamp,Barbell,Vibrator}.png`。验收：五件均为透明底。
- [ ] **16.10 [P2] 吸水内裤穿戴图和物品图不合格** — `Textures/Things/Pawn/Humanlike/Apparel/AbsorbentBriefs/`、`Textures/Things/Item/Apparel/MilkCum_AbsorbentUnderwear.png`。验收：穿戴落在胯位，物品图透明底。
- [ ] **16.11 [P2] 肛塞穿戴图错位或空白** — `Integrations/RjwExBondage/Textures/Items/Plugs/`。S/M/L 偏左上角；可膨胀肛塞正侧面空白。验收：S/M/L 三向落肛位，可膨胀三向可见。
- [ ] **16.12 [P2] Fat 体型纳米衣、袍、束带、避孕套腰带是空图** — `Textures/Things/Pawn/Humanlike/Apparel/{MilkCum_NanoSuit,MilkCum_NanoRobe,MilkCum_NanoHarness,MilkCum_CondomBelt}/*_Fat_*`。验收：Fat 穿戴可见不再空白。
- [ ] **16.13 [P2] 导尿管没有穿戴图** — `Defs/ThingDefs/Apparel_Catheter.xml`、`Textures/Things/Item/Apparel/MilkCum_Catheter.png`。验收：补南/东/北穿戴图并接 Def，物品图透明底。
- [ ] **16.14 [P2] 刺激蕾丝文胸穿戴借用吸奶垫** — `Defs/ThingDefs/Apparel_FluidCare.xml`、`Textures/Things/Item/Apparel/MilkCum_LactationStimBra.png`。验收：独立文胸穿戴图，物品图透明底。
- [ ] **16.15 [P2] 湿痕不随胸围变化** — `Textures/Things/Pawn/Humanlike/Apparel/WetStain/`（`MilkCumMapVisualHelper` 与 `NiceHealthTabDollOverlay` 共用）。验收：按身体与胸围档贴合乳房。
- [ ] **16.16 [P2] KCD 穿刺饰品物品图是灰蓝方块** — `Integrations/KCD/Textures/Things/Item/KCD_Jewelry.png` 及根 `Textures/Things/Item/KCD_Jewelry.png`。十件共用一张。验收：按种类区分，透明底。
- [ ] **16.17 [P2] 催乳素堆叠图 `_b` 与 `_c` 相同** — `Textures/Things/Item/Ingestible/Prolactin/`。验收：`_a` / `_b` / `_c` 三档可区分。
- [ ] **16.18 [P2] 性爱机 X 光道具是两个白圆** — `Integrations/RimworldAnimations/Textures/AnimationProps/Xray/MilkCum_FMXray_north.png`（且当前工单未触发 `MilkCum_Animation_FM_RideLoop`）。验收：可看出插入，按需接入动画。
- [ ] **16.19 [P2] 放气允许图标不合格且已无引用** — `Textures/UI/{DeflateAllowed,DeflateForbidden,Plug}.png`。验收：重画或清理废弃文件。
- [ ] **16.20 [P2] X 光阴道性交插入/拔出双层拆层穿模** — 当前已恢复静态一体图 `XRay_Pelvis_Female_SexVaginal_Cutout.png`（零黑洞零穿模）。未来如需插入动画，改用专业分层重绘或逐帧序列图。
- [ ] **16.22 [P2] X-Ray 剩余未生成状态图与外部体液/设备贴图** — 见下方「二、X-Ray 主图缺失」「三、X-Ray Overlays 覆盖贴图缺失」「四、月经系统全功能动图与可视化对齐清单」。

## 二、X-Ray 主图缺失（高优先级，4 项）

- [ ] **女性肛交**：`Textures/UI/XRay/XRay_Pelvis_Female_SexAnal_Cutout.png`（若做 V2 动态，则补 `Assets/XRayV2/Frames/AnalF_00..23.png`）
- [ ] **男性肛交**：`Textures/UI/XRay/XRay_Pelvis_Male_SexAnal_Cutout.png`（若做 V2 动态，则补 `Assets/XRayV2/Frames/AnalM_00..23.png`）
- [ ] **男性勃起 / 射精**：`Textures/UI/XRay/XRay_Pelvis_Male_ErectEjac_Cutout.png`
- [ ] **女性阴道性交 + 充盈**：`Textures/UI/XRay/XRay_Pelvis_Female_SexVaginalInflated_Cutout.png`

## 三、X-Ray Overlays 覆盖贴图缺失（16 项，已全部移除 C# 程序画兜底）

路径：`Textures/UI/XRay/Overlays/`（当前空目录，放同名透明底 PNG 即可自动生效，缺图保持 `null` 不再画简笔画）：

**4 张纯空缺（无 C# 兜底）：**
- [ ] `Overlay_Hymen.png`（处女膜）
- [ ] `Overlay_Parasite.png`（子宫寄生虫）
- [ ] `Overlay_CondomBulb.png`（避孕套储精囊）
- [ ] `Overlay_NippleScar.png`（乳头闭锁疤痕）

**12 张去程序画待补：**
- [ ] `Overlay_AnalPlug.png`（肛塞）
- [ ] `Overlay_VaginalPlug.png`（阴道塞）
- [ ] `Overlay_Vibrator.png`（震动棒）
- [ ] `Overlay_FoleyBalloon.png`（导尿管球囊）
- [ ] `Overlay_BreastPump_L.png` / `Overlay_BreastPump_R.png`（吸乳泵喇叭罩左/右）
- [ ] `Overlay_NippleRing.png`（乳环 / 乳夹）
- [ ] `Overlay_NursingPad.png`（溢乳垫）
- [ ] `Overlay_CumPump_Sleeve.png`（吸精泵套筒）
- [ ] `Overlay_VaginaPump_Cup.png`（吸阴泵钟罩）
- [ ] `Overlay_VasectomyClamp.png`（结扎夹）
- [ ] `UI_TaijiMedallion.png`（NHT 左下太极微章；补图前临时显示 `☯` 文字框）

## 四、月经系统（RJW Menstruation 1.7）全功能动图与可视化对齐清单（美术资产）

对照本地 `rjw_menstruation` 1.7 与 `rjw-menstruation-resources` 盘点，以下动图/贴图需逐项补齐或走软桥复用：

- [ ] **1. 月经周期与卵巢**：经期子宫出血/内膜脱落动图与底图（对应 `Womb_Bleeding`）、卵巢周期 3 态（静息 / 滤泡成熟 / 排卵破口，对应 `Ovary_00..02`）。
- [ ] **2. 排卵 → 受精 → 着床动画**：排卵卵子（`Egg`）、精子受精 3 帧动图（`Egg_Fertilizing_00..02`）、受精卵分裂 3 阶段（`Egg_Fertilized_00..02`）、单/多胎着床（`Womb_Implanted` / `Multiplet_2..5`）。
- [ ] **3. 妊娠发育动态与多胎/异种**：人类孕期胎动/心搏呼吸动效与临产宫缩入盆态；多胞胎（2–5 胎）孕期贴图（对应 `Fetus_Default00..05_Multiplet_2`）；异种/动物/机械/植物/真菌/史莱姆/杂交胎儿与流产失败态（可配合 `XRayOverlayDef` 或软桥复用对方 `Fetus/*`）。
- [ ] **4. 虫卵寄生多阶段动图**：大卵 3 档（`Womb_Egged_L00..02`）、小卵 5 档（`Womb_Egged_S00..04`）、塞满 5 档（`Womb_Egged_Stuffed_00..04`）及蠕动动画。
- [ ] **5. 乳房周期与形态联动**：孕期乳晕变深扩大（5 档，`Areola00..04`）、乳头形态变化（4 档，`Nipple00..03`）、仿生胸 X-Ray 切面（`Breasts_Artificial`）、多乳头奶牛胸切面（`Breasts_Udder`）。
- [ ] **6. 仿生骨盆与扩张视觉**：仿生阴道/肛门/子宫 X-Ray 切面与松紧扩张度反馈（对应 `Vagina00..05`、`Anal00..05`、`Bionic*`）。

## 五、已归档结论（自原 `要点.md` 迁入）

- **已完成**：`Textures/UI/XRay/UI_Thumb_BreastsFront.png`（由 `协同工作/RawXRay/正面双侧G罩杯解刨图.jpeg` 去白底裁制，256×256 透明 RGBA PNG）、基因独立图标、`MilkCum_Lecithin` / `MilkCum_Galactogogues`、`MilkCum_LubricantGel` / `MilkCum_GirlCumScent`、`MilkCum_HumanMilkFilth`、职位 `MilkCum_WetNurse`/`MilkCum_Milker`、雕塑舱三周期 Gizmo、`Cumpilation_Sluggerdrop`/`Slugmorpher`/`SlugFilth`、`MilkCum_MastitisSalve`、SAR PM/VM 阴部档。
- **后置（Later）**：堆叠 b/c、家具规格细化、SABPE 7–10。
- **明确跳过（Skip）**：组合泵 `MilkCum_*ComboPump`（已删除）、PM 胸围 `Female_0..6`、泵改回细背带/harness、SAR 硬依赖、Male/Hulk 胸围档。
