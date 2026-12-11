using System.Collections.Generic;

namespace ACI.Core.Strings.Theme;

public static class TribalTheme
{
	public static IThemeStrings GetStrings()
	{
		Dictionary<SettingsStringKey, string> commonStrings = CommonSettingsStrings.GetCommonStrings();
		commonStrings[SettingsStringKey.SettingsInbredGeneLabel] = "Enable Spirit-shadowed gene";
		commonStrings[SettingsStringKey.SettingsInbredGeneTooltip] = "Enable a more realistic Spirit-shadowed gene variant.";
		commonStrings[SettingsStringKey.SettingsStrongBloodLabel] = "Enable Ancestor-blessed gene";
		commonStrings[SettingsStringKey.SettingsStrongBloodTooltip] = "Enable the Ancestor-blessed gene for children born from close-kin pairings.";
		commonStrings[SettingsStringKey.SettingsGenerationalModeTooltip] = "Spirit-shadowed chance increases across generations (10/40/70%). Ancestor-blessed chance stays at 10% per generation. Both genes become more powerful in their effects as generation increases.";
		return new ThemeStrings
		{
			GeneStrings = new Dictionary<GeneStringKey, string>
			{
				[GeneStringKey.InbredGeneLabel] = "Spirit-shadowed",
				[GeneStringKey.InbredGeneDesc] = "Carriers of this gene are born from sacred kin unions passed down. Their bodies weaken, and their bond with the spirits dims.",
				[GeneStringKey.InbredGene2Label] = "Spirit-shadowed (Gen2)",
				[GeneStringKey.InbredGene2Desc] = "Carriers of this gene carry deeper echoes of ancestral closeness. Their vitality and awareness are challenged.",
				[GeneStringKey.InbredGene3Label] = "Spirit-shadowed (Gen3)",
				[GeneStringKey.InbredGene3Desc] = "Carriers of this gene walk under heavy ancestral shadow. Their body weakens, and the spirit's balance is shaken.",
				[GeneStringKey.StrongBloodGeneLabel] = "Ancestor-blessed",
				[GeneStringKey.StrongBloodGeneDesc] = "Carriers of this gene are spirit-touched through sacred kin bonds. They carry strength of body and spirit, and hear the ancestors clearly.",
				[GeneStringKey.StrongBloodGene2Label] = "Ancestor-blessed (Gen2)",
				[GeneStringKey.StrongBloodGene2Desc] = "Carriers of this gene benefit from two sacred bonds. They walk with ancestral favor, strength, and purpose.",
				[GeneStringKey.StrongBloodGene3Label] = "Ancestor-blessed (Gen3)",
				[GeneStringKey.StrongBloodGene3Desc] = "Carriers of this gene embody threefold spiritual blessing. Their presence invokes reverence among all."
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
				[ThoughtStringKey.StrongBloodChildThoughtLabel] = "ancestor-blessed child born",
				[ThoughtStringKey.StrongBloodChildThoughtDesc] = "A child was born with a visible blessing from the spirits.",
				[ThoughtStringKey.InbredChildThoughtLabel] = "spirit-shadowed child born",
				[ThoughtStringKey.InbredChildThoughtDesc] = "A child walks in the shadow of the ancestors. The tribe watches over them.",
				[ThoughtStringKey.SharedBloodlineThoughtLabel] = "ancestral unity",
				[ThoughtStringKey.SharedBloodlineThoughtDesc] = "We share a sacred bond guided by ancient spirits.",
				[ThoughtStringKey.BornStrongBloodThoughtLabel] = "spirit-blessed",
				[ThoughtStringKey.BornStrongBloodThoughtDesc] = "The blood of the ancestors flows within me.",
				[ThoughtStringKey.KinshipBondThoughtLabel] = "sacred bond",
				[ThoughtStringKey.KinshipBondThoughtDesc] = "Our bond follows tribal laws and spirit teachings.",
				[ThoughtStringKey.MultiGenThoughtLabel] = "threefold blessing",
				[ThoughtStringKey.MultiGenThoughtDesc] = "This child carries the full weight and favor of three sacred unions.",
				[ThoughtStringKey.MeditationLabel] = "felt ancestral connection during meditation",
				[ThoughtStringKey.MeditationDesc] = "I felt the ancestors move beneath the stones."
			},
			NotificationStrings = new Dictionary<NotificationStringKey, string>
			{
				[NotificationStringKey.StrongBloodNotificationTitle] = "Spiritual Birth",
				[NotificationStringKey.StrongBloodNotificationText] = "{0} was born with the blessing of the ancestors.",
				[NotificationStringKey.InbredNotificationTitle] = "Shadowed Path",
				[NotificationStringKey.InbredNotificationText] = "{0} walks under the spirit-shadow from sacred union.",
				[NotificationStringKey.LegacyNotificationTitle] = "Sacred Line Complete",
				[NotificationStringKey.LegacyNotificationText] = "{0} completes the spirits' circle - three bonds, three blessings."
			},
			SettingsStrings = commonStrings
		};
	}
}
