using System.Collections.Generic;

namespace ACI.Core.Strings.Theme;

public static class DynastyTheme
{
	public static IThemeStrings GetStrings()
	{
		Dictionary<SettingsStringKey, string> commonStrings = CommonSettingsStrings.GetCommonStrings();
		commonStrings[SettingsStringKey.SettingsInbredGeneLabel] = "Enable Lineage strain gene";
		commonStrings[SettingsStringKey.SettingsInbredGeneTooltip] = "Enable a more realistic Lineage strain variant.";
		commonStrings[SettingsStringKey.SettingsStrongBloodLabel] = "Enable Dynasty blood gene";
		commonStrings[SettingsStringKey.SettingsStrongBloodTooltip] = "Enable the Dynasty blood gene for children born from close-kin pairings.";
		commonStrings[SettingsStringKey.SettingsGenerationalModeTooltip] = "Lineage strain chance increases across generations (10/40/70%). Dynasty blood chance stays at 10% per generation. Both genes become more powerful in their effects as generation increases.";
		return new ThemeStrings
		{
			GeneStrings = new Dictionary<GeneStringKey, string>
			{
				[GeneStringKey.InbredGeneLabel] = "Lineage strain",
				[GeneStringKey.InbredGeneDesc] = "Carriers of this gene exhibit hereditary strain resulting from dynastic consolidation through close-kin unions. Their clarity and vitality are modestly impaired.",
				[GeneStringKey.InbredGene2Label] = "Lineage strain (Gen2)",
				[GeneStringKey.InbredGene2Desc] = "Carriers of this gene reflect compounded strain from two generations of intra-family unions. Mental acuity and fertility are visibly diminished.",
				[GeneStringKey.InbredGene3Label] = "Lineage strain (Gen3)",
				[GeneStringKey.InbredGene3Desc] = "Carriers of this gene suffer from legacy degradation following three generations of dynastic pairing. They exhibit pronounced frailty and diminished cognition.",
				[GeneStringKey.StrongBloodGeneLabel] = "Dynasty blood",
				[GeneStringKey.StrongBloodGeneDesc] = "Carriers of this gene benefit from strategic dynastic pairing. Physical endurance, cognitive focus, and resilience are enhanced.",
				[GeneStringKey.StrongBloodGene2Label] = "Dynasty blood (Gen2)",
				[GeneStringKey.StrongBloodGene2Desc] = "Carriers of this gene result from two successive dynastic unions. They demonstrate superior capability in both mental and physical domains.",
				[GeneStringKey.StrongBloodGene3Label] = "Dynasty blood (Gen3)",
				[GeneStringKey.StrongBloodGene3Desc] = "Carriers of this gene embody peak dynastic potential after three generations of selective internal pairing. They display refined attributes and heightened performance."
			},
			IdeologyStrings = new Dictionary<IdeologyStringKey, string>
			{
				[IdeologyStringKey.KinSeekingIssueLabel] = "Kin seeking",
				[IdeologyStringKey.KinshipPreferenceIssueLabel] = "Kinship preference",
				[IdeologyStringKey.KinSeekingRareLabel] = "Rare",
				[IdeologyStringKey.KinSeekingRareDesc] = "Romantic relationships between family members are a notably rare occurrence.",
				[IdeologyStringKey.KinSeekingUncommonLabel] = "Uncommon",
				[IdeologyStringKey.KinSeekingUncommonDesc] = "Romantic relationships between family members are less frequent than non-kin pairings.",
				[IdeologyStringKey.KinSeekingCommonLabel] = "Common",
				[IdeologyStringKey.KinSeekingCommonDesc] = "Romantic relationships between family members occur as often as non-kin pairings.",
				[IdeologyStringKey.KinSeekingFavoredLabel] = "Preferred",
				[IdeologyStringKey.KinSeekingFavoredDesc] = "Romantic relationships between family members are favored over non-kin pairings.",
				[IdeologyStringKey.KinshipPreferenceOpenLabel] = "Open kinship",
				[IdeologyStringKey.KinshipPreferenceOpenDesc] = "All kin bonds equally permitted. No romance restrictions between family members.",
				[IdeologyStringKey.KinshipPreferenceCloseLabel] = "Nuclear kinship",
				[IdeologyStringKey.KinshipPreferenceCloseDesc] = "Only the closest family bonds are permitted. Sibling and parent-child relationships only.",
				[IdeologyStringKey.KinshipPreferenceDistantLabel] = "Extended kinship",
				[IdeologyStringKey.KinshipPreferenceDistantDesc] = "Only distant family bonds are permitted. Cousin, aunt/uncle-nephew/niece, and grandparent relationships only.",
				[IdeologyStringKey.KinshipPreferenceEqualLabel] = "Peer kinship",
				[IdeologyStringKey.KinshipPreferenceEqualDesc] = "Only same-generation bonds are permitted. Sibling and cousin relationships only.",
				[IdeologyStringKey.KinshipPreferenceGenerationalLabel] = "Hierarchical kinship",
				[IdeologyStringKey.KinshipPreferenceGenerationalDesc] = "Only hierarchical bonds are permitted. Parent-child, grandparent-grandchild, and aunt/uncle-nephew/niece relationships only."
			},
			ThoughtStrings = new Dictionary<ThoughtStringKey, string>
			{
				[ThoughtStringKey.StrongBloodChildThoughtLabel] = "dynasty heir born",
				[ThoughtStringKey.StrongBloodChildThoughtDesc] = "A child is born representing the dynasty's finest traits.",
				[ThoughtStringKey.InbredChildThoughtLabel] = "lineage strain born",
				[ThoughtStringKey.InbredChildThoughtDesc] = "A child marked by accumulated strain. Their role in the dynasty must be reconsidered.",
				[ThoughtStringKey.SharedBloodlineThoughtLabel] = "shared dynasty heritage",
				[ThoughtStringKey.SharedBloodlineThoughtDesc] = "Our bloodline is united by dynastic purpose.",
				[ThoughtStringKey.BornStrongBloodThoughtLabel] = "dynasty blood",
				[ThoughtStringKey.BornStrongBloodThoughtDesc] = "I carry the strength and legacy of generations.",
				[ThoughtStringKey.KinshipBondThoughtLabel] = "strengthens the dynasty",
				[ThoughtStringKey.KinshipBondThoughtDesc] = "Their union consolidates loyalty, bloodline, and inheritance.",
				[ThoughtStringKey.MultiGenThoughtLabel] = "dynasty peak",
				[ThoughtStringKey.MultiGenThoughtDesc] = "This child embodies three generations of dynastic refinement, an heir of unmatched pedigree.",
				[ThoughtStringKey.MeditationLabel] = "felt house power during meditation",
				[ThoughtStringKey.MeditationDesc] = "Meditation sharpened my sense of dynastic power."
			},
			NotificationStrings = new Dictionary<NotificationStringKey, string>
			{
				[NotificationStringKey.StrongBloodNotificationTitle] = "Dynastic Successor",
				[NotificationStringKey.StrongBloodNotificationText] = "{0} is born with the finest qualities of the family line.",
				[NotificationStringKey.InbredNotificationTitle] = "Lineage Strain",
				[NotificationStringKey.InbredNotificationText] = "{0} is born reflecting the strain of the dynasty's legacy. Their role must be adjusted.",
				[NotificationStringKey.LegacyNotificationTitle] = "Dynasty Milestone",
				[NotificationStringKey.LegacyNotificationText] = "{0} stands as a testament to dynastic planning and perseverance."
			},
			SettingsStrings = commonStrings
		};
	}
}
