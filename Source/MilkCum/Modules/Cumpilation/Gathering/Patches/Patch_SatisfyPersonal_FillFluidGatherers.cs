using HarmonyLib;
using rjw;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cumpilation.Gathering;

[HarmonyPatch(typeof(SexUtility), nameof(SexUtility.SatisfyPersonal))] // Actual on orgasm method
public static class Patch_SatisfyPersonal_FillFluidGatherers
{
    [ThreadStatic]
    internal static bool SuppressFillFluidGatherers;

    public static void Postfix(SexProps props)
    {
        if (!SuppressFillFluidGatherers)
            GatheringUtility.FillFluidGatherers(props);

        global::Cumpilation.Oscillation.Patch_OnOrgasm_SpawnHediffs_And_ChangeSeverityOfHediffs.HandleOrgasm(props);

        if (props?.pawn != null && props.orgasms > 0)
            MilkCum.Milk.Helpers.GenitalStateSync.OnOrgasm(props.pawn, MilkCum.Milk.Comps.Comp_PortableGenitalPumpBase.IsPumpOrgasmForced);
    }
}
