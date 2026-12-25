using System.Collections.Generic;
using HarmonyLib;
using MilkCum.Milk.Data;
using MilkCum.Milk.Defs;
using MilkCum.Milk.Permissions;
using RimWorld;
using Verse;

namespace MilkCum.Milk.HarmonyPatches;

/// <summary>
/// 声明式 XML 手术总闸：一次性覆盖所有挂载 DefModExtension_SurgeryAccess 的手术与注射配方。
/// </summary>
[HarmonyPatch]
public static class Patch_SurgeryAccessGate
{
    [HarmonyPatch(typeof(Bill), nameof(Bill.PawnAllowedToStartAnew))]
    [HarmonyPostfix]
    public static void AllowBillPostfix(Bill __instance, Pawn p, ref bool __result)
    {
        if (!__result || __instance is not Bill_Medical medBill) return;
        DefModExtension_SurgeryAccess ext = medBill.recipe?.GetModExtension<DefModExtension_SurgeryAccess>();
        if (ext == null || medBill.GiverPawn == null || p == null) return;

        UnifiedBodyPort ports = ext.port != UnifiedBodyPort.None
            ? ext.port
            : BodyPortResolver.ResolvePortFromBodyPart(medBill.Part);

        var req = new AccessRequest
        {
            Actor = p,
            Target = medBill.GiverPawn,
            TargetPorts = ports,
            Intent = AccessIntent.Surgery,
            NeedsHands = true,
            BypassWillingness = true,
            CheckMedicalExclusivity = ext.isMedical
        };
        if (!AccessPolicy.Evaluate(req).Allowed)
            __result = false;
    }

    [HarmonyPatch(typeof(Recipe_Surgery), nameof(Recipe_Surgery.ApplyOnPawn))]
    [HarmonyPrefix]
    public static bool ApplyOnPawnPrefix(Recipe_Surgery __instance, Pawn pawn, BodyPartRecord part, Pawn billDoer)
    {
        if (__instance?.recipe == null || pawn == null || billDoer == null) return true;
        DefModExtension_SurgeryAccess ext = __instance.recipe.GetModExtension<DefModExtension_SurgeryAccess>();
        if (ext == null) return true;

        UnifiedBodyPort ports = ext.port != UnifiedBodyPort.None
            ? ext.port
            : BodyPortResolver.ResolvePortFromBodyPart(part);

        var req = new AccessRequest
        {
            Actor = billDoer,
            Target = pawn,
            TargetPorts = ports,
            Intent = AccessIntent.Surgery,
            NeedsHands = true,
            BypassWillingness = true,
            CheckMedicalExclusivity = ext.isMedical
        };
        var session = new AccessExecutionSession();
        if (!AccessExecutor.TryPrepareUseOrSurgery(req, session, out AccessDecision decision))
        {
            if (!decision.FailReasonKey.NullOrEmpty())
                Messages.Message(decision.FailReasonKey.Translate(), billDoer, MessageTypeDefOf.RejectInput, false);
            return false;
        }
        // ext.keepOpenAfter 为 true 时术后保持打开；false 时立刻按 Use 规则关回
        if (!ext.keepOpenAfter)
            session.KeepOpenAfter = false;
        return true;
    }
}
