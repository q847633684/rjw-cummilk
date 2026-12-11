using System.Collections.Generic;

namespace ACI.Core.Strings.Theme;

public static class BaseTheme
{
    public static IThemeStrings GetStrings()
    {
        Dictionary<SettingsStringKey, string> commonStrings = CommonSettingsStrings.GetCommonStrings();
        commonStrings[SettingsStringKey.SettingsInbredGeneLabel] = "Enable Inbred gene";
        commonStrings[SettingsStringKey.SettingsInbredGeneTooltip] = "Enable a more realistic Inbred gene variant for children born from close-kin pairings.";
        commonStrings[SettingsStringKey.SettingsStrongBloodLabel] = "Enable Strong blood gene";
        commonStrings[SettingsStringKey.SettingsStrongBloodTooltip] = "Enable the Strong blood gene for children born from close-kin pairings.";
        commonStrings[SettingsStringKey.SettingsGenerationalModeTooltip] = "Inbred and Strongblood chances increases across generations (0/30/50% added to the base value). Both genes become more powerful in their effects as generation increases.";
        return new ThemeStrings
        {
            GeneStrings = new Dictionary<GeneStringKey, string>
            {
                [GeneStringKey.InbredGeneLabel] = "Inbred",
                [GeneStringKey.InbredGeneDesc] = "Carriers of this gene suffer mild impairments from close-kin pairing. Learning, manipulation, and immunity are slightly reduced.",
                [GeneStringKey.InbredGene2Label] = "Inbred (Gen2)",
                [GeneStringKey.InbredGene2Desc] = "Carriers of this gene display cumulative impairments from repeated close-kin pairings. Learning, fertility, and mood resilience are moderately reduced.",
                [GeneStringKey.InbredGene3Label] = "Inbred (Gen3)",
                [GeneStringKey.InbredGene3Desc] = "Carriers of this gene inherit severe genetic complications from three generations of close-kin pairing. Cognitive, physical, and immune performance are significantly reduced.",
                [GeneStringKey.StrongBloodGeneLabel] = "Strong blood",
                [GeneStringKey.StrongBloodGeneDesc] = "Carriers of this gene show improved traits reinforced by selective close-kin pairing. Physical and mental task performance is slightly enhanced.",
                [GeneStringKey.StrongBloodGene2Label] = "Strong blood (Gen2)",
                [GeneStringKey.StrongBloodGene2Desc] = "Carriers of this gene inherit reinforced traits through two generations of intentional kin pairing. Gains in focus, stamina, and learning are more pronounced.",
                [GeneStringKey.StrongBloodGene3Label] = "Strong blood (Gen3)",
                [GeneStringKey.StrongBloodGene3Desc] = "Carriers of this gene represent the culmination of three generations of kin-based refinement. They exhibit heightened resilience, cognition, and coordination."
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
                [ThoughtStringKey.StrongBloodChildThoughtLabel] = "strong blood child born",
                [ThoughtStringKey.StrongBloodChildThoughtDesc] = "A child was born with strong blood and robust inherited traits.",
                [ThoughtStringKey.InbredChildThoughtLabel] = "inbred child born",
                [ThoughtStringKey.InbredChildThoughtDesc] = "A child was born with hereditary complications. The colony will adjust to their needs.",
                [ThoughtStringKey.SharedBloodlineThoughtLabel] = "shared strong blood",
                [ThoughtStringKey.SharedBloodlineThoughtDesc] = "We share strong blood in our family line.",
                [ThoughtStringKey.BornStrongBloodThoughtLabel] = "strong blood",
                [ThoughtStringKey.BornStrongBloodThoughtDesc] = "I inherited strong blood and resilient traits from my kin.",
                [ThoughtStringKey.KinshipBondThoughtLabel] = "partnered with kin",
                [ThoughtStringKey.KinshipBondThoughtDesc] = "Formed a relationship with a close relative.",
                [ThoughtStringKey.MultiGenThoughtLabel] = "third-generation strong blood born",
                [ThoughtStringKey.MultiGenThoughtDesc] = "This child represents three generations of strong blood dedication and refinement.",
                [ThoughtStringKey.MeditationLabel] = "meditated on bloodline strength",
                [ThoughtStringKey.MeditationDesc] = "The strength of my bloodline enhanced my meditation focus."
            },
            NotificationStrings = new Dictionary<NotificationStringKey, string>
            {
                [NotificationStringKey.StrongBloodNotificationTitle] = "Strong Blood",
                [NotificationStringKey.StrongBloodNotificationText] = "{0} was born with strong blood.",
                [NotificationStringKey.InbredNotificationTitle] = "Hereditary Complications",
                [NotificationStringKey.InbredNotificationText] = "{0} was born with hereditary complications.",
                [NotificationStringKey.LegacyNotificationTitle] = "Three-Gen Strong Blood",
                [NotificationStringKey.LegacyNotificationText] = "{0} is the product of sustained kin pairing across three generations."
            },
            SettingsStrings = commonStrings
        };
    }
}
