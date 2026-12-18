using System;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace RDF.Traits.Integration
{
    [StaticConstructorOnStartup]
    public static class RDFRJWIntimacyTraitBridge
    {
        private static readonly TraitDef DroneDisposition = DefDatabase<TraitDef>.GetNamedSilentFail("RDF_DroneIntimacyDisposition");
        private static readonly TraitDef CreatureDisposition = DefDatabase<TraitDef>.GetNamedSilentFail("RDF_CreatureIntimacyDisposition");

        private static readonly ThoughtDef DronePositive = DefDatabase<ThoughtDef>.GetNamedSilentFail("RDF_DroneIntimacyPositive");
        private static readonly ThoughtDef DroneNeutral = DefDatabase<ThoughtDef>.GetNamedSilentFail("RDF_DroneIntimacyNeutral");
        private static readonly ThoughtDef DroneNegative = DefDatabase<ThoughtDef>.GetNamedSilentFail("RDF_DroneIntimacyNegative");

        private static readonly ThoughtDef CreaturePositive = DefDatabase<ThoughtDef>.GetNamedSilentFail("RDF_SapientSyntheticIntimacyPositive");
        private static readonly ThoughtDef CreatureNeutral = DefDatabase<ThoughtDef>.GetNamedSilentFail("RDF_SapientSyntheticIntimacyNeutral");
        private static readonly ThoughtDef CreatureNegative = DefDatabase<ThoughtDef>.GetNamedSilentFail("RDF_SapientSyntheticIntimacyNegative");

        static RDFRJWIntimacyTraitBridge()
        {
            try
            {
                Type driverType = AccessTools.TypeByName("rjw.JobDriver_SexBaseInitiator");
                var target = driverType != null ? AccessTools.Method(driverType, "End") : null;
                var postfix = AccessTools.Method(typeof(RDFRJWIntimacyTraitBridge), nameof(EndPostfix));

                if (target == null || postfix == null)
                {
                    Log.Warning("[RDF Traits] RJW interaction-end hook was not found. Drone/sapient-synthetic intimacy mood reactions are disabled.");
                    return;
                }

                new Harmony("rdf.rubberdollfactory.traits.rjw.intimacy").Patch(
                    target,
                    postfix: new HarmonyMethod(postfix));

                Log.Message("[RDF Traits] RJW drone/sapient-synthetic intimacy mood bridge loaded.");
            }
            catch (Exception ex)
            {
                Log.Warning("[RDF Traits] Could not initialize RJW intimacy mood bridge: " + ex.Message);
            }
        }

        public static void EndPostfix(object __instance, Pawn ___pawn)
        {
            try
            {
                JobDriver driver = __instance as JobDriver;
                Pawn actor = ___pawn ?? driver?.pawn;
                Pawn partner = FindPartner(driver?.job, actor);

                if (actor == null || partner == null || actor == partner || actor.Dead || partner.Dead)
                {
                    return;
                }

                ApplyReaction(actor, partner);
                ApplyReaction(partner, actor);
            }
            catch (Exception ex)
            {
                Log.Warning("[RDF Traits] RJW intimacy mood reaction failed safely: " + ex.Message);
            }
        }

        private static Pawn FindPartner(Job job, Pawn actor)
        {
            if (job == null)
            {
                return null;
            }

            Pawn pawn = job.targetA.Thing as Pawn;
            if (pawn != null && pawn != actor)
            {
                return pawn;
            }

            pawn = job.targetB.Thing as Pawn;
            if (pawn != null && pawn != actor)
            {
                return pawn;
            }

            pawn = job.targetC.Thing as Pawn;
            if (pawn != null && pawn != actor)
            {
                return pawn;
            }

            return null;
        }

        private static void ApplyReaction(Pawn subject, Pawn partner)
        {
            if (!IsAdultColonistPawn(subject) || subject.story?.traits == null)
            {
                return;
            }

            if (IsMechanoidPartner(partner))
            {
                GiveDispositionMemory(subject, DroneDisposition, DroneNegative, DroneNeutral, DronePositive);
                return;
            }

            if (IsAnimalOrCreature(partner))
            {
                GiveDispositionMemory(subject, CreatureDisposition, CreatureNegative, CreatureNeutral, CreaturePositive);
            }
        }

        private static void GiveDispositionMemory(
            Pawn pawn,
            TraitDef disposition,
            ThoughtDef negative,
            ThoughtDef neutral,
            ThoughtDef positive)
        {
            if (disposition == null || !pawn.story.traits.HasTrait(disposition))
            {
                return;
            }

            int degree = pawn.story.traits.DegreeOfTrait(disposition);
            ThoughtDef memory = degree < 0 ? negative : degree > 0 ? positive : neutral;
            if (memory == null || pawn.needs?.mood?.thoughts?.memories == null)
            {
                return;
            }

            pawn.needs.mood.thoughts.memories.TryGainMemory(memory);
        }

        private static bool IsAdultColonistPawn(Pawn pawn)
        {
            return pawn != null
                && !pawn.Dead
                && pawn.IsColonist
                && (pawn.DevelopmentalStage & DevelopmentalStage.Adult) != 0;
        }

        private static bool IsMechanoidPartner(Pawn pawn)
        {
            return pawn != null
                && !pawn.Dead
                && pawn.RaceProps != null
                && pawn.RaceProps.IsMechanoid;
        }

        private static bool IsAnimalOrCreature(Pawn pawn)
        {
            return pawn != null
                && !pawn.Dead
                && pawn.RaceProps != null
                && (pawn.RaceProps.Animal || (!pawn.RaceProps.Humanlike && !pawn.RaceProps.IsMechanoid));
        }
    }
}