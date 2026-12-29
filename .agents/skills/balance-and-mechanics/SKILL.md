---
name: balance-and-mechanics
description: Audit or modify rjw-cummilk gameplay mechanics, formulas, lactation pool math, fluid ml conversions, drugs, settings, and vanilla/RJW ownership boundaries. Use when changing numbers, formulas, Hediff/Thought effects, or BodyFluidSettings.
---

# 数值、公式与机制核对规范（rjw-cummilk）

涉及数值、公式、药品、设置项或原版/RJW 机制边界时使用本 Skill。**只打开与当前改动直接相关的一份参考文档，勿通读。**

## 1. 专题参考文档精准索引（真源在 `docs/reference/`）

| 要改 / 核对什么 | 只读这一份 |
|---|---|
| U、Severity、双池、进水、回乳、选侧、炎症公式 | `docs/reference/lactation-math.md` |
| `BodyFluidSettings` 参数与预设影响 | `docs/reference/settings-params.md` |
| 原版 / RJW 已接管量（只读/挂接，禁重算） | `docs/reference/vanilla-rjw-owned.md` |
| 药品 `ThingDef` 字段与剂量扩展 | `docs/reference/drugs.md` |
| 6 真实部位 + `AnatomyNodeDef` + 三模块权限 | `docs/reference/permissions-and-anatomy.md` |
| 池/营养/管道/床边站/称谓/玩法切片设计决定 | `docs/reference/mechanics-notes.md` |
| 外部 Mod 兼容边界与目录落位 | `docs/reference/mod-compat.md` |

## 2. 核心数值不变量（改前必查）

1. **乳池唯一主库与营养 1:1**：左右乳池是唯一主库，`Charge` 仅为单向只读镜像；1 池单位 = 1 件奶 = 该奶 `CachedNutrition`（人奶默认 `0.85`）。
2. **统一体液 `mL` 与 `1:1:1` 同化口径**：
   - `1 瓶奶 (HumanMilk) = 500 mL`
   - `1 单位精液 (Cum) = 10 mL`
   - `1 单位高潮液 (GirlCum) = 5 mL`
   - `1 乳胶原液 = 250 mL`
   - **`1 真实营养 = 1 同化 HP = 1 活性衣耐久`**（常规磨损维修与同化供能已拆开）。
   - 互绑导尿管对连只吸收**对方**液体，禁止吸收自身液体。
3. **纯计算隔离**：核心公式放入 `Source/BodyFluid/Milk/Data/`，保持零 RimWorld 运行时状态依赖，以便 `BodyFluid.Tests` 直接单测。
4. **成瘾/耐受/恢复**：成瘾概率、化学需求升降、耐受日衰减由原版 XML 接管，禁止在 C# 重复实现。

## 3. 审核与修改闭环

1. **确定范围**：单流程（如双池进水 / 乳腺炎判定）或跨模块（设置 → 公式 → Hediff / Job）。
2. **对照核验**：
   - 检查边界与零值：除零、空引用、`Severity` / `Clamp` 范围、整数溢出。
   - 检查数据流：`BodyFluidSettings` → `Milk/Data` → `Comp` / `Harmony`，读写是否同源。
   - 发现代码与文档冲突时，**先明确哪边过时**，再同步更新代码或对应那一份 `docs/reference/*.md`。
3. **验证输出**：
   - 必跑 `dotnet test Source/BodyFluid.Tests/BodyFluid.Tests.csproj -c 1.7`。
   - 若为优化/扩展建议，按「优化 / 扩展 / 建议」分块列出难度（小/中/大）、优先级（高/中/低）与改动文件；禁止建议 Won't-Do 或旧档迁移。
