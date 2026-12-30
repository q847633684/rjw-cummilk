using System.Linq;
using Cumpilation;
using RimWorld;
using rjw;
using BodyFluid.Gear;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;

namespace BodyFluid.RJW;

/// <summary>假阳具工位孔位。见 记忆库/要点.md。</summary>
public enum FuckMachineOrifice : byte
{
    Anus = 0,
    Vagina = 1,
    Both = 2
}

/// <summary>孔位可用性：男默认肛；女阴/肛可选；塞具/贞操/封精拦对应孔。</summary>
public static class FuckMachineAccess
{
    public static bool CanUseMachine(Pawn pawn, Building_FuckMachine machine, out string failKey)
    {
        failKey = null;
        if (pawn == null || machine == null || !machine.Spawned)
        {
            failKey = "BodyFluid.FM.FailUnavailable";
            return false;
        }
        if (!machine.CanUse(pawn))
        {
            failKey = "BodyFluid.FM.FailAccess";
            return false;
        }
        if (machine.IsForbidden(pawn))
        {
            failKey = "BodyFluid.FM.FailForbidden";
            return false;
        }
        CompPowerTrader power = machine.TryGetComp<CompPowerTrader>();
        if (power != null && !power.PowerOn)
        {
            failKey = "BodyFluid.FM.FailNoPower";
            return false;
        }
        FuckMachineOrifice orifice = machine.ResolveOrificeFor(pawn);
        if (!CanUseOrifice(pawn, orifice, out failKey, requireAccessibleSeal: false))
            return false;
        if (!BodyFluid.Lactation.AccessPolicy.CanUsePort(pawn, pawn, FuckMachineTankInject.ResolveTankAccessPort(orifice), out failKey))
            return false;
        return true;
    }

    /// <param name="requireAccessibleSeal">
    /// true：同步执行三模块权限裁决（AccessPolicy.CanUsePort）+ 外部物理塞具检查。
    /// false：仅检解剖与不可自动收起的外部物理塞具，开关口/内置塞交由 AccessPolicy/AccessExecutor 处理。
    /// </param>
    public static bool CanUseOrifice(Pawn pawn, FuckMachineOrifice orifice, out string failKey, bool requireAccessibleSeal = true)
    {
        failKey = null;
        if (pawn == null)
        {
            failKey = "BodyFluid.FM.FailUnavailable";
            return false;
        }

        if (orifice == FuckMachineOrifice.Both)
        {
            if (!CanUseOrifice(pawn, FuckMachineOrifice.Vagina, out failKey, requireAccessibleSeal))
                return false;
            return CanUseOrifice(pawn, FuckMachineOrifice.Anus, out failKey, requireAccessibleSeal);
        }

        if (orifice == FuckMachineOrifice.Vagina)
        {
            if (!Genital_Helper.has_vagina(pawn))
            {
                failKey = "BodyFluid.FM.FailNoVagina";
                return false;
            }
            if (VaginaBlocked(pawn, checkBondageSeal: requireAccessibleSeal))
            {
                failKey = "BodyFluid.FM.FailVaginaBlocked";
                return false;
            }
            return true;
        }

        if (!Genital_Helper.has_anus(pawn))
        {
            failKey = "BodyFluid.FM.FailNoAnus";
            return false;
        }
        if (AnusBlocked(pawn, checkBondageSeal: requireAccessibleSeal))
        {
            failKey = "BodyFluid.FM.FailAnusBlocked";
            return false;
        }
        return true;
    }

    /// <param name="checkBondageSeal">
    /// true：经由三模块权限层（AccessPolicy.CanUsePort）检查阴道访问权限与物理阴道塞。
    /// false：仅检查外部物理阴道塞（纳米衣未锁内置塞可由 AccessExecutor 自动收起）。
    /// </param>
    public static bool VaginaBlocked(Pawn pawn, bool checkBondageSeal = true)
    {
        if (pawn?.apparel?.WornApparel == null) return false;
        if (DefOfs.Cumpilation_Apparel_Plug != null
            && pawn.apparel.WornApparel.Any(a => a.def == DefOfs.Cumpilation_Apparel_Plug))
            return true;
        if (!checkBondageSeal) return false;
        return !BodyFluid.Lactation.AccessPolicy.CanUsePort(pawn, pawn, BodyFluid.Data.UnifiedBodyPort.Vagina, out _);
    }

    /// <summary>是否存在独立穿戴的外部物理肛塞（排除纳米衣可自动收起的内置肛塞）。</summary>
    static bool HasExternalPhysicalAnalPlug(Pawn pawn)
    {
        var worn = pawn?.apparel?.WornApparel;
        if (worn != null)
        {
            for (int i = 0; i < worn.Count; i++)
            {
                Apparel a = worn[i];
                if (a == null) continue;
                if (a.def is anal_plug_def)
                    return true;
            }
        }
        HediffDef plugged = PluggedHediffUtil.Def;
        if (plugged != null && pawn?.health?.hediffSet?.HasHediff(plugged) == true)
        {
            // 若 Plugged Hediff 仅来自纳米衣内置肛塞（AddedPlug），交由三模块权限决定是否可收起；
            // 若未穿带内置肛塞的纳米衣，说明来自外部物理塞具或其他来源，仍按外部塞具拦截。
            Comp_NanoBodysuit nano = NanoBodysuitUtility.GetWornCompForPart(pawn, NanoBodysuitQueryPart.Anus);
            if (nano == null || !nano.AddedPlug)
                return true;
        }
        return false;
    }

    /// <param name="checkBondageSeal">
    /// true：区分外部物理肛塞与未锁纳米衣可收起内置肛塞，并经由 AccessPolicy.CanUsePort 裁决。
    /// false：仅检查外部物理肛塞（纳米衣内置肛塞由 AccessPolicy/AccessExecutor 处理）。
    /// </param>
    public static bool AnusBlocked(Pawn pawn, bool checkBondageSeal = true)
    {
        if (pawn == null) return false;
        if (HasExternalPhysicalAnalPlug(pawn))
            return true;
        if (!checkBondageSeal) return false;
        return !BodyFluid.Lactation.AccessPolicy.CanUsePort(pawn, pawn, BodyFluid.Data.UnifiedBodyPort.Anus, out _);
    }

    public static bool HasAnyUsableOrifice(Pawn pawn)
    {
        if (CanUseOrifice(pawn, FuckMachineOrifice.Vagina, out _)) return true;
        if (CanUseOrifice(pawn, FuckMachineOrifice.Anus, out _)) return true;
        return false;
    }
}
