using System.Reflection;
using HarmonyLib;
using MilkCum.Milk.Helpers;
using Verse;
using Verse.AI;

namespace MilkCum.RJW;

/// <summary>RJW 抽插动画节奏：身上已有挂液随动作闪动/甩动（不抬 Severity 来源）。</summary>
[HarmonyPatch]
public static class Patch_JobDriver_Sex_Animate_BodyFluidRemind
{
    static MethodBase _target;

    public static bool Prepare()
    {
        var t = AccessTools.TypeByName("rjw.JobDriver_Sex");
        _target = t == null ? null : AccessTools.Method(t, "Animate");
        return _target != null;
    }

    public static MethodBase TargetMethod() => _target;

    [HarmonyPostfix]
    static void Postfix(Pawn pawn, Thing target)
    {
        TryRemind(pawn);
        if (target is Pawn partner)
            TryRemind(partner);
    }

    static void TryRemind(Pawn p)
    {
        if (p == null || !p.Spawned || !p.IsAdult() || !p.RaceProps.Humanlike) return;
        BodyFluidVisualHelper.PulseActivityRemindExisting(p);
    }
}