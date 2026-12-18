#nullable disable
using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using rjw;

namespace LivingLatex
{
    public sealed class PawnLatexState : IExposable
    {
        public int lastMainActiveTick = -1;
        public int lastOralActiveTick = -1;
        public int lastRearActiveTick = -1;
        public int lastVaginalActiveTick = -1;
        public int lastPenileActiveTick = -1;
        public int nextRandomMemoryTick = -1;
        public bool mainCompleted;

        public void ExposeData()
        {
            Scribe_Values.Look(ref lastMainActiveTick, "lastMainActiveTick", -1);
            Scribe_Values.Look(ref lastOralActiveTick, "lastOralActiveTick", -1);
            Scribe_Values.Look(ref lastRearActiveTick, "lastRearActiveTick", -1);
            Scribe_Values.Look(ref lastVaginalActiveTick, "lastVaginalActiveTick", -1);
            Scribe_Values.Look(ref lastPenileActiveTick, "lastPenileActiveTick", -1);
            Scribe_Values.Look(ref nextRandomMemoryTick, "nextRandomMemoryTick", -1);
            Scribe_Values.Look(ref mainCompleted, "mainCompleted", false);
        }
    }

    public sealed class LivingLatexGameComponent : GameComponent
    {
        private const int TickInterval = 250;
        private const int TicksPerDay = 60000;
        private const int GraceTicks = 20000; // 8 in-game hours

        private const float StandardPerDay = 0.10f;          // ~10 days
        private const float TransparentPerDay = 1f / 12f;   // ~12 days
        private const float RegressionFactor = 0.50f;
        private const float MatchingFullSetFactor = 1.20f;

        private Dictionary<int, PawnLatexState> pawnStates = new Dictionary<int, PawnLatexState>();

        private static ThingDef StandardCatsuit => DefDatabase<ThingDef>.GetNamedSilentFail("LL_LivingLatexCatsuit");
        private static ThingDef StandardHarness => DefDatabase<ThingDef>.GetNamedSilentFail("LL_LivingLatexHarness");
        private static ThingDef StandardMask => DefDatabase<ThingDef>.GetNamedSilentFail("LL_LivingLatexKittenMask");
        private static ThingDef TransparentCatsuit => DefDatabase<ThingDef>.GetNamedSilentFail("LL_TransparentLivingLatexCatsuit");
        private static ThingDef TransparentHarness => DefDatabase<ThingDef>.GetNamedSilentFail("LL_TransparentLivingLatexHarness");
        private static ThingDef TransparentMask => DefDatabase<ThingDef>.GetNamedSilentFail("LL_TransparentLivingLatexKittenMask");

        private static HediffDef StandardBonding => DefDatabase<HediffDef>.GetNamedSilentFail("LL_LivingLatexBonding");
        private static HediffDef TransparentBonding => DefDatabase<HediffDef>.GetNamedSilentFail("LL_TransparentLivingLatexBonding");
        private static HediffDef OralIntegration => DefDatabase<HediffDef>.GetNamedSilentFail("LL_LatexOralIntegration");
        private static HediffDef RearIntegration => DefDatabase<HediffDef>.GetNamedSilentFail("LL_LatexAnalIntegration");
        private static HediffDef VaginalIntegration => DefDatabase<HediffDef>.GetNamedSilentFail("LL_LatexVaginalIntegration");
        private static HediffDef PenileIntegration => DefDatabase<HediffDef>.GetNamedSilentFail("LL_LatexPenileIntegration");
        private static HediffDef Separation => DefDatabase<HediffDef>.GetNamedSilentFail("LL_LivingLatexSeparation");
        private static HediffDef RubberDollSymbiosis => DefDatabase<HediffDef>.GetNamedSilentFail("LL_RubberDollSymbiosis");
        private static GeneDef RubberDollGene => DefDatabase<GeneDef>.GetNamedSilentFail("LL_RubberDoll");

        private static ThoughtDef NudistLivingLatexThought => DefDatabase<ThoughtDef>.GetNamedSilentFail("LL_Memory_NudistLivingLatex");
        private static ThoughtDef FullSetThought => DefDatabase<ThoughtDef>.GetNamedSilentFail("LL_Memory_LivingLatexFullSet");

