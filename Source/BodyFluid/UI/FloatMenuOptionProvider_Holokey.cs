using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.UI;

/// <summary>
/// BUG-07：RJW Holokey 右键菜单迁移至 RimWorld 1.7 FloatMenuOptionProvider，
/// 替换原全局 ThingWithComps.GetFloatMenuOptions 补丁（Patch_HolokeyPickup 已移除）。
/// 支持：地面 Holokey 收进随身物品栏；点击佩戴者本人可取下（放回其身边）。
/// </summary>
public class FloatMenuOptionProvider_Holokey : FloatMenuOptionProvider
{
    protected override bool Drafted => true;
    protected override bool Undrafted => true;
    protected override bool Multiselect => false;
    protected override bool RequiresManipulation => false;
    protected override bool CanSelfTarget => true;
    protected override bool MechanoidCanDo => false;
    public override bool CanTargetDespawned => false;

    public override bool TargetThingValid(Thing thing, FloatMenuContext context)
    {
        if (!base.TargetThingValid(thing, context)) { return false; }
        ThingDef keyDef = BodyFluid.RJW.RjwBondageHelper.HolokeyDef;
        if (keyDef != null && thing?.def == keyDef) { return true; }
        if (thing is Pawn p && p.apparel?.WornApparel != null && keyDef != null)
        {
            for (int i = 0; i < p.apparel.WornApparel.Count; i++)
                if (p.apparel.WornApparel[i]?.def == keyDef) return true;
        }
        return false;
    }

    public override IEnumerable<FloatMenuOption> GetOptionsFor(Thing clickedThing, FloatMenuContext context)
    {
        Pawn selPawn = context.FirstSelectedPawn;
        if (selPawn == null) yield break;

        ThingDef keyDef = BodyFluid.RJW.RjwBondageHelper.HolokeyDef;
        if (keyDef == null) yield break;

        bool armbound = BodyPortResolver.IsWearingArmbinder(selPawn);

        // 地面 Holokey：收进随身物品栏（与原补丁行为一致，征召与否均可）。
        if (clickedThing?.def == keyDef && clickedThing.Spawned)
        {
            if (selPawn.Faction != Faction.OfPlayer || selPawn.inventory == null) yield break;
            if (!selPawn.CanReach(clickedThing, PathEndMode.ClosestTouch, Danger.Deadly)) yield break;
            if (!selPawn.CanReserve(clickedThing)) yield break;
            if (armbound)
            {
                yield return new FloatMenuOption("BodyFluid.Holokey.PickUp".Translate() + " (" + "BodyFluid.FailArmbinderHolokey".Translate() + ")", null);
                yield break;
            }
            yield return new FloatMenuOption("BodyFluid.Holokey.PickUp".Translate(), () =>
            {
                Job job = JobMaker.MakeJob(JobDefOf.TakeInventory, clickedThing);
                job.count = 1;
                selPawn.jobs?.TryTakeOrderedJob(job, JobTag.Misc);
            });
            yield break;
        }

        // 佩戴者本人：取下 Holokey 放回身边（原补丁无法处理已穿戴场景）。
        if (clickedThing is Pawn wearer && selPawn == wearer && wearer.apparel?.WornApparel != null)
        {
            Apparel holokey = null;
            for (int i = 0; i < wearer.apparel.WornApparel.Count; i++)
            {
                if (wearer.apparel.WornApparel[i]?.def == keyDef)
                {
                    holokey = wearer.apparel.WornApparel[i];
                    break;
                }
            }
            if (holokey == null) yield break;
            if (armbound)
            {
                yield return new FloatMenuOption("BodyFluid.Holokey.TakeOff".Translate() + " (" + "BodyFluid.FailArmbinderHolokey".Translate() + ")", null);
                yield break;
            }
            yield return new FloatMenuOption("BodyFluid.Holokey.TakeOff".Translate(), () =>
            {
                if (wearer.Destroyed || wearer.apparel == null || !wearer.apparel.WornApparel.Contains(holokey)) return;
                if (wearer.Map == null) return;
                wearer.apparel.TryDrop(holokey, out _, wearer.Position, false);
            });
        }
    }
}
