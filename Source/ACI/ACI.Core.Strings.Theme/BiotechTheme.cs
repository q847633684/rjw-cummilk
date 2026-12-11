using System.Collections.Generic;

namespace ACI.Core.Strings.Theme;

public static class BiotechTheme
{
	public static IThemeStrings GetStrings()
	{
		Dictionary<SettingsStringKey, string> commonStrings = CommonSettingsStrings.GetCommonStrings();
		commonStrings[SettingsStringKey.SettingsInbredGeneLabel] = "Enable Genomic instability gene";
		commonStrings[SettingsStringKey.SettingsInbredGeneTooltip] = "Enable a more realistic Genomic instability gene variant.";
		commonStrings[SettingsStringKey.SettingsStrongBloodLabel] = "Enable Genetic refinement gene";
		commonStrings[SettingsStringKey.SettingsStrongBloodTooltip] = "Enable the Genetic refinement gene for children born from close-kin pairings.";
		commonStrings[SettingsStringKey.SettingsGenerationalModeTooltip] = "Genomic instability chance increases across generations (10/40/70%). Genetic refinement chance stays at 10% per generation. Both genes become more powerful in their effects as generation increases.";
		return new ThemeStrings
		{
			GeneStrings = new Dictionary<GeneStringKey, string>
			{
				[GeneStringKey.InbredGeneLabel] = "Genomic instability",
				[GeneStringKey.InbredGeneDesc] = "Carriers of this gene exhibit mild sequence degradation from close-kin pairing. Neural response speed and metabolic adaptability are modestly reduced.",
				[GeneStringKey.InbredGene2Label] = "Genomic instability (Gen2)",
				[GeneStringKey.InbredGene2Desc] = "Carriers of this gene inherit compound genomic errors from two successive kin pairings. Cognitive, fertility, and immune response metrics are reduced.",
				[GeneStringKey.InbredGene3Label] = "Genomic instability (Gen3)",
				[GeneStringKey.InbredGene3Desc] = "Carriers of this gene display systemic failure after three kin pairings. Physical resilience and cognition are critically impaired. Monitoring protocols advised.",
				[GeneStringKey.StrongBloodGeneLabel] = "Genetic refinement",
				[GeneStringKey.StrongBloodGeneDesc] = "Carriers of this gene result from precision-controlled kin pairings. Physical stability and task efficiency show measurable enhancement.",
				[GeneStringKey.StrongBloodGene2Label] = "Genetic refinement (Gen2)",
				[GeneStringKey.StrongBloodGene2Desc] = "Carriers of this gene demonstrate enhanced motor precision and metabolic stability across two generations of controlled inheritance.",
				[GeneStringKey.StrongBloodGene3Label] = "Genetic refinement (Gen3)",
				[GeneStringKey.StrongBloodGene3Desc] = "Carriers of this gene represent peak genomic output following three generations of internal optimization. Functional metrics exceed standard baselines."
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
				[ThoughtStringKey.StrongBloodChildThoughtLabel] = "refined genome detected",
				[ThoughtStringKey.StrongBloodChildThoughtDesc] = "A child was born with a highly refined genome. Performance indicators are elevated.",
				[ThoughtStringKey.InbredChildThoughtLabel] = "instability detected",
				[ThoughtStringKey.InbredChildThoughtDesc] = "This child presents signs of sequence instability. Observation recommended.",
				[ThoughtStringKey.SharedBloodlineThoughtLabel] = "refined heritage",
				[ThoughtStringKey.SharedBloodlineThoughtDesc] = "Our genes are shaped through precision and generational planning.",
				[ThoughtStringKey.BornStrongBloodThoughtLabel] = "refined genome",
				[ThoughtStringKey.BornStrongBloodThoughtDesc] = "My genome reflects strategic inheritance protocols.",
				[ThoughtStringKey.KinshipBondThoughtLabel] = "genetic pairing completed",
				[ThoughtStringKey.KinshipBondThoughtDesc] = "A successful genetic consolidation was achieved through this union.",
				[ThoughtStringKey.MultiGenThoughtLabel] = "protocol complete",
				[ThoughtStringKey.MultiGenThoughtDesc] = "This birth marks the apex of a controlled, three-stage genetic optimization.",
				[ThoughtStringKey.MeditationLabel] = "felt genomic harmony during meditation",
				[ThoughtStringKey.MeditationDesc] = "My refined genetic makeup resonated with the environment, enhancing my meditative state."
			},
			NotificationStrings = new Dictionary<NotificationStringKey, string>
			{
				[NotificationStringKey.StrongBloodNotificationTitle] = "Refined Genome",
				[NotificationStringKey.StrongBloodNotificationText] = "{0} was born with enhanced genomic performance markers.",
				[NotificationStringKey.InbredNotificationTitle] = "Genomic Instability",
				[NotificationStringKey.InbredNotificationText] = "{0} presents degraded traits consistent with genetic instability.",
				[NotificationStringKey.LegacyNotificationTitle] = "Protocol Complete",
				[NotificationStringKey.LegacyNotificationText] = "{0} is the optimized endpoint of structured generational pairing."
			},
			SettingsStrings = commonStrings
		};
	}
}
