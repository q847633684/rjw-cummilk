using System;
using System.Collections.Generic;
using System.Reflection;
using RimWorld;
using UnityEngine;
using Verse;

namespace RDF.Events.Fog
{
    // Forced-weather structure follows the vanilla/Anomaly condition pattern.
    // Environmental coating deliberately reuses RDF Biomes' existing Hediff defs by defName,
    // so RDF Events does not hard-reference RDF.Biomes.dll.
    //
    // Pink fog adds an optional RJW layer:
    // - adult humanlikes with pink coating get extra Sex-need decay while the fog is active;
    // - once colony-wide pink coating/arousal has built up, the fog can invoke RJW Events'
    //   own PsychicArouse incident once during that fog instance.
    // No RJW or RJW Events assembly is referenced directly.
    public class GameCondition_RDFLatexFog : GameCondition_ForceWeather
    {
        private const int ExposureIntervalTicks = 60;
        private const int RJWEscalationCheckIntervalTicks = 2500;

        // Stronger than RDF Biomes rain (0.002/sample). Existing v0.1a1 behavior retained.
        private const float FogExposurePerSample = 0.006f;

        private const float RJWEscalationMinimumAveragePinkCoating = 0.35f;
        private const float RJWArousedNeedThreshold = 0.50f;

        private const string PinkConditionDefName = "RDF_PinkLatexFog";
        private const string PinkCoatingDefName = "RDF_PinkLatexCoating";
        private const string BlackCoatingDefName = "RDF_BlackLatexCoating";
        private const string RJWPackageId = "rim.job.world";
        private const string RJWEventsPackageId = "c0ffee.rjw.events";
        private const string PsychicArouseIncidentDefName = "PsychicArouse";
        private const string PsychicArouseConditionDefName = "PsychicArouse";

        private bool rjwEscalationTriggered;
        private bool rjwEscalationFailureLogged;

        public override void GameConditionTick()
        {
            base.GameConditionTick();

            Map map = SingleMap;
            if (map == null || Find.TickManager == null)
            {
                return;
            }

            int ticksGame = Find.TickManager.TicksGame;
            bool isPinkFog = IsPinkFog;
            HediffDef coatingDef = CoatingDefForThisCondition();

            if (ticksGame % ExposureIntervalTicks == 0 && coatingDef != null)
            {
                ApplyFogExposure(map, coatingDef);
            }

            if (!isPinkFog || !ModsConfig.IsActive(RJWPackageId))
            {
                return;
            }

            HediffDef pinkCoatingDef = DefDatabase<HediffDef>.GetNamedSilentFail(PinkCoatingDefName);
            if (pinkCoatingDef == null)
            {
                return;
            }

            if (!rjwEscalationTriggered
                && ModsConfig.IsActive(RJWEventsPackageId)
                && ticksGame % RJWEscalationCheckIntervalTicks == 0)
            {
                TryEscalateIntoRJWEvent(map, pinkCoatingDef);
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref rjwEscalationTriggered, "rdfPinkFogRJWEscalationTriggered", false);
            Scribe_Values.Look(ref rjwEscalationFailureLogged, "rdfPinkFogRJWEscalationFailureLogged", false);
        }

        private bool IsPinkFog
        {
            get { return def != null && def.defName == PinkConditionDefName; }
        }

        private HediffDef CoatingDefForThisCondition()
        {
            string coatingName = IsPinkFog ? PinkCoatingDefName : BlackCoatingDefName;
            return DefDatabase<HediffDef>.GetNamedSilentFail(coatingName);
        }

        private static void ApplyFogExposure(Map map, HediffDef coatingDef)
        {
            IReadOnlyList<Pawn> pawns = map.mapPawns.AllPawnsSpawned;
            for (int i = 0; i < pawns.Count; i++)
            {
                Pawn pawn = pawns[i];
                if (!EligibleForFogExposure(pawn, map))
                {
                    continue;
                }

                ApplyExposure(pawn, coatingDef, FogExposurePerSample);
            }
        }

        private static bool EligibleForFogExposure(Pawn pawn, Map map)
        {
            return pawn != null
                && !pawn.Dead
                && pawn.Spawned
                && pawn.Map == map
                && pawn.health != null
                && pawn.RaceProps != null
                && !pawn.RaceProps.IsMechanoid
                && (pawn.RaceProps.Humanlike || pawn.RaceProps.Animal)
                && !pawn.Position.Roofed(map);
        }

        private static void ApplyExposure(Pawn pawn, HediffDef coatingDef, float amount)
        {
            if (pawn == null || coatingDef == null || amount <= 0f)
            {
                return;
            }

            Hediff coating = pawn.health.hediffSet.GetFirstHediffOfDef(coatingDef);
            if (coating == null)
            {
                coating = HediffMaker.MakeHediff(coatingDef, pawn);
                coating.Severity = Mathf.Clamp(amount, 0.01f, 1f);
                pawn.health.AddHediff(coating);
            }
            else
            {
                coating.Severity = Mathf.Clamp(coating.Severity + amount, 0.01f, 1f);
            }
        }