        private static readonly string[] RandomMemoryEarly =
        {
            "LL_Memory_ItShiftedAgain",
            "LL_Memory_CreepingDeeper",
            "LL_Memory_CannotStopFeelingIt",
            "LL_Memory_ForeignPresence",
            "LL_Memory_AnotherPartClaimed",
            "LL_Memory_LosingBattle",
            "LL_Memory_SomethingChanged",
            "LL_Memory_RestlessSymbiote",
            "LL_Memory_NotOver",
            "LL_Memory_LosingFamiliarity"
        };

        private static readonly string[] RandomMemoryEarlyStrong =
        {
            "LL_Memory_CreepingDeeper",
            "LL_Memory_ForeignPresence",
            "LL_Memory_AnotherPartClaimed",
            "LL_Memory_LosingBattle",
            "LL_Memory_RestlessSymbiote",
            "LL_Memory_LosingFamiliarity"
        };

        private static readonly string[] RandomMemoryMiddle =
        {
            "LL_Memory_SomethingChanged",
            "LL_Memory_NotOver",
            "LL_Memory_LosingFamiliarity",
            "LL_Memory_BecomingFamiliar",
            "LL_Memory_QuietDay",
            "LL_Memory_UnexpectedCalm",
            "LL_Memory_LearningEachOther",
            "LL_Memory_StableGrowth"
        };

        private static readonly string[] RandomMemoryLate =
        {
            "LL_Memory_BecomingFamiliar",
            "LL_Memory_QuietDay",
            "LL_Memory_UnexpectedCalm",
            "LL_Memory_LearningEachOther",
            "LL_Memory_StableGrowth",
            "LL_Memory_NaturalBalance",
            "LL_Memory_ProtectivePresence",
            "LL_Memory_CompleteTrust"
        };

        private static readonly string[] RandomMemoryFinal =
        {
            "LL_Memory_QuietDay",
            "LL_Memory_LearningEachOther",
            "LL_Memory_NaturalBalance",
            "LL_Memory_ProtectivePresence",
            "LL_Memory_CompleteTrust",
            "LL_Memory_PerfectHarmony",
            "LL_Memory_WeAreOne"
        };

        public LivingLatexGameComponent(Game game)
        {
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref pawnStates, "livingLatexPawnStates", LookMode.Value, LookMode.Deep);
            if (Scribe.mode == LoadSaveMode.LoadingVars && pawnStates == null)
                pawnStates = new Dictionary<int, PawnLatexState>();
        }

        public override void FinalizeInit()
        {
            base.FinalizeInit();
            if (pawnStates == null)
                pawnStates = new Dictionary<int, PawnLatexState>();
        }

        public override void GameComponentTick()
        {
            base.GameComponentTick();

            int now = Find.TickManager.TicksGame;
            if (now % TickInterval != 0)
                return;

            IReadOnlyList<Pawn> pawns = LivingLatexPerformanceCache.EligiblePawns(now);
            for (int i = 0; i < pawns.Count; i++)
            {
                Pawn pawn = pawns[i];
                try
                {
                    ProcessPawn(pawn, now);
                }
                catch (Exception ex)
                {
                    Log.ErrorOnce("[Living Latex] Controller failed for pawn " + pawn.LabelShort + ": " + ex, pawn.thingIDNumber ^ 0x4C4C);
                }
            }
        }

        private static bool Eligible(Pawn pawn)
        {
            return pawn != null
                && !pawn.Dead
                && pawn.health != null
                && pawn.RaceProps != null
                && pawn.RaceProps.Humanlike
                && pawn.apparel != null;
        }

        private PawnLatexState StateFor(Pawn pawn)
        {
            PawnLatexState state;
            if (!pawnStates.TryGetValue(pawn.thingIDNumber, out state) || state == null)
            {
                state = new PawnLatexState();
                pawnStates[pawn.thingIDNumber] = state;
            }
            return state;
        }

