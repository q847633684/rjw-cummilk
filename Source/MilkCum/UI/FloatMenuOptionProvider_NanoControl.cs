using System.Collections.Generic;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;
using MilkCum.RJW;
using RimWorld;
using Verse;
using Verse.AI;

namespace MilkCum.UI;

/// <summary>
/// 右键仅在当前选中小人持有目标匹配钥匙（含可远程产主）时显示「打开体液权限」。
/// 旧的 NanoWardrobeMenu 外观/部位子菜单与 3 态挂法切换已全部移除。
/// </summary>
public class FloatMenuOptionProvider_NanoControl : FloatMenuOptionProvider
{
    protected override bool Drafted => false;
    protected override bool Undrafted => true;
    protected override bool Multiselect => false;
    protected override bool RequiresManipulation => false;
    protected override bool CanSelfTarget => false;
    protected override bool MechanoidCanDo => false;
    public override bool CanTargetDespawned => false;

    public override bool TargetThingValid(Thing thing, FloatMenuContext context)
        => thing is Pawn p && !p.Dead && p.apparel?.WornApparel != null;

    public override IEnumerable<FloatMenuOption> GetOptionsFor(Thing clickedThing, FloatMenuContext context)
    {
        Pawn actor = context.FirstSelectedPawn;
        if (actor == null || !actor.IsColonistPlayerControlled) yield break;
        if (clickedThing is not Pawn target || target == actor || target.Dead || target.apparel?.WornApparel == null) yield break;

        bool hasKey = LatexAssimilationSystem.CanProducerRemoteControl(actor, target);
        if (!hasKey)
        {
            var worn = target.apparel.WornApparel;
            for (int i = 0; i < worn.Count; i++)
            {
                Apparel ap = worn[i];
                if (ap == null || !Comp_LockableApparel.IsLockedApparel(ap)) continue;
                if (RjwBondageHelper.HasMatchingHolokey(actor, ap))
                {
                    hasKey = true;
                    break;
                }
            }
        }
        if (!hasKey) yield break;

        bool isRemote = LatexAssimilationSystem.CanProducerRemoteControl(actor, target);
        bool canReach = isRemote || actor.CanReach(target, PathEndMode.Touch, Danger.Some);
        string label = "MilkCum.NanoOpenFluidAccess".Translate(target.LabelShort);
        if (!canReach)
            yield return new FloatMenuOption(label + " (" + "MilkCum.NanoUnreachable".Translate() + ")", null);
        else
            yield return new FloatMenuOption(label, () => Find.WindowStack.Add(new Window_ProducerRestrictions(target, actor)));
    }
}
