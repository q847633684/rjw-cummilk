using System.Reflection;
using System.Text;
using HarmonyLib;
using RimWorld;
using Verse;

namespace BodyFluid.Lactation;

/// <summary>
/// 4.3 镇静乳剂生效期间延长收容实体越狱 MTB（×2.5），并在逃逸面板附带说明。
/// </summary>
[HarmonyPatch]
public static class Patch_ContainmentSedativeEscapeMtb
{
    static HediffDef _sedatedDef;
    static bool _defLookedUp;

    static MethodBase TargetMethod()
        => AccessTools.Method(typeof(ContainmentUtility), nameof(ContainmentUtility.InitiateEscapeMtbDays),
            new[] { typeof(Pawn), typeof(StringBuilder) });

    static bool Prepare() => ModsConfig.AnomalyActive && TargetMethod() != null;

    [HarmonyPostfix]
    static void Postfix(Pawn pawn, StringBuilder sb, ref float __result)
    {
        if (__result <= 0f || pawn?.health?.hediffSet == null) return;
        if (!_defLookedUp)
        {
            _defLookedUp = true;
            _sedatedDef = DefDatabase<HediffDef>.GetNamedSilentFail("BodyFluid_ContainmentSedated");
        }
        if (_sedatedDef == null || !pawn.health.hediffSet.HasHediff(_sedatedDef)) return;

        const float mult = 2.5f;
        __result *= mult;
        if (sb != null)
        {
            sb.AppendLineIfNotEmpty();
            sb.Append("  - " + "BodyFluid.ContainmentSedatedFactor".Translate() + ": x" + mult.ToStringPercent());
        }
    }
}
