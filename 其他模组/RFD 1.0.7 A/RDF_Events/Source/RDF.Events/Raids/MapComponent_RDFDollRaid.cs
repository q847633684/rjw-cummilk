using System;
using System.Collections.Generic;
using System.Reflection;
using RimWorld;
using Verse;
using Verse.AI;

namespace RDF.Events.Raids
{
    // NurseryFly's special host-seeking behavior lives in CompNurseryFly, not its Lord.
    // This component adapts that pattern for only the Living Display Dolls created by
    // RDF_DollRaid. Every 300 ticks, an otherwise-assaulting raid doll may switch to
    // RJW's native RapeEnemyByAnimal job when a nearby valid adult player humanlike exists.
    // No RJW types are referenced at compile time.
    public class MapComponent_RDFDollRaid : MapComponent
    {
        private const string RJWPackageId = "rim.job.world";
        private const string RJWInteractionJobDefName = "RapeEnemyByAnimal";
        private const int InteractionCheckInterval = 300;
        private const float TargetRadius = 10.9f;
        private const float TargetRadiusSquared = TargetRadius * TargetRadius;

        private List<Pawn> raidPawns = new List<Pawn>();
        private Faction raidFaction;
        private int nextInteractionCheckTick;

        private static bool rjwReflectionInitialized;
        private static MethodInfo canBeFuckedMethod;
        private static FieldInfo rapeEnabledField;
        private static FieldInfo bestialityEnabledField;

        public MapComponent_RDFDollRaid(Map map) : base(map)
        {
        }

        public void Begin(List<Pawn> pawns, Faction faction)
        {
            ClearRegistry();
            raidPawns = pawns != null ? new List<Pawn>(pawns) : new List<Pawn>();
            raidFaction = faction;
            nextInteractionCheckTick = Find.TickManager.TicksGame + InteractionCheckInterval;

            for (int i = 0; i < raidPawns.Count; i++)
            {
                RDFDollRaidRegistry.Register(raidPawns[i]);
            }
        }

        public override void MapComponentTick()
        {
            base.MapComponentTick();

            int ticksGame = Find.TickManager.TicksGame;
            if (ticksGame % 60 == 0)
            {
                PruneRaidPawns();
            }

            if (raidPawns.Count == 0
                || ticksGame < nextInteractionCheckTick
                || !ModsConfig.IsActive(RJWPackageId))
            {
                return;
            }

            nextInteractionCheckTick = ticksGame + InteractionCheckInterval;
            TryRunNurseryFlyStyleInteractions();
        }

        private void PruneRaidPawns()
        {
            for (int i = raidPawns.Count - 1; i >= 0; i--)
            {
                Pawn pawn = raidPawns[i];
                if (pawn == null
                    || pawn.Destroyed
                    || pawn.Dead
                    || !pawn.Spawned
                    || pawn.Map != map
                    || pawn.Faction == Faction.OfPlayer)
                {
                    RDFDollRaidRegistry.Unregister(pawn);
                    raidPawns.RemoveAt(i);
                }
            }
        }

        private void TryRunNurseryFlyStyleInteractions()
        {
            JobDef interactionJob = DefDatabase<JobDef>.GetNamedSilentFail(RJWInteractionJobDefName);
            if (interactionJob == null || !RJWAllowsAnimalEnemyInteraction())
            {
                return;
            }

            for (int i = 0; i < raidPawns.Count; i++)
            {
                Pawn doll = raidPawns[i];
                if (doll == null || !doll.Spawned || doll.Map != map || doll.Dead || doll.Downed)
                {
                    continue;
                }

                if (doll.CurJobDef == interactionJob)
                {
                    continue;
                }

                Pawn target = FindNearbyAdultTarget(doll);
                if (target == null)
                {
                    continue;
                }

                if (doll.CurJob != null)
                {
                    doll.jobs.EndCurrentJob(JobCondition.InterruptForced);
                }

                Job job = JobMaker.MakeJob(interactionJob, target);
                doll.jobs.StartJob(job, JobCondition.InterruptForced);
            }
        }

