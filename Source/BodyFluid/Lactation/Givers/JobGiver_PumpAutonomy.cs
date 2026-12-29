using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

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

        // 未接入（外接 == None）时不开泵，并保持关泵，避免开→关抖动
        bool noExternal = PumpExternalConnectionUtility.Resolve(pawn, out _, out _) == PumpExternalConnection.None;

        Apparel breastPump = Comp_PortableBreastPump.GetWornBreastPump(pawn);
        Comp_PortableBreastPump breastComp = breastPump?.TryGetComp<Comp_PortableBreastPump>();
        if (breastComp != null && !breastComp.IsLockedPump)
        {
            float fullness = GetBreastFullness01(pawn);
            if (noExternal)
            {
                if (breastComp.AutoPump)
                    breastComp.SetAutoPump(false, byKeyholder: false);
            }
            else if (fullness >= 0.80f && !breastComp.AutoPump)
                breastComp.SetAutoPump(true, byKeyholder: false);
            else if (fullness <= 0.10f && breastComp.AutoPump)
                breastComp.SetAutoPump(false, byKeyholder: false);
        }

        Apparel genitalPump = Comp_PortableGenitalPumpBase.GetWornGenitalPump(pawn);
        Comp_PortableGenitalPumpBase genComp = genitalPump != null
            ? Comp_PortableGenitalPumpBase.GetCompOn(genitalPump, pawn)
            : null;
        if (genComp != null && !genComp.IsLockedPump)
        {
            if (noExternal && genComp.AutoPump)
                genComp.SetAutoPump(false, byKeyholder: false);
        }

        Comp_NanoBodysuit nano = NanoBodysuitUtility.GetWornComp(pawn);
        if (nano != null && !BodyFluid.Lactation.BodyPortResolver.IsPortLocked(pawn, BodyFluid.Data.UnifiedBodyPort.Breasts))
        {
            float fullness = GetBreastFullness01(pawn);
            // 与便携泵对称：未接入时不自动开内置泵，开着的关掉；且避让已打开的胸部开口
            if (noExternal)
            {
                if (nano.BreastPumpMode != NanoPumpMode.Off)
                    nano.SetBreastPumpMode(NanoPumpMode.Off, byKeyholder: false);
            }
            else if (fullness >= 0.80f && !nano.OpenBreasts && nano.BreastPumpMode == NanoPumpMode.Off)
                nano.SetBreastPumpMode(NanoPumpMode.Basic, byKeyholder: false);
            else if (fullness <= 0.10f)
                nano.SetBreastPumpMode(NanoPumpMode.Off, byKeyholder: false);
        }

        return null;
    }

    static float GetBreastFullness01(Pawn pawn)
    {
        var milkable = pawn.Comp_BodyFluidMilkable();
        if (milkable != null && milkable.maxFullness > 0.01f)
            return Mathf.Clamp01(milkable.Fullness / milkable.maxFullness);
        return 0f;
    }
}
