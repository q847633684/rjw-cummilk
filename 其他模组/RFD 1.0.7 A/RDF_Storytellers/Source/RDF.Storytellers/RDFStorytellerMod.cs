using RimWorld;
using UnityEngine;
using Verse;

namespace RDF.Storytellers
{
    public class RDFStorytellerSettings : ModSettings
    {
        public bool commentaryEnabled = true;
        public bool startComments = true;
        public bool endComments = true;
        public bool vanillaStorytellerComments = true;
        public float commentChance = 1.0f;
        public float cooldownHours = 8f;
        public bool voiceLinesEnabled = true;
        public float voiceVolume = 1.50f;
        public bool rdfFutaInBlack = true;

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref commentaryEnabled, "commentaryEnabled", true);
            Scribe_Values.Look(ref startComments, "startComments", true);
            Scribe_Values.Look(ref endComments, "endComments", true);
            Scribe_Values.Look(ref vanillaStorytellerComments, "vanillaStorytellerComments", true);
            Scribe_Values.Look(ref commentChance, "commentChance", 1.0f);
            Scribe_Values.Look(ref cooldownHours, "cooldownHours", 8f);
            Scribe_Values.Look(ref voiceLinesEnabled, "voiceLinesEnabled", true);
            Scribe_Values.Look(ref voiceVolume, "voiceVolume", 1.50f);
            Scribe_Values.Look(ref rdfFutaInBlack, "rdfFutaInBlack", true);
        }
    }

    public class RDFStorytellerMod : Mod
    {
        public static RDFStorytellerSettings Settings;

        public RDFStorytellerMod(ModContentPack content) : base(content)
        {
            Settings = GetSettings<RDFStorytellerSettings>();
        }

        public override string SettingsCategory()
        {
            return "RDF_ST_SettingsCategory".Translate();
        }

        public override void DoSettingsWindowContents(Rect inRect)
        {
            RDFStorytellerSettings settings = Settings ?? GetSettings<RDFStorytellerSettings>();
            Listing_Standard list = new Listing_Standard();
            list.Begin(inRect);

            list.CheckboxLabeled("RDF_ST_EnableCommentary".Translate(), ref settings.commentaryEnabled,
                "RDF_ST_EnableCommentaryDesc".Translate());
            list.CheckboxLabeled("RDF_ST_StartComments".Translate(), ref settings.startComments);
            list.CheckboxLabeled("RDF_ST_EndComments".Translate(), ref settings.endComments,
                "RDF_ST_EndCommentsDesc".Translate());
            list.CheckboxLabeled("RDF_ST_VanillaComments".Translate(), ref settings.vanillaStorytellerComments,
                "RDF_ST_VanillaCommentsDesc".Translate());
            list.CheckboxLabeled("RDF_ST_VoiceLines".Translate(), ref settings.voiceLinesEnabled,
                "RDF_ST_VoiceLinesDesc".Translate());
            list.CheckboxLabeled("RDF_ST_FutaInBlack".Translate(), ref settings.rdfFutaInBlack,
                "RDF_ST_FutaInBlackDesc".Translate());

            list.Label("RDF_ST_VoiceVolume".Translate(Mathf.RoundToInt(settings.voiceVolume * 100f)));
            settings.voiceVolume = list.Slider(settings.voiceVolume, 0.50f, 2.00f);
            settings.voiceVolume = Mathf.Clamp(settings.voiceVolume, 0.50f, 2.00f);
            list.Label("RDF_ST_VoiceVolumeHelp".Translate());

            list.Gap();
            list.Label("RDF_ST_CommentChance".Translate(Mathf.RoundToInt(settings.commentChance * 100f)));
            settings.commentChance = list.Slider(settings.commentChance, 0.10f, 1.00f);

            list.Label("RDF_ST_Cooldown".Translate(settings.cooldownHours.ToString("0")));
            settings.cooldownHours = list.Slider(settings.cooldownHours, 0f, 24f);

            list.Gap();
            list.Label("RDF_ST_FutaInBlackInfo".Translate());

            list.End();
        }
    }
}
