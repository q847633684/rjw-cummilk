using Cumpilation.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Verse;
using RimWorld;

namespace Cumpilation.Fluids.Slug;

public class HediffCompProperties_SlugExplosionOnDeath : HediffCompProperties
{

    public float baseRadius = 4;
    public bool radiusMultipliedByBodySize = false;
    public bool radiusMultipliedBySeverity = true;

    public bool doToxicCloud = true;
    public bool doFireExplosion = true;

    public HediffCompProperties_SlugExplosionOnDeath() => this.compClass = typeof(HediffComp_SlugExplosionOnDeath);

}

public class HediffComp_SlugExplosionOnDeath : HediffComp
{
    public HediffCompProperties_SlugExplosionOnDeath Props => (HediffCompProperties_SlugExplosionOnDeath)this.props;

    /// <summary>原生生命周期：死亡时由 HediffWithComps.Notify_PawnDied 逐个回调（替换原全局 Pawn.Kill 补丁）。</summary>
    public override void Notify_PawnDied(DamageInfo? dinfo, Hediff culprit = null)
    {
        Pawn pawn = parent?.pawn;
        if (pawn?.Corpse == null || !pawn.Corpse.Spawned || pawn.Corpse.Map == null) return;
        TriggerExplosion();
    }

    public void TriggerExplosion()
    {
        Pawn pawn = this.parent?.pawn;
        if (pawn?.Corpse == null || !pawn.Corpse.Spawned || pawn.Corpse.Map == null)
        {
            ModLog.Warning("Tried to Trigger an explosion - but received null, unspawned, or off-map corpse");
            return;
        }

        // DevNote: Copied from DeathActionWorker_ToxCloud and DeathActionWorker_MinorExplosion from base.Rimworld
        float radius = Props.baseRadius;
        radius = Props.radiusMultipliedByBodySize ? radius * pawn.BodySize : radius;
        radius = Props.radiusMultipliedBySeverity ? radius * this.parent.Severity : radius;

        ModLog.Debug($"Triggering Slug-Explosion for {pawn}, with a resulting radius of {radius}");

        if (Props.doToxicCloud)
            GenExplosion.DoExplosion(pawn.Corpse.Position, pawn.Corpse.Map, radius, DamageDefOf.ToxGas, pawn.Corpse, postExplosionGasType: new GasType?(GasType.ToxGas));
        if (Props.doFireExplosion)
            GenExplosion.DoExplosion(pawn.Corpse.Position, pawn.Corpse.Map, radius, DamageDefOf.Flame, pawn.Corpse);
    }
}
