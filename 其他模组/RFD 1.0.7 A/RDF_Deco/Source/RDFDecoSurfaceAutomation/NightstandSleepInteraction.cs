using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace RubberDollFactory.Deco
{
    public sealed class RDFNightstandToyInfo
    {
        public readonly RDFChairToyFamily Family;
        public readonly int SizeRank;
        public readonly string ThoughtDefName;

        public RDFNightstandToyInfo(RDFChairToyFamily family, int sizeRank, string thoughtDefName)
        {
            Family = family;
            SizeRank = sizeRank;
            ThoughtDefName = thoughtDefName;
        }

        public RDFChairToyInfo AsChairToyInfo()
        {
            return new RDFChairToyInfo(Family, SizeRank, ThoughtDefName);
        }
    }

    internal sealed class RDFNightstandAssignment
    {
        public RDFNightstandToyInfo Toy;
        public RDFChairOpening Opening;
        public int AnatomyRank;
    }

    public static class RDFNightstandSleepUtility
    {
        private static readonly Dictionary<string, RDFNightstandToyInfo> Toys = new Dictionary<string, RDFNightstandToyInfo>(StringComparer.OrdinalIgnoreCase)
        {
            { "RDF_EquineDisplay_Tabletop_S", new RDFNightstandToyInfo(RDFChairToyFamily.Equine, 0, "RDF_SleepThought_Equine") },
            { "RDF_EquineDisplay_Tabletop", new RDFNightstandToyInfo(RDFChairToyFamily.Equine, 1, "RDF_SleepThought_Equine") },
            { "RDF_EquineDisplay_Tabletop_L", new RDFNightstandToyInfo(RDFChairToyFamily.Equine, 2, "RDF_SleepThought_Equine") },
            { "RDF_EquineDisplay_Tabletop_XL", new RDFNightstandToyInfo(RDFChairToyFamily.Equine, 3, "RDF_SleepThought_Equine") },

            { "RDF_CanineDisplay_Tabletop_S", new RDFNightstandToyInfo(RDFChairToyFamily.Canine, 0, "RDF_SleepThought_Canine") },
            { "RDF_CanineDisplay_Tabletop", new RDFNightstandToyInfo(RDFChairToyFamily.Canine, 1, "RDF_SleepThought_Canine") },
            { "RDF_CanineDisplay_Tabletop_L", new RDFNightstandToyInfo(RDFChairToyFamily.Canine, 2, "RDF_SleepThought_Canine") },
            { "RDF_CanineDisplay_Tabletop_XL", new RDFNightstandToyInfo(RDFChairToyFamily.Canine, 3, "RDF_SleepThought_Canine") },

            { "RDF_DragonDisplay_Tabletop_S", new RDFNightstandToyInfo(RDFChairToyFamily.Dragon, 0, "RDF_SleepThought_Dragon") },
            { "RDF_DragonDisplay_Tabletop", new RDFNightstandToyInfo(RDFChairToyFamily.Dragon, 1, "RDF_SleepThought_Dragon") },
            { "RDF_DragonDisplay_Tabletop_L", new RDFNightstandToyInfo(RDFChairToyFamily.Dragon, 2, "RDF_SleepThought_Dragon") },
            { "RDF_DragonDisplay_Tabletop_XL", new RDFNightstandToyInfo(RDFChairToyFamily.Dragon, 3, "RDF_SleepThought_Dragon") },

            { "RDF_TentacleDisplay_Tabletop_S", new RDFNightstandToyInfo(RDFChairToyFamily.Tentacle, 0, "RDF_SleepThought_Tentacle") },
            { "RDF_TentacleDisplay_Tabletop", new RDFNightstandToyInfo(RDFChairToyFamily.Tentacle, 1, "RDF_SleepThought_Tentacle") },
            { "RDF_TentacleDisplay_Tabletop_L", new RDFNightstandToyInfo(RDFChairToyFamily.Tentacle, 2, "RDF_SleepThought_Tentacle") },
            { "RDF_TentacleDisplay_Tabletop_XL", new RDFNightstandToyInfo(RDFChairToyFamily.Tentacle, 3, "RDF_SleepThought_Tentacle") },

            { "RDF_SmoothPlugDisplay_Tabletop_S", new RDFNightstandToyInfo(RDFChairToyFamily.SmoothPlug, 0, "RDF_SleepThought_SmoothPlug") },
            { "RDF_PlugDisplay_Tabletop", new RDFNightstandToyInfo(RDFChairToyFamily.SmoothPlug, 1, "RDF_SleepThought_SmoothPlug") },
            { "RDF_SmoothPlugDisplay_Tabletop_L", new RDFNightstandToyInfo(RDFChairToyFamily.SmoothPlug, 2, "RDF_SleepThought_SmoothPlug") },
            { "RDF_SmoothPlugDisplay_Tabletop_XL", new RDFNightstandToyInfo(RDFChairToyFamily.SmoothPlug, 3, "RDF_SleepThought_SmoothPlug") },

            { "RDF_BeadedPlugDisplay_Tabletop_S", new RDFNightstandToyInfo(RDFChairToyFamily.BeadedPlug, 0, "RDF_SleepThought_BeadedPlug") },
            { "RDF_BeadDisplay_Tabletop", new RDFNightstandToyInfo(RDFChairToyFamily.BeadedPlug, 1, "RDF_SleepThought_BeadedPlug") },
            { "RDF_BeadedPlugDisplay_Tabletop_L", new RDFNightstandToyInfo(RDFChairToyFamily.BeadedPlug, 2, "RDF_SleepThought_BeadedPlug") },
            { "RDF_BeadedPlugDisplay_Tabletop_XL", new RDFNightstandToyInfo(RDFChairToyFamily.BeadedPlug, 3, "RDF_SleepThought_BeadedPlug") },

            { "RDF_TailPlugDisplay_Tabletop_S", new RDFNightstandToyInfo(RDFChairToyFamily.TailPlug, 0, "RDF_SleepThought_TailPlug") },
            { "RDF_TailPlugDisplay_Tabletop_M", new RDFNightstandToyInfo(RDFChairToyFamily.TailPlug, 1, "RDF_SleepThought_TailPlug") },
            { "RDF_TailPlugDisplay_Tabletop_L", new RDFNightstandToyInfo(RDFChairToyFamily.TailPlug, 2, "RDF_SleepThought_TailPlug") },
            { "RDF_TailPlugDisplay_Tabletop_XL", new RDFNightstandToyInfo(RDFChairToyFamily.TailPlug, 3, "RDF_SleepThought_TailPlug") }
        };

        public static bool Enabled
        {
            get { return RDFDecoMod.Settings == null || RDFDecoMod.Settings.nightstandToySleep; }
        }

        private static bool IsNightstand(Thing thing)
        {
            if (thing == null || thing.def == null || thing.def.category != ThingCategory.Building) return false;
            string text = ((thing.def.defName ?? "") + " " + (thing.def.label ?? "")).ToLowerInvariant();
            return text.Contains("nightstand") || text.Contains("bedside") || text.Contains("endtable") || text.Contains("end table");
        }

        private static bool IsSleepingJob(Pawn pawn)
        {
            if (pawn == null || pawn.CurJobDef == null) return false;
            string name = (pawn.CurJobDef.defName ?? "").ToLowerInvariant();
            return name.Contains("laydown") || name.Contains("sleep");
        }

        private static Building_Bed FindBedAtPawn(Pawn pawn)
        {
            if (pawn == null || pawn.Map == null) return null;
            for (int dx = -1; dx <= 1; dx++)
            {
                for (int dz = -1; dz <= 1; dz++)
                {
                    IntVec3 cell = pawn.Position + new IntVec3(dx, 0, dz);
                    if (!cell.InBounds(pawn.Map)) continue;
                    List<Thing> things = cell.GetThingList(pawn.Map);
                    for (int i = 0; i < things.Count; i++)
                    {
                        Building_Bed bed = things[i] as Building_Bed;
                        if (bed != null) return bed;
                    }
                }
            }
            return null;
        }

        public static bool TryGetNightstandToys(Pawn pawn, out Building_Bed bed, out List<RDFNightstandToyInfo> toys, out string signature)
        {
            bed = null;
            toys = new List<RDFNightstandToyInfo>();
            signature = "";
            if (!Enabled || !RDFChairInteractionUtility.IsAdultPawn(pawn) || pawn.Map == null || !IsSleepingJob(pawn)) return false;

            bed = FindBedAtPawn(pawn);
            if (bed == null) return false;

            CellRect bedRect = GenAdj.OccupiedRect(bed.Position, bed.Rotation, bed.def.size);
            HashSet<Thing> stands = new HashSet<Thing>();
            foreach (IntVec3 bedCell in bedRect.Cells)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    for (int dz = -1; dz <= 1; dz++)
                    {
                        if (dx == 0 && dz == 0) continue;
                        IntVec3 cell = bedCell + new IntVec3(dx, 0, dz);
                        if (!cell.InBounds(pawn.Map)) continue;
                        List<Thing> things = cell.GetThingList(pawn.Map);
                        for (int i = 0; i < things.Count; i++)
                        {
                            Thing stand = things[i];
                            if (IsNightstand(stand)) stands.Add(stand);
                        }
                    }
                }
            }

            List<Tuple<int, RDFNightstandToyInfo, string>> found = new List<Tuple<int, RDFNightstandToyInfo, string>>();
            foreach (Thing stand in stands)
            {
                List<Thing> things = stand.Position.GetThingList(pawn.Map);
                for (int i = 0; i < things.Count; i++)
                {
                    Thing thing = things[i];
                    RDFNightstandToyInfo info;
                    if (thing != null && thing.def != null && Toys.TryGetValue(thing.def.defName, out info))
                    {
                        int distance = Math.Abs(stand.Position.x - pawn.Position.x) + Math.Abs(stand.Position.z - pawn.Position.z);
                        found.Add(Tuple.Create(distance, info, thing.def.defName));
                        break; // one usable RDF toy per nightstand
                    }
                }
            }

            if (found.Count == 0) return false;
            found = found.OrderBy(x => x.Item1).ThenBy(x => x.Item3).Take(2).ToList();
            toys = found.Select(x => x.Item2).ToList();
            signature = string.Join("|", found.Select(x => x.Item3).OrderBy(x => x).ToArray());
            return toys.Count > 0;
        }

        private static List<RDFChairOpening> CompatibleOpenings(RDFNightstandToyInfo toy, Pawn pawn)
        {
            List<RDFChairOpening> openings = new List<RDFChairOpening>();
            Hediff anal = RDFChairInteractionUtility.FindOpeningHediff(pawn, RDFChairOpening.Anal);
            Hediff vaginal = RDFChairInteractionUtility.FindOpeningHediff(pawn, RDFChairOpening.Vaginal);

            if (toy.Family == RDFChairToyFamily.TailPlug)
            {
                if (anal != null) openings.Add(RDFChairOpening.Anal);
                return openings;
            }

            if (anal != null) openings.Add(RDFChairOpening.Anal);
            if (vaginal != null) openings.Add(RDFChairOpening.Vaginal);

            // Dildo-style families may use oral; plug families remain anal/vaginal only.
            bool oralCompatible = toy.Family == RDFChairToyFamily.Equine || toy.Family == RDFChairToyFamily.Canine ||
                                  toy.Family == RDFChairToyFamily.Dragon || toy.Family == RDFChairToyFamily.Tentacle;
            if (oralCompatible && (anal != null || vaginal != null)) openings.Add(RDFChairOpening.Oral);
            return openings;
        }

        private static int OpeningSizeRank(Pawn pawn, RDFChairOpening opening)
        {
            if (opening == RDFChairOpening.Oral)
            {
                Hediff oral = RDFChairInteractionUtility.FindOpeningHediff(pawn, RDFChairOpening.Oral);
                int detected = RDFChairInteractionUtility.AnatomySizeRank(oral);
                return detected >= 0 ? detected : 1; // M baseline if RJW has no separate mouth/throat size Hediff.
            }
            return RDFChairInteractionUtility.AnatomySizeRank(RDFChairInteractionUtility.FindOpeningHediff(pawn, opening));
        }

        private static List<RDFNightstandAssignment> ChooseAssignments(Pawn pawn, List<RDFNightstandToyInfo> toys)
        {
            List<RDFNightstandAssignment> result = new List<RDFNightstandAssignment>();
            if (toys == null || toys.Count == 0) return result;

            RDFNightstandToyInfo first = toys[0];
            List<RDFChairOpening> firstOpenings = CompatibleOpenings(first, pawn);
            if (toys.Count == 1)
            {
                if (firstOpenings.Count == 0) return result;
                RDFChairOpening picked = firstOpenings.RandomElement();
                int rank = OpeningSizeRank(pawn, picked);
                if (rank >= 0) result.Add(new RDFNightstandAssignment { Toy = first, Opening = picked, AnatomyRank = rank });
                return result;
            }

            RDFNightstandToyInfo second = toys[1];
            List<RDFChairOpening> secondOpenings = CompatibleOpenings(second, pawn);
            List<Tuple<RDFChairOpening, RDFChairOpening>> pairs = new List<Tuple<RDFChairOpening, RDFChairOpening>>();
            for (int i = 0; i < firstOpenings.Count; i++)
                for (int j = 0; j < secondOpenings.Count; j++)
                    if (firstOpenings[i] != secondOpenings[j]) pairs.Add(Tuple.Create(firstOpenings[i], secondOpenings[j]));

            if (pairs.Count > 0)
            {
                Tuple<RDFChairOpening, RDFChairOpening> pair = pairs.RandomElement();
                int rank1 = OpeningSizeRank(pawn, pair.Item1);
                int rank2 = OpeningSizeRank(pawn, pair.Item2);
                if (rank1 >= 0) result.Add(new RDFNightstandAssignment { Toy = first, Opening = pair.Item1, AnatomyRank = rank1 });
                if (rank2 >= 0) result.Add(new RDFNightstandAssignment { Toy = second, Opening = pair.Item2, AnatomyRank = rank2 });
                return result;
            }

            // If two toys cannot be assigned to distinct compatible openings, use one safely rather than duplicating an opening.
            List<Tuple<RDFNightstandToyInfo, RDFChairOpening>> singles = new List<Tuple<RDFNightstandToyInfo, RDFChairOpening>>();
            for (int i = 0; i < firstOpenings.Count; i++) singles.Add(Tuple.Create(first, firstOpenings[i]));
            for (int i = 0; i < secondOpenings.Count; i++) singles.Add(Tuple.Create(second, secondOpenings[i]));
            if (singles.Count > 0)
            {
                Tuple<RDFNightstandToyInfo, RDFChairOpening> single = singles.RandomElement();
                int rank = OpeningSizeRank(pawn, single.Item2);
                if (rank >= 0) result.Add(new RDFNightstandAssignment { Toy = single.Item1, Opening = single.Item2, AnatomyRank = rank });
            }
            return result;
        }

        private static void GiveThought(Pawn pawn, RDFNightstandToyInfo toy, int stage)
        {
            if (pawn == null || toy == null || pawn.needs == null || pawn.needs.mood == null || pawn.needs.mood.thoughts == null || pawn.needs.mood.thoughts.memories == null) return;
            ThoughtDef thoughtDef = DefDatabase<ThoughtDef>.GetNamedSilentFail(toy.ThoughtDefName);
            if (thoughtDef == null) return;
            Thought_Memory memory = ThoughtMaker.MakeThought(thoughtDef, stage) as Thought_Memory;
            if (memory != null) pawn.needs.mood.thoughts.memories.TryGainMemory(memory);
        }

        private static void ApplyPositiveDayBoost(Pawn pawn, int positiveCount)
        {
            if (pawn == null || positiveCount <= 0 || pawn.health == null || pawn.health.hediffSet == null) return;
            HediffDef def = DefDatabase<HediffDef>.GetNamedSilentFail("RDF_SleptWithToy_Positive");
            if (def == null) return;
            Hediff old = pawn.health.hediffSet.GetFirstHediffOfDef(def);
            if (old != null) pawn.health.RemoveHediff(old);
            Hediff boost = HediffMaker.MakeHediff(def, pawn);
            boost.Severity = positiveCount >= 2 ? 2f : 1f;
            pawn.health.AddHediff(boost);
        }

        public static void ResolveSleep(Pawn pawn, List<RDFNightstandToyInfo> toys)
        {
            if (!Enabled || !RDFChairInteractionUtility.IsAdultPawn(pawn) || toys == null || toys.Count == 0) return;
            List<RDFNightstandAssignment> assignments = ChooseAssignments(pawn, toys);
            int positiveCount = 0;
            for (int i = 0; i < assignments.Count; i++)
            {
                RDFNightstandAssignment assignment = assignments[i];
                float acclimation = RDFChairInteractionUtility.GetAcclimation(pawn, assignment.Opening);
                int stage = RDFChairInteractionUtility.ThoughtStage(assignment.Toy.AsChairToyInfo(), assignment.AnatomyRank, acclimation);
                GiveThought(pawn, assignment.Toy, stage);
                if (stage >= 3) positiveCount++;
                RDFChairInteractionUtility.GainAcclimation(pawn, assignment.Opening, assignment.AnatomyRank, assignment.Toy.SizeRank);
            }
            ApplyPositiveDayBoost(pawn, positiveCount);
        }
    }

    internal sealed class RDFNightstandSleepSession
    {
        public Map Map;
        public int BedThingId;
        public string ToySignature;
        public List<RDFNightstandToyInfo> Toys;
        public int SleepTicks;
    }

    public class RDFNightstandSleepTracker : GameComponent
    {
        private const int ScanInterval = 60;
        private const int RequiredSleepTicks = 6000; // ~2.4 in-game hours: prevents brief bed visits from counting as a night.
        private const int RepeatCooldownTicks = 30000; // prevents multiple wake-up rewards from one interrupted night.
        private readonly Dictionary<int, RDFNightstandSleepSession> sessions = new Dictionary<int, RDFNightstandSleepSession>();
        private readonly Dictionary<int, int> nextAllowedTickByPawn = new Dictionary<int, int>();
        private readonly HashSet<int> seenSleeping = new HashSet<int>();
        private readonly List<int> staleSessions = new List<int>();

        public RDFNightstandSleepTracker(Game game) { }

        private void FinishSession(Pawn pawn, RDFNightstandSleepSession session)
        {
            if (pawn == null || session == null || session.SleepTicks < RequiredSleepTicks || Find.TickManager == null) return;
            int now = Find.TickManager.TicksGame;
            int next;
            if (nextAllowedTickByPawn.TryGetValue(pawn.thingIDNumber, out next) && now < next) return;
            RDFNightstandSleepUtility.ResolveSleep(pawn, session.Toys);
            nextAllowedTickByPawn[pawn.thingIDNumber] = now + RepeatCooldownTicks;
        }

        public override void GameComponentTick()
        {
            base.GameComponentTick();
            if (!RDFNightstandSleepUtility.Enabled || Find.TickManager == null || Find.TickManager.TicksGame % ScanInterval != 0) return;

            seenSleeping.Clear();
            List<Pawn> pawns = RDFDecoPawnScanCache.SpawnedPawnsForCurrentTick();
            for (int i = 0; i < pawns.Count; i++)
            {
                Pawn pawn = pawns[i];
                if (!RDFChairInteractionUtility.IsAdultPawn(pawn)) continue;

                Building_Bed bed;
                List<RDFNightstandToyInfo> toys;
                string signature;
                bool sleepingWithToys = RDFNightstandSleepUtility.TryGetNightstandToys(pawn, out bed, out toys, out signature);
                RDFNightstandSleepSession session;
                if (!sleepingWithToys)
                {
                    if (sessions.TryGetValue(pawn.thingIDNumber, out session))
                    {
                        FinishSession(pawn, session);
                        sessions.Remove(pawn.thingIDNumber);
                    }
                    continue;
                }

                seenSleeping.Add(pawn.thingIDNumber);
                bool same = sessions.TryGetValue(pawn.thingIDNumber, out session) && session.Map == pawn.Map &&
                            session.BedThingId == bed.thingIDNumber && string.Equals(session.ToySignature, signature, StringComparison.Ordinal);
                if (!same)
                {
                    if (session != null) FinishSession(pawn, session);
                    session = new RDFNightstandSleepSession
                    {
                        Map = pawn.Map,
                        BedThingId = bed.thingIDNumber,
                        ToySignature = signature,
                        Toys = new List<RDFNightstandToyInfo>(toys),
                        SleepTicks = 0
                    };
                    sessions[pawn.thingIDNumber] = session;
                }
                session.SleepTicks += ScanInterval;
            }

            if (sessions.Count > 0)
            {
                staleSessions.Clear();
                foreach (int id in sessions.Keys)
                    if (!seenSleeping.Contains(id))
                        staleSessions.Add(id);
                for (int i = 0; i < staleSessions.Count; i++)
                    sessions.Remove(staleSessions[i]);
            }
        }
    }
}
