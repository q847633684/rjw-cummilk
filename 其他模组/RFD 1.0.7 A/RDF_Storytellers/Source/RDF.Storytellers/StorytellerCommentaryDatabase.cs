using System;
using System.Collections.Generic;
using Verse;

namespace RDF.Storytellers
{
    internal static class StorytellerCommentaryDatabase
    {
        private static readonly Dictionary<string, string[]> Lines =
            new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);

        static StorytellerCommentaryDatabase()
        {
            // Expanded v0.4 line pools. PlayDrone and Mistress lines have matching
            // matching selected neural voice clips for currently implemented events.
            // Future placeholder events keep text only until their RDF Events mechanics are added.

            // -------------------- PLAYDRONE --------------------
            Add("RDF_PlayDrone", "RaidEnemy", false,
                "RDF_STC_PD_RaidEnemy_S_00".Translate(),
                "RDF_STC_PD_RaidEnemy_S_01".Translate(),
                "RDF_STC_PD_RaidEnemy_S_02".Translate(),
                "RDF_STC_PD_RaidEnemy_S_03".Translate(),
                "RDF_STC_PD_RaidEnemy_S_04".Translate());
            Add("RDF_PlayDrone", "RaidEnemy", true,
                "RDF_STC_PD_RaidEnemy_E_00".Translate(),
                "RDF_STC_PD_RaidEnemy_E_01".Translate(),
                "RDF_STC_PD_RaidEnemy_E_02".Translate(),
                "RDF_STC_PD_RaidEnemy_E_03".Translate());
            Add("RDF_PlayDrone", "RDF_PinkLatexFogIncident", false,
                "RDF_STC_PD_RDF_PinkLatexFogIncident_S_00".Translate(),
                "RDF_STC_PD_RDF_PinkLatexFogIncident_S_01".Translate(),
                "RDF_STC_PD_RDF_PinkLatexFogIncident_S_02".Translate(),
                "RDF_STC_PD_RDF_PinkLatexFogIncident_S_03".Translate(),
                "RDF_STC_PD_RDF_PinkLatexFogIncident_S_04".Translate());
            Add("RDF_PlayDrone", "RDF_PinkLatexFogIncident", true,
                "RDF_STC_PD_RDF_PinkLatexFogIncident_E_00".Translate(),
                "RDF_STC_PD_RDF_PinkLatexFogIncident_E_01".Translate(),
                "RDF_STC_PD_RDF_PinkLatexFogIncident_E_02".Translate());
            Add("RDF_PlayDrone", "RDF_BlackLatexFogIncident", false,
                "RDF_STC_PD_RDF_BlackLatexFogIncident_S_00".Translate(),
                "RDF_STC_PD_RDF_BlackLatexFogIncident_S_01".Translate(),
                "RDF_STC_PD_RDF_BlackLatexFogIncident_S_02".Translate(),
                "RDF_STC_PD_RDF_BlackLatexFogIncident_S_03".Translate(),
                "RDF_STC_PD_RDF_BlackLatexFogIncident_S_04".Translate());
            Add("RDF_PlayDrone", "RDF_BlackLatexFogIncident", true,
                "RDF_STC_PD_RDF_BlackLatexFogIncident_E_00".Translate(),
                "RDF_STC_PD_RDF_BlackLatexFogIncident_E_01".Translate(),
                "RDF_STC_PD_RDF_BlackLatexFogIncident_E_02".Translate());
            Add("RDF_PlayDrone", "RDF_LatexFlooding", false,
                "RDF_STC_PD_RDF_LatexFlooding_S_00".Translate(),
                "RDF_STC_PD_RDF_LatexFlooding_S_01".Translate(),
                "RDF_STC_PD_RDF_LatexFlooding_S_02".Translate(),
                "RDF_STC_PD_RDF_LatexFlooding_S_03".Translate(),
                "RDF_STC_PD_RDF_LatexFlooding_S_04".Translate());
            Add("RDF_PlayDrone", "RDF_LatexFlooding", true,
                "RDF_STC_PD_RDF_LatexFlooding_E_00".Translate(),
                "RDF_STC_PD_RDF_LatexFlooding_E_01".Translate(),
                "RDF_STC_PD_RDF_LatexFlooding_E_02".Translate());
            Add("RDF_PlayDrone", "RDF_LatexGeysers", false,
                "RDF_STC_PD_RDF_LatexGeysers_S_00".Translate(),
                "RDF_STC_PD_RDF_LatexGeysers_S_01".Translate(),
                "RDF_STC_PD_RDF_LatexGeysers_S_02".Translate(),
                "RDF_STC_PD_RDF_LatexGeysers_S_03".Translate(),
                "RDF_STC_PD_RDF_LatexGeysers_S_04".Translate());
            Add("RDF_PlayDrone", "RDF_CreatureMigration", false,
                "RDF_STC_PD_RDF_CreatureMigration_S_00".Translate(),
                "RDF_STC_PD_RDF_CreatureMigration_S_01".Translate(),
                "RDF_STC_PD_RDF_CreatureMigration_S_02".Translate(),
                "RDF_STC_PD_RDF_CreatureMigration_S_03".Translate(),
                "RDF_STC_PD_RDF_CreatureMigration_S_04".Translate());
            Add("RDF_PlayDrone", "RDF_CreatureMigration", true,
                "RDF_STC_PD_RDF_CreatureMigration_E_00".Translate(),
                "RDF_STC_PD_RDF_CreatureMigration_E_01".Translate(),
                "RDF_STC_PD_RDF_CreatureMigration_E_02".Translate());
            Add("RDF_PlayDrone", "RDF_DollMigration", false,
                "RDF_STC_PD_RDF_DollMigration_S_00".Translate(),
                "RDF_STC_PD_RDF_DollMigration_S_01".Translate(),
                "RDF_STC_PD_RDF_DollMigration_S_02".Translate(),
                "RDF_STC_PD_RDF_DollMigration_S_03".Translate(),
                "RDF_STC_PD_RDF_DollMigration_S_04".Translate());
            Add("RDF_PlayDrone", "RDF_DollMigration", true,
                "RDF_STC_PD_RDF_DollMigration_E_00".Translate(),
                "RDF_STC_PD_RDF_DollMigration_E_01".Translate(),
                "RDF_STC_PD_RDF_DollMigration_E_02".Translate());
            Add("RDF_PlayDrone", "RDF_DollRaid", false,
                "RDF_STC_PD_RDF_DollRaid_S_00".Translate(),
                "RDF_STC_PD_RDF_DollRaid_S_01".Translate(),
                "RDF_STC_PD_RDF_DollRaid_S_02".Translate(),
                "RDF_STC_PD_RDF_DollRaid_S_03".Translate(),
                "RDF_STC_PD_RDF_DollRaid_S_04".Translate());
            Add("RDF_PlayDrone", "RDF_DollRaid", true,
                "RDF_STC_PD_RDF_DollRaid_E_00".Translate(),
                "RDF_STC_PD_RDF_DollRaid_E_01".Translate(),
                "RDF_STC_PD_RDF_DollRaid_E_02".Translate(),
                "RDF_STC_PD_RDF_DollRaid_E_03".Translate());
            Add("RDF_PlayDrone", "RDF_FacehuggerInfestation", false,
                "RDF_STC_PD_RDF_FacehuggerInfestation_S_00".Translate(),
                "RDF_STC_PD_RDF_FacehuggerInfestation_S_01".Translate(),
                "RDF_STC_PD_RDF_FacehuggerInfestation_S_02".Translate(),
                "RDF_STC_PD_RDF_FacehuggerInfestation_S_03".Translate(),
                "RDF_STC_PD_RDF_FacehuggerInfestation_S_04".Translate());
            Add("RDF_PlayDrone", "RDF_WigglerInfestation", false,
                "RDF_STC_PD_RDF_WigglerInfestation_S_00".Translate(),
                "RDF_STC_PD_RDF_WigglerInfestation_S_01".Translate(),
                "RDF_STC_PD_RDF_WigglerInfestation_S_02".Translate(),
                "RDF_STC_PD_RDF_WigglerInfestation_S_03".Translate(),
                "RDF_STC_PD_RDF_WigglerInfestation_S_04".Translate());
            Add("RDF_PlayDrone", "RDF_FeralPulseIncident", false,
                "RDF_STC_PD_RDF_FeralPulseIncident_S_00".Translate(),
                "RDF_STC_PD_RDF_FeralPulseIncident_S_01".Translate(),
                "RDF_STC_PD_RDF_FeralPulseIncident_S_02".Translate(),
                "RDF_STC_PD_RDF_FeralPulseIncident_S_03".Translate(),
                "RDF_STC_PD_RDF_FeralPulseIncident_S_04".Translate());
            Add("RDF_PlayDrone", "RDF_FeralPulseIncident", true,
                "RDF_STC_PD_RDF_FeralPulseIncident_E_00".Translate(),
                "RDF_STC_PD_RDF_FeralPulseIncident_E_01".Translate(),
                "RDF_STC_PD_RDF_FeralPulseIncident_E_02".Translate());
            Add("RDF_PlayDrone", "MeteoriteImpact", false,
                "RDF_STC_PD_MeteoriteImpact_S_00".Translate(),
                "RDF_STC_PD_MeteoriteImpact_S_01".Translate(),
                "RDF_STC_PD_MeteoriteImpact_S_02".Translate(),
                "RDF_STC_PD_MeteoriteImpact_S_03".Translate());
            Add("RDF_PlayDrone", "ResourcePodCrash", false,
                "RDF_STC_PD_ResourcePodCrash_S_00".Translate(),
                "RDF_STC_PD_ResourcePodCrash_S_01".Translate(),
                "RDF_STC_PD_ResourcePodCrash_S_02".Translate(),
                "RDF_STC_PD_ResourcePodCrash_S_03".Translate());
            Add("RDF_PlayDrone", "TraderCaravanArrival", false,
                "RDF_STC_PD_TraderCaravanArrival_S_00".Translate(),
                "RDF_STC_PD_TraderCaravanArrival_S_01".Translate(),
                "RDF_STC_PD_TraderCaravanArrival_S_02".Translate(),
                "RDF_STC_PD_TraderCaravanArrival_S_03".Translate());
            Add("RDF_PlayDrone", "RDF_DronePulseIncident", false,
                "RDF_STC_PD_RDF_DronePulseIncident_S_00".Translate(),
                "RDF_STC_PD_RDF_DronePulseIncident_S_01".Translate());
            Add("RDF_PlayDrone", "RDF_DronePulseIncident", true,
                "RDF_STC_PD_RDF_DronePulseIncident_E_00".Translate(),
                "RDF_STC_PD_RDF_DronePulseIncident_E_01".Translate());
            Add("RDF_PlayDrone", "RDF_Mimic", false,
                "RDF_STC_PD_RDF_Mimic_S_00".Translate(),
                "RDF_STC_PD_RDF_Mimic_S_01".Translate());
            Add("RDF_PlayDrone", "RDF_Mimic", true,
                "RDF_STC_PD_RDF_Mimic_E_00".Translate());

            Add("RDF_PlayDrone", "RDF_FutaInBlack", false,
                "RDF_STC_PD_RDF_FutaInBlack_S_00".Translate(),
                "RDF_STC_PD_RDF_FutaInBlack_S_01".Translate(),
                "RDF_STC_PD_RDF_FutaInBlack_S_02".Translate());

            // -------------------- MISTRESS --------------------
            Add("RDF_Mistress", "RaidEnemy", false,
                "RDF_STC_MS_RaidEnemy_S_00".Translate(),
                "RDF_STC_MS_RaidEnemy_S_01".Translate(),
                "RDF_STC_MS_RaidEnemy_S_02".Translate(),
                "RDF_STC_MS_RaidEnemy_S_03".Translate(),
                "RDF_STC_MS_RaidEnemy_S_04".Translate());
            Add("RDF_Mistress", "RaidEnemy", true,
                "RDF_STC_MS_RaidEnemy_E_00".Translate(),
                "RDF_STC_MS_RaidEnemy_E_01".Translate(),
                "RDF_STC_MS_RaidEnemy_E_02".Translate(),
                "RDF_STC_MS_RaidEnemy_E_03".Translate());
            Add("RDF_Mistress", "RDF_PinkLatexFogIncident", false,
                "RDF_STC_MS_RDF_PinkLatexFogIncident_S_00".Translate(),
                "RDF_STC_MS_RDF_PinkLatexFogIncident_S_01".Translate(),
                "RDF_STC_MS_RDF_PinkLatexFogIncident_S_02".Translate(),
                "RDF_STC_MS_RDF_PinkLatexFogIncident_S_03".Translate(),
                "RDF_STC_MS_RDF_PinkLatexFogIncident_S_04".Translate());
            Add("RDF_Mistress", "RDF_PinkLatexFogIncident", true,
                "RDF_STC_MS_RDF_PinkLatexFogIncident_E_00".Translate(),
                "RDF_STC_MS_RDF_PinkLatexFogIncident_E_01".Translate(),
                "RDF_STC_MS_RDF_PinkLatexFogIncident_E_02".Translate());
            Add("RDF_Mistress", "RDF_BlackLatexFogIncident", false,
                "RDF_STC_MS_RDF_BlackLatexFogIncident_S_00".Translate(),
                "RDF_STC_MS_RDF_BlackLatexFogIncident_S_01".Translate(),
                "RDF_STC_MS_RDF_BlackLatexFogIncident_S_02".Translate(),
                "RDF_STC_MS_RDF_BlackLatexFogIncident_S_03".Translate(),
                "RDF_STC_MS_RDF_BlackLatexFogIncident_S_04".Translate());
            Add("RDF_Mistress", "RDF_BlackLatexFogIncident", true,
                "RDF_STC_MS_RDF_BlackLatexFogIncident_E_00".Translate(),
                "RDF_STC_MS_RDF_BlackLatexFogIncident_E_01".Translate(),
                "RDF_STC_MS_RDF_BlackLatexFogIncident_E_02".Translate());
            Add("RDF_Mistress", "RDF_LatexFlooding", false,
                "RDF_STC_MS_RDF_LatexFlooding_S_00".Translate(),
                "RDF_STC_MS_RDF_LatexFlooding_S_01".Translate(),
                "RDF_STC_MS_RDF_LatexFlooding_S_02".Translate(),
                "RDF_STC_MS_RDF_LatexFlooding_S_03".Translate(),
                "RDF_STC_MS_RDF_LatexFlooding_S_04".Translate());
            Add("RDF_Mistress", "RDF_LatexFlooding", true,
                "RDF_STC_MS_RDF_LatexFlooding_E_00".Translate(),
                "RDF_STC_MS_RDF_LatexFlooding_E_01".Translate(),
                "RDF_STC_MS_RDF_LatexFlooding_E_02".Translate());
            Add("RDF_Mistress", "RDF_LatexGeysers", false,
                "RDF_STC_MS_RDF_LatexGeysers_S_00".Translate(),
                "RDF_STC_MS_RDF_LatexGeysers_S_01".Translate(),
                "RDF_STC_MS_RDF_LatexGeysers_S_02".Translate(),
                "RDF_STC_MS_RDF_LatexGeysers_S_03".Translate(),
                "RDF_STC_MS_RDF_LatexGeysers_S_04".Translate());
            Add("RDF_Mistress", "RDF_CreatureMigration", false,
                "RDF_STC_MS_RDF_CreatureMigration_S_00".Translate(),
                "RDF_STC_MS_RDF_CreatureMigration_S_01".Translate(),
                "RDF_STC_MS_RDF_CreatureMigration_S_02".Translate(),
                "RDF_STC_MS_RDF_CreatureMigration_S_03".Translate(),
                "RDF_STC_MS_RDF_CreatureMigration_S_04".Translate());
            Add("RDF_Mistress", "RDF_CreatureMigration", true,
                "RDF_STC_MS_RDF_CreatureMigration_E_00".Translate(),
                "RDF_STC_MS_RDF_CreatureMigration_E_01".Translate(),
                "RDF_STC_MS_RDF_CreatureMigration_E_02".Translate());
            Add("RDF_Mistress", "RDF_DollMigration", false,
                "RDF_STC_MS_RDF_DollMigration_S_00".Translate(),
                "RDF_STC_MS_RDF_DollMigration_S_01".Translate(),
                "RDF_STC_MS_RDF_DollMigration_S_02".Translate(),
                "RDF_STC_MS_RDF_DollMigration_S_03".Translate(),
                "RDF_STC_MS_RDF_DollMigration_S_04".Translate());
            Add("RDF_Mistress", "RDF_DollMigration", true,
                "RDF_STC_MS_RDF_DollMigration_E_00".Translate(),
                "RDF_STC_MS_RDF_DollMigration_E_01".Translate(),
                "RDF_STC_MS_RDF_DollMigration_E_02".Translate());
            Add("RDF_Mistress", "RDF_DollRaid", false,
                "RDF_STC_MS_RDF_DollRaid_S_00".Translate(),
                "RDF_STC_MS_RDF_DollRaid_S_01".Translate(),
                "RDF_STC_MS_RDF_DollRaid_S_02".Translate(),
                "RDF_STC_MS_RDF_DollRaid_S_03".Translate(),
                "RDF_STC_MS_RDF_DollRaid_S_04".Translate());
            Add("RDF_Mistress", "RDF_DollRaid", true,
                "RDF_STC_MS_RDF_DollRaid_E_00".Translate(),
                "RDF_STC_MS_RDF_DollRaid_E_01".Translate(),
                "RDF_STC_MS_RDF_DollRaid_E_02".Translate(),
                "RDF_STC_MS_RDF_DollRaid_E_03".Translate());
            Add("RDF_Mistress", "RDF_FacehuggerInfestation", false,
                "RDF_STC_MS_RDF_FacehuggerInfestation_S_00".Translate(),
                "RDF_STC_MS_RDF_FacehuggerInfestation_S_01".Translate(),
                "RDF_STC_MS_RDF_FacehuggerInfestation_S_02".Translate(),
                "RDF_STC_MS_RDF_FacehuggerInfestation_S_03".Translate(),
                "RDF_STC_MS_RDF_FacehuggerInfestation_S_04".Translate());
            Add("RDF_Mistress", "RDF_WigglerInfestation", false,
                "RDF_STC_MS_RDF_WigglerInfestation_S_00".Translate(),
                "RDF_STC_MS_RDF_WigglerInfestation_S_01".Translate(),
                "RDF_STC_MS_RDF_WigglerInfestation_S_02".Translate(),
                "RDF_STC_MS_RDF_WigglerInfestation_S_03".Translate(),
                "RDF_STC_MS_RDF_WigglerInfestation_S_04".Translate());
            Add("RDF_Mistress", "RDF_FeralPulseIncident", false,
                "RDF_STC_MS_RDF_FeralPulseIncident_S_00".Translate(),
                "RDF_STC_MS_RDF_FeralPulseIncident_S_01".Translate(),
                "RDF_STC_MS_RDF_FeralPulseIncident_S_02".Translate(),
                "RDF_STC_MS_RDF_FeralPulseIncident_S_03".Translate(),
                "RDF_STC_MS_RDF_FeralPulseIncident_S_04".Translate());
            Add("RDF_Mistress", "RDF_FeralPulseIncident", true,
                "RDF_STC_MS_RDF_FeralPulseIncident_E_00".Translate(),
                "RDF_STC_MS_RDF_FeralPulseIncident_E_01".Translate(),
                "RDF_STC_MS_RDF_FeralPulseIncident_E_02".Translate());
            Add("RDF_Mistress", "MeteoriteImpact", false,
                "RDF_STC_MS_MeteoriteImpact_S_00".Translate(),
                "RDF_STC_MS_MeteoriteImpact_S_01".Translate(),
                "RDF_STC_MS_MeteoriteImpact_S_02".Translate(),
                "RDF_STC_MS_MeteoriteImpact_S_03".Translate());
            Add("RDF_Mistress", "ResourcePodCrash", false,
                "RDF_STC_MS_ResourcePodCrash_S_00".Translate(),
                "RDF_STC_MS_ResourcePodCrash_S_01".Translate(),
                "RDF_STC_MS_ResourcePodCrash_S_02".Translate(),
                "RDF_STC_MS_ResourcePodCrash_S_03".Translate());
            Add("RDF_Mistress", "TraderCaravanArrival", false,
                "RDF_STC_MS_TraderCaravanArrival_S_00".Translate(),
                "RDF_STC_MS_TraderCaravanArrival_S_01".Translate(),
                "RDF_STC_MS_TraderCaravanArrival_S_02".Translate(),
                "RDF_STC_MS_TraderCaravanArrival_S_03".Translate());
            Add("RDF_Mistress", "RDF_DronePulseIncident", false,
                "RDF_STC_MS_RDF_DronePulseIncident_S_00".Translate(),
                "RDF_STC_MS_RDF_DronePulseIncident_S_01".Translate());
            Add("RDF_Mistress", "RDF_DronePulseIncident", true,
                "RDF_STC_MS_RDF_DronePulseIncident_E_00".Translate());
            Add("RDF_Mistress", "RDF_Mimic", false,
                "RDF_STC_MS_RDF_Mimic_S_00".Translate(),
                "RDF_STC_MS_RDF_Mimic_S_01".Translate());
            Add("RDF_Mistress", "RDF_Mimic", true,
                "RDF_STC_MS_RDF_Mimic_E_00".Translate());

            Add("RDF_Mistress", "RDF_FutaInBlack", false,
                "RDF_STC_MS_RDF_FutaInBlack_S_00".Translate(),
                "RDF_STC_MS_RDF_FutaInBlack_S_01".Translate(),
                "RDF_STC_MS_RDF_FutaInBlack_S_02".Translate());

            // -------------------- CASSANDRA --------------------
            Add("Cassandra", "RaidEnemy", false,
                "RDF_STC_CA_RaidEnemy_S_00".Translate(),
                "RDF_STC_CA_RaidEnemy_S_01".Translate(),
                "RDF_STC_CA_RaidEnemy_S_02".Translate());
            Add("Cassandra", "RaidEnemy", true,
                "RDF_STC_CA_RaidEnemy_E_00".Translate(),
                "RDF_STC_CA_RaidEnemy_E_01".Translate(),
                "RDF_STC_CA_RaidEnemy_E_02".Translate());
            Add("Cassandra", "RDF_PinkLatexFogIncident", false,
                "RDF_STC_CA_RDF_PinkLatexFogIncident_S_00".Translate(),
                "RDF_STC_CA_RDF_PinkLatexFogIncident_S_01".Translate(),
                "RDF_STC_CA_RDF_PinkLatexFogIncident_S_02".Translate());
            Add("Cassandra", "RDF_PinkLatexFogIncident", true,
                "RDF_STC_CA_RDF_PinkLatexFogIncident_E_00".Translate(),
                "RDF_STC_CA_RDF_PinkLatexFogIncident_E_01".Translate(),
                "RDF_STC_CA_RDF_PinkLatexFogIncident_E_02".Translate());
            Add("Cassandra", "RDF_BlackLatexFogIncident", false,
                "RDF_STC_CA_RDF_BlackLatexFogIncident_S_00".Translate(),
                "RDF_STC_CA_RDF_BlackLatexFogIncident_S_01".Translate(),
                "RDF_STC_CA_RDF_BlackLatexFogIncident_S_02".Translate());
            Add("Cassandra", "RDF_BlackLatexFogIncident", true,
                "RDF_STC_CA_RDF_BlackLatexFogIncident_E_00".Translate(),
                "RDF_STC_CA_RDF_BlackLatexFogIncident_E_01".Translate(),
                "RDF_STC_CA_RDF_BlackLatexFogIncident_E_02".Translate());
            Add("Cassandra", "RDF_LatexFlooding", false,
                "RDF_STC_CA_RDF_LatexFlooding_S_00".Translate(),
                "RDF_STC_CA_RDF_LatexFlooding_S_01".Translate(),
                "RDF_STC_CA_RDF_LatexFlooding_S_02".Translate());
            Add("Cassandra", "RDF_LatexFlooding", true,
                "RDF_STC_CA_RDF_LatexFlooding_E_00".Translate(),
                "RDF_STC_CA_RDF_LatexFlooding_E_01".Translate(),
                "RDF_STC_CA_RDF_LatexFlooding_E_02".Translate());
            Add("Cassandra", "RDF_LatexGeysers", false,
                "RDF_STC_CA_RDF_LatexGeysers_S_00".Translate(),
                "RDF_STC_CA_RDF_LatexGeysers_S_01".Translate(),
                "RDF_STC_CA_RDF_LatexGeysers_S_02".Translate());
            Add("Cassandra", "RDF_CreatureMigration", false,
                "RDF_STC_CA_RDF_CreatureMigration_S_00".Translate(),
                "RDF_STC_CA_RDF_CreatureMigration_S_01".Translate(),
                "RDF_STC_CA_RDF_CreatureMigration_S_02".Translate());
            Add("Cassandra", "RDF_CreatureMigration", true,
                "RDF_STC_CA_RDF_CreatureMigration_E_00".Translate(),
                "RDF_STC_CA_RDF_CreatureMigration_E_01".Translate(),
                "RDF_STC_CA_RDF_CreatureMigration_E_02".Translate());
            Add("Cassandra", "RDF_DollMigration", false,
                "RDF_STC_CA_RDF_DollMigration_S_00".Translate(),
                "RDF_STC_CA_RDF_DollMigration_S_01".Translate(),
                "RDF_STC_CA_RDF_DollMigration_S_02".Translate());
            Add("Cassandra", "RDF_DollMigration", true,
                "RDF_STC_CA_RDF_DollMigration_E_00".Translate(),
                "RDF_STC_CA_RDF_DollMigration_E_01".Translate(),
                "RDF_STC_CA_RDF_DollMigration_E_02".Translate());
            Add("Cassandra", "RDF_DollRaid", false,
                "RDF_STC_CA_RDF_DollRaid_S_00".Translate(),
                "RDF_STC_CA_RDF_DollRaid_S_01".Translate(),
                "RDF_STC_CA_RDF_DollRaid_S_02".Translate());
            Add("Cassandra", "RDF_DollRaid", true,
                "RDF_STC_CA_RDF_DollRaid_E_00".Translate(),
                "RDF_STC_CA_RDF_DollRaid_E_01".Translate(),
                "RDF_STC_CA_RDF_DollRaid_E_02".Translate());
            Add("Cassandra", "RDF_FacehuggerInfestation", false,
                "RDF_STC_CA_RDF_FacehuggerInfestation_S_00".Translate(),
                "RDF_STC_CA_RDF_FacehuggerInfestation_S_01".Translate(),
                "RDF_STC_CA_RDF_FacehuggerInfestation_S_02".Translate());
            Add("Cassandra", "RDF_WigglerInfestation", false,
                "RDF_STC_CA_RDF_WigglerInfestation_S_00".Translate(),
                "RDF_STC_CA_RDF_WigglerInfestation_S_01".Translate(),
                "RDF_STC_CA_RDF_WigglerInfestation_S_02".Translate());
            Add("Cassandra", "RDF_FeralPulseIncident", false,
                "RDF_STC_CA_RDF_FeralPulseIncident_S_00".Translate(),
                "RDF_STC_CA_RDF_FeralPulseIncident_S_01".Translate(),
                "RDF_STC_CA_RDF_FeralPulseIncident_S_02".Translate());
            Add("Cassandra", "RDF_FeralPulseIncident", true,
                "RDF_STC_CA_RDF_FeralPulseIncident_E_00".Translate(),
                "RDF_STC_CA_RDF_FeralPulseIncident_E_01".Translate(),
                "RDF_STC_CA_RDF_FeralPulseIncident_E_02".Translate());
            Add("Cassandra", "MeteoriteImpact", false,
                "RDF_STC_CA_MeteoriteImpact_S_00".Translate(),
                "RDF_STC_CA_MeteoriteImpact_S_01".Translate(),
                "RDF_STC_CA_MeteoriteImpact_S_02".Translate());
            Add("Cassandra", "ResourcePodCrash", false,
                "RDF_STC_CA_ResourcePodCrash_S_00".Translate(),
                "RDF_STC_CA_ResourcePodCrash_S_01".Translate(),
                "RDF_STC_CA_ResourcePodCrash_S_02".Translate());
            Add("Cassandra", "TraderCaravanArrival", false,
                "RDF_STC_CA_TraderCaravanArrival_S_00".Translate(),
                "RDF_STC_CA_TraderCaravanArrival_S_01".Translate(),
                "RDF_STC_CA_TraderCaravanArrival_S_02".Translate());

            // -------------------- PHOEBE --------------------
            Add("Phoebe", "RaidEnemy", false,
                "RDF_STC_PH_RaidEnemy_S_00".Translate(),
                "RDF_STC_PH_RaidEnemy_S_01".Translate(),
                "RDF_STC_PH_RaidEnemy_S_02".Translate());
            Add("Phoebe", "RaidEnemy", true,
                "RDF_STC_PH_RaidEnemy_E_00".Translate(),
                "RDF_STC_PH_RaidEnemy_E_01".Translate(),
                "RDF_STC_PH_RaidEnemy_E_02".Translate());
            Add("Phoebe", "RDF_PinkLatexFogIncident", false,
                "RDF_STC_PH_RDF_PinkLatexFogIncident_S_00".Translate(),
                "RDF_STC_PH_RDF_PinkLatexFogIncident_S_01".Translate(),
                "RDF_STC_PH_RDF_PinkLatexFogIncident_S_02".Translate());
            Add("Phoebe", "RDF_PinkLatexFogIncident", true,
                "RDF_STC_PH_RDF_PinkLatexFogIncident_E_00".Translate(),
                "RDF_STC_PH_RDF_PinkLatexFogIncident_E_01".Translate(),
                "RDF_STC_PH_RDF_PinkLatexFogIncident_E_02".Translate());
            Add("Phoebe", "RDF_BlackLatexFogIncident", false,
                "RDF_STC_PH_RDF_BlackLatexFogIncident_S_00".Translate(),
                "RDF_STC_PH_RDF_BlackLatexFogIncident_S_01".Translate(),
                "RDF_STC_PH_RDF_BlackLatexFogIncident_S_02".Translate());
            Add("Phoebe", "RDF_BlackLatexFogIncident", true,
                "RDF_STC_PH_RDF_BlackLatexFogIncident_E_00".Translate(),
                "RDF_STC_PH_RDF_BlackLatexFogIncident_E_01".Translate(),
                "RDF_STC_PH_RDF_BlackLatexFogIncident_E_02".Translate());
            Add("Phoebe", "RDF_LatexFlooding", false,
                "RDF_STC_PH_RDF_LatexFlooding_S_00".Translate(),
                "RDF_STC_PH_RDF_LatexFlooding_S_01".Translate(),
                "RDF_STC_PH_RDF_LatexFlooding_S_02".Translate());
            Add("Phoebe", "RDF_LatexFlooding", true,
                "RDF_STC_PH_RDF_LatexFlooding_E_00".Translate(),
                "RDF_STC_PH_RDF_LatexFlooding_E_01".Translate(),
                "RDF_STC_PH_RDF_LatexFlooding_E_02".Translate());
            Add("Phoebe", "RDF_LatexGeysers", false,
                "RDF_STC_PH_RDF_LatexGeysers_S_00".Translate(),
                "RDF_STC_PH_RDF_LatexGeysers_S_01".Translate(),
                "RDF_STC_PH_RDF_LatexGeysers_S_02".Translate());
            Add("Phoebe", "RDF_CreatureMigration", false,
                "RDF_STC_PH_RDF_CreatureMigration_S_00".Translate(),
                "RDF_STC_PH_RDF_CreatureMigration_S_01".Translate(),
                "RDF_STC_PH_RDF_CreatureMigration_S_02".Translate());
            Add("Phoebe", "RDF_CreatureMigration", true,
                "RDF_STC_PH_RDF_CreatureMigration_E_00".Translate(),
                "RDF_STC_PH_RDF_CreatureMigration_E_01".Translate(),
                "RDF_STC_PH_RDF_CreatureMigration_E_02".Translate());
            Add("Phoebe", "RDF_DollMigration", false,
                "RDF_STC_PH_RDF_DollMigration_S_00".Translate(),
                "RDF_STC_PH_RDF_DollMigration_S_01".Translate(),
                "RDF_STC_PH_RDF_DollMigration_S_02".Translate());
            Add("Phoebe", "RDF_DollMigration", true,
                "RDF_STC_PH_RDF_DollMigration_E_00".Translate(),
                "RDF_STC_PH_RDF_DollMigration_E_01".Translate(),
                "RDF_STC_PH_RDF_DollMigration_E_02".Translate());
            Add("Phoebe", "RDF_DollRaid", false,
                "RDF_STC_PH_RDF_DollRaid_S_00".Translate(),
                "RDF_STC_PH_RDF_DollRaid_S_01".Translate(),
                "RDF_STC_PH_RDF_DollRaid_S_02".Translate());
            Add("Phoebe", "RDF_DollRaid", true,
                "RDF_STC_PH_RDF_DollRaid_E_00".Translate(),
                "RDF_STC_PH_RDF_DollRaid_E_01".Translate(),
                "RDF_STC_PH_RDF_DollRaid_E_02".Translate());
            Add("Phoebe", "RDF_FacehuggerInfestation", false,
                "RDF_STC_PH_RDF_FacehuggerInfestation_S_00".Translate(),
                "RDF_STC_PH_RDF_FacehuggerInfestation_S_01".Translate(),
                "RDF_STC_PH_RDF_FacehuggerInfestation_S_02".Translate());
            Add("Phoebe", "RDF_WigglerInfestation", false,
                "RDF_STC_PH_RDF_WigglerInfestation_S_00".Translate(),
                "RDF_STC_PH_RDF_WigglerInfestation_S_01".Translate(),
                "RDF_STC_PH_RDF_WigglerInfestation_S_02".Translate());
            Add("Phoebe", "RDF_FeralPulseIncident", false,
                "RDF_STC_PH_RDF_FeralPulseIncident_S_00".Translate(),
                "RDF_STC_PH_RDF_FeralPulseIncident_S_01".Translate(),
                "RDF_STC_PH_RDF_FeralPulseIncident_S_02".Translate());
            Add("Phoebe", "RDF_FeralPulseIncident", true,
                "RDF_STC_PH_RDF_FeralPulseIncident_E_00".Translate(),
                "RDF_STC_PH_RDF_FeralPulseIncident_E_01".Translate(),
                "RDF_STC_PH_RDF_FeralPulseIncident_E_02".Translate());
            Add("Phoebe", "MeteoriteImpact", false,
                "RDF_STC_PH_MeteoriteImpact_S_00".Translate(),
                "RDF_STC_PH_MeteoriteImpact_S_01".Translate(),
                "RDF_STC_PH_MeteoriteImpact_S_02".Translate());
            Add("Phoebe", "ResourcePodCrash", false,
                "RDF_STC_PH_ResourcePodCrash_S_00".Translate(),
                "RDF_STC_PH_ResourcePodCrash_S_01".Translate(),
                "RDF_STC_PH_ResourcePodCrash_S_02".Translate());
            Add("Phoebe", "TraderCaravanArrival", false,
                "RDF_STC_PH_TraderCaravanArrival_S_00".Translate(),
                "RDF_STC_PH_TraderCaravanArrival_S_01".Translate(),
                "RDF_STC_PH_TraderCaravanArrival_S_02".Translate());

            // -------------------- RANDY --------------------
            Add("Randy", "RaidEnemy", false,
                "RDF_STC_RA_RaidEnemy_S_00".Translate(),
                "RDF_STC_RA_RaidEnemy_S_01".Translate(),
                "RDF_STC_RA_RaidEnemy_S_02".Translate());
            Add("Randy", "RaidEnemy", true,
                "RDF_STC_RA_RaidEnemy_E_00".Translate(),
                "RDF_STC_RA_RaidEnemy_E_01".Translate(),
                "RDF_STC_RA_RaidEnemy_E_02".Translate());
            Add("Randy", "RDF_PinkLatexFogIncident", false,
                "RDF_STC_RA_RDF_PinkLatexFogIncident_S_00".Translate(),
                "RDF_STC_RA_RDF_PinkLatexFogIncident_S_01".Translate(),
                "RDF_STC_RA_RDF_PinkLatexFogIncident_S_02".Translate());
            Add("Randy", "RDF_PinkLatexFogIncident", true,
                "RDF_STC_RA_RDF_PinkLatexFogIncident_E_00".Translate(),
                "RDF_STC_RA_RDF_PinkLatexFogIncident_E_01".Translate(),
                "RDF_STC_RA_RDF_PinkLatexFogIncident_E_02".Translate());
            Add("Randy", "RDF_BlackLatexFogIncident", false,
                "RDF_STC_RA_RDF_BlackLatexFogIncident_S_00".Translate(),
                "RDF_STC_RA_RDF_BlackLatexFogIncident_S_01".Translate(),
                "RDF_STC_RA_RDF_BlackLatexFogIncident_S_02".Translate());
            Add("Randy", "RDF_BlackLatexFogIncident", true,
                "RDF_STC_RA_RDF_BlackLatexFogIncident_E_00".Translate(),
                "RDF_STC_RA_RDF_BlackLatexFogIncident_E_01".Translate(),
                "RDF_STC_RA_RDF_BlackLatexFogIncident_E_02".Translate());
            Add("Randy", "RDF_LatexFlooding", false,
                "RDF_STC_RA_RDF_LatexFlooding_S_00".Translate(),
                "RDF_STC_RA_RDF_LatexFlooding_S_01".Translate(),
                "RDF_STC_RA_RDF_LatexFlooding_S_02".Translate());
            Add("Randy", "RDF_LatexFlooding", true,
                "RDF_STC_RA_RDF_LatexFlooding_E_00".Translate(),
                "RDF_STC_RA_RDF_LatexFlooding_E_01".Translate(),
                "RDF_STC_RA_RDF_LatexFlooding_E_02".Translate());
            Add("Randy", "RDF_LatexGeysers", false,
                "RDF_STC_RA_RDF_LatexGeysers_S_00".Translate(),
                "RDF_STC_RA_RDF_LatexGeysers_S_01".Translate(),
                "RDF_STC_RA_RDF_LatexGeysers_S_02".Translate());
            Add("Randy", "RDF_CreatureMigration", false,
                "RDF_STC_RA_RDF_CreatureMigration_S_00".Translate(),
                "RDF_STC_RA_RDF_CreatureMigration_S_01".Translate(),
                "RDF_STC_RA_RDF_CreatureMigration_S_02".Translate());
            Add("Randy", "RDF_CreatureMigration", true,
                "RDF_STC_RA_RDF_CreatureMigration_E_00".Translate(),
                "RDF_STC_RA_RDF_CreatureMigration_E_01".Translate(),
                "RDF_STC_RA_RDF_CreatureMigration_E_02".Translate());
            Add("Randy", "RDF_DollMigration", false,
                "RDF_STC_RA_RDF_DollMigration_S_00".Translate(),
                "RDF_STC_RA_RDF_DollMigration_S_01".Translate(),
                "RDF_STC_RA_RDF_DollMigration_S_02".Translate());
            Add("Randy", "RDF_DollMigration", true,
                "RDF_STC_RA_RDF_DollMigration_E_00".Translate(),
                "RDF_STC_RA_RDF_DollMigration_E_01".Translate(),
                "RDF_STC_RA_RDF_DollMigration_E_02".Translate());
            Add("Randy", "RDF_DollRaid", false,
                "RDF_STC_RA_RDF_DollRaid_S_00".Translate(),
                "RDF_STC_RA_RDF_DollRaid_S_01".Translate(),
                "RDF_STC_RA_RDF_DollRaid_S_02".Translate());
            Add("Randy", "RDF_DollRaid", true,
                "RDF_STC_RA_RDF_DollRaid_E_00".Translate(),
                "RDF_STC_RA_RDF_DollRaid_E_01".Translate(),
                "RDF_STC_RA_RDF_DollRaid_E_02".Translate());
            Add("Randy", "RDF_FacehuggerInfestation", false,
                "RDF_STC_RA_RDF_FacehuggerInfestation_S_00".Translate(),
                "RDF_STC_RA_RDF_FacehuggerInfestation_S_01".Translate(),
                "RDF_STC_RA_RDF_FacehuggerInfestation_S_02".Translate());
            Add("Randy", "RDF_WigglerInfestation", false,
                "RDF_STC_RA_RDF_WigglerInfestation_S_00".Translate(),
                "RDF_STC_RA_RDF_WigglerInfestation_S_01".Translate(),
                "RDF_STC_RA_RDF_WigglerInfestation_S_02".Translate());
            Add("Randy", "RDF_FeralPulseIncident", false,
                "RDF_STC_RA_RDF_FeralPulseIncident_S_00".Translate(),
                "RDF_STC_RA_RDF_FeralPulseIncident_S_01".Translate(),
                "RDF_STC_RA_RDF_FeralPulseIncident_S_02".Translate());
            Add("Randy", "RDF_FeralPulseIncident", true,
                "RDF_STC_RA_RDF_FeralPulseIncident_E_00".Translate(),
                "RDF_STC_RA_RDF_FeralPulseIncident_E_01".Translate(),
                "RDF_STC_RA_RDF_FeralPulseIncident_E_02".Translate());
            Add("Randy", "MeteoriteImpact", false,
                "RDF_STC_RA_MeteoriteImpact_S_00".Translate(),
                "RDF_STC_RA_MeteoriteImpact_S_01".Translate(),
                "RDF_STC_RA_MeteoriteImpact_S_02".Translate());
            Add("Randy", "ResourcePodCrash", false,
                "RDF_STC_RA_ResourcePodCrash_S_00".Translate(),
                "RDF_STC_RA_ResourcePodCrash_S_01".Translate(),
                "RDF_STC_RA_ResourcePodCrash_S_02".Translate());
            Add("Randy", "TraderCaravanArrival", false,
                "RDF_STC_RA_TraderCaravanArrival_S_00".Translate(),
                "RDF_STC_RA_TraderCaravanArrival_S_01".Translate(),
                "RDF_STC_RA_TraderCaravanArrival_S_02".Translate());
        }

