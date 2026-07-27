using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Fluids.Shared.Utils;

/// <summary>
/// 内部奶品质 0..1 → 原版 <see cref="QualityCategory"/> 映射（可选开关）。
/// 见 记忆库/design/奶瓶品质与QualityCategory.md
/// </summary>
public static class MilkQualityCategoryUtility
{
	/// <summary>
	/// 映射表（左闭右开，末档含 1）：
	/// [0, 0.15) Awful · [0.15, 0.30) Poor · [0.30, 0.50) Normal ·
	/// [0.50, 0.70) Good · [0.70, 0.85) Excellent · [0.85, 0.95) Masterwork · [0.95, 1] Legendary
	/// </summary>
	public static QualityCategory FromInternal(float quality01)
	{
		float q = Mathf.Clamp01(quality01);
		if (q < 0.15f) return QualityCategory.Awful;
		if (q < 0.30f) return QualityCategory.Poor;
		if (q < 0.50f) return QualityCategory.Normal;
		if (q < 0.70f) return QualityCategory.Good;
		if (q < 0.85f) return QualityCategory.Excellent;
		if (q < 0.95f) return QualityCategory.Masterwork;
		return QualityCategory.Legendary;
	}

	/// <summary>若 Thing 带 CompQuality 且开关开启，按内部品质写入原版档位。</summary>
	public static void TryApplyVanillaQuality(Thing thing, float quality01)
	{
		if (thing == null || !MilkCum.Core.Settings.MilkCumSettings.mapBottleQualityToVanilla)
			return;
		CompQuality comp = thing.TryGetComp<CompQuality>();
		if (comp == null)
			return;
		comp.SetQuality(FromInternal(quality01), ArtGenerationContext.Outsider);
	}
}
