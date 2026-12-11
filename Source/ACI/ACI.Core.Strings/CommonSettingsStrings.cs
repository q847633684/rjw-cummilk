using System.Collections.Generic;

namespace ACI.Core.Strings;

public static class CommonSettingsStrings
{
    public static Dictionary<SettingsStringKey, string> GetCommonStrings()
    {
        return new Dictionary<SettingsStringKey, string>
        {
            [SettingsStringKey.SettingsAllowedRelationshipsHeader] = "Allowed Kin Relationships",
            [SettingsStringKey.SettingsBloodlineGeneHeader] = "Bloodline Gene Configuration",
            [SettingsStringKey.SettingsNotificationHeader] = "Other Settings",
            [SettingsStringKey.SettingsRJWHeader] = "RJW Compatibility",
            [SettingsStringKey.SettingsParentChildLabel] = "Parent/Child",
            [SettingsStringKey.SettingsParentChildTooltip] = "Includes biological parents and children.",
            [SettingsStringKey.SettingsSiblingsLabel] = "Siblings",
            [SettingsStringKey.SettingsSiblingsTooltip] = "Includes full and half siblings.",
            [SettingsStringKey.SettingsGrandparentLabel] = "Grandparent/Grandchild",
            [SettingsStringKey.SettingsGrandparentTooltip] = "Includes grandparents and great-grandparents.",
            [SettingsStringKey.SettingsUncleLabel] = "UncleOrAunt/NephewOrNiece",
            [SettingsStringKey.SettingsUncleTooltip] = "Includes uncles, aunts, granduncles, and grandaunts.",
            [SettingsStringKey.SettingsInheritanceModeLabel] = "Gene Inheritance Mode:",
            [SettingsStringKey.SettingsInbredChanceLabel] = "Inbred Gene Chance:",
            [SettingsStringKey.SettingsInbredChanceTooltip] = "The probability that a pawn will have the inbred gene.",
            [SettingsStringKey.SettingsStrongbloodChangeLabel] = "Strong Blood Gene Chance:",
            [SettingsStringKey.SettingsStrongbloodChangeTooltip] = "The probability that a pawn will have the strong blood gene.",
            [SettingsStringKey.SettingsFixedModeLabel] = "Fixed",
            [SettingsStringKey.SettingsFixedModeTooltip] = "Static chance for both bloodline genes. Effects are mild and do not scale with generation.",
            [SettingsStringKey.SettingsGenerationalModeLabel] = "Generational",
            [SettingsStringKey.SettingsBirthNotificationsLabel] = "Enable birth notifications",
            [SettingsStringKey.SettingsBirthNotificationsTooltip] = "Show alerts when children with bloodline genes are born.",
            [SettingsStringKey.SettingsMoodThoughtsLabel] = "Enable mood effects",
            [SettingsStringKey.SettingsMoodThoughtsTooltip] = "Apply mood and opinion effects based on bloodline gene births and relationships.",
            [SettingsStringKey.SettingsAtLeastOneRelationshipMessage] = "At least one relationship type must be allowed.",
            [SettingsStringKey.SettingsMeditationLabel] = "Enable meditation modifiers",
            [SettingsStringKey.SettingsMeditationTooltip] = "Pawns with bloodline genes gain meditation bonuses/penalties. Family proximity and environmental themes may provide additional bonuses.",
            [SettingsStringKey.SettingsRJWAnimalRelationshipLabel] = "Enable for Bestiality relationships",
            [SettingsStringKey.SettingsRJWAnimalRelationshipTooltip] = "Enables the mod for relationships with animals formed via bestiality interactions."
        };
    }
}
