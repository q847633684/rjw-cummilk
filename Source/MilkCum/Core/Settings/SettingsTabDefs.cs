namespace MilkCum.Core.Settings;

/// <summary>设置主/子 Tab 元数据（标签键）。改 Tab 结构时只改此处与 Draw 分发。见 记忆库/design/UI审阅结论 §9。</summary>
internal static class SettingsTabDefs
{
	private static readonly string[] Empty = System.Array.Empty<string>();

	/// <summary>简易模式：日常用的泌乳子页。</summary>
	private static readonly string[] LactationSubsSimple =
	{
		"EM.SubTab.BreastfeedSystem",
		"EM.SubTab.BalanceCore"
	};

	/// <summary>专业模式：含健康与风险、拟真、导管模型、殖民者加成、畜化。</summary>
	private static readonly string[] LactationSubsAdvanced =
	{
		"EM.SubTab.BreastfeedSystem",
		"EM.SubTab.BalanceCore",
		"EM.SubTab.HealthRisk",
		"EM.SubTab.BalanceRealism",
		"EM.SubTab.BalanceAdvancedModel",
		"EM.SubTab.BalanceColonistExtras",
		"EM.SubTab.CattleConditioning"
	};

	private static readonly string[] PermissionsSubs =
	{
		"EM.SubTab.GlobalRulesAndMenu",
		"EM.SubTab.DefaultBehavior"
	};

	private static readonly string[] DataSubs =
	{
		"EM.SubTab.RaceMilkMapping",
		"EM.SubTab.MilkTags",
		"EM.SubTab.RaceOverrides",
		"EM.SubTab.GeneMilkTypes"
	};

	/// <summary>
	/// 泌乳子 Tab 在专业模式下的逻辑下标（与 <see cref="LactationSubsAdvanced"/> 对齐）。
	/// 简易模式仅 0/1；分发时用同一套常量，简易下不会出现 ≥2。
	/// </summary>
	internal static class LactationSub
	{
		public const int Breastfeed = 0;
		public const int Core = 1;
		public const int HealthRisk = 2;
		public const int Realism = 3;
		public const int AdvancedModel = 4;
		public const int ColonistExtras = 5;
		public const int Cattle = 6;
	}

	public static string[] GetSubTabKeys(int mainTabIndex, bool advancedMode) => mainTabIndex switch
	{
		(int)MainTabIndex.Lactation => advancedMode ? LactationSubsAdvanced : LactationSubsSimple,
		(int)MainTabIndex.Permissions => PermissionsSubs,
		(int)MainTabIndex.Data => advancedMode ? DataSubs : Empty,
		_ => Empty // 精液（Ballz 折叠进本页）/ 妹汁 / 联动 / 调试：无子 Tab
	};

	public static bool IsMainTabVisible(int mainTabIndex, bool advancedMode)
	{
		if (mainTabIndex == (int)MainTabIndex.Debug)
			return Verse.Prefs.DevMode;
		if (!advancedMode)
		{
			return mainTabIndex == (int)MainTabIndex.Lactation
				|| mainTabIndex == (int)MainTabIndex.Permissions
				|| mainTabIndex == (int)MainTabIndex.Integrations;
		}
		return mainTabIndex != (int)MainTabIndex.Debug || Verse.Prefs.DevMode;
	}
}