        private void ProcessPawn(Pawn pawn, int now)
        {
            PawnLatexState state = StateFor(pawn);

            LivingLatexWornSnapshot worn = LivingLatexPerformanceCache.Worn(pawn, now);
            Apparel stdSuit = worn.standardCatsuit;
            Apparel trSuit = worn.transparentCatsuit;
            Apparel stdHarness = worn.standardHarness;
            Apparel trHarness = worn.transparentHarness;
            Apparel stdMask = worn.standardMask;
            Apparel trMask = worn.transparentMask;

            bool transparentSuitActive = trSuit != null;
            bool suitActive = transparentSuitActive || stdSuit != null;
            bool transparentMaskActive = trMask != null;
            bool maskActive = transparentMaskActive || stdMask != null;

            bool matchingStandardSet = IsMatchingSet(stdSuit, stdHarness, stdMask);
            bool matchingTransparentSet = IsMatchingSet(trSuit, trHarness, trMask);
            float setFactor = (matchingStandardSet || matchingTransparentSet) ? MatchingFullSetFactor : 1f;

            // If either permanent marker exists, the saved state becomes authoritative.
            if (HasHediff(pawn, RubberDollSymbiosis) || HasGene(pawn, RubberDollGene))
                state.mainCompleted = true;

            if (state.mainCompleted)
            {
                EnsurePermanentCompletion(pawn);
                RemoveHediff(pawn, StandardBonding);
                RemoveHediff(pawn, TransparentBonding);

                // Completion is permanent, but the pawn can still miss the catsuit.
                // Wearing either Living Latex catsuit clears separation immediately.
                if (suitActive)
                {
                    state.lastMainActiveTick = now;
                    RemoveHediff(pawn, Separation);
                }
                else
                {
                    if (state.lastMainActiveTick < 0)
                        state.lastMainActiveTick = now;

                    int completedAbsentTicks = now - state.lastMainActiveTick;
                    if (completedAbsentTicks <= GraceTicks)
                    {
                        RemoveHediff(pawn, Separation);
                    }
                    else
                    {
                        UpdateSeparation(pawn, completedAbsentTicks - GraceTicks);
                    }
                }
            }
            else
            {
                UpdateMain(pawn, state, now, suitActive, transparentSuitActive, setFactor);
            }

            // Regional transformations remain independent even after the main transformation completes.
            // A completed regional Hediff (severity 1.0) is permanent.
            float suitRate = transparentSuitActive ? TransparentPerDay : StandardPerDay;
            if (!suitActive)
                suitRate = ExistingMainIsTransparent(pawn) ? TransparentPerDay : StandardPerDay;

            float maskRate = transparentMaskActive ? TransparentPerDay : StandardPerDay;

            BodyPartRecord mouth = Genital_Helper.get_mouthBPR(pawn);
            bool oralSource = maskActive && mouth != null && Genital_Helper.has_bpr(pawn, mouth);
            UpdateRegional(pawn, OralIntegration, mouth, oralSource, ref state.lastOralActiveTick, now, maskRate, setFactor);

            BodyPartRecord anus = Genital_Helper.get_anusBPR(pawn);
            bool rearSource = suitActive && anus != null && Genital_Helper.has_anus(pawn);
            UpdateRegional(pawn, RearIntegration, anus, rearSource, ref state.lastRearActiveTick, now, suitRate, setFactor);

            BodyPartRecord genitals = Genital_Helper.get_genitalsBPR(pawn);
            bool vaginaSource = suitActive && genitals != null && Genital_Helper.has_vagina(pawn);
            UpdateRegional(pawn, VaginalIntegration, genitals, vaginaSource, ref state.lastVaginalActiveTick, now, suitRate, setFactor);

            bool penisSource = suitActive && genitals != null && Genital_Helper.has_male_bits(pawn);
            UpdateRegional(pawn, PenileIntegration, genitals, penisSource, ref state.lastPenileActiveTick, now, suitRate, setFactor);

            // Mood systems added in v0.3c.
            UpdateNudistThought(pawn, state, suitActive);
            UpdateFullSetThought(pawn, stdSuit, stdHarness, stdMask, trSuit, trHarness, trMask,
                matchingStandardSet, matchingTransparentSet);
            UpdateRandomTransformationMemory(
                pawn,
                state,
                now,
                suitActive || maskActive,
                transparentSuitActive || transparentMaskActive);
        }

