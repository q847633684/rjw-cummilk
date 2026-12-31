using System.Collections.Generic;
using BodyFluid.Gear;
using BodyFluid.RJW;
using RimWorld;
using Verse;
using Verse.AI;

namespace BodyFluid.UI;

/// <summary>
/// 全息锁具尸体解锁右键菜单（RimWorld 1.7 FloatMenuOptionProvider）：
/// 装锁/日常解锁/脱衣已收口至工作台「为服装装配全息锁芯」与 FloatMenuOptionProvider_NanoControl；
/// 双人神经解绑已迁入原版健康页手术菜单（BodyFluid_CoopNeuralUnbind）。
/// 此处仅保留「尸体上持物理钥匙脱下已锁衣物」。
/// </summary>
public class FloatMenuOptionProvider_LockableApparel : FloatMenuOptionProvider
{
    protected override bool Drafted => true;
    protected override bool Undrafted => true;
    protected override bool Multiselect => false;
    protected override bool RequiresManipulation => true;
    protected override bool CanSelfTarget => false;
    protected override bool MechanoidCanDo => false;
    public override bool CanTargetDespawned => false;

    public override bool TargetThingValid(Thing thing, FloatMenuContext context)
    {
        if (!RjwBondageHelper.Active) return false;
        if (!base.TargetThingValid(thing, context)) return false;
        return thing is Corpse;
    }

    public override IEnumerable<FloatMenuOption> GetOptionsFor(Thing clickedThing, FloatMenuContext context)
    {
        Pawn selPawn = context.FirstSelectedPawn;
        if (selPawn == null || !RjwBondageHelper.Active) yield break;
        if (clickedThing is not Corpse corpse || corpse.InnerPawn == null) yield break;
        if (!selPawn.CanReach(corpse, PathEndMode.Touch, Danger.Some)) yield break;

        var worn = corpse.InnerPawn.apparel?.WornApparel;
        if (worn == null) yield break;
        for (int i = 0; i < worn.Count; i++)
        {
            Apparel ap = worn[i];
            Comp_LockableApparel lockComp = ap?.TryGetComp<Comp_LockableApparel>();
            if (lockComp == null || !lockComp.IsLocked) continue;
            if (!RjwBondageHelper.HasMatchingPhysicalHolokey(selPawn, ap)) continue;
            Apparel capAp = ap;
            Comp_LockableApparel capComp = lockComp;
            yield return new FloatMenuOption("BodyFluid.Lock.UnlockAndRemoveOption".Translate(capAp.LabelCap), () =>
            {
                if (!capComp.IsLocked) return;
                capComp.UnlockAndRemove(selPawn, usedPhysicalKey: null, dropApparel: true, allowNeuralKey: false);
            });
        }
    }
}
