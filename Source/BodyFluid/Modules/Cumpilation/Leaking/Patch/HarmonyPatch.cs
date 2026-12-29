using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Cumpilation;
using HarmonyLib;
using RimWorld;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace Cumpilation.Leaking;

/// <summary>1.7：PawnRenderer.GetDrawParms(...) → PawnDrawParms（非 public，只能用字符串名）；pawn 字段仍为 private。</summary>
[HarmonyPatch(typeof(PawnRenderer), "GetDrawParms")]
public class Patch_GetDrawParms
{
    // OPT-05：FieldRefAccess 一次性编译字段访问，替换每渲染帧 Traverse.Create 反射。
    static readonly AccessTools.FieldRef<PawnRenderer, Pawn> _pawnRef =
        AccessTools.FieldRefAccess<PawnRenderer, Pawn>("pawn");

    public static void Postfix(PawnRenderer __instance, ref PawnDrawParms __result)
    {
        var pawn = _pawnRef(__instance);
        if (pawn != null && pawn.health?.hediffSet != null && pawn.health.hediffSet.HasHediff(DefOfs.Deflating))
        {
            __result.flags &= ~PawnRenderFlags.Clothes;
        }

        if (pawn != null)
            PawnRenderPoseVisualHelper.CacheDrawParms(pawn, __result);
    }
}
