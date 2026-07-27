using Verse;

namespace MilkCum.Fluids.Lactation.Data;

/// <summary>产主通道总闸（存于 Comp）。名单与默认见指定窗 / MilkPermissionExtensions。见 记忆库/design/权限系统收敛方案.md</summary>
public class MilkSettings : IExposable
{
	/// <summary>允许自己手挤。</summary>
	public bool allowMilkingSelf = true;
	/// <summary>允许自己机器挤（台/管道等）。</summary>
	public bool allowMachineMilkingSelf = true;
	/// <summary>允许自己食用产出的奶/精液制品。</summary>
	public bool allowSelfConsumeProducts = true;
	/// <summary>允许对 Baby / 配偶直接吸（通道总闸）。</summary>
	public bool allowBreastFeeding = true;
	/// <summary>允许成年非亲属直接吸。</summary>
	public bool allowBreastFeedingAdult = false;
	/// <summary>允许被哺乳。</summary>
	public bool canBeFed = true;
	/// <summary>本产主是否允许他婴紧急代哺（指定总闸，默认关）。</summary>
	public bool enableEmergencyOtherInfantNursing = false;

	public void ExposeData()
	{
		Scribe_Values.Look(ref allowMilkingSelf, "allowMilkingSelf", true, false);
		Scribe_Values.Look(ref allowMachineMilkingSelf, "allowMachineMilkingSelf", true, false);
		Scribe_Values.Look(ref allowSelfConsumeProducts, "allowSelfConsumeProducts", true, false);
		Scribe_Values.Look(ref allowBreastFeeding, "allowBreastFeeding", true, false);
		Scribe_Values.Look(ref allowBreastFeedingAdult, "allowBreastFeedingAdult", false, false);
		Scribe_Values.Look(ref canBeFed, "canBeFed", true, false);
		Scribe_Values.Look(ref enableEmergencyOtherInfantNursing, "enableEmergencyOtherInfantNursing", false, false);
	}

	public MilkSettings Copy()
	{
		return new MilkSettings
		{
			allowMilkingSelf = allowMilkingSelf,
			allowMachineMilkingSelf = allowMachineMilkingSelf,
			allowSelfConsumeProducts = allowSelfConsumeProducts,
			allowBreastFeeding = allowBreastFeeding,
			allowBreastFeedingAdult = allowBreastFeedingAdult,
			canBeFed = canBeFed,
			enableEmergencyOtherInfantNursing = enableEmergencyOtherInfantNursing
		};
	}
}
