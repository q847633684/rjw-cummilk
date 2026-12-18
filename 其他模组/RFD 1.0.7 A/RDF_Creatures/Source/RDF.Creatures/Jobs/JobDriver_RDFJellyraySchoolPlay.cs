using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace RDF.Creatures
{
    /// <summary>
    /// Lightweight autonomous schooling/play behavior. The initiating Jellyray glides to a
    /// water cell near another Jellyray, lingers beside it, and then returns to normal animal AI.
    /// No reservations are used so several Jellyrays can naturally form a loose school.
    /// </summary>
    public class JobDriver_RDFJellyraySchoolPlay : JobDriver
    {
        private Pawn Partner => job.targetA.Pawn;
        private const int PlayTicks = 1400;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return Partner != null;
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDestroyedOrNull(TargetIndex.A);
            this.FailOn(() => Partner == null || Partner.Dead || Partner.Downed || !Partner.Spawned ||
                              Partner.def == null || Partner.def.defName != "RDF_Jellyray" ||
                              pawn.Map == null || Partner.Map != pawn.Map ||
                              !IsWater(pawn.Map, Partner.Position) ||
                              !job.targetB.Cell.IsValid || !IsWater(pawn.Map, job.targetB.Cell));

            yield return Toils_Goto.GotoCell(TargetIndex.B, PathEndMode.OnCell);

            Toil play = Toils_General.WaitWith(TargetIndex.A, PlayTicks, true, true);
            play.AddFailCondition(() => Partner == null || Partner.Dead || Partner.Downed || !Partner.Spawned ||
                                        pawn.Map == null || Partner.Map != pawn.Map ||
                                        !IsWater(pawn.Map, pawn.Position) || !IsWater(pawn.Map, Partner.Position) ||
                                        pawn.Position.DistanceToSquared(Partner.Position) > 64);
            yield return play;

            Toil finish = ToilMaker.MakeToil("RDFJellyraySchoolingFinished");
            finish.initAction = () =>
            {
                Pawn partner = Partner;
                pawn.TryGetComp<CompRDFJellyray>()?.NotifySchoolingFinished(partner);
                partner?.TryGetComp<CompRDFJellyray>()?.NotifySchoolingPartner(pawn);

                Map map = pawn.Map;
                if (map != null)
                {
                    foreach (Pawn observer in map.mapPawns.FreeColonistsSpawned)
                    {
                        if (!RDFCreatureThoughtUtility.CanHaveAdultReaction(observer) ||
                            observer.Position.DistanceToSquared(pawn.Position) > 144)
                            continue;

                        string memory = RDFCreatureThoughtUtility.IsWater(map, observer.Position)
                            ? "RDF_SwamWithJellyrays"
                            : "RDF_WatchedJellyraysPlay";
                        RDFCreatureThoughtUtility.TryGainMemory(observer, memory, pawn);
                    }
                }
            };
            finish.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return finish;
        }

        private static bool IsWater(Map map, IntVec3 cell)
        {
            if (map == null || !cell.IsValid || !cell.InBounds(map))
                return false;

            TerrainDef terrain = cell.GetTerrain(map);
            return terrain != null && terrain.IsWater;
        }
    }
}
