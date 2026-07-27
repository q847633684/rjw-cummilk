using Verse;

namespace MilkCum.Core.Settings;

/// <summary>伦理/初乳等（紧急代哺总闸在产主 MilkSettings；湿妈已删除）。</summary>
internal partial class MilkCumSettings
{
	/// <summary>紧急吸成功后冷却（游戏小时）。</summary>
	public static int emergencyNursingCooldownHours = 6;

	/// <summary>哺乳时旁观成人 → 产主心情。</summary>
	public static bool enableNursingPrivacyMood = true;

	/// <summary>挤奶时旁观成人 → 产主心情。</summary>
	public static bool enableMilkingPrivacyMood = true;

	/// <summary>初乳窗口（游戏日）。</summary>
	public static float colostrumDurationDays = 1.5f;
	/// <summary>初乳期瓶品质加成。</summary>
	public static float colostrumQualityBonus = 0.15f;

	internal static void ExposeEthicsData()
	{
		Scribe_Values.Look(ref emergencyNursingCooldownHours, "MC2.EM.EmergencyNursingCooldownHours", 6);
		Scribe_Values.Look(ref enableNursingPrivacyMood, "MC2.EM.EnableNursingPrivacyMood", true);
		Scribe_Values.Look(ref enableMilkingPrivacyMood, "MC2.EM.EnableMilkingPrivacyMood", true);
		Scribe_Values.Look(ref colostrumDurationDays, "MC2.EM.ColostrumDurationDays", 1.5f);
		Scribe_Values.Look(ref colostrumQualityBonus, "MC2.EM.ColostrumQualityBonus", 0.15f);
	}
}
