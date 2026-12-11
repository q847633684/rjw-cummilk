using Verse;

namespace MilkCum.RJW;

/// <summary>假阳具工位 Def 扩展（替代 rjw-ex 自定义 ThingDef 字段）。</summary>
public class FuckMachineProps : DefModExtension
{
	public bool forced;
	public bool allowIntensityGizmo;
	public bool powered;
	/// <summary>会话结束从 Cumflation/高潮收精进建筑储位（自动椅）。</summary>
	public bool collectCumToTank;
	public float quality = 1f;
	public float height = 0.12f;
	public float amplitude = 0.08f;
	public bool vertical = true;
}