        private Pawn FindNearbyAdultTarget(Pawn doll)
        {
            IReadOnlyList<Pawn> pawns = map.mapPawns.AllPawnsSpawned;
            List<Pawn> candidates = new List<Pawn>();

            for (int i = 0; i < pawns.Count; i++)
            {
                Pawn target = pawns[i];
                if (!IsValidAdultTarget(doll, target))
                {
                    continue;
                }

                candidates.Add(target);
            }

            return candidates.Count > 0 ? candidates.RandomElement() : null;
        }

        private bool IsValidAdultTarget(Pawn doll, Pawn target)
        {
            if (target == null
                || target == doll
                || target.Dead
                || target.Downed
                || !target.Spawned
                || target.Map != map
                || target.Faction != Faction.OfPlayer
                || target.RaceProps == null
                || !target.RaceProps.Humanlike
                || target.RaceProps.IsMechanoid
                || (target.DevelopmentalStage & DevelopmentalStage.Adult) == 0
                || doll.Position.DistanceToSquared(target.Position) > TargetRadiusSquared
                || !target.HostileTo(doll)
                || !GenSight.LineOfSight(doll.Position, target.Position, map))
            {
                return false;
            }

            if (!doll.CanReserveAndReach(target, PathEndMode.OnCell, Danger.Some))
            {
                return false;
            }

            return RJWCanBeFucked(target);
        }

        private static bool RJWAllowsAnimalEnemyInteraction()
        {
            EnsureRJWReflection();

            try
            {
                if (rapeEnabledField != null && !(bool)rapeEnabledField.GetValue(null))
                {
                    return false;
                }

                if (bestialityEnabledField != null && !(bool)bestialityEnabledField.GetValue(null))
                {
                    return false;
                }
            }
            catch
            {
                return false;
            }

            return true;
        }

        private static bool RJWCanBeFucked(Pawn target)
        {
            EnsureRJWReflection();
            if (canBeFuckedMethod == null)
            {
                return false;
            }

            try
            {
                object value = canBeFuckedMethod.Invoke(null, new object[] { target });
                return value is bool && (bool)value;
            }
            catch
            {
                return false;
            }
        }

        private static void EnsureRJWReflection()
        {
            if (rjwReflectionInitialized)
            {
                return;
            }

            rjwReflectionInitialized = true;
            Type xxxType = FindType("rjw.xxx");
            Type settingsType = FindType("rjw.RJWSettings");

            if (xxxType != null)
            {
                canBeFuckedMethod = xxxType.GetMethod(
                    "can_be_fucked",
                    BindingFlags.Static | BindingFlags.Public,
                    null,
                    new[] { typeof(Pawn) },
                    null);
            }

            if (settingsType != null)
            {
                rapeEnabledField = settingsType.GetField("rape_enabled", BindingFlags.Static | BindingFlags.Public);
                bestialityEnabledField = settingsType.GetField("bestiality_enabled", BindingFlags.Static | BindingFlags.Public);
            }
        }

        private static Type FindType(string fullName)
        {
            Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < assemblies.Length; i++)
            {
                Type type = assemblies[i].GetType(fullName, false);
                if (type != null)
                {
                    return type;
                }
            }

            return null;
        }

        private void ClearRegistry()
        {
            if (raidPawns == null)
            {
                return;
            }

            for (int i = 0; i < raidPawns.Count; i++)
            {
                RDFDollRaidRegistry.Unregister(raidPawns[i]);
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref raidPawns, "rdfDollRaidPawns", LookMode.Reference);
            Scribe_References.Look(ref raidFaction, "rdfDollRaidFaction");
            Scribe_Values.Look(ref nextInteractionCheckTick, "rdfDollRaidNextInteractionCheckTick", 0);

            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (raidPawns == null)
                {
                    raidPawns = new List<Pawn>();
                }

                for (int i = 0; i < raidPawns.Count; i++)
                {
                    RDFDollRaidRegistry.Register(raidPawns[i]);
                }
            }
        }
    }
}
