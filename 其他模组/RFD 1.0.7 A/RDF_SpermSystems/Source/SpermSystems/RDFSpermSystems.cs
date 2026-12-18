using System;
using System.Collections.Generic;
using System.Reflection;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace RDF.SpermSystems
{
    [DefOf]
    public static class RDFSpermDefOf
    {
        public static ThingDef RDF_FilledBag;
        public static ThingDef RDF_CreamFilth;
        public static ThingDef RDF_CreamImmersionTube;
        public static ThingDef RDF_ForcedDrinkMachine;
        public static HediffDef RDF_CreamSplashCoating;
        public static JobDef RDF_PourFilledBag;
        public static JobDef RDF_RinseCreamInRDFShower;
        public static JobDef RDF_UseImmersionTube;
        public static JobDef RDF_ForcedImmersionTube;
        public static JobDef RDF_ForcedDrinkJob;
        public static JobDef RDF_UseFeedingMachineMeal;
        public static ThoughtDef RDF_PouredBag;
        public static ThoughtDef RDF_ImmersionEnjoyed;
        public static ThoughtDef RDF_ImmersionForced;
        public static ThoughtDef RDF_ForcedDrink;
        public static ThoughtDef RDF_FeedingMachineChosen;
        public static ThoughtDef RDF_FeedingMachineOnlyOption;
        public static ThoughtDef RDF_FeedingMachineLoved;
        public static ThoughtDef RDF_FeedingMachineNeutral;
        public static ThoughtDef RDF_FeedingMachineDisliked;
        public static ThoughtDef RDF_FeedingMachineHated;
        public static ThoughtDef RDF_FeedingMachineOnlyLoved;
        public static ThoughtDef RDF_FeedingMachineOnlyLiked;
        public static ThoughtDef RDF_FeedingMachineOnlyDisliked;
        public static ThoughtDef RDF_FeedingMachineOnlyHated;
        public static ThoughtDef RDF_ForcedDrinkTolerated;
        public static ThoughtDef RDF_ForcedDrinkHated;
        public static JoyKindDef RDF_CreamPlay;
        public static EffecterDef RDF_CreamShowerWaterEffect;

        static RDFSpermDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(RDFSpermDefOf));
        }
    }

    public static class SpermUtility
    {
        public static bool IsAdultHumanlike(Pawn pawn)
        {
            return pawn != null
                && pawn.RaceProps != null
                && pawn.RaceProps.Humanlike
                && (pawn.DevelopmentalStage & DevelopmentalStage.Adult) != 0;
        }

        public static bool HasSplash(Pawn pawn)
        {
            return pawn != null
                && pawn.health != null
                && pawn.health.hediffSet != null
                && pawn.health.hediffSet.HasHediff(RDFSpermDefOf.RDF_CreamSplashCoating);
        }

        public static void AddSplash(Pawn pawn, float amount)
        {
            if (pawn == null || pawn.health == null || pawn.health.hediffSet == null)
            {
                return;
            }

            Hediff hediff = pawn.health.hediffSet.GetFirstHediffOfDef(RDFSpermDefOf.RDF_CreamSplashCoating);
            if (hediff == null)
            {
                hediff = HediffMaker.MakeHediff(RDFSpermDefOf.RDF_CreamSplashCoating, pawn);
                hediff.Severity = Mathf.Clamp(amount, 1f, 3f);
                pawn.health.AddHediff(hediff);
            }
            else
            {
                hediff.Severity = Mathf.Clamp(hediff.Severity + amount, 1f, 3f);
            }

            MarkGraphicsDirty(pawn);
        }

        public static bool CleanSplash(Pawn pawn)
        {
            if (pawn == null || pawn.health == null || pawn.health.hediffSet == null)
            {
                return false;
            }

            Hediff hediff = pawn.health.hediffSet.GetFirstHediffOfDef(RDFSpermDefOf.RDF_CreamSplashCoating);
            if (hediff == null)
            {
                return false;
            }

            pawn.health.RemoveHediff(hediff);
            MarkGraphicsDirty(pawn);
            return true;
        }

        public static void MarkGraphicsDirty(Pawn pawn)
        {
            if (pawn != null && pawn.Drawer != null && pawn.Drawer.renderer != null)
            {
                pawn.Drawer.renderer.SetAllGraphicsDirty();
            }
        }

        public static void GiveMemory(Pawn pawn, ThoughtDef thought)
        {
            if (pawn == null || thought == null || pawn.needs == null || pawn.needs.mood == null
                || pawn.needs.mood.thoughts == null || pawn.needs.mood.thoughts.memories == null)
            {
                return;
            }

            pawn.needs.mood.thoughts.memories.TryGainMemory(thought);
        }

        public static bool HasReachableAlternativeFood(Pawn pawn)
        {
            if (pawn == null || pawn.Map == null)
            {
                return false;
            }

            List<Thing> foods = pawn.Map.listerThings.ThingsMatching(
                ThingRequest.ForGroup(ThingRequestGroup.FoodSource));

            if (foods == null)
            {
                return false;
            }

            for (int i = 0; i < foods.Count; i++)
            {
                Thing food = foods[i];

                if (food == null
                    || food.Destroyed
                    || !food.Spawned
                    || food.stackCount <= 0
                    || food.def == null
                    || food.def.ingestible == null)
                {
                    continue;
                }

                if (food.IsForbidden(pawn))
                {
                    continue;
                }

                if (!pawn.CanReserveAndReach(food, PathEndMode.ClosestTouch, Danger.Some))
                {
                    continue;
                }

                return true;
            }

            return false;
        }

        public static bool Powered(Building building)
        {
            if (building == null)
            {
                return false;
            }

            CompPowerTrader power = building.GetComp<CompPowerTrader>();
            return power == null || power.PowerOn;
        }

        public static CompRefuelable Fuel(Building building)
        {
            return building != null ? building.GetComp<CompRefuelable>() : null;
        }
    }


    public enum FeedingMachineReaction
    {
        Hated = -2,
        Disliked = -1,
        Neutral = 0,
        Liked = 1,
        Loved = 2
    }

    public static class RDFSpermFeedingPreferenceUtility
    {
        // Actual current RDF Traits v0.1 defNames.
        private const string RDFLatexGourmand = "RDF_LatexGourmand";
        private const string RDFLatexLover = "RDF_LatexLover";
        private const string RDFLatexAversion = "RDF_LatexAversion";
        private const string RDFPamperedDoll = "RDF_PamperedDoll";
        private const string RDFRubberDoll = "RDF_RubberDoll";
        private const string RDFTransformationEnthusiast = "RDF_TransformationEnthusiast";
        private const string RDFBodyPurist = "RDF_BodyPurist";
        private const string RDFFreeSpirit = "RDF_FreeSpirit";
        private const string RDFLatexAdaptable = "RDF_LatexAdaptable";

        // Current vanilla 1.6 defNames.
        private const string VanillaTranshumanist = "Transhumanist";
        private const string VanillaAscetic = "Ascetic";
        private const string VanillaGourmand = "Gourmand";

        // RJW / RJW Traits. All are soft lookups; no RJW assembly dependency.
        private const string RJWNymphomaniac = "Nymphomaniac";
        private const string RJWCumSlut = "CumSlut";
        private const string RJWInsatiable = "RJW_Traits_Insatiable";
        private const string RJWSexuallyNumb = "RJW_Traits_Sexually_Numb";

        // Actual current RDF Ideology precepts.
        private const string IdeoLatexExalted = "RDF_Precept_Latex_Exalted";
        private const string IdeoDollificationDesired = "RDF_Precept_Dollification_Desired";
        private const string IdeoServiceHonored = "RDF_Precept_Service_Honored";
        private const string IdeoSyntheticEnvironment = "RDF_Precept_SyntheticEnvironment_Preferred";

        public static bool HasTrait(Pawn pawn, string defName)
        {
            if (pawn == null
                || pawn.story == null
                || pawn.story.traits == null
                || string.IsNullOrEmpty(defName))
            {
                return false;
            }

            TraitDef traitDef = DefDatabase<TraitDef>.GetNamedSilentFail(defName);
            return traitDef != null && pawn.story.traits.HasTrait(traitDef);
        }

        private static bool HasPrecept(Pawn pawn, string defName)
        {
            if (!ModsConfig.IdeologyActive
                || pawn == null
                || pawn.Ideo == null
                || string.IsNullOrEmpty(defName))
            {
                return false;
            }

            PreceptDef precept = DefDatabase<PreceptDef>.GetNamedSilentFail(defName);
            return precept != null && pawn.Ideo.HasPrecept(precept);
        }

        public static int PreferenceScore(Pawn pawn)
        {
            if (pawn == null)
            {
                return 0;
            }

            int score = 0;

            // RDF Traits: food-specific definitions dominate.
            if (HasTrait(pawn, RDFLatexGourmand)) score += 5;
            if (HasTrait(pawn, RDFLatexLover)) score += 2;
            if (HasTrait(pawn, RDFPamperedDoll)) score += 1;
            if (HasTrait(pawn, RDFRubberDoll)) score += 1;
            if (HasTrait(pawn, RDFTransformationEnthusiast)) score += 1;
            if (HasTrait(pawn, RDFLatexAversion)) score -= 4;
            if (HasTrait(pawn, RDFBodyPurist)) score -= 1;

            // Vanilla: only traits with a reasonably direct food/synthetic link.
            if (HasTrait(pawn, VanillaTranshumanist)) score += 1;
            if (HasTrait(pawn, VanillaAscetic)) score += 1;
            if (HasTrait(pawn, VanillaGourmand)) score -= 2;

            // RJW / RJW Traits: soft compatibility by real DefName.
            // CumSlut is supported if another active RJW-compatible package supplies it.
            if (HasTrait(pawn, RJWCumSlut)) score += 4;
            if (HasTrait(pawn, RJWNymphomaniac)) score += 1;
            if (HasTrait(pawn, RJWInsatiable)) score += 1;
            if (HasTrait(pawn, RJWSexuallyNumb)) score -= 1;

            // RDF Ideology: all lookups remain optional.
            if (HasPrecept(pawn, IdeoLatexExalted)) score += 2;
            if (HasPrecept(pawn, IdeoSyntheticEnvironment)) score += 2;
            if (HasPrecept(pawn, IdeoServiceHonored)) score += 1;
            if (HasPrecept(pawn, IdeoDollificationDesired)) score += 1;

            return score;
        }

        private static FeedingMachineReaction ReactionFromScore(int score)
        {
            if (score >= 6) return FeedingMachineReaction.Loved;
            if (score >= 2) return FeedingMachineReaction.Liked;
            if (score <= -5) return FeedingMachineReaction.Hated;
            if (score <= -2) return FeedingMachineReaction.Disliked;
            return FeedingMachineReaction.Neutral;
        }

        public static FeedingMachineReaction VoluntaryReaction(Pawn pawn)
        {
            return ReactionFromScore(PreferenceScore(pawn));
        }

        public static FeedingMachineReaction OnlyOptionReaction(Pawn pawn)
        {
            int score = PreferenceScore(pawn);

            // Free Spirit specifically dislikes loss of choice.
            if (HasTrait(pawn, RDFFreeSpirit))
            {
                score -= 4;
            }

            // Latex Adaptable softens a negative unavoidable experience without
            // turning the pawn into an automatic enthusiast.
            if (score < 0 && HasTrait(pawn, RDFLatexAdaptable))
            {
                score += 2;
            }

            return ReactionFromScore(score);
        }

        public static bool StronglyPrefersMachine(Pawn pawn)
        {
            return PreferenceScore(pawn) >= 6;
        }

        public static void GiveMealMemory(Pawn pawn, bool forced, bool onlyFoodOption)
        {
            if (pawn == null)
            {
                return;
            }

            ThoughtDef thought = null;

            if (forced)
            {
                int forcedScore = PreferenceScore(pawn);

                if (HasTrait(pawn, RDFFreeSpirit))
                {
                    forcedScore -= 4;
                }

                if (forcedScore >= 4)
                {
                    thought = RDFSpermDefOf.RDF_ForcedDrinkTolerated;
                }
                else if (forcedScore <= -4)
                {
                    thought = RDFSpermDefOf.RDF_ForcedDrinkHated;
                }
                else
                {
                    thought = RDFSpermDefOf.RDF_ForcedDrink;
                }

                SpermUtility.GiveMemory(pawn, thought);
                return;
            }

            FeedingMachineReaction reaction = onlyFoodOption
                ? OnlyOptionReaction(pawn)
                : VoluntaryReaction(pawn);

            if (onlyFoodOption)
            {
                if (reaction == FeedingMachineReaction.Loved)
                    thought = RDFSpermDefOf.RDF_FeedingMachineOnlyLoved;
                else if (reaction == FeedingMachineReaction.Liked)
                    thought = RDFSpermDefOf.RDF_FeedingMachineOnlyLiked;
                else if (reaction == FeedingMachineReaction.Disliked)
                    thought = RDFSpermDefOf.RDF_FeedingMachineOnlyDisliked;
                else if (reaction == FeedingMachineReaction.Hated)
                    thought = RDFSpermDefOf.RDF_FeedingMachineOnlyHated;
                else
                    thought = RDFSpermDefOf.RDF_FeedingMachineOnlyOption;
            }
            else
            {
                if (reaction == FeedingMachineReaction.Loved)
                    thought = RDFSpermDefOf.RDF_FeedingMachineLoved;
                else if (reaction == FeedingMachineReaction.Liked)
                    thought = RDFSpermDefOf.RDF_FeedingMachineChosen;
                else if (reaction == FeedingMachineReaction.Disliked)
                    thought = RDFSpermDefOf.RDF_FeedingMachineDisliked;
                else if (reaction == FeedingMachineReaction.Hated)
                    thought = RDFSpermDefOf.RDF_FeedingMachineHated;
                else
                    thought = RDFSpermDefOf.RDF_FeedingMachineNeutral;
            }

            SpermUtility.GiveMemory(pawn, thought);
        }

        public static Building_SpermFeedingMachine FindAvailableMachine(Pawn pawn)
        {
            if (pawn == null || pawn.Map == null || RDFSpermDefOf.RDF_ForcedDrinkMachine == null)
            {
                return null;
            }

            List<Thing> machines = pawn.Map.listerThings.ThingsOfDef(RDFSpermDefOf.RDF_ForcedDrinkMachine);
            Building_SpermFeedingMachine best = null;
            int bestDistance = int.MaxValue;

            for (int i = 0; i < machines.Count; i++)
            {
                Building_SpermFeedingMachine machine = machines[i] as Building_SpermFeedingMachine;
                if (machine == null || !machine.Spawned)
                {
                    continue;
                }

                AcceptanceReport report = machine.CanAcceptPawnForMode(pawn, false);
                if (!report.Accepted)
                {
                    continue;
                }

                if (!pawn.CanReserveAndReach(machine, PathEndMode.InteractionCell, Danger.Some))
                {
                    continue;
                }

                int distance = pawn.Position.DistanceToSquared(machine.Position);
                if (distance < bestDistance)
                {
                    best = machine;
                    bestDistance = distance;
                }
            }

            return best;
        }
    }

    public class Hediff_SpermSplash : HediffWithComps
    {
    }

    public abstract class PawnRenderNode_SpermBase : PawnRenderNode
    {
        protected PawnRenderNode_SpermBase(Pawn pawn, PawnRenderNodeProperties props, PawnRenderTree tree)
            : base(pawn, props, tree)
        {
        }

        protected float Severity(Pawn pawn)
        {
            if (pawn == null || pawn.health == null || pawn.health.hediffSet == null)
            {
                return 0f;
            }

            Hediff hediff = pawn.health.hediffSet.GetFirstHediffOfDef(RDFSpermDefOf.RDF_CreamSplashCoating);
            return hediff != null ? hediff.Severity : 0f;
        }
    }

    public class PawnRenderNode_SpermBody : PawnRenderNode_SpermBase
    {
        public PawnRenderNode_SpermBody(Pawn pawn, PawnRenderNodeProperties props, PawnRenderTree tree)
            : base(pawn, props, tree)
        {
        }

        public override Graphic GraphicFor(Pawn pawn)
        {
            if (pawn == null || pawn.story == null || pawn.story.bodyType == null)
            {
                return null;
            }

            string bodyType = pawn.story.bodyType.defName;
            if (bodyType != "Male" && bodyType != "Thin" && bodyType != "Fat" && bodyType != "Hulk")
            {
                bodyType = "Female";
            }

            float severity = Severity(pawn);
            float alpha = severity >= 3f ? 1f : (severity >= 2f ? 0.78f : 0.58f);
            Color tint = new Color(1f, 0.97f, 0.84f, alpha);

            try
            {
                return GraphicDatabase.Get<Graphic_Multi>(
                    "RDFSperm/Overlays/SpermBody_" + bodyType,
                    ShaderDatabase.TransparentPostLight,
                    new Vector2(1.5f, 1.5f),
                    tint);
            }
            catch
            {
                return null;
            }
        }
    }

    public class PawnRenderNode_SpermHead : PawnRenderNode_SpermBase
    {
        public PawnRenderNode_SpermHead(Pawn pawn, PawnRenderNodeProperties props, PawnRenderTree tree)
            : base(pawn, props, tree)
        {
        }

        public override Graphic GraphicFor(Pawn pawn)
        {
            float severity = Severity(pawn);
            float alpha = severity >= 3f ? 0.92f : (severity >= 2f ? 0.70f : 0.48f);
            Color tint = new Color(1f, 0.97f, 0.84f, alpha);

            try
            {
                return GraphicDatabase.Get<Graphic_Multi>(
                    "RDFSperm/Overlays/SpermHead",
                    ShaderDatabase.TransparentPostLight,
                    new Vector2(1.5f, 1.5f),
                    tint);
            }
            catch
            {
                return null;
            }
        }
    }

    public class PawnRenderNodeWorker_Sperm : PawnRenderNodeWorker
    {
        public override bool CanDrawNow(PawnRenderNode node, PawnDrawParms parms)
        {
            return base.CanDrawNow(node, parms)
                && SpermUtility.HasSplash(parms.pawn);
        }
    }

    public class Thing_SpermBalloon : ThingWithComps
    {
        public override IEnumerable<FloatMenuOption> GetFloatMenuOptions(Pawn selectedPawn)
        {
            foreach (FloatMenuOption option in base.GetFloatMenuOptions(selectedPawn))
            {
                yield return option;
            }

            if (!SpermUtility.IsAdultHumanlike(selectedPawn) || selectedPawn.Downed)
            {
                yield break;
            }

            if (!selectedPawn.CanReserveAndReach(this, PathEndMode.Touch, Danger.Some))
            {
                yield return new FloatMenuOption("Cannot pour filled bag: no path", null);
                yield break;
            }

            Thing_SpermBalloon bag = this;
            yield return new FloatMenuOption(
                "Pour filled bag over self",
                delegate
                {
                    Job job = JobMaker.MakeJob(RDFSpermDefOf.RDF_PourFilledBag, bag);
                    selectedPawn.jobs.TryTakeOrderedJob(job, JobTag.Misc);
                });
        }
    }

    public class JobDriver_PourSpermBalloon : JobDriver
    {
        private Thing Bag
        {
            get { return job.GetTarget(TargetIndex.A).Thing; }
        }

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(job.targetA, job, 1, 1, null, errorOnFailed);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDestroyedOrNull(TargetIndex.A);
            this.FailOnForbidden(TargetIndex.A);

            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);

            Toil pour = Toils_General.Wait(240);
            pour.WithProgressBarToilDelay(TargetIndex.A, false, -0.5f);
            yield return pour;

            Toil finish = ToilMaker.MakeToil("RDF_PourFilledBagFinish");
            finish.defaultCompleteMode = ToilCompleteMode.Instant;
            finish.initAction = delegate
            {
                Thing bag = Bag;
                if (bag == null || bag.Destroyed)
                {
                    return;
                }

                Thing used = bag.SplitOff(1);
                if (used != null && !used.Destroyed)
                {
                    used.Destroy(DestroyMode.Vanish);
                }

                SpermUtility.AddSplash(pawn, 2f);
                SpermUtility.GiveMemory(pawn, RDFSpermDefOf.RDF_PouredBag);
            };
            yield return finish;
        }
    }

    public class JobDriver_RinseSpermInRDFShower : JobDriver
    {
        private Effecter showerEffecter;

        private Building Shower
        {
            get { return job.GetTarget(TargetIndex.A).Thing as Building; }
        }

        private EffecterDef ResolveShowerEffectDef()
        {
            // When DBH is active, reuse the same continuous washing particle effect
            // its shower job uses. This is a Def lookup only: no hard DBH DLL reference.
            EffecterDef dbh = DefDatabase<EffecterDef>.GetNamedSilentFail("WashingEffect");
            if (dbh != null)
            {
                return dbh;
            }

            return RDFSpermDefOf.RDF_CreamShowerWaterEffect;
        }

        private void TickShowerEffect(Building shower)
        {
            if (pawn == null || pawn.Map == null || shower == null)
            {
                return;
            }

            if (showerEffecter == null)
            {
                EffecterDef def = ResolveShowerEffectDef();
                if (def != null)
                {
                    showerEffecter = def.Spawn();
                }
            }

            if (showerEffecter != null)
            {
                TargetInfo pawnTarget = new TargetInfo(pawn.Position, pawn.Map);
                TargetInfo showerTarget = new TargetInfo(shower.Position, shower.Map);
                showerEffecter.EffectTick(pawnTarget, showerTarget);
            }
        }

        private void CleanupShowerEffect()
        {
            if (showerEffecter != null)
            {
                showerEffecter.Cleanup();
                showerEffecter = null;
            }
        }

        private MethodInfo Method(Building shower, string name, Type[] args)
        {
            if (shower == null)
            {
                return null;
            }

            return shower.GetType().GetMethod(
                name,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                null,
                args,
                null);
        }

        private bool InvokeBool(Building shower, string name, object[] args)
        {
            try
            {
                MethodInfo method = Method(shower, name, new Type[] { typeof(Pawn) });
                if (method == null)
                {
                    return false;
                }

                object result = method.Invoke(shower, args);
                return result is bool && (bool)result;
            }
            catch
            {
                return false;
            }
        }

        private void InvokePawn(Building shower, string name, Pawn target)
        {
            try
            {
                MethodInfo method = Method(shower, name, new Type[] { typeof(Pawn) });
                if (method != null)
                {
                    method.Invoke(shower, new object[] { target });
                }
            }
            catch
            {
            }
        }

        private void InvokeNoArgs(Building shower, string name)
        {
            try
            {
                MethodInfo method = Method(shower, name, Type.EmptyTypes);
                if (method != null)
                {
                    method.Invoke(shower, null);
                }
            }
            catch
            {
            }
        }

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(job.targetA, job, 1, -1, null, errorOnFailed);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDestroyedOrNull(TargetIndex.A);
            this.FailOn(delegate
            {
                Building shower = Shower;
                return shower == null || !SpermUtility.Powered(shower);
            });

            AddFinishAction(delegate
            {
                CleanupShowerEffect();
                Building shower = Shower;
                if (shower != null)
                {
                    InvokeNoArgs(shower, "CancelVisualCycle");
                    InvokePawn(shower, "RestoreAfterTreatment", pawn);
                }
            });

            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.OnCell);

            Toil prepare = ToilMaker.MakeToil("RDF_PrepareSpermRinse");
            prepare.defaultCompleteMode = ToilCompleteMode.Instant;
            prepare.initAction = delegate
            {
                Building shower = Shower;
                if (shower == null || !InvokeBool(shower, "StripForTreatment", new object[] { pawn }))
                {
                    EndJobWith(JobCondition.Incompletable);
                }
            };
            yield return prepare;

            Toil wash = ToilMaker.MakeToil("RDF_RinseSpermCoating");
            wash.defaultCompleteMode = ToilCompleteMode.Delay;
            wash.defaultDuration = 1500;
            wash.socialMode = RandomSocialMode.Off;
            wash.initAction = delegate
            {
                InvokePawn(Shower, "BeginVisualCycle", pawn);
            };
            wash.tickAction = delegate
            {
                pawn.Rotation = Rot4.South;
                Building shower = Shower;
                TickShowerEffect(shower);
                if (shower != null && pawn.Position != shower.Position && pawn.pather != null && !pawn.pather.Moving)
                {
                    pawn.pather.StartPath(shower, PathEndMode.OnCell);
                }
            };
            yield return wash;

            Toil clean = ToilMaker.MakeToil("RDF_FinishSpermRinse");
            clean.defaultCompleteMode = ToilCompleteMode.Instant;
            clean.initAction = delegate
            {
                CleanupShowerEffect();
                if (SpermUtility.CleanSplash(pawn))
                {
                    InvokeNoArgs(Shower, "FinishVisualCycle");
                }
            };
            yield return clean;
        }
    }

    [StaticConstructorOnStartup]
    public class Building_SpermImmersionTube : Building
    {
        private const int ReservoirBags = 8;
        private const int FillDuration = 1200;
        private const int SessionDuration = 3000;

        private Pawn activeUser;
        private int fillTicks;
        private int lastOverlayDrawFrame = -1;

        private static Graphic emptyTubeGraphic;
        private static Graphic rearTubeGraphic;
        private static Graphic frontGlassGraphic;
        private static Graphic fluid25Graphic;
        private static Graphic fluid50Graphic;
        private static Graphic fluid75Graphic;
        private static Graphic fluidFullGraphic;

        public static int RequiredBags
        {
            get { return ReservoirBags; }
        }

        public static int TotalSessionTicks
        {
            get { return SessionDuration; }
        }

        public bool HasFullReservoir
        {
            get
            {
                CompRefuelable fuel = SpermUtility.Fuel(this);
                return fuel != null && fuel.Fuel >= ReservoirBags - 0.01f;
            }
        }

        public bool Ready
        {
            get
            {
                return Spawned && SpermUtility.Powered(this) && HasFullReservoir && activeUser == null;
            }
        }

        private Graphic EmptyTubeGraphic
        {
            get
            {
                if (emptyTubeGraphic == null)
                {
                    emptyTubeGraphic = GraphicDatabase.Get<Graphic_Single>(
                        "RDFSperm/Buildings/SpermTube_Empty",
                        ShaderTypeDefOf.Transparent.Shader,
                        new Vector2(3.10f, 4.05f),
                        Color.white);
                }
                return emptyTubeGraphic;
            }
        }

        private Graphic RearTubeGraphic
        {
            get
            {
                if (rearTubeGraphic == null)
                {
                    rearTubeGraphic = GraphicDatabase.Get<Graphic_Single>(
                        "RDFSperm/Buildings/SpermTube_Rear",
                        ShaderTypeDefOf.Transparent.Shader,
                        new Vector2(3.10f, 4.05f),
                        Color.white);
                }
                return rearTubeGraphic;
            }
        }

        public override Graphic Graphic
        {
            get { return activeUser == null ? EmptyTubeGraphic : RearTubeGraphic; }
        }

        private Graphic FrontGlassGraphic
        {
            get
            {
                if (frontGlassGraphic == null)
                {
                    frontGlassGraphic = GraphicDatabase.Get<Graphic_Single>(
                        "RDFSperm/Buildings/SpermTube_FrontGlass",
                        ShaderTypeDefOf.Transparent.Shader,
                        new Vector2(3.10f, 4.05f),
                        Color.white);
                }
                return frontGlassGraphic;
            }
        }

        private Graphic FluidGraphic(int stage)
        {
            try
            {
                if (stage == 1)
                {
                    if (fluid25Graphic == null)
                    {
                        fluid25Graphic = GraphicDatabase.Get<Graphic_Single>(
                            "RDFSperm/Buildings/SpermTube_Fluid_25",
                            ShaderTypeDefOf.Transparent.Shader,
                            new Vector2(3.10f, 4.05f),
                            Color.white);
                    }
                    return fluid25Graphic;
                }
                if (stage == 2)
                {
                    if (fluid50Graphic == null)
                    {
                        fluid50Graphic = GraphicDatabase.Get<Graphic_Single>(
                            "RDFSperm/Buildings/SpermTube_Fluid_50",
                            ShaderTypeDefOf.Transparent.Shader,
                            new Vector2(3.10f, 4.05f),
                            Color.white);
                    }
                    return fluid50Graphic;
                }
                if (stage == 3)
                {
                    if (fluid75Graphic == null)
                    {
                        fluid75Graphic = GraphicDatabase.Get<Graphic_Single>(
                            "RDFSperm/Buildings/SpermTube_Fluid_75",
                            ShaderTypeDefOf.Transparent.Shader,
                            new Vector2(3.10f, 4.05f),
                            Color.white);
                    }
                    return fluid75Graphic;
                }
                if (stage >= 4)
                {
                    if (fluidFullGraphic == null)
                    {
                        fluidFullGraphic = GraphicDatabase.Get<Graphic_Single>(
                            "RDFSperm/Buildings/SpermTube_Fluid_Full",
                            ShaderTypeDefOf.Transparent.Shader,
                            new Vector2(3.10f, 4.05f),
                            Color.white);
                    }
                    return fluidFullGraphic;
                }
            }
            catch
            {
            }

            return null;
        }

        private int FillStage
        {
            get
            {
                if (activeUser == null)
                {
                    return 0;
                }

                float pct = Mathf.Clamp01(fillTicks / (float)FillDuration);
                if (pct <= 0.01f) return 0;
                if (pct < 0.375f) return 1;
                if (pct < 0.625f) return 2;
                if (pct < 0.875f) return 3;
                return 4;
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_References.Look(ref activeUser, "rdfCreamTubeActiveUser");
            Scribe_Values.Look(ref fillTicks, "rdfCreamTubeFillTicks", 0);
        }

        private bool PawnStillUsingTube(Pawn pawn)
        {
            if (pawn == null || pawn.CurJob == null || pawn.CurJob.def == null)
            {
                return false;
            }

            if (pawn.CurJob.def != RDFSpermDefOf.RDF_UseImmersionTube
                && pawn.CurJob.def != RDFSpermDefOf.RDF_ForcedImmersionTube)
            {
                return false;
            }

            return pawn.CurJob.GetTarget(TargetIndex.A).Thing == this;
        }

        protected override void Tick()
        {
            base.Tick();

            if (activeUser == null)
            {
                return;
            }

            if (!activeUser.Spawned || activeUser.Dead || !PawnStillUsingTube(activeUser))
            {
                activeUser = null;
                fillTicks = 0;
                if (Spawned && Map != null)
                {
                    Map.mapDrawer.MapMeshDirty(Position, MapMeshFlagDefOf.Things);
                }
            }
        }

        public void BeginSession(Pawn pawn)
        {
            activeUser = pawn;
            fillTicks = 0;
            if (Spawned && Map != null)
            {
                Map.mapDrawer.MapMeshDirty(Position, MapMeshFlagDefOf.Things);
            }
        }

        public void SessionTick(Pawn pawn)
        {
            if (activeUser == pawn && fillTicks < FillDuration)
            {
                fillTicks++;
            }
        }

        public void AbortSession(Pawn pawn)
        {
            if (activeUser == pawn)
            {
                activeUser = null;
                fillTicks = 0;
                if (Spawned && Map != null)
                {
                    Map.mapDrawer.MapMeshDirty(Position, MapMeshFlagDefOf.Things);
                }
            }
        }

        private void SpawnSpill()
        {
            if (Map == null || RDFSpermDefOf.RDF_CreamFilth == null)
            {
                return;
            }

            for (int i = 0; i < ReservoirBags; i++)
            {
                IntVec3 cell = CellFinder.RandomClosewalkCellNear(Position, Map, 2);
                FilthMaker.TryMakeFilth(cell, Map, RDFSpermDefOf.RDF_CreamFilth, 1);
            }
        }

        public void FinishSession(Pawn pawn, bool forced)
        {
            if (pawn == null || activeUser != pawn)
            {
                return;
            }

            CompRefuelable fuel = SpermUtility.Fuel(this);
            if (fuel != null)
            {
                float amount = Mathf.Min(ReservoirBags, fuel.Fuel);
                if (amount > 0f)
                {
                    fuel.ConsumeFuel(amount);
                }
            }

            SpermUtility.AddSplash(pawn, 3f);
            SpermUtility.GiveMemory(
                pawn,
                forced ? RDFSpermDefOf.RDF_ImmersionForced : RDFSpermDefOf.RDF_ImmersionEnjoyed);

            SpawnSpill();
            activeUser = null;
            fillTicks = 0;
            if (Spawned && Map != null)
            {
                Map.mapDrawer.MapMeshDirty(Position, MapMeshFlagDefOf.Things);
            }
        }

        private void DrawTubeForeground(Vector3 drawLoc)
        {
            if (activeUser == null)
            {
                return;
            }

            int stage = FillStage;
            Vector3 fluidLoc = drawLoc;
            Vector3 glassLoc = drawLoc;

            float pawnAltitude = activeUser.DrawPos.y;
            fluidLoc.y = Mathf.Max(drawLoc.y + 0.045f, pawnAltitude + 0.045f);
            glassLoc.y = Mathf.Max(drawLoc.y + 0.060f, pawnAltitude + 0.060f);

            Graphic fluid = FluidGraphic(stage);
            if (fluid != null)
            {
                fluid.Draw(fluidLoc, Rot4.North, this);
            }

            FrontGlassGraphic.Draw(glassLoc, Rot4.North, this);
        }

        public override void DynamicDrawPhaseAt(DrawPhase drawPhase, Vector3 drawLoc, bool flip = false)
        {
            base.DynamicDrawPhaseAt(drawPhase, drawLoc, flip);

            if (activeUser == null || lastOverlayDrawFrame == Time.frameCount)
            {
                return;
            }

            lastOverlayDrawFrame = Time.frameCount;
            DrawTubeForeground(drawLoc);
        }

        public override IEnumerable<FloatMenuOption> GetFloatMenuOptions(Pawn selectedPawn)
        {
            foreach (FloatMenuOption option in base.GetFloatMenuOptions(selectedPawn))
            {
                yield return option;
            }

            if (!SpermUtility.IsAdultHumanlike(selectedPawn) || selectedPawn.IsPrisonerOfColony)
            {
                yield break;
            }

            if (!SpermUtility.Powered(this))
            {
                yield return new FloatMenuOption("Use RDF immersion tube (no power)", null);
                yield break;
            }

            if (!HasFullReservoir)
            {
                yield return new FloatMenuOption("Use RDF immersion tube (needs 8 filled bags)", null);
                yield break;
            }

            if (activeUser != null)
            {
                yield return new FloatMenuOption("Use RDF immersion tube (occupied)", null);
                yield break;
            }

            if (!selectedPawn.CanReserveAndReach(this, PathEndMode.OnCell, Danger.Some))
            {
                yield return new FloatMenuOption("Use RDF immersion tube (no path)", null);
                yield break;
            }

            Building_SpermImmersionTube tube = this;
            yield return new FloatMenuOption(
                "Use RDF immersion tube for recreation",
                delegate
                {
                    Job job = JobMaker.MakeJob(RDFSpermDefOf.RDF_UseImmersionTube, tube);
                    selectedPawn.jobs.TryTakeOrderedJob(job, JobTag.Misc);
                });
        }

        public override IEnumerable<Gizmo> GetGizmos()
        {
            foreach (Gizmo gizmo in base.GetGizmos())
            {
                yield return gizmo;
            }

            Command_Action command = new Command_Action();
            command.defaultLabel = "Assign prisoner to tube";
            command.defaultDesc = "Choose an adult colony prisoner for one RDF immersion cycle.";
            command.icon = ContentFinder<Texture2D>.Get("UI/Commands/ForbidOff", false);
            command.action = delegate
            {
                List<FloatMenuOption> options = new List<FloatMenuOption>();

                if (Map != null && Map.mapPawns != null)
                {
                    foreach (Pawn prisoner in Map.mapPawns.PrisonersOfColonySpawned)
                    {
                        Pawn target = prisoner;
                        if (!SpermUtility.IsAdultHumanlike(target))
                        {
                            continue;
                        }

                        if (!target.CanReserveAndReach(this, PathEndMode.OnCell, Danger.Some))
                        {
                            options.Add(new FloatMenuOption(target.LabelShort + " (no path)", null));
                            continue;
                        }

                        options.Add(new FloatMenuOption(
                            target.LabelShort,
                            delegate
                            {
                                if (!Ready)
                                {
                                    Messages.Message(
                                        "The immersion tube needs power, eight filled bags, and an empty chamber.",
                                        this,
                                        MessageTypeDefOf.RejectInput,
                                        false);
                                    return;
                                }

                                Job job = JobMaker.MakeJob(RDFSpermDefOf.RDF_ForcedImmersionTube, this);
                                target.jobs.StartJob(job, JobCondition.InterruptForced);
                            }));
                    }
                }

                if (options.Count == 0)
                {
                    options.Add(new FloatMenuOption("No eligible prisoners", null));
                }

                Find.WindowStack.Add(new FloatMenu(options));
            };

            yield return command;
        }

        public override string GetInspectString()
        {
            string text = base.GetInspectString();
            if (!string.IsNullOrEmpty(text))
            {
                text += "\n";
            }

            CompRefuelable fuel = SpermUtility.Fuel(this);
            int loaded = fuel != null ? Mathf.Clamp(Mathf.FloorToInt(fuel.Fuel + 0.001f), 0, ReservoirBags) : 0;
            text += "Filled-bag reservoir: " + loaded.ToString() + "/" + ReservoirBags.ToString();

            if (activeUser != null)
            {
                int pct = Mathf.Clamp(Mathf.RoundToInt(Mathf.Clamp01(fillTicks / (float)FillDuration) * 100f), 0, 100);
                text += "\nChamber fill: " + pct.ToString() + "%";
            }
            else if (!SpermUtility.Powered(this))
            {
                text += "\nStatus: unpowered";
            }
            else if (HasFullReservoir)
            {
                text += "\nStatus: ready";
            }
            else
            {
                text += "\nStatus: waiting for feedstock";
            }

            return text;
        }
    }

    public class JobDriver_UseImmersionTube : JobDriver
    {
        private Building_SpermImmersionTube Tube
        {
            get { return job.GetTarget(TargetIndex.A).Thing as Building_SpermImmersionTube; }
        }

        private bool Forced
        {
            get { return job.def == RDFSpermDefOf.RDF_ForcedImmersionTube; }
        }

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(job.targetA, job, 1, -1, null, errorOnFailed);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDestroyedOrNull(TargetIndex.A);
            this.FailOn(delegate
            {
                Building_SpermImmersionTube tube = Tube;
                return tube == null || !SpermUtility.Powered(tube);
            });

            AddFinishAction(delegate
            {
                if (Tube != null)
                {
                    Tube.AbortSession(pawn);
                }
            });

            Toil verify = ToilMaker.MakeToil("RDF_VerifySpermImmersionReady");
            verify.defaultCompleteMode = ToilCompleteMode.Instant;
            verify.initAction = delegate
            {
                Building_SpermImmersionTube tube = Tube;
                if (tube == null || !tube.Ready)
                {
                    EndJobWith(JobCondition.Incompletable);
                }
            };
            yield return verify;

            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.OnCell);

            Toil session = ToilMaker.MakeToil("RDF_SpermImmersionSession");
            session.defaultCompleteMode = ToilCompleteMode.Delay;
            session.defaultDuration = Building_SpermImmersionTube.TotalSessionTicks;
            session.socialMode = RandomSocialMode.Off;
            session.handlingFacing = true;
            session.initAction = delegate
            {
                pawn.Rotation = Rot4.South;
                if (Tube != null)
                {
                    Tube.BeginSession(pawn);
                }
            };
            session.tickAction = delegate
            {
                pawn.Rotation = Rot4.South;
                if (Tube != null)
                {
                    Tube.SessionTick(pawn);
                    if (pawn.Position != Tube.Position && pawn.pather != null && !pawn.pather.Moving)
                    {
                        pawn.pather.StartPath(Tube.Position, PathEndMode.OnCell);
                    }
                }

                if (!Forced && pawn.needs != null && pawn.needs.joy != null)
                {
                    pawn.needs.joy.GainJoy(0.00030f, RDFSpermDefOf.RDF_CreamPlay);
                }
            };
            yield return session;

            Toil finish = ToilMaker.MakeToil("RDF_FinishSpermImmersion");
            finish.defaultCompleteMode = ToilCompleteMode.Instant;
            finish.initAction = delegate
            {
                if (Tube != null)
                {
                    Tube.FinishSession(pawn, Forced);
                }
            };
            yield return finish;
        }
    }

    [StaticConstructorOnStartup]
    public class Building_SpermFeedingMachine : Building_Enterable, IThingHolderWithDrawnPawn
    {
        private const int ReservoirBags = 10;
        public const int CycleTicks = 900;

        private int cycleTicksLeft;
        private bool forcedCycle;
        private bool onlyFoodOptionCycle;
        private int lastHoseDrawFrame = -1;
        private static Graphic idleGraphic;
        private static Graphic hoseGraphic;
        private static Graphic[] hoseFillGraphics = new Graphic[6];
        private static Graphic[] hoseFlowGraphics = new Graphic[8];

        public float HeldPawnDrawPos_Y
        {
            get { return DrawPos.y + 0.03658537f; }
        }

        public float HeldPawnBodyAngle
        {
            get { return Rotation.AsAngle; }
        }

        public PawnPosture HeldPawnPosture
        {
            get { return PawnPosture.LayingOnGroundFaceUp; }
        }

        public override Vector3 PawnDrawOffset
        {
            get { return new Vector3(-0.241935f, 0f, -0.154812f); }
        }

        public Pawn Occupant
        {
            get
            {
                for (int i = 0; i < innerContainer.Count; i++)
                {
                    Pawn pawn = innerContainer[i] as Pawn;
                    if (pawn != null)
                    {
                        return pawn;
                    }
                }
                return null;
            }
        }

        public bool HasFeedstock
        {
            get
            {
                CompRefuelable fuel = SpermUtility.Fuel(this);
                return fuel != null && fuel.Fuel >= 0.999f;
            }
        }

        public bool Ready
        {
            get
            {
                return Spawned
                    && SpermUtility.Powered(this)
                    && HasFeedstock
                    && Occupant == null;
            }
        }

        private Graphic IdleGraphic
        {
            get
            {
                if (idleGraphic == null)
                {
                    idleGraphic = GraphicDatabase.Get<Graphic_Single>(
                        "RDFSperm/Buildings/SpermFeedMachine_Idle",
                        ShaderTypeDefOf.Transparent.Shader,
                        new Vector2(3f, 2f),
                        Color.white);
                }
                return idleGraphic;
            }
        }

        public override Graphic Graphic
        {
            get { return IdleGraphic; }
        }

        private Graphic HoseGraphic
        {
            get
            {
                if (hoseGraphic == null)
                {
                    hoseGraphic = GraphicDatabase.Get<Graphic_Single>(
                        "RDFSperm/Buildings/SpermFeedMachine_Hose",
                        ShaderTypeDefOf.Transparent.Shader,
                        new Vector2(3f, 2f),
                        Color.white);
                }
                return hoseGraphic;
            }
        }

        private Graphic HoseFillGraphic(int stage)
        {
            if (stage < 1 || stage > 6)
            {
                return null;
            }

            int index = stage - 1;
            if (hoseFillGraphics[index] == null)
            {
                hoseFillGraphics[index] = GraphicDatabase.Get<Graphic_Single>(
                    "RDFSperm/Buildings/SpermFeedMachine_Fill_" + stage,
                    ShaderTypeDefOf.Transparent.Shader,
                    new Vector2(3f, 2f),
                    Color.white);
            }

            return hoseFillGraphics[index];
        }

        private Graphic HoseFlowGraphic(int frame)
        {
            if (frame < 0)
            {
                frame = 0;
            }

            frame %= 8;

            if (hoseFlowGraphics[frame] == null)
            {
                hoseFlowGraphics[frame] = GraphicDatabase.Get<Graphic_Single>(
                    "RDFSperm/Buildings/SpermFeedMachine_Flow_" + frame,
                    ShaderTypeDefOf.Transparent.Shader,
                    new Vector2(3f, 2f),
                    Color.white);
            }

            return hoseFlowGraphics[frame];
        }

        private void DrawFeedingHose(Vector3 drawLoc)
        {
            Pawn occupant = Occupant;
            if (occupant == null || cycleTicksLeft <= 0)
            {
                return;
            }

            Vector3 hoseLoc = drawLoc;
            hoseLoc.y = Mathf.Max(
                drawLoc.y + 0.080f,
                HeldPawnDrawPos_Y + 0.050f);

            HoseGraphic.Draw(hoseLoc, Rot4.North, this);

            int elapsed = CycleTicks - cycleTicksLeft;
            if (elapsed < 0)
            {
                elapsed = 0;
            }

            Graphic fluid;

            // First 180 active ticks: sperm visibly advances from reservoir to mouth.
            if (elapsed < 180)
            {
                int stage = 1 + (elapsed / 30);
                if (stage > 6)
                {
                    stage = 6;
                }
                fluid = HoseFillGraphic(stage);
            }
            else
            {
                // Once full, a brighter pulse continuously travels toward the mouth.
                // Because elapsed only advances while the powered cycle advances,
                // loss of power/feedstock freezes the visual rather than faking flow.
                int frame = ((elapsed - 180) / 10) % 8;
                fluid = HoseFlowGraphic(frame);
            }

            if (fluid != null)
            {
                Vector3 fluidLoc = hoseLoc;
                fluidLoc.y += 0.002f;
                fluid.Draw(fluidLoc, Rot4.North, this);
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref cycleTicksLeft, "cycleTicksLeft", 0);
            Scribe_Values.Look(ref forcedCycle, "forcedCycle", false);
            Scribe_Values.Look(ref onlyFoodOptionCycle, "onlyFoodOptionCycle", false);
        }

        public AcceptanceReport CanAcceptPawnForMode(Pawn pawn, bool forced)
        {
            if (pawn == null || !SpermUtility.IsAdultHumanlike(pawn))
            {
                return false;
            }

            if (forced)
            {
                if (!pawn.IsPrisonerOfColony)
                {
                    return "Only adult colony prisoners can use the forced processing mode.";
                }
            }
            else
            {
                if (pawn.Faction != Faction.OfPlayer || pawn.IsPrisoner)
                {
                    return "Only adult player-controlled pawns can use the voluntary meal mode.";
                }

                if (pawn.needs == null || pawn.needs.food == null)
                {
                    return "This pawn has no food need.";
                }
            }

            if (!SpermUtility.Powered(this))
            {
                return "No power.";
            }

            if (!HasFeedstock)
            {
                return "Needs at least one filled latex bag.";
            }

            if (Occupant != null)
            {
                return "Machine is occupied.";
            }

            return true;
        }

        public override AcceptanceReport CanAcceptPawn(Pawn pawn)
        {
            return CanAcceptPawnForMode(pawn, pawn != null && pawn.IsPrisonerOfColony);
        }

        public void TryAcceptPawnForMode(Pawn pawn, bool forced)
        {
            TryAcceptPawnForMode(pawn, forced, 0);
        }

        public void TryAcceptPawnForMode(Pawn pawn, bool forced, int mealContext)
        {
            if (!(bool)CanAcceptPawnForMode(pawn, forced))
            {
                return;
            }

            bool onlyOptionBeforeEntry = false;
            if (!forced)
            {
                if (mealContext == 2)
                {
                    onlyOptionBeforeEntry = true;
                }
                else if (mealContext == 1)
                {
                    onlyOptionBeforeEntry = false;
                }
                else
                {
                    onlyOptionBeforeEntry = !SpermUtility.HasReachableAlternativeFood(pawn);
                }
            }

            bool wasSelected = pawn.DeSpawnOrDeselect();

            if (pawn.holdingOwner != null)
            {
                pawn.holdingOwner.TryTransferToContainer(pawn, innerContainer);
            }
            else
            {
                innerContainer.TryAdd(pawn);
            }

            if (wasSelected)
            {
                Find.Selector.Select(pawn, false, false);
            }

            forcedCycle = forced;
            onlyFoodOptionCycle = onlyOptionBeforeEntry;
            cycleTicksLeft = CycleTicks;
            selectedPawn = null;
            DirtyGraphic();
        }

        public override void TryAcceptPawn(Pawn pawn)
        {
            TryAcceptPawnForMode(pawn, pawn != null && pawn.IsPrisonerOfColony);
        }

        public override void DynamicDrawPhaseAt(DrawPhase phase, Vector3 drawLoc, bool flip = false)
        {
            base.DynamicDrawPhaseAt(phase, drawLoc, flip);

            Pawn occupant = Occupant;
            if (occupant != null && occupant.Drawer != null && occupant.Drawer.renderer != null)
            {
                occupant.Drawer.renderer.DynamicDrawPhaseAt(phase, drawLoc + PawnDrawOffset, null, true);
            }

            if (occupant != null && lastHoseDrawFrame != Time.frameCount)
            {
                lastHoseDrawFrame = Time.frameCount;
                DrawFeedingHose(drawLoc);
            }
        }

        protected override void Tick()
        {
            base.Tick();

            Pawn occupant = Occupant;
            if (occupant == null)
            {
                return;
            }

            // Match the subcore-scanner behavior: loss of power pauses the cycle
            // instead of ejecting or consuming feedstock.
            if (!SpermUtility.Powered(this) || !HasFeedstock)
            {
                return;
            }

            cycleTicksLeft--;
            if (cycleTicksLeft <= 0)
            {
                FinishCycle();
            }
        }

        private void FinishCycle()
        {
            Pawn occupant = Occupant;
            if (occupant == null)
            {
                cycleTicksLeft = 0;
                return;
            }

            CompRefuelable fuel = SpermUtility.Fuel(this);
            if (fuel != null && fuel.Fuel >= 0.999f)
            {
                fuel.ConsumeFuel(1f);
            }

            if (occupant.needs != null && occupant.needs.food != null)
            {
                occupant.needs.food.CurLevel = Mathf.Min(
                    occupant.needs.food.MaxLevel,
                    occupant.needs.food.CurLevel + 0.25f);
            }

            RDFSpermFeedingPreferenceUtility.GiveMealMemory(
                occupant,
                forcedCycle,
                onlyFoodOptionCycle);

            Thing droppedThing;
            innerContainer.TryDrop(
                occupant,
                InteractionCell,
                Map,
                ThingPlaceMode.Near,
                1,
                out droppedThing);

            cycleTicksLeft = 0;
            forcedCycle = false;
            onlyFoodOptionCycle = false;
            selectedPawn = null;
            DirtyGraphic();
        }

        private void DirtyGraphic()
        {
            if (Spawned && Map != null)
            {
                Map.mapDrawer.MapMeshDirty(Position, MapMeshFlagDefOf.Things);
            }
        }

        public override IEnumerable<FloatMenuOption> GetFloatMenuOptions(Pawn selectedPawn)
        {
            foreach (FloatMenuOption option in base.GetFloatMenuOptions(selectedPawn))
            {
                yield return option;
            }

            if (selectedPawn == null
                || !SpermUtility.IsAdultHumanlike(selectedPawn)
                || selectedPawn.Faction != Faction.OfPlayer
                || selectedPawn.IsPrisoner)
            {
                yield break;
            }

            AcceptanceReport report = CanAcceptPawnForMode(selectedPawn, false);

            if (!report.Accepted)
            {
                yield return new FloatMenuOption(
                    "Cannot use RDF feeding machine: " +
                    (report.Reason.NullOrEmpty() ? "unavailable" : report.Reason),
                    null);
                yield break;
            }

            if (!selectedPawn.CanReserveAndReach(this, PathEndMode.InteractionCell, Danger.Some))
            {
                yield return new FloatMenuOption("Cannot use RDF feeding machine: no path", null);
                yield break;
            }

            Building_SpermFeedingMachine machine = this;
            yield return new FloatMenuOption(
                "Eat using RDF feeding machine",
                delegate
                {
                    Job job = JobMaker.MakeJob(RDFSpermDefOf.RDF_UseFeedingMachineMeal, machine);
                    job.count = 0;
                    selectedPawn.jobs.TryTakeOrderedJob(job, JobTag.Misc);
                });
        }

        public override IEnumerable<Gizmo> GetGizmos()
        {
            foreach (Gizmo gizmo in base.GetGizmos())
            {
                yield return gizmo;
            }

            Command_Action command = new Command_Action();
            command.defaultLabel = "Assign prisoner to feeding machine";
            command.defaultDesc = "Choose an adult colony prisoner. The prisoner approaches through the same south interaction cell used by the Biotech subcore scanner, then is held and drawn at the exact building center.";
            command.icon = ContentFinder<Texture2D>.Get("UI/Commands/ForbidOff", false);

            if (!SpermUtility.Powered(this))
            {
                command.Disable("No power.");
            }
            else if (!HasFeedstock)
            {
                command.Disable("Needs at least one filled latex bag.");
            }
            else if (Occupant != null)
            {
                command.Disable("Machine is occupied.");
            }

            command.action = delegate
            {
                List<FloatMenuOption> options = new List<FloatMenuOption>();

                if (Map != null && Map.mapPawns != null)
                {
                    foreach (Pawn prisoner in Map.mapPawns.PrisonersOfColonySpawned)
                    {
                        Pawn target = prisoner;

                        if (!SpermUtility.IsAdultHumanlike(target))
                        {
                            continue;
                        }

                        if (!target.CanReserveAndReach(this, PathEndMode.InteractionCell, Danger.Some))
                        {
                            options.Add(new FloatMenuOption(target.LabelShort + " (no path)", null));
                            continue;
                        }

                        options.Add(new FloatMenuOption(
                            target.LabelShort,
                            delegate
                            {
                                AcceptanceReport report = CanAcceptPawn(target);
                                if (!report.Accepted)
                                {
                                    Messages.Message(
                                        report.Reason.NullOrEmpty() ? "The feeding machine is not ready." : report.Reason,
                                        this,
                                        MessageTypeDefOf.RejectInput,
                                        false);
                                    return;
                                }

                                Job job = JobMaker.MakeJob(RDFSpermDefOf.RDF_ForcedDrinkJob, this);
                                target.jobs.StartJob(job, JobCondition.InterruptForced);
                            }));
                    }
                }

                if (options.Count == 0)
                {
                    options.Add(new FloatMenuOption("No eligible prisoners", null));
                }

                Find.WindowStack.Add(new FloatMenu(options));
            };

            yield return command;
        }

        public override string GetInspectString()
        {
            string text = base.GetInspectString();
            if (!string.IsNullOrEmpty(text))
            {
                text += "\n";
            }

            CompRefuelable fuel = SpermUtility.Fuel(this);
            int loaded = fuel != null
                ? Mathf.Clamp(Mathf.FloorToInt(fuel.Fuel + 0.001f), 0, ReservoirBags)
                : 0;

            text += "Filled-bag reservoir: " + loaded.ToString() + "/" + ReservoirBags.ToString();

            Pawn occupant = Occupant;
            if (occupant != null)
            {
                if (forcedCycle)
                {
                    text += "\nStatus: forced processing - " + occupant.LabelShort;
                }
                else if (onlyFoodOptionCycle)
                {
                    text += "\nStatus: meal cycle (only reachable food) - " + occupant.LabelShort;
                }
                else
                {
                    text += "\nStatus: voluntary meal cycle - " + occupant.LabelShort;
                }
            }
            else if (!SpermUtility.Powered(this))
            {
                text += "\nStatus: unpowered";
            }
            else if (HasFeedstock)
            {
                text += "\nStatus: ready";
            }
            else
            {
                text += "\nStatus: waiting for feedstock";
            }

            return text;
        }
    }

    public class JobDriver_SpermFeedingMachine : JobDriver
    {
        private Building_SpermFeedingMachine Machine
        {
            get { return job.GetTarget(TargetIndex.A).Thing as Building_SpermFeedingMachine; }
        }

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(job.targetA, job, 1, -1, null, errorOnFailed);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDestroyedOrNull(TargetIndex.A);

            Toil verify = ToilMaker.MakeToil("RDF_VerifyFeedingMachineReady");
            verify.defaultCompleteMode = ToilCompleteMode.Instant;
            verify.initAction = delegate
            {
                Building_SpermFeedingMachine machine = Machine;
                bool forced = job.def == RDFSpermDefOf.RDF_ForcedDrinkJob;
                if (machine == null || !(bool)machine.CanAcceptPawnForMode(pawn, forced))
                {
                    EndJobWith(JobCondition.Incompletable);
                }
            };
            yield return verify;

            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.InteractionCell);

            Toil enter = ToilMaker.MakeToil("RDF_EnterFeedingMachine");
            enter.defaultCompleteMode = ToilCompleteMode.Instant;
            enter.initAction = delegate
            {
                Building_SpermFeedingMachine machine = Machine;
                bool forced = job.def == RDFSpermDefOf.RDF_ForcedDrinkJob;
                if (machine == null || !(bool)machine.CanAcceptPawnForMode(pawn, forced))
                {
                    EndJobWith(JobCondition.Incompletable);
                    return;
                }

                int mealContext = forced ? 0 : job.count;
                machine.TryAcceptPawnForMode(pawn, forced, mealContext);
            };
            yield return enter;
        }
    }

}
