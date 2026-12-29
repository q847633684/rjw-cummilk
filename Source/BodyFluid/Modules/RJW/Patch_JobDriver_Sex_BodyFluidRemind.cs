using System.Reflection;
using HarmonyLib;
using Verse;
using Verse.AI;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.RJW;

/// <summary>RJW 抽插动画节奏：身上已有挂液随动作闪动/甩动（不抬 Severity 来源）。</summary>
[HarmonyPatch]
public static class Patch_JobDriver_Sex_Animate_BodyFluidRemind
{
    static MethodBase _target;
    static AccessTools.FieldRef<JobDriver, Pawn> _pawnField;
    static PropertyInfo _partnerProperty;

    public static bool Prepare()
    {
        var t = AccessTools.TypeByName("rjw.JobDriver_Sex");
        _target = t == null ? null : AccessTools.Method(t, "Animate");
        if (_target == null) return false;
        _pawnField = AccessTools.FieldRefAccess<JobDriver, Pawn>("pawn");
        _partnerProperty = t.GetProperty("Partner", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        return true;
    }

    public static MethodBase TargetMethod() => _target;

    [HarmonyPostfix]
    static void Postfix(JobDriver __instance)
    {
        if (__instance == null) return;
        Pawn pawn = _pawnField(__instance);
        Pawn partner = _partnerProperty?.GetValue(__instance, null) as Pawn;
        TryRemind(pawn);
        if (partner != null)
            TryRemind(partner);
        BodyFluid.Compat.AnatomyXRayCompat.RecordSexStroke(pawn, partner);
        if (partner != null)
            BodyFluid.Compat.AnatomyXRayCompat.RecordSexStroke(partner, pawn);
    }

    static void TryRemind(Pawn p)
    {
        if (p == null || !p.Spawned || !p.RaceProps.Humanlike) return;
        BodyFluidVisualHelper.PulseActivityRemindExisting(p);
    }
}