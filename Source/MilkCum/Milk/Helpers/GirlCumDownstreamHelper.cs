using RimWorld;
using Verse;

namespace MilkCum.Milk.Helpers;

/// <summary>潮吹液下游：润滑 hediff 查询。Defs 在 Integrations/GirlCum，未加载时 no-op。</summary>
public static class GirlCumDownstreamHelper
{
    const string LubricatedDefName = "MilkCum_Lubricated";
    static HediffDef _lubricated;

    public static HediffDef LubricatedDef
    {
        get
        {
            _lubricated ??= DefDatabase<HediffDef>.GetNamedSilentFail(LubricatedDefName);
            return _lubricated;
        }
    }

    public static bool IsLubricated(Pawn pawn)
    {
        HediffDef def = LubricatedDef;
        if (def == null || pawn?.health?.hediffSet == null) return false;
        return pawn.health.hediffSet.HasHediff(def);
    }

    /// <summary>有润滑时骑乘/灌入 Rest 消耗乘子（&lt;1 更省）。</summary>
    public static float FuckMachineRestFallFactor(Pawn pawn)
        => IsLubricated(pawn) ? 0.55f : 1f;
}
