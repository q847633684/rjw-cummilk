# Unleashed Gastronomy（可选）

`packageId`: `rjw.unleashed.gastronomy`

LoadFolders：`IfModActive="rjw.unleashed.gastronomy"` 时加载本目录。

| 内容 | 作用 |
|------|------|
| `Defs/Items_Humilk.xml` | 补对方因 `MayRequire="rjw.milk.humanoid"` 未加载的粉末/炼乳（同名 Def，贴图用对方路径） |
| `Defs/Recipes_Humilk.xml` | 粉末/炼乳/复水配方；复水产物为 `EM_HumanMilk` |
| `Patches/PemmicanCondensed.xml` | Pemmican 过滤补回炼乳 |

分类白名单（`EM_HumanMilk` → `RJW_Gastronomy_Humilk`）在主包 `Patches/Integrations.xml`（`MayRequire` gastronomy）。
