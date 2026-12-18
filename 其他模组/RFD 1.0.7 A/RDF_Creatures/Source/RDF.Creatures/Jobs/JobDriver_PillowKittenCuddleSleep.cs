
using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace RDF.Creatures
{
    public class JobDriver_PillowKittenCuddleSleep : JobDriver
    {
        private const int CuddleTicks = 2500; // ~1 in-game hour
        private Pawn Sleeper => job.targetA.Pawn;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            // We intentionally do not reserve the sleeper/bed: several comfort animals
            // should not block the colonist's own LayDown reservation.
            return Sleeper != null;
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDestroyedOrNull(TargetIndex.A);
            this.FailOn(() => Sleeper == null || Sleeper.Dead || !Sleeper.Spawned);

            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);

            Toil cuddle = Toils_General.WaitWith(TargetIndex.A, CuddleTicks, true, true);
            cuddle.AddFailCondition(() => Sleeper == null ||
                                          Sleeper.Dead ||
                                          !Sleeper.Spawned ||
                                          Sleeper.CurJobDef != JobDefOf.LayDown);
            yield return cuddle;

            Toil finish = ToilMaker.MakeToil("PillowKittenCuddleThought");
            finish.initAction = () =>
            {
                Pawn sleeper = Sleeper;
                if (sleeper?.needs?.mood?.thoughts?.memories == null)
                    return;

                ThoughtDef thoughtDef;
                if (DislikesAnimalCuddles(sleeper))
                {
                    thoughtDef = DefDatabase<ThoughtDef>.GetNamedSilentFail("RDF_PillowKittenCuddle_Disliked");
                }
                else if (pawn.relations != null &&
                         pawn.relations.DirectRelationExists(PawnRelationDefOf.Bond, sleeper))
                {
                    thoughtDef = DefDatabase<ThoughtDef>.GetNamedSilentFail("RDF_PillowKittenCuddle_Bonded");
                }
                else
                {
                    thoughtDef = DefDatabase<ThoughtDef>.GetNamedSilentFail("RDF_PillowKittenCuddle");
                }

                if (thoughtDef != null)
                    sleeper.needs.mood.thoughts.memories.TryGainMemory(thoughtDef, pawn);
            };
            finish.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return finish;
        }

        private static bool DislikesAnimalCuddles(Pawn pawn)
        {
            if (pawn?.story?.traits?.allTraits == null)
                return false;

            foreach (Trait trait in pawn.story.traits.allTraits)
            {
                string defName = trait?.def?.defName ?? string.Empty;
                if (defName == "AnimalHater" ||
                    defName == "DislikesAnimals" ||
                    defName == "RDF_DislikesAnimals" ||
                    defName == "RDF_AnimalAverse")
                    return true;
            }
            return false;
        }
    }
}
