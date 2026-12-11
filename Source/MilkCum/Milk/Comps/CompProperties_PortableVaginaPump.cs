using Verse;

namespace MilkCum.Milk.Comps;

/// <summary>便携吸阴泵属性。按阴道 GirlCum 湿润产能持续装瓶。见 记忆库/逻辑.md §12.17。</summary>
public class CompProperties_PortableVaginaPump : CompProperties
{
	/// <summary>每游戏时基准产液量（再×湿润缩放；默认 3 ≈ 约 8 时/瓶 @湿润25）。</summary>
	public float fluidPerHour = 3f;

	/// <summary>阴道 GirlCum 湿润合计低于此值空吸。</summary>
	public float minFluid = 1f;

	public CompProperties_PortableVaginaPump()
	{
		compClass = typeof(Comp_PortableVaginaPump);
	}
}
