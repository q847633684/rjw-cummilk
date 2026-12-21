using MilkCum.Milk.Comps;
using MilkCum.Milk.Fluids;
using MilkCum.Milk.Helpers;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace MilkCum.Milk.Givers;

/// <summary>
/// 未上锁且意愿门开启自己·机挤时：满度高自主开泵，排空后关泵；上锁禁止。
/// 未接入时解锁自保关泵。
/// </summary>
public class JobGiver_PumpAutonomy : ThinkNode_JobGiver
{
    protected override Job TryGiveJob(Pawn pawn)
    {
        if (pawn?.Map == null || pawn.Downed || pawn.Drafted) return null;
        if (!pawn.WantsSelfMachine()) return null;

        Apparel breastPump = Comp_PortableBreastPump.GetWornBreastPump(pawn);
        Comp_PortableBreastPump breastComp = breastPump?.TryGetComp<Comp_PortableBreastPump>();
        if (breastComp != null && !breastComp.IsLockedPump)
        {
            float fullness = GetBreastFullness01(pawn);
            if (fullness >= 0.80f && !breastComp.AutoPump)
                breastComp.SetAutoPump(true);
            else if (fullness <= 0.10f && breastComp.AutoPump)
                breastComp.SetAutoPump(false);

            if (PumpExternalConnectionUtility.Resolve(pawn, out _, out _) == PumpExternalConnection.None && breastComp.AutoPump)
                breastComp.SetAutoPump(false);
        }

        Apparel genitalPump = Comp_PortableGenitalPumpBase.GetWornGenitalPump(pawn);
        Comp_PortableGenitalPumpBase genComp = genitalPump != null
            ? Comp_PortableGenitalPumpBase.GetCompOn(genitalPump, pawn)
            : null;
        if (genComp != null && !genComp.IsLockedPump)
        {
            if (PumpExternalConnectionUtility.Resolve(pawn, out _, out _) == PumpExternalConnection.None && genComp.AutoPump)
                genComp.SetAutoPump(false);
        }

        Comp_NanoBodysuit nano = NanoBodysuitUtility.GetWornComp(pawn);
        if (nano != null && !nano.BreastsLocked)
        {
            float fullness = GetBreastFullness01(pawn);
            if (fullness >= 0.80f)
                nano.SetBreastPumpMode(NanoPumpMode.Basic, byKeyholder: false);
            else if (fullness <= 0.10f)
                nano.SetBreastPumpMode(NanoPumpMode.Off, byKeyholder: false);
        }

        return null;
    }

    static float GetBreastFullness01(Pawn pawn)
    {
        var milkable = pawn.CompMilkCumMilkable();
        if (milkable != null && milkable.maxFullness > 0.01f)
            return Mathf.Clamp01(milkable.Fullness / milkable.maxFullness);
        return 0f;
    }
}
