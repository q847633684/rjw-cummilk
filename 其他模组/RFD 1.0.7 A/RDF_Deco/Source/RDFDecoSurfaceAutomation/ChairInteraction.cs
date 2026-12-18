using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace RubberDollFactory.Deco
{
    public enum RDFChairOpening
    {
        Anal,
        Vaginal,
        Oral
    }

    public enum RDFChairToyFamily
    {
        SmoothPlug,
        BeadedPlug,
        TailPlug,
        Equine,
        Canine,
        Dragon,
        Tentacle
    }

    public sealed class RDFChairToyInfo
    {
        public readonly RDFChairToyFamily Family;
        public readonly int SizeRank; // 0=S, 1=M, 2=L, 3=XL
        public readonly string ThoughtDefName;

        public RDFChairToyInfo(RDFChairToyFamily family, int sizeRank, string thoughtDefName)
        {
            Family = family;
            SizeRank = sizeRank;
            ThoughtDefName = thoughtDefName;
        }
    }

    public static class RDFChairInteractionUtility
    {
        private const float AdultMinimumAge = 18f;
        private const float AcclimationCap = 3f;

        private static readonly Dictionary<string, RDFChairToyInfo> Toys = new Dictionary<string, RDFChairToyInfo>(StringComparer.OrdinalIgnoreCase)
        {
            { "RDF_ChairSmoothPlugDeco_S", new RDFChairToyInfo(RDFChairToyFamily.SmoothPlug, 0, "RDF_ChairThought_SmoothPlug") },
            { "RDF_ChairPlugDeco", new RDFChairToyInfo(RDFChairToyFamily.SmoothPlug, 1, "RDF_ChairThought_SmoothPlug") },
            { "RDF_ChairSmoothPlugDeco_L", new RDFChairToyInfo(RDFChairToyFamily.SmoothPlug, 2, "RDF_ChairThought_SmoothPlug") },
            { "RDF_ChairSmoothPlugDeco_XL", new RDFChairToyInfo(RDFChairToyFamily.SmoothPlug, 3, "RDF_ChairThought_SmoothPlug") },

            { "RDF_ChairBeadedPlugDeco_S", new RDFChairToyInfo(RDFChairToyFamily.BeadedPlug, 0, "RDF_ChairThought_BeadedPlug") },
            { "RDF_ChairBeadedPlugDeco_M", new RDFChairToyInfo(RDFChairToyFamily.BeadedPlug, 1, "RDF_ChairThought_BeadedPlug") },
            { "RDF_ChairBeadedPlugDeco_L", new RDFChairToyInfo(RDFChairToyFamily.BeadedPlug, 2, "RDF_ChairThought_BeadedPlug") },
            { "RDF_ChairBeadedPlugDeco_XL", new RDFChairToyInfo(RDFChairToyFamily.BeadedPlug, 3, "RDF_ChairThought_BeadedPlug") },

            { "RDF_ChairTailPlugDeco_S", new RDFChairToyInfo(RDFChairToyFamily.TailPlug, 0, "RDF_ChairThought_TailPlug") },
            { "RDF_ChairTailPlugDeco_M", new RDFChairToyInfo(RDFChairToyFamily.TailPlug, 1, "RDF_ChairThought_TailPlug") },
            { "RDF_ChairTailPlugDeco_L", new RDFChairToyInfo(RDFChairToyFamily.TailPlug, 2, "RDF_ChairThought_TailPlug") },
            { "RDF_ChairTailPlugDeco_XL", new RDFChairToyInfo(RDFChairToyFamily.TailPlug, 3, "RDF_ChairThought_TailPlug") },

            { "RDF_ChairEquineDildoDeco_S", new RDFChairToyInfo(RDFChairToyFamily.Equine, 0, "RDF_ChairThought_Equine") },
            { "RDF_ChairEquineDildoDeco", new RDFChairToyInfo(RDFChairToyFamily.Equine, 1, "RDF_ChairThought_Equine") },
            { "RDF_ChairEquineDildoDeco_L", new RDFChairToyInfo(RDFChairToyFamily.Equine, 2, "RDF_ChairThought_Equine") },
            { "RDF_ChairEquineDildoDeco_XL", new RDFChairToyInfo(RDFChairToyFamily.Equine, 3, "RDF_ChairThought_Equine") },

            { "RDF_ChairCanineDildoDeco_S", new RDFChairToyInfo(RDFChairToyFamily.Canine, 0, "RDF_ChairThought_Canine") },
            { "RDF_ChairCanineDildoDeco", new RDFChairToyInfo(RDFChairToyFamily.Canine, 1, "RDF_ChairThought_Canine") },
            { "RDF_ChairCanineDildoDeco_L", new RDFChairToyInfo(RDFChairToyFamily.Canine, 2, "RDF_ChairThought_Canine") },
            { "RDF_ChairCanineDildoDeco_XL", new RDFChairToyInfo(RDFChairToyFamily.Canine, 3, "RDF_ChairThought_Canine") },

            { "RDF_ChairDragonDildoDeco_S", new RDFChairToyInfo(RDFChairToyFamily.Dragon, 0, "RDF_ChairThought_Dragon") },
            { "RDF_ChairDragonDildoDeco", new RDFChairToyInfo(RDFChairToyFamily.Dragon, 1, "RDF_ChairThought_Dragon") },
            { "RDF_ChairDragonDildoDeco_L", new RDFChairToyInfo(RDFChairToyFamily.Dragon, 2, "RDF_ChairThought_Dragon") },
            { "RDF_ChairDragonDildoDeco_XL", new RDFChairToyInfo(RDFChairToyFamily.Dragon, 3, "RDF_ChairThought_Dragon") },

            { "RDF_ChairTentacleDildoDeco_S", new RDFChairToyInfo(RDFChairToyFamily.Tentacle, 0, "RDF_ChairThought_Tentacle") },
            { "RDF_ChairTentacleDildoDeco", new RDFChairToyInfo(RDFChairToyFamily.Tentacle, 1, "RDF_ChairThought_Tentacle") },
            { "RDF_ChairTentacleDildoDeco_L", new RDFChairToyInfo(RDFChairToyFamily.Tentacle, 2, "RDF_ChairThought_Tentacle") },
            { "RDF_ChairTentacleDildoDeco_XL", new RDFChairToyInfo(RDFChairToyFamily.Tentacle, 3, "RDF_ChairThought_Tentacle") }
        };

        public static bool Enabled
        {
            get { return RDFDecoMod.Settings == null || RDFDecoMod.Settings.chairInteractionThoughts; }
        }

        public static bool IsAdultPawn(Pawn pawn)
        {
            return pawn != null && pawn.Spawned && pawn.RaceProps != null && pawn.RaceProps.Humanlike &&
                   pawn.ageTracker != null && pawn.ageTracker.AgeBiologicalYearsFloat >= AdultMinimumAge;
        }

        public static bool TryGetDecoratedSeat(Pawn pawn, out Thing decoration, out RDFChairToyInfo info)
        {
            decoration = null;
            info = null;
            if (!IsAdultPawn(pawn) || pawn.Map == null || pawn.Drafted || pawn.CurJob == null) return false;
            if (pawn.pather != null && pawn.pather.MovingNow) return false;

            List<Thing> things = pawn.Position.GetThingList(pawn.Map);
            bool hasChair = things.Any(t => t != null && t.def != null && t.def.building != null && t.def.building.isSittable);
            if (!hasChair) return false;

            for (int i = 0; i < things.Count; i++)
            {
                Thing thing = things[i];
                RDFChairToyInfo found;
                if (thing != null && thing.def != null && Toys.TryGetValue(thing.def.defName, out found))
                {
                    decoration = thing;
                    info = found;
                    return true;
                }
            }
            return false;
        }

        private static bool IsRJWOpening(Hediff hediff, string token)
        {
            if (hediff == null || hediff.def == null) return false;
            string name = ((hediff.def.defName ?? "") + " " + (hediff.def.label ?? "")).ToLowerInvariant();
            if (!name.Contains(token)) return false;

            string hediffType = hediff.GetType().FullName ?? "";
            string defType = hediff.def.GetType().FullName ?? "";
            return hediffType.IndexOf("rjw", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   defType.IndexOf("rjw", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public static Hediff FindOpeningHediff(Pawn pawn, RDFChairOpening opening)
        {
            if (pawn == null || pawn.health == null || pawn.health.hediffSet == null) return null;
            if (opening == RDFChairOpening.Oral)
            {
                string[] oralTokens = { "mouth", "oral", "throat" };
                return pawn.health.hediffSet.hediffs
                    .Where(h => oralTokens.Any(token => IsRJWOpening(h, token)))
                    .OrderByDescending(h => h.Severity)
                    .FirstOrDefault();
            }

            string token = opening == RDFChairOpening.Anal ? "anus" : "vagina";
            return pawn.health.hediffSet.hediffs
                .Where(h => IsRJWOpening(h, token))
                .OrderByDescending(h => h.Severity)
                .FirstOrDefault();
        }

        public static bool TryChooseOpening(Pawn pawn, out RDFChairOpening opening, out Hediff anatomy)
        {
            Hediff anal = FindOpeningHediff(pawn, RDFChairOpening.Anal);
            Hediff vaginal = FindOpeningHediff(pawn, RDFChairOpening.Vaginal);

            if (anal != null && vaginal != null)
            {
                if (Rand.Bool)
                {
                    opening = RDFChairOpening.Anal;
                    anatomy = anal;
                }
                else
                {
                    opening = RDFChairOpening.Vaginal;
                    anatomy = vaginal;
                }
                return true;
            }

            if (vaginal != null)
            {
                opening = RDFChairOpening.Vaginal;
                anatomy = vaginal;
                return true;
            }

            if (anal != null)
            {
                opening = RDFChairOpening.Anal;
                anatomy = anal;
                return true;
            }

            opening = RDFChairOpening.Anal;
            anatomy = null;
            return false;
        }

        // RJW natural/artificial opening stages conventionally use severity bands around
        // 0.20, 0.40, 0.60 and 0.80. We collapse them to the four RDF decoration sizes.
        public static int AnatomySizeRank(Hediff anatomy)
        {
            if (anatomy == null) return -1;
            float severity = anatomy.Severity;
            if (severity < 0.40f) return 0; // micro/tight -> S
            if (severity < 0.60f) return 1; // average -> M
            if (severity < 0.80f) return 2; // accommodating -> L
            return 3;                       // cavernous+ -> XL
        }

        private static HediffDef AcclimationDef(RDFChairOpening opening)
        {
            string name;
            if (opening == RDFChairOpening.Anal) name = "RDF_ChairAcclimation_Anal";
            else if (opening == RDFChairOpening.Vaginal) name = "RDF_ChairAcclimation_Vaginal";
            else name = "RDF_ChairAcclimation_Oral";
            return DefDatabase<HediffDef>.GetNamedSilentFail(name);
        }

        public static float GetAcclimation(Pawn pawn, RDFChairOpening opening)
        {
            HediffDef def = AcclimationDef(opening);
            if (pawn == null || def == null || pawn.health == null || pawn.health.hediffSet == null) return 0f;
            Hediff hediff = pawn.health.hediffSet.GetFirstHediffOfDef(def);
            return hediff == null ? 0f : Mathf.Clamp(hediff.Severity, 0f, AcclimationCap);
        }

        private static Hediff GetOrCreateAcclimationHediff(Pawn pawn, RDFChairOpening opening)
        {
            HediffDef def = AcclimationDef(opening);
            if (pawn == null || def == null || pawn.health == null || pawn.health.hediffSet == null) return null;
            Hediff existing = pawn.health.hediffSet.GetFirstHediffOfDef(def);
            if (existing != null) return existing;

            Hediff created = HediffMaker.MakeHediff(def, pawn);
            created.Severity = 0.01f;
            pawn.health.AddHediff(created);
            return created;
        }

        public static void GainAcclimation(Pawn pawn, RDFChairOpening opening, int anatomyRank, int toyRank)
        {
            int rawGap = toyRank - anatomyRank;
            if (rawGap <= 0) return;

            Hediff acclimation = GetOrCreateAcclimationHediff(pawn, opening);
            if (acclimation == null) return;

            int currentRank = Mathf.FloorToInt(Mathf.Clamp(acclimation.Severity, 0f, AcclimationCap));
            if (anatomyRank + currentRank >= toyRank) return;

            // Bigger challenges train somewhat faster, but require more total acclimation.
            float gain = 0.20f + 0.04f * Mathf.Clamp(rawGap, 1, 3);
            acclimation.Severity = Mathf.Min(AcclimationCap, acclimation.Severity + gain);
        }

        public static int ThoughtStage(RDFChairToyInfo toy, int anatomyRank, float acclimation)
        {
            int acclimationRank = Mathf.FloorToInt(Mathf.Clamp(acclimation, 0f, AcclimationCap));
            int effectiveTolerance = Mathf.Clamp(anatomyRank + acclimationRank, 0, 3);
            int gap = toy.SizeRank - effectiveTolerance;

            if (gap >= 3) return 0; // extreme mismatch
            if (gap == 2) return 1; // strong mismatch
            if (gap == 1) return 2; // mild mismatch
            return 3 + Mathf.Clamp(toy.SizeRank, 0, 3); // comfortable S/M/L/XL
        }


        public static void RefillOptionalSexNeed(Pawn pawn)
        {
            if (pawn == null || pawn.needs == null || RDFDecoMod.Settings == null || !RDFDecoMod.Settings.chairInteractionSexNeed) return;

            List<Need> needs = pawn.needs.AllNeeds;
            if (needs == null) return;

            for (int i = 0; i < needs.Count; i++)
            {
                Need need = needs[i];
                if (need == null || need.def == null) continue;

                string defName = (need.def.defName ?? "").ToLowerInvariant();
                string label = (need.def.label ?? "").ToLowerInvariant();
                string typeName = (need.GetType().FullName ?? "").ToLowerInvariant();

                // Optional/soft RJW detection: no compile-time dependency.
                bool looksLikeSexNeed = defName.Contains("sex") || label.Contains("sex");
                bool looksLikeRJW = typeName.Contains("rjw") || defName.Contains("rjw") || typeName.Contains("rimjobworld");
                if (!looksLikeSexNeed || !looksLikeRJW) continue;

                need.CurLevel = Mathf.Clamp01(need.CurLevel + 0.12f);
                return;
            }
        }

        public static void ResolveSitting(Pawn pawn, RDFChairToyInfo toy)
        {
            if (!Enabled || !IsAdultPawn(pawn) || toy == null) return;

            RDFChairOpening opening;
            Hediff anatomy;
            if (!TryChooseOpening(pawn, out opening, out anatomy)) return; // No compatible RJW anatomy: decoration-only fallback.

            int anatomyRank = AnatomySizeRank(anatomy);
            if (anatomyRank < 0) return;

            float acclimationBefore = GetAcclimation(pawn, opening);
            int stage = ThoughtStage(toy, anatomyRank, acclimationBefore);

            if (pawn.needs != null && pawn.needs.mood != null && pawn.needs.mood.thoughts != null && pawn.needs.mood.thoughts.memories != null)
            {
                ThoughtDef thoughtDef = DefDatabase<ThoughtDef>.GetNamedSilentFail(toy.ThoughtDefName);
                if (thoughtDef != null)
                {
                    Thought_Memory memory = ThoughtMaker.MakeThought(thoughtDef, stage) as Thought_Memory;
                    if (memory != null) pawn.needs.mood.thoughts.memories.TryGainMemory(memory);
                }
            }

            RefillOptionalSexNeed(pawn);
            GainAcclimation(pawn, opening, anatomyRank, toy.SizeRank);
        }
    }

    internal sealed class RDFChairSession
    {
        public Map Map;
        public IntVec3 Cell;
        public string ToyDefName;
        public int StableTicks;
        public bool Triggered;
    }

    public class RDFChairInteractionTracker : GameComponent
    {
        private const int ScanInterval = 60;
        private const int RequiredStableTicks = 180;
        private readonly Dictionary<int, RDFChairSession> sessions = new Dictionary<int, RDFChairSession>();
        private readonly HashSet<int> seen = new HashSet<int>();
        private readonly List<int> staleSessions = new List<int>();

        public RDFChairInteractionTracker(Game game) { }

        public override void GameComponentTick()
        {
            base.GameComponentTick();
            if (!RDFChairInteractionUtility.Enabled || Find.TickManager == null || Find.TickManager.TicksGame % ScanInterval != 0) return;

            seen.Clear();
            List<Pawn> pawns = RDFDecoPawnScanCache.SpawnedPawnsForCurrentTick();
            for (int i = 0; i < pawns.Count; i++)
            {
                Pawn pawn = pawns[i];
                if (!RDFChairInteractionUtility.IsAdultPawn(pawn)) continue;

                Thing decoration;
                RDFChairToyInfo toy;
                if (!RDFChairInteractionUtility.TryGetDecoratedSeat(pawn, out decoration, out toy))
                {
                    sessions.Remove(pawn.thingIDNumber);
                    continue;
                }

                seen.Add(pawn.thingIDNumber);
                RDFChairSession session;
                bool sameSession = sessions.TryGetValue(pawn.thingIDNumber, out session) &&
                                   session.Map == pawn.Map && session.Cell == pawn.Position &&
                                   string.Equals(session.ToyDefName, decoration.def.defName, StringComparison.OrdinalIgnoreCase);

                if (!sameSession)
                {
                    session = new RDFChairSession
                    {
                        Map = pawn.Map,
                        Cell = pawn.Position,
                        ToyDefName = decoration.def.defName,
                        StableTicks = 0,
                        Triggered = false
                    };
                    sessions[pawn.thingIDNumber] = session;
                }

                session.StableTicks += ScanInterval;
                if (!session.Triggered && session.StableTicks >= RequiredStableTicks)
                {
                    session.Triggered = true;
                    RDFChairInteractionUtility.ResolveSitting(pawn, toy);
                }
            }

            if (sessions.Count > 0)
            {
                staleSessions.Clear();
                foreach (int id in sessions.Keys)
                    if (!seen.Contains(id))
                        staleSessions.Add(id);
                for (int i = 0; i < staleSessions.Count; i++)
                    sessions.Remove(staleSessions[i]);
            }
        }
    }
}
