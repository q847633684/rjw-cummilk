using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

/// <summary>
/// 声明式 XML 手术总闸：一次性覆盖所有挂载 DefModExtension_SurgeryAccess 的手术与注射配方。
/// 通过 Bill.PawnAllowedToStartAnew 拦截接单，并在 Bill_Medical.Notify_IterationCompleted 前后统一开门/关门。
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

    [HarmonyPatch(typeof(Bill_Medical), nameof(Bill_Medical.Notify_IterationCompleted))]
    [HarmonyPrefix]
    public static bool NotifyIterationPrefix(Bill_Medical __instance, Pawn billDoer, out AccessExecutionSession __state)
    {
        __state = null;
        if (__instance?.recipe == null || __instance.GiverPawn == null || billDoer == null) return true;
        DefModExtension_SurgeryAccess ext = __instance.recipe.GetModExtension<DefModExtension_SurgeryAccess>();
        if (ext == null) return true;

        UnifiedBodyPort ports = ext.port != UnifiedBodyPort.None
            ? ext.port
            : BodyPortResolver.ResolvePortFromBodyPart(__instance.Part);

        var req = new AccessRequest
        {
            Actor = billDoer,
            Target = __instance.GiverPawn,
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
        session.KeepOpenAfter = ext.keepOpenAfter;
        __state = session;
        return true;
    }

    [HarmonyPatch(typeof(Bill_Medical), nameof(Bill_Medical.Notify_IterationCompleted))]
    [HarmonyPostfix]
    public static void NotifyIterationPostfix(AccessExecutionSession __state)
    {
        if (__state != null)
            AccessExecutor.Restore(__state);
    }
}
