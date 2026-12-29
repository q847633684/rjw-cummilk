using BodyFluid.ACI.Core.Constants;
using BodyFluid.ACI.Core.Strings;
using BodyFluid.ACI.Patches.Harmony;
using RimWorld;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Verse;

namespace BodyFluid.ACI.Core.Mod;

public class ACIModSettings : ModSettings
{
    public bool enableAdvancedLogging = false;

    public bool allowParentChild = true;

    public bool allowSiblings = true;

    public bool allowGrandparentChild = true;

    public bool allowUncleNephew = true;

    public bool enableInbredGene = true;

    public bool enableStrongBloodGene = true;

    public bool enableMeditationModifiers = false;

    public bool enableBirthNotifications = false;

    public bool enableMoodThoughts = false;

    public bool enableBloodlineSuccession = false;

    public bool enableAdoptions = false;

    public GeneInheritanceMode inheritanceMode = GeneInheritanceMode.Generational;

    public float inbredChance = 0.1f;

    public float strongBloodChance = 0.1f;

    public LoreTheme selectedLoreTheme;

    public void ResetToDefault()
    {
        enableInbredGene = true;
        enableStrongBloodGene = true;
        enableMeditationModifiers = false;
        enableBirthNotifications = false;
        enableMoodThoughts = false;
        inheritanceMode = GeneInheritanceMode.Generational;
        if (selectedLoreTheme != LoreTheme.None)
        {
            selectedLoreTheme = LoreTheme.None;
        }
        allowParentChild = true;
        allowSiblings = true;
        allowGrandparentChild = true;
        allowUncleNephew = true;
        enableBloodlineSuccession = false;
        enableAdoptions = false;
        inbredChance = 0.1f;
        strongBloodChance = 0.1f;
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref enableAdvancedLogging, "enableAdvancedLogging", defaultValue: false);
        Scribe_Values.Look(ref allowParentChild, "allowParentChild", defaultValue: true);
        Scribe_Values.Look(ref allowSiblings, "allowSiblings", defaultValue: true);
        Scribe_Values.Look(ref allowGrandparentChild, "allowGrandparentChild", defaultValue: true);
        Scribe_Values.Look(ref allowUncleNephew, "allowUncleNephew", defaultValue: true);
        Scribe_Values.Look(ref enableInbredGene, "enableInbredGene", defaultValue: true);
        Scribe_Values.Look(ref enableStrongBloodGene, "enableStrongBloodGene", defaultValue: true);
        Scribe_Values.Look(ref enableMeditationModifiers, "enableMeditationModifiers", defaultValue: false);
        Scribe_Values.Look(ref enableBirthNotifications, "enableBirthNotifications", defaultValue: false);
        Scribe_Values.Look(ref enableMoodThoughts, "enableMoodThoughts", defaultValue: false);
        Scribe_Values.Look(ref enableBloodlineSuccession, "enableBloodlineSuccession", defaultValue: false);
        Scribe_Values.Look(ref enableAdoptions, "enableAdoptions", defaultValue: false);
        Scribe_Values.Look(ref inheritanceMode, "inheritanceMode", GeneInheritanceMode.Generational);
        Scribe_Values.Look(ref inbredChance, "inbredChance", 0.1f);
        Scribe_Values.Look(ref strongBloodChance, "strongBloodChance", 0.1f);
        Scribe_Values.Look(ref selectedLoreTheme, "selectedLoreTheme", LoreTheme.None);
    }

    private static Vector2 scrollPosition = Vector2.zero;
    private static float viewRectHeight = 1000f; // High initial estimate to prevent clipping on frame 1

    public void DoWindowContents(Rect inRect)
    {
        // 1. Define outer window (preserve inRect origin)
        Rect outRect = inRect;

        // 2. Define scroll canvas using the tracked height (minimum 800f so it never collapses to 0)
        float canvasHeight = UnityEngine.Mathf.Max(viewRectHeight, 800f);
        Rect viewRect = new Rect(0f, 0f, inRect.width - 16f, canvasHeight);

        // 3. Begin Scroll Area
        Widgets.BeginScrollView(outRect, ref scrollPosition, viewRect);

        Listing_Standard listing = new Listing_Standard();
        listing.Begin(viewRect);

        // Reset Button Section
        DrawProfileButtons(listing);
        listing.Gap(10f);

        // Debug Logging (Dev Mode only)
        if (Prefs.DevMode)
        {
            listing.CheckboxLabeled("ACI.EnableAdvancedLogging".Translate(), ref enableAdvancedLogging, "ACI.EnableAdvancedLoggingDesc".Translate());
            listing.Gap(10f);
        }

        // Main Settings Section (Relationships + Genes + Notifications)
        DoMainSettingsContent(listing);

        // 4. Update height for the next frame AFTER all elements have measured their height
        viewRectHeight = listing.CurHeight + 30f;

        listing.End();
        Widgets.EndScrollView();
    }

    private void DrawProfileButtons(Listing_Standard listing)
    {
        Rect rect = listing.GetRect(30f);
        Rect buttonRect = new Rect(rect.x, rect.y, (rect.width / 2f) - 5f, rect.height);

        if (Widgets.ButtonText(buttonRect, "ACI.ResetToBasicSettings".Translate()))
        {
            ResetToDefault();
        }
    }

    private void DoMainSettingsContent(Listing_Standard listing)
    {
        if (!ModsConfig.IdeologyActive)
        {
            DrawRelationshipSettings(listing);
            listing.Gap(10f);
        }

        DrawGeneSettings(listing);
    }

    private void DrawRelationshipSettings(Listing_Standard listing)
    {
        DrawSectionHeader(listing, StringRepository.GetString(SettingsStringKey.SettingsAllowedRelationshipsHeader));

        CheckRel(SettingsStringKey.SettingsParentChildLabel, ref allowParentChild, SettingsStringKey.SettingsParentChildTooltip);
        CheckRel(SettingsStringKey.SettingsSiblingsLabel, ref allowSiblings, SettingsStringKey.SettingsSiblingsTooltip);
        CheckRel(SettingsStringKey.SettingsGrandparentLabel, ref allowGrandparentChild, SettingsStringKey.SettingsGrandparentTooltip);
        CheckRel(SettingsStringKey.SettingsUncleLabel, ref allowUncleNephew, SettingsStringKey.SettingsUncleTooltip);

        void CheckRel(SettingsStringKey labelKey, ref bool field, SettingsStringKey tooltipKey)
        {
            bool wasEnabled = field;
            listing.CheckboxLabeled(StringRepository.GetString(labelKey), ref field, StringRepository.GetString(tooltipKey));

            if (wasEnabled && !field && GetEnabledRelationshipsCount() < 1)
            {
                field = true;
                Messages.Message(StringRepository.GetString(SettingsStringKey.SettingsAtLeastOneRelationshipMessage), MessageTypeDefOf.RejectInput);
            }
        }
    }

    private void DrawGeneSettings(Listing_Standard listing)
    {
        DrawSectionHeader(listing, StringRepository.GetString(SettingsStringKey.SettingsBloodlineGeneHeader));
        listing.CheckboxLabeled(StringRepository.GetString(SettingsStringKey.SettingsInbredGeneLabel), ref enableInbredGene, StringRepository.GetString(SettingsStringKey.SettingsInbredGeneTooltip));
        listing.CheckboxLabeled(StringRepository.GetString(SettingsStringKey.SettingsStrongBloodLabel), ref enableStrongBloodGene, StringRepository.GetString(SettingsStringKey.SettingsStrongBloodTooltip));

        if (!enableInbredGene && !enableStrongBloodGene)
        {
            return;
        }

        listing.Gap(10f);
        listing.Label(StringRepository.GetString(SettingsStringKey.SettingsInheritanceModeLabel));
        listing.Gap(5f);

        if (listing.RadioButton(StringRepository.GetString(SettingsStringKey.SettingsFixedModeLabel), inheritanceMode == GeneInheritanceMode.Fixed, 0f, StringRepository.GetString(SettingsStringKey.SettingsFixedModeTooltip)))
        {
            inheritanceMode = GeneInheritanceMode.Fixed;
        }
        listing.Gap(5f);

        if (listing.RadioButton(StringRepository.GetString(SettingsStringKey.SettingsGenerationalModeLabel), inheritanceMode == GeneInheritanceMode.Generational, 0f, StringRepository.GetString(SettingsStringKey.SettingsGenerationalModeTooltip)))
        {
            inheritanceMode = GeneInheritanceMode.Generational;
        }
        listing.Gap(10f);

        // Fixed % format string (Removed trailing %)
        DrawChanceSlider(listing,
            StringRepository.GetString(SettingsStringKey.SettingsInbredChanceLabel) + $" ({inbredChance:P0})",
            ref inbredChance, 0.0f, 1.0f - strongBloodChance,
            StringRepository.GetString(SettingsStringKey.SettingsInbredChanceTooltip));
        listing.Gap(5f);

        DrawChanceSlider(listing,
            StringRepository.GetString(SettingsStringKey.SettingsStrongbloodChangeLabel) + $" ({strongBloodChance:P0})",
            ref strongBloodChance, 0.0f, 1.0f - inbredChance,
            StringRepository.GetString(SettingsStringKey.SettingsStrongbloodChangeTooltip));
        listing.Gap(15f);

        // Notifications Section
        DrawSectionHeader(listing, StringRepository.GetString(SettingsStringKey.SettingsNotificationHeader));
        listing.CheckboxLabeled(StringRepository.GetString(SettingsStringKey.SettingsBirthNotificationsLabel), ref enableBirthNotifications, StringRepository.GetString(SettingsStringKey.SettingsBirthNotificationsTooltip));
        listing.CheckboxLabeled(StringRepository.GetString(SettingsStringKey.SettingsMoodThoughtsLabel), ref enableMoodThoughts, StringRepository.GetString(SettingsStringKey.SettingsMoodThoughtsTooltip));

        if (ModsConfig.RoyaltyActive)
        {
            listing.CheckboxLabeled(StringRepository.GetString(SettingsStringKey.SettingsMeditationLabel), ref enableMeditationModifiers, StringRepository.GetString(SettingsStringKey.SettingsMeditationTooltip));

            if (ModsConfig.IdeologyActive && RoyalSuccessionPatches.IsVIEMemesActive)
            {
                listing.CheckboxLabeled("ACI.EnableBloodlineSuccession".Translate(), ref enableBloodlineSuccession, "ACI.EnableBloodlineSuccessionDesc".Translate());
            }
        }

        // https://steamcommunity.com/sharedfiles/filedetails/?id=3698779894
        if (ModsConfig.IsActive("Rycon.FamilyRelationsAdoption"))
        {
            listing.CheckboxLabeled("ACI.EnableAdoptions".Translate(), ref enableAdoptions, "ACI.EnableAdoptionsDesc".Translate());
        }

        //if (ModsConfig.IsActive("rim.job.world"))
        //{
        //    listing.Gap(10f);
        //    DrawSectionHeader(listing, StringRepository.GetString(SettingsStringKey.SettingsRJWHeader));
        //}
    }

    static void DrawChanceSlider(Listing_Standard listing, string label, ref float value, float min, float max, string tooltip)
    {
        Rect rect = listing.GetRect(30f);
        Text.Anchor = TextAnchor.MiddleLeft;
        Widgets.Label(rect.LeftPart(0.3f), label);
        if (tooltip != null)
            TooltipHandler.TipRegion(rect.LeftPart(0.3f), tooltip);
        Text.Anchor = TextAnchor.UpperLeft;
        BodyFluid.UI.SettingsUi.Slider(rect.RightPart(0.7f), ref value, new FloatRange(min, max), 0.01f, middleAlignment: true);
        listing.Gap(listing.verticalSpacing);
    }

    private void DrawSectionHeader(Listing_Standard listing, string? text)
    {
        listing.Gap(5f);
        GameFont origFont = Text.Font;
        Text.Font = GameFont.Medium;
        listing.Label(text ?? "");
        Text.Font = origFont;
        listing.Gap(5f);
    }

    private int GetEnabledRelationshipsCount()
    {
        return new bool[4] { allowParentChild, allowSiblings, allowGrandparentChild, allowUncleNephew }.Count((bool x) => x);
    }
}
