using System.Linq;
using Cumpilation;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;
using RimWorld;
using rjw;
using rjwex;
using Verse;

namespace MilkCum.RJW;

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
    public static FuckMachineOrifice DefaultOrifice(Pawn pawn)
    {
        if (pawn == null) return FuckMachineOrifice.Anus;
        if (Genital_Helper.has_vagina(pawn) && !VaginaBlocked(pawn))
            return FuckMachineOrifice.Vagina;
        return FuckMachineOrifice.Anus;
    }

    public static bool CanUseMachine(Pawn pawn, Building_FuckMachine machine, out string failKey)
    {
        failKey = null;
        if (pawn == null || machine == null || !machine.Spawned)
        {
            failKey = "MilkCum.FM.FailUnavailable";
            return false;
        }
        if (!machine.CanUse(pawn))
        {
            failKey = "MilkCum.FM.FailAccess";
            return false;
        }
        if (machine.IsForbidden(pawn))
        {
            failKey = "MilkCum.FM.FailForbidden";
            return false;
        }
        CompPowerTrader power = machine.TryGetComp<CompPowerTrader>();
        if (power != null && !power.PowerOn)
        {
            failKey = "MilkCum.FM.FailNoPower";
            return false;
        }
        FuckMachineOrifice orifice = machine.ResolveOrificeFor(pawn);
        return CanUseOrifice(pawn, orifice, out failKey);
    }

    /// <param name="requireAccessibleSeal">
    /// true：全封精 + bondage 封孔直接失败（骑乘）。false：只检解剖/物理塞具，封精交给 AccessPolicy/AccessExecutor（注入可临时开口）。
    /// </param>
    public static bool CanUseOrifice(Pawn pawn, FuckMachineOrifice orifice, out string failKey, bool requireAccessibleSeal = true)
    {
        failKey = null;
        if (pawn == null)
        {
            failKey = "MilkCum.FM.FailUnavailable";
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
                failKey = "MilkCum.FM.FailNoVagina";
                return false;
            }
            if (VaginaBlocked(pawn, checkBondageSeal: requireAccessibleSeal))
            {
                failKey = "MilkCum.FM.FailVaginaBlocked";
                return false;
            }
            return true;
        }

        if (!Genital_Helper.has_anus(pawn))
        {
            failKey = "MilkCum.FM.FailNoAnus";
            return false;
        }
        if (AnusBlocked(pawn, checkBondageSeal: requireAccessibleSeal))
        {
            failKey = "MilkCum.FM.FailAnusBlocked";
            return false;
        }
        return true;
    }

    /// <param name="checkBondageSeal">
    /// true：贞操带等 bondage 封阴拦截（跳过临时开锁、开着的带锁吸精泵）。
    /// false：仅物理阴道塞。
    /// </param>
    public static bool VaginaBlocked(Pawn pawn, bool checkBondageSeal = true)
    {
        if (pawn?.apparel?.WornApparel == null) return false;
        if (DefOfs.Cumpilation_Apparel_Plug != null
            && pawn.apparel.WornApparel.Any(a => a.def == DefOfs.Cumpilation_Apparel_Plug))
            return true;
        if (!checkBondageSeal) return false;
        if (MilkCum.Milk.Permissions.BodyPortResolver.IsPortBlocked(pawn, MilkCum.Milk.Data.UnifiedBodyPort.Vagina))
            return true;
        foreach (Apparel a in pawn.apparel.WornApparel)
        {
            if (!RjwBondageHelper.ApparelBlocksVagina(a)) continue;
            if (BondageSealIgnoredForAccess(a)) continue;
            return true;
        }
        return false;
    }

    /// <param name="checkBondageSeal">
    /// true：bondage 封肛拦截（跳过临时开锁等）。false：仅 Plugged hediff / RJW anus_blocked 物理侧。
    /// </param>
    public static bool AnusBlocked(Pawn pawn, bool checkBondageSeal = true)
    {
        if (pawn == null) return false;
        HediffDef plugged = PluggedHediffUtil.Def;
        if (plugged != null && pawn.health?.hediffSet?.HasHediff(plugged) == true)
            return true;
        if (pawn.apparel?.WornApparel == null)
            return checkBondageSeal && Genital_Helper.anus_blocked(pawn);
        if (checkBondageSeal)
        {
            if (MilkCum.Milk.Permissions.BodyPortResolver.IsPortBlocked(pawn, MilkCum.Milk.Data.UnifiedBodyPort.Anus))
                return true;
            foreach (Apparel a in pawn.apparel.WornApparel)
            {
                if (a?.def is not bondage_gear_def bg || !bg.blocks_anus) continue;
                if (BondageSealIgnoredForAccess(a)) continue;
                return true;
            }
            if (Genital_Helper.anus_blocked(pawn)) return true;
        }
        return false;
    }

    /// <summary>仅临时开锁豁免；移除旧的带锁便携泵运行中豁免（12.10）。</summary>
    static bool BondageSealIgnoredForAccess(Apparel a)
    {
        if (a == null) return true;
        return RjwBondageHelper.IsTemporarilyUnlockedAny(a);
    }

    public static bool HasAnyUsableOrifice(Pawn pawn)
    {
        if (CanUseOrifice(pawn, FuckMachineOrifice.Vagina, out _)) return true;
        if (CanUseOrifice(pawn, FuckMachineOrifice.Anus, out _)) return true;
        return false;
    }
}
