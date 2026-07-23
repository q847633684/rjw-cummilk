using Verse;

namespace MilkCum.Core.Settings;

/// <summary>伦理/代哺/初乳等设置（ADR-009/010）。</summary>
internal partial class MilkCumSettings
{
	/// <summary>他婴紧急直接吸（ADR-009）。默认开。</summary>
	public static bool enableEmergencyOtherInfantNursing = true;
	/// <summary>紧急吸成功后冷却（游戏小时）。</summary>
	public static int emergencyNursingCooldownHours = 6;

	/// <summary>湿妈/代哺：自由殖民者婴可吸任意自由殖民者产主（须产主允许哺乳婴儿）。默认关。</summary>
	public static bool enableWetNurseSurrogacy;

	/// <summary>哺乳时旁观成人 → 产主心情（公开 vs 私密）。默认开。</summary>
	public static bool enableNursingPrivacyMood = true;

	/// <summary>挤奶时旁观成人 → 产主心情（公开 vs 私密）。默认开。</summary>
	public static bool enableMilkingPrivacyMood = true;

	/// <summary>初乳窗口（游戏日）。</summary>
	public static float colostrumDurationDays = 1.5f;
	/// <summary>初乳期瓶品质加成（加到 0～1 品质上后钳制）。</summary>
	public static float colostrumQualityBonus = 0.15f;

	internal static void ExposeEthicsData()
	{
		Scribe_Values.Look(ref enableEmergencyOtherInfantNursing, "MC2.EM.EnableEmergencyOtherInfantNursing", true);
		Scribe_Values.Look(ref emergencyNursingCooldownHours, "MC2.EM.EmergencyNursingCooldownHours", 6);
		Scribe_Values.Look(ref enableWetNurseSurrogacy, "MC2.EM.EnableWetNurseSurrogacy", false);
		Scribe_Values.Look(ref enableNursingPrivacyMood, "MC2.EM.EnableNursingPrivacyMood", true);
		Scribe_Values.Look(ref enableMilkingPrivacyMood, "MC2.EM.EnableMilkingPrivacyMood", true);
		Scribe_Values.Look(ref colostrumDurationDays, "MC2.EM.ColostrumDurationDays", 1.5f);
		Scribe_Values.Look(ref colostrumQualityBonus, "MC2.EM.ColostrumQualityBonus", 0.15f);
	}
}
