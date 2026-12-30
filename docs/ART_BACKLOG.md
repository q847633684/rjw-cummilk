# 美术与贴图挂起清单（ART_BACKLOG）

> 本清单承接原 `01-总待办与执行顺序.md` 中挂起的 `16.7–16.19` 及原 `要点.md` 的体液本体贴图 backlog。
> X-Ray 2.0 美术与解剖资产已全部迁出至独立模组 `../rjw-anatomy-xray/docs/XRAYV2_MASTER_PLAN.md`。
> 纳米衣全包对照说明保留在 `协同工作/图库/纳米衣贴图/说明.md`；生成脚本见 `tools/generate_*.py`。

## 一、待重绘 / 补图挂起项（13 项）

- [ ] **16.7 [P2] 吸奶垫穿戴图不随胸围变化** — `Textures/Things/Item/Apparel/BodyFluid_NursingPad.png`、`Textures/Things/Pawn/Humanlike/Apparel/NursingPad/`。物品图 `128×128` 角落带浅灰不透明底；穿戴无体型和胸围档。验收：Female/Thin/Fat 0–6 号胸贴合，干湿两套齐全，物品图透明底。
- [ ] **16.8 [P2] 乳饰穿戴图不随胸围变化** — `Textures/Things/Pawn/Humanlike/Apparel/{NippleRing,NipplePastie,NippleClamp,NippleBarbell,NippleVibrator}/`。验收：五件乳饰在 Female/Thin/Fat 0–6 号胸落在乳头上。
- [ ] **16.9 [P2] 乳饰物品图带深色方底** — `Textures/Things/Item/Apparel/BodyFluid_Nipple{Ring,Pastie,Clamp,Barbell,Vibrator}.png`。验收：五件均为透明底。
- [ ] **16.10 [P2] 吸水内裤穿戴图和物品图不合格** — `Textures/Things/Pawn/Humanlike/Apparel/AbsorbentBriefs/`、`Textures/Things/Item/Apparel/BodyFluid_AbsorbentUnderwear.png`。验收：穿戴落在胯位，物品图透明底。
- [ ] **16.11 [P2] 肛塞穿戴图错位或空白** — `Integrations/RjwExBondage/Textures/Items/Plugs/`。S/M/L 偏左上角；可膨胀肛塞正侧面空白。验收：S/M/L 三向落肛位，可膨胀三向可见。
- [ ] **16.12 [P2] Fat 体型纳米衣、袍、束带、避孕套腰带是空图** — `Textures/Things/Pawn/Humanlike/Apparel/{BodyFluid_NanoSuit,BodyFluid_NanoRobe,BodyFluid_NanoHarness,BodyFluid_CondomBelt}/*_Fat_*`。验收：Fat 穿戴可见不再空白。
- [ ] **16.13 [P2] 导尿管没有穿戴图** — `Defs/ThingDefs/Apparel_Catheter.xml`、`Textures/Things/Item/Apparel/BodyFluid_Catheter.png`。验收：补南/东/北穿戴图并接 Def，物品图透明底。
- [ ] **16.14 [P2] 刺激蕾丝文胸穿戴借用吸奶垫** — `Defs/ThingDefs/Apparel_FluidCare.xml`、`Textures/Things/Item/Apparel/BodyFluid_LactationStimBra.png`。验收：独立文胸穿戴图，物品图透明底。
- [ ] **16.15 [P2] 湿痕不随胸围变化** — `Textures/Things/Pawn/Humanlike/Apparel/WetStain/`（`BodyFluidMapVisualHelper` 与 `NiceHealthTabDollOverlay` 共用）。验收：按身体与胸围档贴合乳房。
- [ ] **16.16 [P2] KCD 穿刺饰品物品图是灰蓝方块** — `Integrations/KCD/Textures/Things/Item/KCD_Jewelry.png` 及根 `Textures/Things/Item/KCD_Jewelry.png`。十件共用一张。验收：按种类区分，透明底。
- [ ] **16.17 [P2] 催乳素堆叠图 `_b` 与 `_c` 相同** — `Textures/Things/Item/Ingestible/Prolactin/`。验收：`_a` / `_b` / `_c` 三档可区分。
- [ ] **16.18 [P2] 性爱机 X 光道具是两个白圆** — `Integrations/RimworldAnimations/Textures/AnimationProps/Xray/BodyFluid_FMXray_north.png`（且当前工单未触发 `BodyFluid_Animation_FM_RideLoop`）。验收：可看出插入，按需接入动画。
- [ ] **16.19 [P2] 放气允许图标不合格且已无引用** — `Textures/UI/{DeflateAllowed,DeflateForbidden,Plug}.png`。验收：重画或清理废弃文件。
- [ ] **16.20 [P2] `RDF_Dollsuit` SAR 分部位图去重** — `Mods/SizedApparel/Textures/SizedApparel/ApparelBodyParts/RDF_Dollsuit/` 现有 1293 张 / 5.04 MB，MD5 仅 515 张唯一；约 650 张为 1096 字节占位图（多为未使用的生殖器档）。验收：实机确认人偶服胸围/体型/朝向仍贴合后，再删重复与空占位，不先动 `Base_*` 与有效 `Breasts_*`/`Nipples_*`。

## 二、已归档结论（自原 `要点.md` 迁入）

- **已完成**：基因独立图标、`BodyFluid_Lecithin` / `BodyFluid_Galactogogues`、`BodyFluid_LubricantGel` / `BodyFluid_GirlCumScent`、`BodyFluid_HumanMilkFilth`、职位 `BodyFluid_WetNurse`/`BodyFluid_Milker`、雕塑舱三周期 Gizmo、`Cumpilation_Sluggerdrop`/`Slugmorpher`/`SlugFilth`、`BodyFluid_MastitisSalve`、SAR PM/VM 阴部档。
- **后置（Later）**：堆叠 b/c、家具规格细化、SABPE 7–10。
- **明确跳过（Skip）**：组合泵 `BodyFluid_*ComboPump`（已删除）、PM 胸围 `Female_0..6`、泵改回细背带/harness、SAR 硬依赖、Male/Hulk 胸围档。
