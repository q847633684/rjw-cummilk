using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace RDF.Events.Infestations
{
    /// <summary>
    /// Seeds RDF Creatures' existing Latex Wiggler colony Hediff into adult
    /// non-humanlike hosts already present on the map. The entire infection
    /// lifecycle remains owned by RDF Creatures.
    ///
    /// Reference inspected before implementation:
    /// - RDF Creatures CompRDFLatexWiggler.ValidHost
    /// - RDF Creatures JobDriver_RDFLatexWigglerInfect
    /// - RDF Creatures Hediff_RDFLatexWigglerColony
    /// </summary>
    public class IncidentWorker_RDFWigglerInfestation : IncidentWorker
    {
        private const string ColonyDefName = "RDF_LatexWigglerColony";
        private const string WigglerDefName = "RDF_LatexWiggler";
        private const string FacehuggerDefName = "RDF_Facehugger";

        protected override bool CanFireNowSub(IncidentParms parms)
        {
            if (!base.CanFireNowSub(parms))
            {
                return false;
            }

            Map map = parms.target as Map;
            HediffDef colonyDef = DefDatabase<HediffDef>.GetNamedSilentFail(ColonyDefName);
            if (map == null || colonyDef == null)
            {
                return false;
            }

            return CountEligibleHosts(map, colonyDef) > 0;
        }

        protected override bool TryExecuteWorker(IncidentParms parms)
        {
            Map map = parms.target as Map;
            HediffDef colonyDef = DefDatabase<HediffDef>.GetNamedSilentFail(ColonyDefName);
            if (map == null || colonyDef == null)
            {
                return false;
            }

            List<Pawn> candidates = CollectEligibleHosts(map, colonyDef);
            if (candidates.Count == 0)
            {
                return false;
            }

            int desired = ResolveInfectionCount(parms.points, candidates.Count);
            List<Pawn> infected = new List<Pawn>(desired);

            for (int i = 0; i < desired && candidates.Count > 0; i++)
            {
                int index = Rand.Range(0, candidates.Count);
                Pawn host = candidates[index];
                candidates.RemoveAt(index);

                if (TrySeedColony(host, colonyDef))
                {
                    infected.Add(host);
                }
            }

            if (infected.Count == 0)
            {
                return false;
            }

            SendStandardLetter(parms, new LookTargets(infected), Array.Empty<NamedArgument>());
            Find.TickManager.slower.SignalForceNormalSpeedShort();
            return true;
        }

        private static int CountEligibleHosts(Map map, HediffDef colonyDef)
        {
            int count = 0;
            IReadOnlyList<Pawn> pawns = map.mapPawns.AllPawnsSpawned;
            for (int i = 0; i < pawns.Count; i++)
            {
                if (ValidHost(pawns[i], colonyDef))
                {
                    count++;
                }
            }

            return count;
        }

        private static List<Pawn> CollectEligibleHosts(Map map, HediffDef colonyDef)
        {
            List<Pawn> result = new List<Pawn>();
            IReadOnlyList<Pawn> pawns = map.mapPawns.AllPawnsSpawned;
            for (int i = 0; i < pawns.Count; i++)
            {
                Pawn pawn = pawns[i];
                if (ValidHost(pawn, colonyDef))
                {
                    result.Add(pawn);
                }
            }

            return result;
        }

        private static bool ValidHost(Pawn pawn, HediffDef colonyDef)
        {
            if (pawn == null || pawn.Dead || !pawn.Spawned || pawn.health == null)
            {
                return false;
            }

            if (pawn.RaceProps == null || pawn.RaceProps.IsMechanoid || pawn.RaceProps.Humanlike)
            {
                return false;
            }

            // Match the adult-only rule already used by the Wiggler's own host seeker.
            if (pawn.ageTracker != null && !pawn.ageTracker.Adult)
            {
                return false;
            }

            // The infestation is for animals / RDF creatures, not the parasite pawns themselves.
            string defName = pawn.def != null ? pawn.def.defName : null;
            if (defName == WigglerDefName || defName == FacehuggerDefName)
            {
                return false;
            }

            if (pawn.health.hediffSet.HasHediff(colonyDef))
            {
                return false;
            }

            return true;
        }

        private static bool TrySeedColony(Pawn host, HediffDef colonyDef)
        {
            if (!ValidHost(host, colonyDef))
            {
                return false;
            }

            try
            {
                // HediffMaker instantiates RDF Creatures' own Hediff_RDFLatexWigglerColony.
                // Its base class defaults to InternalCount=1 and Detected=true, exactly
                // matching a successful individual Wiggler infection.
                Hediff colony = HediffMaker.MakeHediff(colonyDef, host);
                colony.Severity = 0.01f;
                host.health.AddHediff(colony);
                return true;
            }
            catch (Exception ex)
            {
                Log.Error("[RDF Events] Wiggler infestation failed infecting " + host.LabelShortCap + ": " + ex);
                return false;
            }
        }

        private static int ResolveInfectionCount(float points, int eligibleCount)
        {
            int count = 2 + (int)(points / 250f);
            if (count < 2)
            {
                count = 2;
            }
            else if (count > 10)
            {
                count = 10;
            }

            return count > eligibleCount ? eligibleCount : count;
        }
    }
}