        private void UpdateMain(Pawn pawn, PawnLatexState state, int now, bool suitActive, bool transparentSuitActive, float setFactor)
        {
            Hediff std = GetHediff(pawn, StandardBonding);
            Hediff tr = GetHediff(pawn, TransparentBonding);
            Hediff current = tr ?? std;

            if (suitActive)
            {
                HediffDef desired = transparentSuitActive ? TransparentBonding : StandardBonding;
                Hediff other = desired == TransparentBonding ? std : tr;

                float severity = current != null ? current.Severity : 0.001f;

                if (other != null)
                {
                    severity = Mathf.Max(severity, other.Severity);
                    pawn.health.RemoveHediff(other);
                }

                current = GetHediff(pawn, desired);
                if (current == null)
                    current = AddHediff(pawn, desired, null, severity);
                else
                    current.Severity = Mathf.Max(current.Severity, severity);

                state.lastMainActiveTick = now;
                RemoveHediff(pawn, Separation);

                float activePerDay = transparentSuitActive ? TransparentPerDay : StandardPerDay;
                Advance(current, activePerDay * setFactor);

                if (current.Severity >= 0.9999f)
                {
                    current.Severity = 1f;
                    CompleteMain(pawn, state);
                }
                return;
            }

            if (current == null)
            {
                RemoveHediff(pawn, Separation);
                return;
            }

            if (current.Severity >= 0.9999f)
            {
                current.Severity = 1f;
                CompleteMain(pawn, state);
                return;
            }

            if (state.lastMainActiveTick < 0)
                state.lastMainActiveTick = now;

            int absentTicks = now - state.lastMainActiveTick;
            if (absentTicks <= GraceTicks)
            {
                RemoveHediff(pawn, Separation);
                return;
            }

            // Stage 1 is still early enough that being without the suit does not
            // cause withdrawal/separation discomfort. Starting at Stage 2,
            // the pawn has adapted enough to miss the Living Latex.
            if (current.Severity >= 0.20f)
                UpdateSeparation(pawn, absentTicks - GraceTicks);
            else
                RemoveHediff(pawn, Separation);

            float regressionPerDay = current.def == TransparentBonding ? TransparentPerDay : StandardPerDay;
            Regress(pawn, current, regressionPerDay * RegressionFactor);
        }

        private void UpdateRegional(
            Pawn pawn,
            HediffDef def,
            BodyPartRecord part,
            bool sourceActive,
            ref int lastActiveTick,
            int now,
            float perDay,
            float setFactor)
        {
            if (def == null)
                return;

            Hediff h = GetHediff(pawn, def);

            if (h != null && h.Severity >= 0.9999f)
            {
                h.Severity = 1f;
                return; // completed regional integrations are permanent
            }

            if (sourceActive)
            {
                lastActiveTick = now;
                if (h == null)
                    h = AddHediff(pawn, def, part, 0.001f);

                if (h != null)
                {
                    Advance(h, perDay * setFactor);
                    if (h.Severity >= 0.9999f)
                        h.Severity = 1f;
                }
                return;
            }

            if (h == null)
                return;

            if (lastActiveTick < 0)
                lastActiveTick = now;

            if (now - lastActiveTick <= GraceTicks)
                return;

            Regress(pawn, h, perDay * RegressionFactor);
        }

        private void UpdateNudistThought(Pawn pawn, PawnLatexState state, bool suitActive)
        {
            if (NudistLivingLatexThought == null || pawn?.needs?.mood == null)
                return;

            MemoryThoughtHandler memories = pawn.needs.mood.thoughts.memories;
            bool isNudist = pawn.story?.traits != null && pawn.story.traits.HasTrait(TraitDefOf.Nudist);

            if (!isNudist || !suitActive)
            {
                memories.RemoveMemoriesOfDef(NudistLivingLatexThought);
                return;
            }

            float severity = state.mainCompleted ? 1f : GetMainSeverity(pawn);
            int stage = StageIndexForSeverity(severity);
            memories.TryGainMemoryFast(NudistLivingLatexThought, stage);
        }

        private void UpdateFullSetThought(
            Pawn pawn,
            Apparel stdSuit,
            Apparel stdHarness,
            Apparel stdMask,
            Apparel trSuit,
            Apparel trHarness,
            Apparel trMask,
            bool matchingStandardSet,
            bool matchingTransparentSet)
        {
            if (FullSetThought == null || pawn?.needs?.mood == null)
                return;

            MemoryThoughtHandler memories = pawn.needs.mood.thoughts.memories;
            bool standardFullSet = stdSuit != null && stdHarness != null && stdMask != null;
            bool transparentFullSet = trSuit != null && trHarness != null && trMask != null;

            if (!standardFullSet && !transparentFullSet)
            {
                memories.RemoveMemoriesOfDef(FullSetThought);
                return;
            }

            int stage;
            if (transparentFullSet)
            {
                bool exceptional = AllAtLeastExcellent(trSuit, trHarness, trMask);
                int bonusTier = (matchingTransparentSet ? 1 : 0) + (exceptional ? 1 : 0);
                stage = 3 + Mathf.Clamp(bonusTier, 0, 2);
            }
            else
            {
                bool exceptional = AllAtLeastExcellent(stdSuit, stdHarness, stdMask);
                int bonusTier = (matchingStandardSet ? 1 : 0) + (exceptional ? 1 : 0);
                stage = Mathf.Clamp(bonusTier, 0, 2);
            }

            memories.TryGainMemoryFast(FullSetThought, stage);
        }

