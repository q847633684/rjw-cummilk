using RimWorld;
using rjw;
using System;
using System.Collections.Generic;
using System.Linq;
using Verse;
using Verse.AI;
using Cumpilation.Gathering;

namespace Cumpilation.Cumflation;

/// <summary>
/// - Stop the pawn flat / make it look like it
/// - Spray correct outside of it
/// - Spray until the cumflation is at &lt;1.0
/// </summary>
public class JobDriver_OverflowingCumflation : JobDriver
{
    IntVec3 orientation = new IntVec3();
    public override bool TryMakePreToilReservations(bool errorOnFailed) => true;

    protected override IEnumerable<Toil> MakeNewToils()
    {
        orientation = GetRandomOrientation();
        Hediff cumflationHediff_for_debug = CumflationUtility.GetOrCreateCumflationHediff(pawn);
        ModLog.Debug($"{this.pawn} got over-inflated and has Cumflation Severity {cumflationHediff_for_debug.Severity} - spraying cum until reaching severity 1.0");
        ModLog.Debug($"\tSpraying from {this.pawn}@{this.pawn.PositionHeld} towards {orientation}");

        int spawned_filth = 0;

        var toil = new Toil();
        toil.tickAction = delegate ()
        {
            if (ShouldEnd()) {
                ModLog.Debug($"Finished overflowing for {this.pawn} - severity is back down to 1.0. Spawned a total of {spawned_filth} filth.");
                base.ReadyForNextToil();
                // TODO: TaleRecorder.RecordTale
            }
            else
            {
                if (pawn.IsHashIntervalTick(75))
                {
                    //ModLog.Debug("Spawning Filth from Emptying Cumflation");
                    SpawnFilth();
                    // RISK-03/BUG-10：只读获取并判空，避免凭空创建或 NRE。
                    Hediff cumflationHediff = CumflationUtility.TryGetCumflationHediff(pawn);
                    if (cumflationHediff != null)
                        cumflationHediff.Severity -= 0.075f;
                    spawned_filth++;
                }
            }
        };
        toil.defaultCompleteMode = ToilCompleteMode.Never;
        toil.PlaySustainerOrSound(() => SoundDefOf.FleshmassBirth);
        yield return toil;
    }

    private bool ShouldEnd()
    {
        Hediff cumflationHediff = CumflationUtility.TryGetCumflationHediff(pawn);
        return cumflationHediff == null || cumflationHediff.Severity <= 1.0;
    }

    private static int getGenitalBPR(Pawn pawn)
    {
        BodyPartRecord genital_bodypart = Genital_Helper.get_genitalsBPR(pawn);
        var genital_id = genital_bodypart.Index; 
        return genital_id;
    }

    private void SpawnFilth()
    {
        if (pawn.Map == null) return; // BUG-10：无地图（商队等）不生成污物。
        Hediff cumflationHediff = CumflationUtility.TryGetCumflationHediff(pawn);

        var storage = cumflationHediff?.TryGetComp<HediffComp_SourceStorage>();
        if (storage?.sources == null || !storage.sources.Any()) { return; }
        FluidSource chosenFluid = storage.sources.RandomElementByWeight(source => source.amount);
        if (chosenFluid?.fluid?.filth == null) { return; }

        // Currently, the Hediff can have atmost 3 Severity. This should also be the Max-Distance.
        int maxDistance = Math.Max(1, (int) ((cumflationHediff.Severity - 1.0f) / 0.5f));
        IntVec3 filthPosition = GetRandomNearbyPosition(maxDistance);

        FilthMaker.TryMakeFilth(filthPosition, pawn.Map, chosenFluid.fluid.filth);
        FilthProducerRegistry.Record(pawn.Map, filthPosition, chosenFluid.fluid.filth, pawn);
    }

    private IntVec3 GetRandomNearbyPosition(int maxDistance = 3, int retries = 6)
    {
        if (maxDistance < 1) maxDistance = 1;
        // RISK-03：改用 Verse.Rand，避免每实例 System.Random。
        IntVec3 offset = orientation * Rand.Range(0, maxDistance);
        IntVec3 positionCandidate = pawn.PositionHeld + offset;
        Map map = pawn.MapHeld;
        bool inBounds = map != null && positionCandidate.InBounds(map);
        if (retries <= 0)
            return inBounds ? positionCandidate : pawn.PositionHeld;
        // Quick Check whether the cell is in the room, not to spawn through walls etc. 
        Room room = pawn.GetRoom();
        if (inBounds && (room == null || room.ContainsCell(positionCandidate)))
            return positionCandidate;
        return GetRandomNearbyPosition(maxDistance, retries-1);
    }

    public override bool CanBeginNowWhileLyingDown() => true;

    private IntVec3 GetRandomOrientation()
    {
        var orientations = new List<IntVec3>()
        {
            new IntVec3(-1,0,-1),
            new IntVec3(-1,0, 1),
            new IntVec3(1,0,-1),
            new IntVec3(1,0,1),
        };
        return orientations.RandomElement();
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look<IntVec3>(ref this.orientation, "orientation");
    }

}
