using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Verse;

namespace Cumpilation.Common;

public class HediffCompProperties_SpawnOtherHediffOverTime : HediffCompProperties_PawnTargetting
{

    public int tickInterval;
    public float severityIncrease;
    public HediffDef hediff;

    public bool tryToSpawnInSameBodyPart = true;
    public bool scaleWithHediffSeverity = false;
    public float applicationChance = 1.0f;

    public bool needsOscillationSettingOn = false;

    public HediffCompProperties_SpawnOtherHediffOverTime() => this.compClass = typeof(HediffComp_SpawnOtherHediffOverTime);
}

public class HediffComp_SpawnOtherHediffOverTime : HediffComp
{
    public HediffCompProperties_SpawnOtherHediffOverTime Props => (HediffCompProperties_SpawnOtherHediffOverTime)this.props;

    // 1.7 原生变步长节拍（与 HediffComp_RandomlySpawnFilth 同模式）。
    public override void CompPostTickInterval(ref float severityAdjustment, int delta)
    {
        base.CompPostTickInterval(ref severityAdjustment, delta);

        if (this.props == null || parent == null || parent.pawn == null || !parent.pawn.Spawned) return;

        // See #15, this was missing and Blue Balls would spawn all the time. 
        if (Props.needsOscillationSettingOn && !Settings.EnableOscillationMechanics)
            return; 

        if (this.props != null && parent.pawn.IsHashIntervalTick(Props.tickInterval, delta) && Props.IsValidPawn(parent.pawn)) {
            if (Rand.Value <= Props.applicationChance){
                Hediff spawnedHediff = parent.pawn.health.hediffSet.GetFirstHediffOfDef(Props.hediff);
                if (spawnedHediff == null)
                {
                    BodyPartRecord bpr = Props.tryToSpawnInSameBodyPart ? parent.Part : null;
                    spawnedHediff = HediffMaker.MakeHediff(Props.hediff, parent.pawn, bpr);
                    spawnedHediff.Severity = 0.0f;
                    Pawn.health.AddHediff(spawnedHediff);
                }
                spawnedHediff.Severity += Props.scaleWithHediffSeverity ? parent.Severity * Props.severityIncrease : Props.severityIncrease;
            }
        }
    }
}