        private void UpdateRandomTransformationMemory(
            Pawn pawn,
            PawnLatexState state,
            int now,
            bool anyLivingLatexActive,
            bool transparentActive)
        {
            if (pawn?.needs?.mood == null)
                return;

            // Random memories describe active contact with the symbiote.
            // Separation has its own dedicated thought system.
            if (!anyLivingLatexActive)
            {
                if (state.nextRandomMemoryTick < now)
                    state.nextRandomMemoryTick = now + RandomMemoryDelayTicks(transparentActive);
                return;
            }

            if (state.nextRandomMemoryTick < 0)
            {
                state.nextRandomMemoryTick = now + RandomMemoryDelayTicks(transparentActive);
                return;
            }

            if (now < state.nextRandomMemoryTick)
                return;

            float severity = state.mainCompleted ? 1f : HighestTransformationSeverity(pawn);
            string defName = PickRandomMemoryDefName(severity, transparentActive);
            ThoughtDef memory = DefDatabase<ThoughtDef>.GetNamedSilentFail(defName);
            if (memory != null)
                pawn.needs.mood.thoughts.memories.TryGainMemory(memory);

            state.nextRandomMemoryTick = now + RandomMemoryDelayTicks(transparentActive);
        }

        private static int RandomMemoryDelayTicks(bool transparentActive)
        {
            // Standard: about once every 1.5-3.0 days.
            // Transparent: slightly more intense/frequent at about 1.25-2.5 days.
            float minDays = transparentActive ? 1.25f : 1.50f;
            float maxDays = transparentActive ? 2.50f : 3.00f;
            return Rand.RangeInclusive(
                Mathf.RoundToInt(minDays * TicksPerDay),
                Mathf.RoundToInt(maxDays * TicksPerDay));
        }

        private static string PickRandomMemoryDefName(float severity, bool transparentActive)
        {
            string[] pool;

            if (severity < 0.20f)
            {
                if (transparentActive && Rand.Value < 0.70f)
                    pool = RandomMemoryEarlyStrong;
                else
                    pool = RandomMemoryEarly;
            }
            else if (severity < 0.40f)
            {
                if (transparentActive && Rand.Value < 0.50f)
                    pool = RandomMemoryEarlyStrong;
                else
                    pool = RandomMemoryEarly;
            }
            else if (severity < 0.60f)
            {
                pool = RandomMemoryMiddle;
            }
            else if (severity < 0.80f)
            {
                pool = RandomMemoryLate;
            }
            else
            {
                pool = RandomMemoryFinal;
            }

            return pool[Rand.Range(0, pool.Length)];
        }

        private static float HighestTransformationSeverity(Pawn pawn)
        {
            float value = GetMainSeverity(pawn);
            value = Mathf.Max(value, SeverityOf(pawn, OralIntegration));
            value = Mathf.Max(value, SeverityOf(pawn, RearIntegration));
            value = Mathf.Max(value, SeverityOf(pawn, VaginalIntegration));
            value = Mathf.Max(value, SeverityOf(pawn, PenileIntegration));
            return value;
        }

        private static float GetMainSeverity(Pawn pawn)
        {
            Hediff tr = GetHediff(pawn, TransparentBonding);
            Hediff std = GetHediff(pawn, StandardBonding);
            if (tr != null)
                return tr.Severity;
            if (std != null)
                return std.Severity;
            return 0f;
        }

        private static float SeverityOf(Pawn pawn, HediffDef def)
        {
            Hediff h = GetHediff(pawn, def);
            return h?.Severity ?? 0f;
        }

        private static int StageIndexForSeverity(float severity)
        {
            if (severity >= 1f)
                return 4;
            if (severity >= 0.60f)
                return 3;
            if (severity >= 0.40f)
                return 2;
            if (severity >= 0.20f)
                return 1;
            return 0;
        }

        private static bool AllAtLeastExcellent(Apparel a, Apparel b, Apparel c)
        {
            return AtLeastExcellent(a) && AtLeastExcellent(b) && AtLeastExcellent(c);
        }