        // Same soft-detection strategy used by the inspected RDF Biomes v1.0 pink-coating hook.
        private static Need FindRJWSexNeed(Pawn pawn)
        {
            if (pawn == null || pawn.needs == null || pawn.needs.AllNeeds == null)
            {
                return null;
            }

            List<Need> needs = pawn.needs.AllNeeds;
            for (int i = 0; i < needs.Count; i++)
            {
                Need need = needs[i];
                if (need == null)
                {
                    continue;
                }

                string typeName = need.GetType().FullName ?? string.Empty;
                string defName = need.def == null ? string.Empty : (need.def.defName ?? string.Empty);

                bool looksLikeRJWSexNeed =
                    typeName.Equals("rjw.Need_Sex", StringComparison.Ordinal)
                    || typeName.EndsWith(".Need_Sex", StringComparison.Ordinal)
                    || defName.Equals("Sex", StringComparison.OrdinalIgnoreCase)
                    || defName.Equals("SexNeed", StringComparison.OrdinalIgnoreCase)
                    || (defName.IndexOf("RJW", StringComparison.OrdinalIgnoreCase) >= 0
                        && defName.IndexOf("Sex", StringComparison.OrdinalIgnoreCase) >= 0);

                if (looksLikeRJWSexNeed)
                {
                    return need;
                }
            }

            return null;
        }

        private void TryEscalateIntoRJWEvent(Map map, HediffDef pinkCoatingDef)
        {
            if (map == null || pinkCoatingDef == null || HasActivePsychicArouse(map))
            {
                return;
            }

            IReadOnlyList<Pawn> pawns = map.mapPawns.AllPawnsSpawned;
            int eligibleAdults = 0;
            int adultsWithSexNeed = 0;
            int arousedAdults = 0;
            float totalPinkSeverity = 0f;

            for (int i = 0; i < pawns.Count; i++)
            {
                Pawn pawn = pawns[i];
                if (!EligiblePlayerAdultForEscalation(pawn, map))
                {
                    continue;
                }

                Hediff coating = pawn.health.hediffSet.GetFirstHediffOfDef(pinkCoatingDef);
                if (coating == null || coating.Severity <= 0f)
                {
                    continue;
                }

                eligibleAdults++;
                totalPinkSeverity += Mathf.Clamp01(coating.Severity);

                Need sexNeed = FindRJWSexNeed(pawn);
                if (sexNeed != null)
                {
                    adultsWithSexNeed++;
                    if (sexNeed.CurLevel <= RJWArousedNeedThreshold)
                    {
                        arousedAdults++;
                    }
                }
            }

            if (eligibleAdults <= 0 || adultsWithSexNeed <= 0)
            {
                return;
            }

            float averagePinkSeverity = totalPinkSeverity / eligibleAdults;
            if (averagePinkSeverity < RJWEscalationMinimumAveragePinkCoating)
            {
                return;
            }

            float arousedFraction = (float)arousedAdults / adultsWithSexNeed;

            // Checked roughly once per RimWorld hour. At threshold this starts modestly,
            // then rises as both coating severity and actual RJW arousal build up.
            float chance = 0.025f + averagePinkSeverity * 0.075f + arousedFraction * 0.10f;
            chance = Mathf.Clamp(chance, 0.04f, 0.20f);

            if (!Rand.Chance(chance))
            {
                return;
            }

            if (TryInvokeRJWPsychicArouseIncident(map))
            {
                rjwEscalationTriggered = true;
            }
        }

        private static bool EligiblePlayerAdultForEscalation(Pawn pawn, Map map)
        {
            return pawn != null
                && !pawn.Dead
                && pawn.Spawned
                && pawn.Map == map
                && pawn.Faction == Faction.OfPlayer
                && pawn.health != null
                && pawn.RaceProps != null
                && pawn.RaceProps.Humanlike
                && !pawn.RaceProps.IsMechanoid
                && (pawn.DevelopmentalStage & DevelopmentalStage.Adult) != 0;
        }

        private static bool HasActivePsychicArouse(Map map)
        {
            if (map == null || map.gameConditionManager == null)
            {
                return false;
            }

            List<GameCondition> active = map.gameConditionManager.ActiveConditions;
            for (int i = 0; i < active.Count; i++)
            {
                GameCondition condition = active[i];
                if (condition != null
                    && condition.def != null
                    && condition.def.defName == PsychicArouseConditionDefName)
                {
                    return true;
                }
            }

            return false;
        }

        // Invoke RJW Events through RimWorld's IncidentDef/IncidentWorker surface by reflection.
        // This keeps c0ffee.rjw.events a true optional integration and avoids a hard DLL reference.
        private bool TryInvokeRJWPsychicArouseIncident(Map map)
        {
            try
            {
                IncidentDef incidentDef = DefDatabase<IncidentDef>.GetNamedSilentFail(PsychicArouseIncidentDefName);
                if (incidentDef == null)
                {
                    return false;
                }

                PropertyInfo workerProperty = typeof(IncidentDef).GetProperty(
                    "Worker",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

                object worker = workerProperty == null ? null : workerProperty.GetValue(incidentDef, null);
                if (worker == null)
                {
                    return false;
                }

                MethodInfo tryExecuteMethod = worker.GetType().GetMethod(
                    "TryExecute",
                    BindingFlags.Instance | BindingFlags.Public,
                    null,
                    new Type[] { typeof(IncidentParms) },
                    null);

                if (tryExecuteMethod == null)
                {
                    return false;
                }

                IncidentParms parms = new IncidentParms();
                parms.target = map;
                parms.points = 1200f;

                object result = tryExecuteMethod.Invoke(worker, new object[] { parms });
                return result is bool && (bool)result;
            }
            catch (Exception ex)
            {
                if (!rjwEscalationFailureLogged)
                {
                    rjwEscalationFailureLogged = true;
                    Log.Warning("[RDF Events] Pink Latex Fog could not invoke RJW Events PsychicArouse: " + ex.Message);
                }
                return false;
            }
        }
    }
}
