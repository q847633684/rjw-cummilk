using Verse;

namespace MilkCum.Milk.Comps;

/// <summary>便携吸精泵属性。见 记忆库/逻辑.md §12.17。</summary>
public class CompProperties_PortableCumPump : CompProperties
{
	/// <summary>每游戏时抽取的 Cumflation Severity（默认 0.08 ≈ 与桶泄同量级）。</summary>
	public float severityPerHour = 0.08f;

	/// <summary>Severity 低于此值不抽（空吸）。</summary>
	public float minSeverity = 0.02f;

	public CompProperties_PortableCumPump()
	{
		compClass = typeof(Comp_PortableCumPump);
	}
}
