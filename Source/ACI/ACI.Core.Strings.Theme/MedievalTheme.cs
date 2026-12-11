using System.Collections.Generic;

namespace ACI.Core.Strings.Theme;

public static class MedievalTheme
{
	public static IThemeStrings GetStrings()
	{
		Dictionary<SettingsStringKey, string> commonStrings = CommonSettingsStrings.GetCommonStrings();
		commonStrings[SettingsStringKey.SettingsInbredGeneLabel] = "Enable Tainted blood gene";
		commonStrings[SettingsStringKey.SettingsInbredGeneTooltip] = "Enable a more realistic Tainted blood gene variant.";
		commonStrings[SettingsStringKey.SettingsStrongBloodLabel] = "Enable Noble blood gene";
		commonStrings[SettingsStringKey.SettingsStrongBloodTooltip] = "Enable the Noble blood gene for children born from close-kin pairings.";
		commonStrings[SettingsStringKey.SettingsGenerationalModeTooltip] = "Tainted blood chance increases across generations (10/40/70%). Noble blood chance stays at 10% per generation. Both genes become more powerful in their effects as generation increases.";
		return new ThemeStrings
		{
			GeneStrings = new Dictionary<GeneStringKey, string>
			{
				[GeneStringKey.InbredGeneLabel] = "Tainted blood",
				[GeneStringKey.InbredGeneDesc] = "Carriers of this gene reflect the frailty passed through overly close noble lines.",
				[GeneStringKey.InbredGene2Label] = "Tainted blood (Gen2)",
				[GeneStringKey.InbredGene2Desc] = "Carriers of this gene show deeper signs of noble inbreeding across two generations. Learning, fertility, and focus are visibly impaired.",
				[GeneStringKey.InbredGene3Label] = "Tainted blood (Gen3)",
				[GeneStringKey.InbredGene3Desc] = "Carriers of this gene bear heavy cost for noble pride from successive family unions. Cognition and physical strength are deeply hindered.",
				[GeneStringKey.StrongBloodGeneLabel] = "Noble blood",
				[GeneStringKey.StrongBloodGeneDesc] = "Carriers of this gene display strength and poise born of deliberate noble unions. They command respect and uphold discipline.",
				[GeneStringKey.StrongBloodGene2Label] = "Noble blood (Gen2)",
				[GeneStringKey.StrongBloodGene2Desc] = "Carriers of this gene are born of reinforced noble lineage. They display leadership, enduring vigor, and sound judgment.",
				[GeneStringKey.StrongBloodGene3Label] = "Noble blood (Gen3)",
				[GeneStringKey.StrongBloodGene3Desc] = "Carriers of this gene walk with peerless grace and authority, their bloodline revered."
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
				[ThoughtStringKey.StrongBloodChildThoughtLabel] = "noble heir born",
				[ThoughtStringKey.StrongBloodChildThoughtDesc] = "A noble child is born with worthy traits.",
				[ThoughtStringKey.InbredChildThoughtLabel] = "weakened house born",
				[ThoughtStringKey.InbredChildThoughtDesc] = "The child bears weakness from tainted blood. The house must endure the mark.",
				[ThoughtStringKey.SharedBloodlineThoughtLabel] = "shared noble heritage",
				[ThoughtStringKey.SharedBloodlineThoughtDesc] = "We share the same noble line, preserved through tradition.",
				[ThoughtStringKey.BornStrongBloodThoughtLabel] = "noble lineage",
				[ThoughtStringKey.BornStrongBloodThoughtDesc] = "I carry the legacy of noble ancestors.",
				[ThoughtStringKey.KinshipBondThoughtLabel] = "preserved the line",
				[ThoughtStringKey.KinshipBondThoughtDesc] = "This union fortifies our legacy and preserves noble right.",
				[ThoughtStringKey.MultiGenThoughtLabel] = "threefold noble heir",
				[ThoughtStringKey.MultiGenThoughtDesc] = "This child is the reward for generations of sacred union.",
				[ThoughtStringKey.MeditationLabel] = "felt noble heritage during meditation",
				[ThoughtStringKey.MeditationDesc] = "While meditating among royal surroundings, I felt the strength of my noble bloodline flow through me."
			},
			NotificationStrings = new Dictionary<NotificationStringKey, string>
			{
				[NotificationStringKey.StrongBloodNotificationTitle] = "Noble Line Continues",
				[NotificationStringKey.StrongBloodNotificationText] = "{0} was born to carry the noble name.",
				[NotificationStringKey.InbredNotificationTitle] = "Tainted Bloodline",
				[NotificationStringKey.InbredNotificationText] = "{0}'s frailty betrays the dangers of close noble unions.",
				[NotificationStringKey.LegacyNotificationTitle] = "Line Preserved",
				[NotificationStringKey.LegacyNotificationText] = "{0} stands as proof of our house's enduring purity."
			},
			SettingsStrings = commonStrings
		};
	}
}