        private static bool AtLeastExcellent(Apparel apparel)
        {
            if (apparel == null)
                return false;

            QualityCategory quality;
            if (!apparel.TryGetQuality(out quality))
                return false;

            return quality >= QualityCategory.Excellent;
        }

        private void CompleteMain(Pawn pawn, PawnLatexState state)
        {
            state.mainCompleted = true;
            RemoveHediff(pawn, StandardBonding);
            RemoveHediff(pawn, TransparentBonding);
            RemoveHediff(pawn, Separation);
            EnsurePermanentCompletion(pawn);
        }

        private void EnsurePermanentCompletion(Pawn pawn)
        {
            if (RubberDollSymbiosis != null && !HasHediff(pawn, RubberDollSymbiosis))
                AddHediff(pawn, RubberDollSymbiosis, null, 1f);

            if (ModsConfig.BiotechActive && pawn.genes != null && RubberDollGene != null && !HasGene(pawn, RubberDollGene))
                pawn.genes.AddGene(RubberDollGene, true);
        }

        private void UpdateSeparation(Pawn pawn, int ticksAfterGrace)
        {
            if (Separation == null)
                return;

            Hediff h = GetHediff(pawn, Separation);
            if (h == null)
                h = AddHediff(pawn, Separation, null, 0.001f);

            if (h == null)
                return;

            // Reaches the strongest separation stage after roughly one additional day.
            h.Severity = Mathf.Clamp01((float)ticksAfterGrace / TicksPerDay);
        }

        private static void Advance(Hediff h, float perDay)
        {
            if (h == null)
                return;

            h.Severity = Mathf.Clamp01(h.Severity + perDay * TickInterval / TicksPerDay);
        }

        private static void Regress(Pawn pawn, Hediff h, float perDay)
        {
            if (h == null)
                return;

            h.Severity -= perDay * TickInterval / TicksPerDay;
            if (h.Severity <= 0.0001f)
                pawn.health.RemoveHediff(h);
        }

        private static bool ExistingMainIsTransparent(Pawn pawn)
        {
            Hediff tr = GetHediff(pawn, TransparentBonding);
            return tr != null;
        }

        private static Apparel FindWorn(Pawn pawn, ThingDef def)
        {
            if (pawn == null || pawn.apparel == null || def == null)
                return null;

            return pawn.apparel.WornApparel.FirstOrDefault(a => a.def == def);
        }

        private static bool IsMatchingSet(Apparel catsuit, Apparel harness, Apparel mask)
        {
            if (catsuit == null || harness == null || mask == null)
                return false;

            return SameColor(catsuit.DrawColor, harness.DrawColor)
                && SameColor(catsuit.DrawColor, mask.DrawColor);
        }

        private static bool SameColor(Color a, Color b)
        {
            const float eps = 0.015f;
            return Mathf.Abs(a.r - b.r) <= eps
                && Mathf.Abs(a.g - b.g) <= eps
                && Mathf.Abs(a.b - b.b) <= eps
                && Mathf.Abs(a.a - b.a) <= eps;
        }

        private static Hediff GetHediff(Pawn pawn, HediffDef def)
        {
            if (pawn == null || pawn.health == null || def == null)
                return null;

            return pawn.health.hediffSet.hediffs.FirstOrDefault(h => h.def == def);
        }

        private static bool HasHediff(Pawn pawn, HediffDef def)
        {
            return GetHediff(pawn, def) != null;
        }

        private static Hediff AddHediff(Pawn pawn, HediffDef def, BodyPartRecord part, float severity)
        {
            if (pawn == null || pawn.health == null || def == null)
                return null;

            Hediff existing = GetHediff(pawn, def);
            if (existing != null)
                return existing;

            Hediff h = HediffMaker.MakeHediff(def, pawn, part);
            h.Severity = Mathf.Clamp01(severity);
            pawn.health.AddHediff(h, part);
            return h;
        }

        private static void RemoveHediff(Pawn pawn, HediffDef def)
        {
            Hediff h = GetHediff(pawn, def);
            if (h != null)
                pawn.health.RemoveHediff(h);
        }

        private static bool HasGene(Pawn pawn, GeneDef def)
        {
            if (!ModsConfig.BiotechActive || pawn == null || pawn.genes == null || def == null)
                return false;

            return pawn.genes.GenesListForReading.Any(g => g.def == def);
        }
    }
}
