using System.Linq;
using Cumpilation;
using RimWorld;
using rjw;
using Verse;

namespace MilkCum.RJW;

/// <summary>假阳具工位孔位。见 记忆库/要点.md。</summary>
public enum FuckMachineOrifice : byte
{
	Anus = 0,
	Vagina = 1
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
			failKey = "EM.FM.FailUnavailable";
			return false;
		}
		if (!machine.CanUse(pawn))
		{
			failKey = "EM.FM.FailAccess";
			return false;
		}
		if (machine.IsForbidden(pawn))
		{
			failKey = "EM.FM.FailForbidden";
			return false;
		}
		CompPowerTrader power = machine.TryGetComp<CompPowerTrader>();
		if (power != null && !power.PowerOn)
		{
			failKey = "EM.FM.FailNoPower";
			return false;
		}
		FuckMachineOrifice orifice = machine.ResolveOrificeFor(pawn);
		return CanUseOrifice(pawn, orifice, out failKey);
	}

	/// <param name="requireAccessibleSeal">
	/// true：全封精直接失败（骑乘）。false：只检解剖/塞具，封精交给 GenitalAccess（注入可 Prepare 临时开锁）。
	/// </param>
	public static bool CanUseOrifice(Pawn pawn, FuckMachineOrifice orifice, out string failKey, bool requireAccessibleSeal = true)
	{
		failKey = null;
		if (pawn == null)
		{
			failKey = "EM.FM.FailUnavailable";
			return false;
		}

		// 全封精（贞操带/关着的带锁吸精泵）→ 两孔都不可用（临时开锁后 WearingGenitalChastity 为 false）
		if (requireAccessibleSeal && RjwBondageHelper.WearingGenitalChastity(pawn))
		{
			failKey = "EM.FM.FailSealed";
			return false;
		}

		if (orifice == FuckMachineOrifice.Vagina)
		{
			if (!Genital_Helper.has_vagina(pawn))
			{
				failKey = "EM.FM.FailNoVagina";
				return false;
			}
			if (VaginaBlocked(pawn))
			{
				failKey = "EM.FM.FailVaginaBlocked";
				return false;
			}
			return true;
		}

		if (!Genital_Helper.has_anus(pawn))
		{
			failKey = "EM.FM.FailNoAnus";
			return false;
		}
		if (AnusBlocked(pawn))
		{
			failKey = "EM.FM.FailAnusBlocked";
			return false;
		}
		return true;
	}

	public static bool VaginaBlocked(Pawn pawn)
	{
		if (pawn?.apparel?.WornApparel == null) return false;
		if (DefOfs.Cumpilation_Apparel_Plug != null
			&& pawn.apparel.WornApparel.Any(a => a.def == DefOfs.Cumpilation_Apparel_Plug))
			return true;
		foreach (Apparel a in pawn.apparel.WornApparel)
		{
			if (a?.def is bondage_gear_def bg && bg.blocks_vagina)
				return true;
		}
		return false;
	}

	public static bool AnusBlocked(Pawn pawn)
	{
		if (pawn == null) return false;
		HediffDef plugged = DefDatabase<HediffDef>.GetNamedSilentFail("Plugged");
		if (plugged != null && pawn.health?.hediffSet?.HasHediff(plugged) == true)
			return true;
		if (pawn.apparel?.WornApparel == null) return false;
		foreach (Apparel a in pawn.apparel.WornApparel)
		{
			if (a?.def is bondage_gear_def bg && bg.blocks_anus)
				return true;
		}
		return Genital_Helper.anus_blocked(pawn);
	}

	public static bool HasAnyUsableOrifice(Pawn pawn)
	{
		if (CanUseOrifice(pawn, FuckMachineOrifice.Vagina, out _)) return true;
		if (CanUseOrifice(pawn, FuckMachineOrifice.Anus, out _)) return true;
		return false;
	}
}
