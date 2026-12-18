using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace RDF.Creatures
{
    /// <summary>
    /// RJW 6.0.3 conception-time offspring bridge.
    ///
    /// RJW pre-generates and stores babies inside Hediff_BasePregnancy.GenerateBabies().
    /// Changing a generated pawn after that request is too late and patching global
    /// PawnGenerator.GeneratePawn risks touching unrelated pawn generation.
    ///
    /// The clean integration used here follows the same proven pattern as the current
    /// RJW Animal Gene Inheritance / VGE hybrid bridge from the Mod Basis: temporarily
    /// substitute the parents' PawnKindDefs only for the GenerateBabies() call. RJW then
    /// builds its normal PawnGenerationRequest with the desired child kind while retaining
    /// its own pregnancy persistence, litter, relation, trait and endogene logic. Parent
    /// kinds are restored immediately after the call and again in the finalizer on errors.
    ///
    /// No hard RJW assembly reference is used; RJW stays optional.
    /// </summary>
    [StaticConstructorOnStartup]
    public static class RDFRJWOffspringBridge
    {
        private const string HarmonyId = "rdf.creatures.rjw.offspring.1.0.4";

        // Canonical Rubber Bitch sheet says 50/50 Rubber Bitch vs other-parent species,
        // plus a rare Sapient Rubber Bitch. RC3 interprets "rare" as 5% overall; the
        // remaining 95% is split 50/50 (47.5 / 47.5 overall).
        private const float SapientRubberBitchRareChance = 0.05f;

        private enum OutcomeIdentity
        {
            None,
            RubberBitch,
            SapientRubberBitch,
            Dollmare,
            SentientDollmare,
            SentientDisplayDoll,
            LivingDisplayDoll,
            NormalHuman,
            OtherAnimal
        }

        private sealed class OffspringPlan
        {
            public PawnKindDef Kind;
            public OutcomeIdentity Identity;
            public bool ApplyHorseEarsAndTail;
            public Pawn DollmarePhenotypeSource;
            public string Label;
        }

        private sealed class GenerateBabiesState
        {
            public Pawn Mother;
            public Pawn Father;
            public PawnKindDef OriginalMotherKind;
            public PawnKindDef OriginalFatherKind;
            public OffspringPlan Plan;
            public int ExistingBabyCount;
            public bool ParentsSwitched;
        }

        static RDFRJWOffspringBridge()
        {
            try
            {
                Type pregnancyType = AccessTools.TypeByName("rjw.Hediff_BasePregnancy");
                if (pregnancyType == null)
                {
                    Log.Message("[RDF Creatures] RJW offspring bridge idle: rjw.Hediff_BasePregnancy not present.");
                    return;
                }

                MethodInfo generateBabies = pregnancyType
                    .GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                    .FirstOrDefault(m => m.Name == "GenerateBabies" && m.GetParameters().Length == 1);

                if (generateBabies == null)
                {
                    Log.Warning("[RDF Creatures] RJW offspring bridge could not find Hediff_BasePregnancy.GenerateBabies; no RDF offspring override installed.");
                    return;
                }

                Harmony harmony = new Harmony(HarmonyId);
                HarmonyMethod prefix = new HarmonyMethod(typeof(RDFRJWOffspringBridge), nameof(GenerateBabiesPrefix))
                {
                    // Run after other prefixes so they inspect the real parent kinds.
                    priority = Priority.Last
                };
                HarmonyMethod postfix = new HarmonyMethod(typeof(RDFRJWOffspringBridge), nameof(GenerateBabiesPostfix))
                {
                    // Restore kinds before lower-priority postfix work inspects the parents.
                    priority = Priority.First
                };
                HarmonyMethod finalizer = new HarmonyMethod(typeof(RDFRJWOffspringBridge), nameof(GenerateBabiesFinalizer))
                {
                    priority = Priority.First
                };

                harmony.Patch(generateBabies, prefix: prefix, postfix: postfix, finalizer: finalizer);

                Log.Message("[RDF Creatures] RDF 1.0.4 RJW offspring bridge installed (GenerateBabies-only temporary-kind hook; Dollmare/Rubber Bitch/Sentient Rubberdoll/Doll Queen inheritance active).");
            }
            catch (Exception ex)
            {
                Log.Error("[RDF Creatures] Failed to install RDF 1.0.4 RJW offspring bridge: " + ex);
            }
        }

        private static void GenerateBabiesPrefix(object __instance, ref GenerateBabiesState __state)
        {
            __state = null;

            try
            {
                Hediff pregnancy = __instance as Hediff;
                Pawn mother = pregnancy?.pawn;
                if (mother == null || __instance == null) return;

                Pawn father = ReadFather(__instance);
                if (father == null) return;

                OffspringPlan plan;
                if (!TryCreatePlan(mother, father, out plan) || plan?.Kind == null) return;

                GenerateBabiesState state = new GenerateBabiesState
                {
                    Mother = mother,
                    Father = father,
                    OriginalMotherKind = mother.kindDef,
                    OriginalFatherKind = father.kindDef,
                    Plan = plan,
                    ExistingBabyCount = ReadBabies(__instance)?.Count ?? 0
                };

                // Set BOTH parents to the resolved child kind for the duration of RJW's
                // request build. This makes the result independent of DnaGivingParent and
                // prevents RJW RaceGroupDef hybrid selection from replacing our resolved kind.
                mother.kindDef = plan.Kind;
                father.kindDef = plan.Kind;
                state.ParentsSwitched = true;
                __state = state;
            }
            catch (Exception ex)
            {
                if (__state != null) RestoreParents(__state);
                __state = null;
                Log.Warning("[RDF Creatures] RJW offspring-plan setup failed; RJW default retained: " + ex.Message);
            }
        }

        private static void GenerateBabiesPostfix(object __instance, GenerateBabiesState __state)
        {
            if (__state == null) return;

            try
            {
                RestoreParents(__state);
                ApplyPlanToNewBabies(__instance, __state);
            }
            catch (Exception ex)
            {
                Log.Warning("[RDF Creatures] RJW offspring post-processing failed: " + ex.Message);
            }
            finally
            {
                RestoreParents(__state);
                if (__state.Mother != null &&
                    (RDFCreatureReproductionUtility.IsSentientDisplayDoll(__state.Mother) ||
                     RDFCreatureReproductionUtility.IsSentientDisplayDoll(__state.Father) ||
                     RDFDollReproductionUtility.IsQueen(__state.Mother) ||
                     RDFDollReproductionUtility.IsQueen(__state.Father)))
                {
                    RDFDollReproductionUtility.Registry?.Clear(__state.Mother);
                }
            }
        }

        private static Exception GenerateBabiesFinalizer(Exception __exception, GenerateBabiesState __state)
        {
            if (__state != null) RestoreParents(__state);
            return __exception;
        }

        private static bool TryCreatePlan(Pawn mother, Pawn father, out OffspringPlan plan)
        {
            plan = null;
            if (mother == null || father == null) return false;

            // -----------------------------------------------------------------
            // Wild Rubber Bitch + ordinary humanlike
            // Canonical creature reference:
            //   rare Sapient Rubber Bitch
            //   otherwise 50% Rubber Bitch / 50% other parent's species.
            // -----------------------------------------------------------------
            Pawn rubber = RDFCreatureReproductionUtility.IsRubberBitch(mother) ? mother
                : (RDFCreatureReproductionUtility.IsRubberBitch(father) ? father : null);
            if (rubber != null)
            {
                Pawn other = RDFCreatureReproductionUtility.OtherParent(mother, father, rubber);
                if (other != null && RDFCreatureReproductionUtility.IsOrdinaryHumanlike(other))
                {
                    if (Rand.Value < SapientRubberBitchRareChance)
                    {
                        PawnKindDef sapient = RDFCreatureReproductionUtility.KindNamed(RDFCreatureReproductionUtility.SapientRubberBitchKindDefName);
                        if (sapient != null)
                        {
                            plan = NewPlan(sapient, OutcomeIdentity.SapientRubberBitch, "Sapient Rubber Bitch (rare)");
                            return true;
                        }
                    }

                    if (Rand.Bool)
                    {
                        PawnKindDef rubberKind = RDFCreatureReproductionUtility.KindNamed(RDFCreatureReproductionUtility.RubberBitchKindDefName);
                        if (rubberKind != null)
                        {
                            plan = NewPlan(rubberKind, OutcomeIdentity.RubberBitch, "Rubber Bitch");
                            return true;
                        }
                    }

                    PawnKindDef humanKind = SafeHumanKind(other);
                    if (humanKind != null)
                    {
                        plan = NewPlan(humanKind, OutcomeIdentity.NormalHuman, "normal humanlike (Rubber Bitch cross)");
                        return true;
                    }

                    return false;
                }

                // Existing animal rule: 50% Rubber Bitch / 50% other animal species.
                if (other?.RaceProps?.Animal == true && !RDFCreatureReproductionUtility.IsRubberBitch(other))
                {
                    PawnKindDef rubberKind = RDFCreatureReproductionUtility.KindNamed(RDFCreatureReproductionUtility.RubberBitchKindDefName);
                    PawnKindDef otherKind = other.kindDef;
                    PawnKindDef selected = Rand.Bool ? rubberKind : otherKind;
                    if (selected == null) selected = rubberKind ?? otherKind;
                    if (selected != null)
                    {
                        plan = NewPlan(selected,
                            selected == rubberKind ? OutcomeIdentity.RubberBitch : OutcomeIdentity.OtherAnimal,
                            selected == rubberKind ? "Rubber Bitch" : "other animal species");
                        return true;
                    }
                }
            }

            // -----------------------------------------------------------------
            // Wild Dollmare + humanlike: locked RC2 rule, 50% wild / 50% sentient.
            // -----------------------------------------------------------------
            Pawn wildDollmare = RDFCreatureReproductionUtility.IsDollmare(mother) ? mother
                : (RDFCreatureReproductionUtility.IsDollmare(father) ? father : null);
            if (wildDollmare != null)
            {
                Pawn other = RDFCreatureReproductionUtility.OtherParent(mother, father, wildDollmare);
                if (other?.RaceProps?.Humanlike == true)
                {
                    if (Rand.Bool)
                    {
                        PawnKindDef sentient = RDFCreatureReproductionUtility.KindNamed(RDFCreatureReproductionUtility.SentientDollmareKindDefName);
                        if (sentient != null)
                        {
                            plan = NewPlan(sentient, OutcomeIdentity.SentientDollmare, "Sentient Dollmare");
                            plan.DollmarePhenotypeSource = wildDollmare;
                            return true;
                        }
                    }

                    PawnKindDef native = RDFCreatureReproductionUtility.KindNamed(RDFCreatureReproductionUtility.DollmareKindDefName);
                    if (native != null)
                    {
                        plan = NewPlan(native, OutcomeIdentity.Dollmare, "wild Dollmare");
                        return true;
                    }
                    return false;
                }
            }

            // -----------------------------------------------------------------
            // Sentient Display Doll + Sentient Dollmare: 50/50 complete identity.
            // This must be checked before either is treated as a generic humanlike.
            // -----------------------------------------------------------------
            Pawn display = RDFCreatureReproductionUtility.IsSentientDisplayDoll(mother) ? mother
                : (RDFCreatureReproductionUtility.IsSentientDisplayDoll(father) ? father : null);
            Pawn sentientDollmare = RDFCreatureReproductionUtility.IsSentientDollmare(mother) ? mother
                : (RDFCreatureReproductionUtility.IsSentientDollmare(father) ? father : null);

            if (display != null && sentientDollmare != null && display != sentientDollmare)
            {
                if (Rand.Bool)
                {
                    PawnKindDef displayKind = SafeHumanKind(display);
                    if (displayKind != null)
                    {
                        plan = NewPlan(displayKind, OutcomeIdentity.SentientDisplayDoll, "Sentient Display Doll");
                        return true;
                    }
                }

                PawnKindDef dmKind = RDFCreatureReproductionUtility.KindNamed(RDFCreatureReproductionUtility.SentientDollmareKindDefName);
                if (dmKind != null)
                {
                    plan = NewPlan(dmKind, OutcomeIdentity.SentientDollmare, "Sentient Dollmare");
                    plan.DollmarePhenotypeSource = sentientDollmare;
                    return true;
                }
                return false;
            }

            // -----------------------------------------------------------------
            // Sentient Dollmare + ordinary pawn: 50% Sentient Dollmare / 50%
            // normal pawn. The normal branch explicitly receives ONLY Horse Ears + Tail.
            // -----------------------------------------------------------------
            if (sentientDollmare != null)
            {
                Pawn other = RDFCreatureReproductionUtility.OtherParent(mother, father, sentientDollmare);
                if (RDFCreatureReproductionUtility.IsOrdinaryHumanlike(other))
                {
                    if (Rand.Bool)
                    {
                        PawnKindDef dmKind = RDFCreatureReproductionUtility.KindNamed(RDFCreatureReproductionUtility.SentientDollmareKindDefName);
                        if (dmKind != null)
                        {
                            plan = NewPlan(dmKind, OutcomeIdentity.SentientDollmare, "Sentient Dollmare");
                            plan.DollmarePhenotypeSource = sentientDollmare;
                            return true;
                        }
                    }

                    PawnKindDef normalKind = SafeHumanKind(other);
                    if (normalKind != null)
                    {
                        plan = NewPlan(normalKind, OutcomeIdentity.NormalHuman, "normal humanlike + horse ears/tail");
                        plan.ApplyHorseEarsAndTail = true;
                        return true;
                    }
                    return false;
                }

                // Sentient Dollmare x Sentient Dollmare: 100% Sentient Dollmare.
                if (RDFCreatureReproductionUtility.IsSentientDollmare(other))
                {
                    PawnKindDef dmKind = RDFCreatureReproductionUtility.KindNamed(RDFCreatureReproductionUtility.SentientDollmareKindDefName);
                    if (dmKind != null)
                    {
                        plan = NewPlan(dmKind, OutcomeIdentity.SentientDollmare, "Sentient Dollmare (two Dollmare parents)");
                        plan.DollmarePhenotypeSource = Rand.Bool ? sentientDollmare : other;
                        return true;
                    }
                }
            }

            // -----------------------------------------------------------------
            // Doll Queen + ordinary humanlike/colonist: existing RDF rule is
            // exactly 50% Sentient Rubberdoll / 50% Living Display Doll. There is
            // deliberately no normal-human outcome for this pairing. Reuse the
            // shared conception registry so Vanilla and RJW see the same roll.
            // -----------------------------------------------------------------
            Pawn queen = RDFDollReproductionUtility.IsQueen(mother) ? mother
                : (RDFDollReproductionUtility.IsQueen(father) ? father : null);
            if (queen != null)
            {
                Pawn other = RDFCreatureReproductionUtility.OtherParent(mother, father, queen);
                if (RDFCreatureReproductionUtility.IsOrdinaryHumanlike(other))
                {
                    RDFDollOffspringOutcome outcome = RDFDollReproductionUtility.GetOrRoll(mother, father);
                    if (outcome == RDFDollOffspringOutcome.Sentient)
                    {
                        PawnKindDef humanKind = SafeHumanKind(other);
                        if (humanKind != null)
                        {
                            plan = NewPlan(humanKind, OutcomeIdentity.SentientDisplayDoll, "Sentient Rubberdoll (Doll Queen cross)");
                            return true;
                        }
                    }
                    else if (outcome == RDFDollOffspringOutcome.Living)
                    {
                        PawnKindDef living = RDFCreatureReproductionUtility.KindNamed(RDFCreatureReproductionUtility.LivingDisplayDollKindDefName);
                        if (living != null)
                        {
                            plan = NewPlan(living, OutcomeIdentity.LivingDisplayDoll, "Living Display Doll (Doll Queen cross)");
                            return true;
                        }
                    }
                    return false;
                }
            }

            // -----------------------------------------------------------------
            // Sentient Rubberdoll / Display Doll pairings. The modular build already
            // owns these chances in RDFDollReproductionUtility. Reuse that registry
            // instead of rolling a second time, so Vanilla and RJW pregnancies share
            // exactly one outcome: 50/50 with an ordinary humanlike, and 75/24/1 for
            // two Sentient Rubberdolls.
            // -----------------------------------------------------------------
            if (display != null)
            {
                Pawn other = RDFCreatureReproductionUtility.OtherParent(mother, father, display);
                bool supportedDisplayPair = RDFCreatureReproductionUtility.IsOrdinaryHumanlike(other) ||
                                            RDFCreatureReproductionUtility.IsSentientDisplayDoll(other);
                if (supportedDisplayPair)
                {
                    RDFDollOffspringOutcome outcome = RDFDollReproductionUtility.GetOrRoll(mother, father);
                    if (outcome == RDFDollOffspringOutcome.Sentient)
                    {
                        PawnKindDef displayKind = SafeHumanKind(display);
                        if (displayKind != null)
                        {
                            plan = NewPlan(displayKind, OutcomeIdentity.SentientDisplayDoll, "Sentient Rubberdoll");
                            return true;
                        }
                    }
                    else if (outcome == RDFDollOffspringOutcome.Living)
                    {
                        PawnKindDef living = RDFCreatureReproductionUtility.KindNamed(RDFCreatureReproductionUtility.LivingDisplayDollKindDefName);
                        if (living != null)
                        {
                            plan = NewPlan(living, OutcomeIdentity.LivingDisplayDoll, "Living Display Doll");
                            return true;
                        }
                    }
                    else if (outcome == RDFDollOffspringOutcome.Normal)
                    {
                        PawnKindDef normalKind = RDFCreatureReproductionUtility.IsOrdinaryHumanlike(other)
                            ? SafeHumanKind(other)
                            : (SafeHumanKind(mother) ?? SafeHumanKind(father) ?? RDFCreatureReproductionUtility.KindNamed("Colonist"));
                        if (normalKind != null)
                        {
                            plan = NewPlan(normalKind, OutcomeIdentity.NormalHuman, "normal humanlike (Sentient Rubberdoll cross)");
                            return true;
                        }
                    }
                    return false;
                }
            }

            return false;
        }

        private static OffspringPlan NewPlan(PawnKindDef kind, OutcomeIdentity identity, string label)
        {
            return new OffspringPlan
            {
                Kind = kind,
                Identity = identity,
                Label = label
            };
        }

        private static PawnKindDef SafeHumanKind(Pawn pawn)
        {
            if (pawn?.RaceProps?.Humanlike == true && pawn.kindDef?.race?.race?.Humanlike == true)
                return pawn.kindDef;

            PawnKindDef colonist = RDFCreatureReproductionUtility.KindNamed("Colonist");
            return colonist?.race?.race?.Humanlike == true ? colonist : pawn?.kindDef;
        }

        private static Pawn ReadFather(object pregnancy)
        {
            if (pregnancy == null) return null;
            FieldInfo fatherField = AccessTools.Field(pregnancy.GetType(), "father");
            return fatherField?.GetValue(pregnancy) as Pawn;
        }

        private static IList ReadBabies(object pregnancy)
        {
            if (pregnancy == null) return null;

            FieldInfo babiesField = AccessTools.Field(pregnancy.GetType(), "babies");
            IList babies = babiesField?.GetValue(pregnancy) as IList;
            if (babies != null) return babies;

            PropertyInfo babiesProperty = AccessTools.Property(pregnancy.GetType(), "babies");
            return babiesProperty?.GetValue(pregnancy, null) as IList;
        }

        private static void RestoreParents(GenerateBabiesState state)
        {
            if (state == null || !state.ParentsSwitched) return;

            if (state.Mother != null) state.Mother.kindDef = state.OriginalMotherKind;
            if (state.Father != null) state.Father.kindDef = state.OriginalFatherKind;
            state.ParentsSwitched = false;
        }

        private static void ApplyPlanToNewBabies(object pregnancy, GenerateBabiesState state)
        {
            IList babies = ReadBabies(pregnancy);
            if (babies == null || state?.Plan == null) return;

            int start = Math.Max(0, Math.Min(state.ExistingBabyCount, babies.Count));
            for (int i = start; i < babies.Count; i++)
            {
                Pawn baby = babies[i] as Pawn;
                if (baby == null) continue;

                switch (state.Plan.Identity)
                {
                    case OutcomeIdentity.SapientRubberBitch:
                        RDFGenesBridge.ApplySentientRubberBitchGenes(baby);
                        break;

                    case OutcomeIdentity.SentientDollmare:
                        string skin;
                        string hair;
                        ResolveDollmarePhenotype(state.Plan.DollmarePhenotypeSource, out skin, out hair);
                        RDFGenesBridge.ApplySentientDollmareGenes(baby, skin, hair);
                        break;

                    case OutcomeIdentity.SentientDisplayDoll:
                        RDFDollReproductionUtility.ApplySentientXenotype(baby);
                        break;

                    case OutcomeIdentity.NormalHuman:
                        // A normal Display-Doll result must not accidentally keep RDF body
                        // xenogenes. For a Dollmare-normal branch we then add ONLY ears/tail.
                        RDFGenesBridge.RemoveRDFGenesFromPawn(baby);
                        if (state.Plan.ApplyHorseEarsAndTail)
                            RDFGenesBridge.ApplyHorseEarsAndTail(baby);
                        break;
                }

                baby.Drawer?.renderer?.SetAllGraphicsDirty();
            }
        }

        private static void ResolveDollmarePhenotype(Pawn source, out string skin, out string hair)
        {
            skin = null;
            hair = null;
            if (source == null) return;

            CompRDFDollmare wildComp = source.TryGetComp<CompRDFDollmare>();
            if (wildComp != null)
            {
                skin = wildComp.LatentSkinGene;
                hair = wildComp.LatentHairGene;
                return;
            }

            skin = RDFGenesBridge.ActiveGeneDefNameWithPrefix(source, "RDF_Skin_");
            hair = RDFGenesBridge.ActiveGeneDefNameWithPrefix(source, "RDF_Hair_");
        }
    }
}
