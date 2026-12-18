using UnityEngine;
using Verse;

namespace ShinyExpansion
{
    public class ModMain : Mod
    {
        public static ShinyExpansionSettings Settings;

        public ModMain(ModContentPack content) : base(content)
        {
            Settings = GetSettings<ShinyExpansionSettings>();
            // Harmony is applied via StaticConstructorOnStartup in HarmonyPatches.cs
        }

        public override string SettingsCategory()
        {
            return "Shiny Expansion";
        }

        public override void DoSettingsWindowContents(Rect inRect)
        {
            Listing_Standard listing = new Listing_Standard();
            listing.Begin(inRect);

            listing.CheckboxLabeled(
                "ShinyExpansion.Settings.EnableOccupiedFemaleSounds".Translate(),
                ref Settings.enableOccupiedFemaleSounds,
                "ShinyExpansion.Settings.EnableOccupiedFemaleSoundsTip".Translate());

            listing.End();
            base.DoSettingsWindowContents(inRect);
        }
    }
}
