using System.Collections.Generic;
using RimWorld;
using Verse;

namespace RDF.Events.Pulses
{
    public class IncidentWorker_RDFFeralPulse : IncidentWorker
    {
        private const string ConditionDefName = "RDF_FeralPulse";
        private const string RJWAnimalJobDefName = "RapeEnemyByAnimal";
        private const int MinimumDurationTicks = 21000;
        private const int MaximumDurationTicks = 39000;

        protected override bool CanFireNowSub(IncidentParms parms)
        {
            if (!base.CanFireNowSub(parms))
            {
                return false;
            }

            Map map = parms.target as Map;
            if (map == null
                || !RDFFeralPulseRJWBridge.IsBestialityEnabled()
                || DefDatabase<JobDef>.GetNamedSilentFail(RJWAnimalJobDefName) == null
                || HasActiveCondition(map))
            {
                return false;
            }

            return HasEligibleAdultAnimal(map) && HasEligibleAdultHumanlike(map);
        }

        protected override bool TryExecuteWorker(IncidentParms parms)
        {
            Map map = parms.target as Map;
            if (map == null
                || !RDFFeralPulseRJWBridge.IsBestialityEnabled()
                || HasActiveCondition(map))
            {
                return false;
            }

            GameConditionDef conditionDef = DefDatabase<GameConditionDef>.GetNamedSilentFail(ConditionDefName);
            if (conditionDef == null)
            {
                return false;
            }

            int duration = Rand.RangeInclusive(MinimumDurationTicks, MaximumDurationTicks);
            GameCondition condition = GameConditionMaker.MakeCondition(conditionDef, duration);
            map.gameConditionManager.RegisterCondition(condition);

            TaggedString label = "Feral pulse";
            TaggedString text = "A strange arousal pulse is affecting adult animals and RDF creatures across the map. "
                + "For several hours they will aggressively seek eligible adult humanlike pawns for RJW interactions. "
                + "Juvenile animals and non-adult humanlikes are unaffected.";

            SendStandardLetter(label, text, def.letterDef, parms, LookTargets.Invalid);
            Find.TickManager.slower.SignalForceNormalSpeedShort();
            return true;
        }

        private static bool HasActiveCondition(Map map)
        {
            if (map == null || map.gameConditionManager == null)
            {
                return false;
            }

            List<GameCondition> conditions = map.gameConditionManager.ActiveConditions;
            for (int i = 0; i < conditions.Count; i++)
            {
                GameCondition condition = conditions[i];
                if (condition != null && condition.def != null && condition.def.defName == ConditionDefName)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool HasEligibleAdultAnimal(Map map)
        {
            IReadOnlyList<Pawn> pawns = map.mapPawns.AllPawnsSpawned;
            for (int i = 0; i < pawns.Count; i++)
            {
                Pawn pawn = pawns[i];
                if (pawn == null
                    || pawn.Dead
                    || pawn.Downed
                    || !pawn.Spawned
                    || pawn.RaceProps == null
                    || !pawn.RaceProps.Animal
                    || pawn.RaceProps.IsMechanoid
                    || pawn.RaceProps.FleshType == FleshTypeDefOf.Insectoid
                    || pawn.ageTracker == null)
                {
                    continue;
                }

                if ((pawn.ageTracker.CurLifeStage != null && pawn.ageTracker.CurLifeStage.reproductive)
                    || pawn.ageTracker.Adult)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool HasEligibleAdultHumanlike(Map map)
        {
            IReadOnlyList<Pawn> pawns = map.mapPawns.AllPawnsSpawned;
            for (int i = 0; i < pawns.Count; i++)
            {
                Pawn pawn = pawns[i];
                if (pawn == null
                    || pawn.Dead
                    || !pawn.Spawned
                    || pawn.RaceProps == null
                    || !pawn.RaceProps.Humanlike
                    || pawn.RaceProps.IsMechanoid
                    || (pawn.DevelopmentalStage & DevelopmentalStage.Adult) == 0)
                {
                    continue;
                }

                if (RDFFeralPulseRJWBridge.CanBeRJWTarget(pawn))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