        public static bool TryGetLines(string storytellerDefName, string eventDefName, bool ending, out string[] lines)
        {
            lines = null;
            if (string.IsNullOrEmpty(storytellerDefName) || string.IsNullOrEmpty(eventDefName))
            {
                return false;
            }

            string normalizedStoryteller = NormalizeStoryteller(storytellerDefName);
            return Lines.TryGetValue(Key(normalizedStoryteller, eventDefName, ending), out lines)
                && lines != null
                && lines.Length > 0;
        }

        public static string VoiceDefName(string storytellerDefName, string eventDefName, bool ending, int lineIndex)
        {
            string normalizedStoryteller = NormalizeStoryteller(storytellerDefName);
            string speakerCode;
            if (normalizedStoryteller == "RDF_PlayDrone")
            {
                speakerCode = "PD";
            }
            else if (normalizedStoryteller == "RDF_Mistress")
            {
                speakerCode = "MS";
            }
            else
            {
                return null;
            }

            if (string.IsNullOrEmpty(eventDefName) || lineIndex < 0)
            {
                return null;
            }

            return "RDFST_VO_" + speakerCode + "_" + eventDefName + "_" +
                (ending ? "E" : "S") + "_" + lineIndex.ToString("00");
        }

        private static void Add(string storyteller, string eventName, bool ending, params string[] lines)
        {
            Lines[Key(storyteller, eventName, ending)] = lines;
        }

        private static string Key(string storyteller, string eventName, bool ending)
        {
            return storyteller + "|" + eventName + "|" + (ending ? "end" : "start");
        }

        private static string NormalizeStoryteller(string defName)
        {
            if (defName.Equals("Randy_Random", StringComparison.OrdinalIgnoreCase))
            {
                return "Randy";
            }

            return defName;
        }
    }
}
