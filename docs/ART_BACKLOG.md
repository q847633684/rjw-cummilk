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

## 二、X-Ray 主图缺失（待精细轮廓蒙版重绘或手绘源图，4 项）

> 注：本轮已严格自检拦截并清理 `FLUX.1-Kontext`（安全软化/畸变）与矩形遮罩 SDXL Inpaint（拼缝明显）的残次稿，仓库中**未保留任何不合格图**；后续需基于精确器官轮廓蒙版或 `协同工作/RawXRay/` 源图精修。

- [ ] **女性肛交**：`Textures/UI/XRay/XRay_Pelvis_Female_SexAnal_Cutout.png`（若做 V2 动态，则补 `Assets/XRayV2/Frames/AnalF_00..23.png`）
- [ ] **男性肛交**：`Textures/UI/XRay/XRay_Pelvis_Male_SexAnal_Cutout.png`（若做 V2 动态，则补 `Assets/XRayV2/Frames/AnalM_00..23.png`）
- [ ] **男性勃起 / 射精**：`Textures/UI/XRay/XRay_Pelvis_Male_ErectEjac_Cutout.png`
- [ ] **女性阴道性交 + 充盈**：`Textures/UI/XRay/XRay_Pelvis_Female_SexVaginalInflated_Cutout.png`

## 三、X-Ray Overlays 覆盖贴图（16 / 16 已全部通过审查入库 ✅）

路径：`Textures/UI/XRay/Overlays/`（全部透明底 RGBA，零 C# 程序画兜底）：
- [x] `Overlay_AnalPlug.png`（ComfyUI FLUX.1 + RMBG-2.0 + `atlas_grade`）
- [x] `Overlay_VaginalPlug.png`（**Blender 5.3** Subsurf 3 + Freestyle 医学墨线半透明渲染）
- [x] `Overlay_Vibrator.png`（ComfyUI 重绘版：含内部马达线圈透视）
- [x] `Overlay_FoleyBalloon.png`
- [x] `Overlay_BreastPump_L.png` / `Overlay_BreastPump_R.png`（左右严格镜像对称）
- [x] `Overlay_NippleRing.png`
- [x] `Overlay_NursingPad.png`
- [x] `Overlay_CumPump_Sleeve.png`
- [x] `Overlay_VaginaPump_Cup.png`（**Blender 5.3** Subsurf 3 + Freestyle 半透明玻璃钟罩）
- [x] `Overlay_VasectomyClamp.png`
- [x] `Overlay_Hymen.png`（ComfyUI 重绘版：有机黏膜褶皱）
- [x] `Overlay_Parasite.png`
- [x] `Overlay_CondomBulb.png`（**Blender 5.3** Subsurf 3 + Freestyle 半透明乳胶储精囊）
- [x] `Overlay_NippleScar.png`
- [x] `UI_TaijiMedallion.png`（ComfyUI 重绘版：经典 S 形阴阳生物太极微章）

## 四、月经系统全功能动图与特色医学图谱（0 软桥复用，核心 28 张已入库 ✅）

- [x] **1. 月经周期与卵巢（`Textures/UI/XRay/Menstruation/`）**：`Ovary_00.png`（**Blender 5.3** 水平卵巢+静息滤泡）、`Ovary_01.png`（成熟滤泡）、`Ovary_02.png`（排卵破口）、`Womb_Bleeding_Overlay.png`（经期出血叠加层）。
- [x] **2. 排卵 → 受精 3 帧 → 分裂 3 阶段 → 着床（`Textures/UI/XRay/Menstruation/`）**：`Egg_Ovum.png`、`Egg_Fertilizing_00..02.png`（3 FPS 动态循环）、`Egg_Fertilized_00..02.png`（2细胞/4细胞/16细胞桑椹囊胚）、`Egg_Implanted.png`。
- [x] **3. 虫卵寄生 4 档渐进（`Textures/UI/XRay/Menstruation/`）**：`Insect_Egged_00..03.png`。
- [x] **4. 双胎 / 临产 / 非人胚胎（`Textures/UI/XRay/Fetus/`）**：`Fetus_Twins_Early.png`、`Fetus_Twins_Mid.png`、`Fetus_Twins_Late.png`、`Fetus_Labor_Engaged.png`、`Fetus_Canine.png`、`Fetus_Feline.png`、`Fetus_Bovine.png`、`Fetus_Insect.png`、`Fetus_Mechanoid.png`、`Fetus_Slime.png`。
- [x] **5. 仿生乳腺切面（`Textures/UI/XRay/`）**：`XRay_Mammary_Bionic_Cutout_L.png` / `XRay_Mammary_Bionic_Cutout_R.png`（外底精确对齐 `#10141B`）。
- [x] **6. X-Ray 2.0 核心医学图谱资产（`Assets/XRayV2/`，2026-12-28 完成 ✅）**：基于免费 `Z-Anatomy + HuBMAP HRA（CC-BY 4.0）` 3D 真剖面锁位与 Mask ＋ Netter/Thieme 2D 医学图谱精绘混合管线，已全量升级 `Mammary/`（`Breast_Front` + 13 档罩杯/胸型 + `anchors_nipple.json`）、`Pelvis/`（15 档女性 + 10 档男性 + `Futa_Base` + Growth）、`Head/`（`Head_Side` + Mask + Growth）。
- [ ] **7. 可选扩展（后续按需增补）**：孕期乳晕/乳头 5 档变化、多乳头奶牛胸（Udder）切面、仿生骨盆/阴道/肛门独立切面及更多种族专属胚胎。

## 五、已归档结论（自原 `要点.md` 迁入）

- **已完成**：`Textures/UI/XRay/UI_Thumb_BreastsFront.png`（由 `协同工作/RawXRay/正面双侧G罩杯解刨图.jpeg` 去白底裁制，256×256 透明 RGBA PNG）、基因独立图标、`MilkCum_Lecithin` / `MilkCum_Galactogogues`、`MilkCum_LubricantGel` / `MilkCum_GirlCumScent`、`MilkCum_HumanMilkFilth`、职位 `MilkCum_WetNurse`/`MilkCum_Milker`、雕塑舱三周期 Gizmo、`Cumpilation_Sluggerdrop`/`Slugmorpher`/`SlugFilth`、`MilkCum_MastitisSalve`、SAR PM/VM 阴部档。
- **后置（Later）**：堆叠 b/c、家具规格细化、SABPE 7–10。
- **明确跳过（Skip）**：组合泵 `MilkCum_*ComboPump`（已删除）、PM 胸围 `Female_0..6`、泵改回细背带/harness、SAR 硬依赖、Male/Hulk 胸围档。
