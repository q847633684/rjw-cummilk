# rjw-cummilk Source 参考

## 命名空间与目录对应

| 目录 (Source 下) | 命名空间 |
|------------------|----------|
| MilkCum/Core | MilkCum.Core |
| MilkCum/UI | MilkCum.UI |
| MilkCum/Compat | MilkCum.Compat |
| MilkCum/Milk/Comps | MilkCum.Milk.Comps |
| MilkCum/Milk/Data | MilkCum.Milk.Data |
| MilkCum/Milk/Givers | MilkCum.Milk.Givers |
| MilkCum/Milk/Jobs | MilkCum.Milk.Jobs |
| MilkCum/Milk/Helpers | MilkCum.Milk.Helpers |
| MilkCum/Milk/Thoughts | MilkCum.Milk.Thoughts |
| MilkCum/Milk/HarmonyPatches | MilkCum.Milk.HarmonyPatches |
| MilkCum/Cumpilation/** | `Cumpilation.*`（历史；Def 依赖） |
| MilkCum/RJW | MilkCum.RJW |
| MilkCum/RJW/RjwEx | **rjwex**（例外） |
| MilkCum/ACI/** | MilkCum.ACI.* |
| PipeSystem | MilkCum.PipeSystem（独立 DLL） |

构建：`Source/MilkCum.sln`，`-c 1.7` → `Versions/1.7/Assemblies/MilkCum.dll` + `Versions/1.7/Integrations/PipeSystem/Assemblies/MilkCum_PipeSystem.dll`。

## Harmony Bootstrap 顺序

1. PackageIdAlias（Mod 构造期）
2. `MilkCum.Milk.HarmonyPatches` + `MilkCum.Milk.Comps` 属性补丁；手动 CompMilkable / Ingest / Prolactin
3. `Cumpilation.*` + `CumpilationIntegration.ApplyPatches`
4. `MilkCum.Compat` 属性补丁 + MenstruationCompat / VmeCompat.ApplyPatches
5. `RjwPatchBootstrap`（`MilkCum.RJW` + `rjwex`）
6. `AciPatchBootstrap`（仅 Biotech）
7. `HarmonyPatchSelfCheck.RunAll`

## Helpers 拆分（原 ExtensionHelper）

| 类型 | 职责 |
|------|------|
| PawnMilkQueryExtensions | IsMilkable / MilkDef / MilkAmount / 乳状态查询 |
| MilkPermissionExtensions | 挤奶/吸奶权限与名单 |
| LactationRelationHelper | 伴侣/忙碌判定 |
| NursingSpotHelper | 隐私点与挤奶建筑选取 |
| LactatingStateCache | 泌乳状态缓存 |
| BreastPoolExtensions | 双池容量/流速 |
| PawnBodyUtilExtensions | 部位 / CompMilkCumMilkable / 初乳记忆 |

## MilkCumDefOf 常用项（示例）

- ThingDef: MilkCum_Prolactin, MilkCum_Lucilactin, MilkCum_HumanMilk, MilkCum_MilkingPump, MilkCum_MilkingElectric
- HediffDef: MilkCum_Prolactin_Tolerance, MilkCum_Mastitis, MilkCum_LactatingGain 等
- JobDef: MilkCum_InjectLactatingDrug, MilkCum_ForcedBreastfeed, MilkCum_ActiveSuckle

## 翻译与 Lang

- Keyed: English + ChineseSimplified 同步。
- ACI Keyed 前缀保持 `ACI.`（代码 `StringRepository`）。

## 设置与 Scribe 键

- 前缀 `"MilkCum.XXX"`；月经同步：`MilkCum.EnableMenstruationWashCumflationDrain`、`MilkCum.EnableDeflateDrainMenstrualCums`。

## Docs

- 兼容/目录边界：`协同工作/记忆库/兼容.md`；参数：`协同工作/记忆库/参数.md`；逻辑：`协同工作/记忆库/逻辑.md`。
- 代码入口：`协同工作/记忆库/要点.md` 的「代码位置」表。
