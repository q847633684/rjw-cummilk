using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace RDF.Creatures
{
    /// <summary>
    /// Manual or autonomous recreational conversation with a tamed RDF Siren.
    /// Sirens are semi-intelligent, so this uses an RDF-specific social interaction
    /// instead of vanilla AnimalChat and grants Social recreation while the chat runs.
    /// </summary>
    public class JobDriver_RDFSocializeWithSiren : JobDriver
    {
        private const int SocializeTicks = 900;
        private const float JoyPerTick = 0.00030f;
        private Pawn Siren => job.targetA.Pawn;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            Pawn siren = Siren;
            return siren != null && pawn.Reserve(siren, job, 1, -1, null, errorOnFailed);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDestroyedOrNull(TargetIndex.A);
            this.FailOn(() => Siren == null || Siren.Dead || Siren.Downed || !Siren.Spawned ||
                              Siren.def == null || Siren.def.defName != "RDF_Siren" ||
                              Siren.Faction != Faction.OfPlayer);

            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);

            Toil socialize = Toils_General.WaitWith(TargetIndex.A, SocializeTicks, true, true);
            socialize.tickAction = delegate
            {
                if (pawn.needs != null && pawn.needs.joy != null)
                    pawn.needs.joy.GainJoy(JoyPerTick, JoyKindDefOf.Social);
            };
            yield return socialize;

            Toil finish = ToilMaker.MakeToil("RDFSirenChitchat");
            finish.initAction = () =>
            {
                Pawn siren = Siren;
                if (siren == null || siren.Dead || !siren.Spawned)
                    return;

                InteractionDef sirenChat = DefDatabase<InteractionDef>.GetNamedSilentFail("RDF_SirenChitchat");
                if (sirenChat == null)
                    sirenChat = DefDatabase<InteractionDef>.GetNamedSilentFail("AnimalChat");

                if (sirenChat != null && pawn.interactions != null)
                    pawn.interactions.TryInteractWith(siren, sirenChat);

                CompRDFSiren sirenComp = siren.TryGetComp<CompRDFSiren>();
                sirenComp?.NotifySocialized(pawn);
            };
            finish.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return finish;
        }
    }
}
