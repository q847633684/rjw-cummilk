using System.Collections.Generic;
using RimWorld;
using RDF.OdysseyEvents.RJW;
using Verse;

namespace RDF.OdysseyEvents.Pulses
{
    public class IncidentWorker_RDFFeralDronePulse : IncidentWorker
    {
        private const string ConditionDefName = "RDF_Odyssey_FeralDronePulse";
        private const string RJWInteractionJobDefName = "RapeEnemyByAnimal";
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
                || !RDFOdysseyRJWBridge.IsBestialityEnabled()
                || DefDatabase<JobDef>.GetNamedSilentFail(RJWInteractionJobDefName) == null
                || HasActiveCondition(map))
            {
                return false;
            }

            return HasEligibleMech(map) && HasEligibleAdultHumanlike(map);
        }

        protected override bool TryExecuteWorker(IncidentParms parms)
        {
            Map map = parms.target as Map;
            if (map == null
                || !RDFOdysseyRJWBridge.IsBestialityEnabled()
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

            SendStandardLetter(parms, LookTargets.Invalid);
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

        private static bool HasEligibleMech(Map map)
        {
            IReadOnlyList<Pawn> pawns = map.mapPawns.AllPawnsSpawned;
            for (int i = 0; i < pawns.Count; i++)
            {
                Pawn pawn = pawns[i];
                if (pawn != null
                    && !pawn.Dead
                    && !pawn.Downed
                    && pawn.Spawned
                    && pawn.RaceProps != null
                    && pawn.RaceProps.IsMechanoid
                    && pawn.jobs != null)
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

                if (RDFOdysseyRJWBridge.CanBeRJWTarget(pawn))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
