using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace RDF.Creatures
{
    /// <summary>
    /// War-Queen-style defensive group controller for Living Display Dolls.
    /// A Lord is created only while the Queen/brood is threatened, so normal animal
    /// work/idle behavior is not permanently replaced by a combat duty.
    /// </summary>
    public static class RDFDollQueenDefenseUtility
    {
        private const float QueenThreatRadius = 22f;
        private const float DollThreatRadius = 14f;

        public static void RefreshDefenseFromNearbyThreats(Pawn queen)
        {
            if (!IsUsableQueen(queen))
                return;

            Pawn threat = FindNearbyHostile(queen);
            Lord defenseLord = FindDefenseLord(queen);

            if (threat != null)
            {
                AlertQueenGroup(queen, threat);
            }
            else if (defenseLord != null)
            {
                AddAvailableLinkedDolls(defenseLord, queen);
            }
        }

        public static void AlertQueenGroup(Pawn queen, Pawn attacker)
        {
            if (!IsUsableQueen(queen) || attacker == null || attacker.Dead || !attacker.Spawned || attacker.Map != queen.Map)
                return;

            List<Pawn> defenders = LinkedDolls(queen);
            if (defenders.Count == 0)
                return;

            // Immediate retaliation is deliberate: vanilla Escort only defends the
            // escortee, so a Doll being struck is not by itself enough to make the
            // rest of the brood fight. Give every available linked Doll the proven
            // vanilla AttackMelee job first, then let the temporary Lord own the
            // sustained fight/regroup phase.
            IssueImmediateRetaliation(defenders, attacker);

            // Flavor-only reaction: nearby adult colonists can feel protected when the
            // Queen's linked brood visibly closes ranks and retaliates.
            RDFCreatureThoughtUtility.GiveNearbyAdultColonistsMemory(
                queen.Map,
                queen.Position,
                12f,
                "RDF_ProtectedByQueenDolls",
                queen);

            // Wild/dev-spawned animals may be factionless. A direct attack job still
            // works there, but Lord faction logic is intended for faction-owned groups.
            if (queen.Faction == null)
                return;

            Lord defenseLord = FindDefenseLord(queen);
            LordJob_RDFDollQueenDefense job;

            if (defenseLord == null)
            {
                job = new LordJob_RDFDollQueenDefense(queen, attacker);
                defenseLord = LordMaker.MakeNewLord(queen.Faction, job, queen.Map);
            }
            else
            {
                job = defenseLord.LordJob as LordJob_RDFDollQueenDefense;
                job?.SetThreat(attacker);
            }

            AddAvailableLinkedDolls(defenseLord, queen);
            defenseLord.CurLordToil?.UpdateAllDuties();
        }

        private static void IssueImmediateRetaliation(IEnumerable<Pawn> defenders, Pawn attacker)
        {
            foreach (Pawn doll in defenders)
            {
                if (doll == null || doll.Dead || doll.Downed || !doll.Spawned || doll.Map != attacker.Map)
                    continue;

                Lord currentLord = doll.GetLord();
                if (currentLord != null && !(currentLord.LordJob is LordJob_RDFDollQueenDefense))
                    continue;

                if (!doll.CanReach(attacker, PathEndMode.Touch, Danger.Deadly))
                    continue;

                doll.jobs.TryTakeOrderedJob(JobMaker.MakeJob(JobDefOf.AttackMelee, attacker));
            }
        }

        public static List<Pawn> LinkedDolls(Pawn queen)
        {
            if (queen?.Map == null)
                return new List<Pawn>();

            return queen.Map.mapPawns.AllPawnsSpawned
                .Where(p => p?.def?.defName == "RDF_LivingDisplayDoll" && !p.Dead)
                .Where(p => p.TryGetComp<CompRDFQueenLinked>()?.Queen == queen)
                .ToList();
        }

        public static Pawn FindNearbyHostile(Pawn queen)
        {
            if (!IsUsableQueen(queen))
                return null;

            List<Pawn> dolls = LinkedDolls(queen);
            return queen.Map.mapPawns.AllPawnsSpawned
                .Where(p => p != null && p != queen && !p.Dead && !p.Downed && p.Spawned)
                .Where(p => p.HostileTo(queen) || dolls.Any(d => p.HostileTo(d)))
                .Where(p => p.Position.InHorDistOf(queen.Position, QueenThreatRadius) ||
                            dolls.Any(d => p.Position.InHorDistOf(d.Position, DollThreatRadius)))
                .OrderBy(p => p.Position.DistanceToSquared(queen.Position))
                .FirstOrDefault();
        }

        public static bool ThreatStillNearGroup(Pawn queen, Pawn threat, IEnumerable<Pawn> defenders)
        {
            if (!IsUsableQueen(queen) || threat == null || threat.Dead || threat.Downed || !threat.Spawned || threat.Map != queen.Map)
                return false;

            if (threat.Position.InHorDistOf(queen.Position, 30f))
                return true;

            return defenders.Any(d => d != null && d.Spawned && !d.Dead && d.Map == queen.Map &&
                                      threat.Position.InHorDistOf(d.Position, 24f));
        }

        private static bool IsUsableQueen(Pawn queen)
        {
            return queen != null && !queen.Dead && queen.Spawned && queen.Map != null;
        }

        private static Lord FindDefenseLord(Pawn queen)
        {
            if (queen?.Map == null)
                return null;

            foreach (Lord lord in queen.Map.lordManager.lords)
            {
                LordJob_RDFDollQueenDefense job = lord?.LordJob as LordJob_RDFDollQueenDefense;
                if (job != null && job.Queen == queen)
                    return lord;
            }

            return null;
        }

        private static void AddAvailableLinkedDolls(Lord lord, Pawn queen)
        {
            if (lord == null || queen == null)
                return;

            foreach (Pawn doll in LinkedDolls(queen))
            {
                Lord currentLord = doll.GetLord();
                if (currentLord == lord)
                    continue;

                // Respect another active Lord (quests, scripted events, caravans, etc.).
                if (currentLord != null)
                    continue;

                if (queen.Faction != null && doll.Faction != queen.Faction)
                    doll.SetFaction(queen.Faction);

                lord.AddPawn(doll);
            }
        }
    }

    public class LordJob_RDFDollQueenDefense : LordJob
    {
        private const int CalmReleaseTicks = 600;

        private Pawn queen;
        private Pawn threat;
        private int calmTicks;

        public Pawn Queen => queen;
        public Pawn Threat => threat;

        public LordJob_RDFDollQueenDefense()
        {
        }

        public LordJob_RDFDollQueenDefense(Pawn queen, Pawn threat)
        {
            this.queen = queen;
            this.threat = threat;
        }

        public void SetThreat(Pawn newThreat)
        {
            if (newThreat == null || newThreat.Dead)
                return;

            threat = newThreat;
            calmTicks = 0;
        }

        public override StateGraph CreateGraph()
        {
            StateGraph graph = new StateGraph();
            graph.StartingToil = new LordToil_RDFDollQueenDefense(this);
            return graph;
        }

        public override void LordJobTick()
        {
            base.LordJobTick();

            if (lord == null)
                return;

            if (queen == null || queen.Dead || !queen.Spawned)
            {
                ReleaseAllDefenders();
                return;
            }

            if (!RDFDollQueenDefenseUtility.ThreatStillNearGroup(queen, threat, lord.ownedPawns))
            {
                Pawn nearby = RDFDollQueenDefenseUtility.FindNearbyHostile(queen);
                if (nearby != null)
                {
                    threat = nearby;
                    calmTicks = 0;
                    lord.CurLordToil?.UpdateAllDuties();
                    return;
                }

                calmTicks++;
                if (calmTicks >= CalmReleaseTicks)
                    ReleaseAllDefenders();
            }
            else
            {
                calmTicks = 0;
            }
        }

        private void ReleaseAllDefenders()
        {
            if (lord == null)
                return;

            List<Pawn> pawns = lord.ownedPawns.ToList();
            foreach (Pawn pawn in pawns)
                lord.Notify_PawnLost(pawn, PawnLostCondition.ForcedByPlayerAction);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_References.Look(ref queen, "rdfDefenseQueen");
            Scribe_References.Look(ref threat, "rdfDefenseThreat");
            Scribe_Values.Look(ref calmTicks, "rdfDefenseCalmTicks", 0);
        }
    }

    public class LordToil_RDFDollQueenDefense : LordToil
    {
        private readonly LordJob_RDFDollQueenDefense defenseJob;
        private int nextDutyRefreshTick;

        public LordToil_RDFDollQueenDefense(LordJob_RDFDollQueenDefense defenseJob)
        {
            this.defenseJob = defenseJob;
        }

        public override void UpdateAllDuties()
        {
            Pawn queen = defenseJob?.Queen;
            if (queen == null)
                return;

            float radius = queen.Downed ? 4f : 8f;
            DutyDef dutyDef = DefDatabase<DutyDef>.GetNamedSilentFail("RDF_DollQueenDefense");
            if (dutyDef == null)
                return;

            foreach (Pawn pawn in lord.ownedPawns)
            {
                if (pawn?.mindState != null && !pawn.Dead)
                    pawn.mindState.duty = new PawnDuty(dutyDef, queen, radius);
            }
        }

        public override void LordToilTick()
        {
            base.LordToilTick();

            if (Find.TickManager.TicksGame >= nextDutyRefreshTick)
            {
                nextDutyRefreshTick = Find.TickManager.TicksGame + 120;
                UpdateAllDuties();
            }
        }
    }

    /// <summary>
    /// First-priority retaliation node. It attacks the exact pawn that hurt the Queen
    /// or a linked Doll, even when faction hostility would not normally classify that
    /// pawn as an enemy (e.g. dev-spawned factionless animals).
    /// </summary>
    public class JobGiver_RDFDollQueenAttackTrigger : ThinkNode_JobGiver
    {
        protected override Job TryGiveJob(Pawn pawn)
        {
            LordJob_RDFDollQueenDefense job = pawn?.GetLord()?.LordJob as LordJob_RDFDollQueenDefense;
            Pawn target = job?.Threat;
            if (pawn == null || target == null || target.Dead || target.Downed || !target.Spawned || target.Map != pawn.Map)
                return null;

            if (!pawn.CanReach(target, PathEndMode.Touch, Danger.Deadly))
                return null;

            return JobMaker.MakeJob(JobDefOf.AttackMelee, target);
        }
    }
}
