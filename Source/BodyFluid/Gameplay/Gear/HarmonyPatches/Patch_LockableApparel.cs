using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using BodyFluid.RJW;
using RimWorld;
using rjw;
using Verse;
using Verse.AI;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;

namespace BodyFluid.Gear;

/// <summary>让 RJW has_lock() 识别动态加锁的 Comp_LockableApparel（自动覆盖 Wear/TryDrop/InterfaceDrop/PrisonerGetDressed 等）。</summary>
[HarmonyPatch]
public static class Patch_BondageGearExtensions_HasLock
{
    static MethodBase _target;

    public static bool Prepare()
    {
        if (!RjwBondageHelper.Active) return false;
        Type t = AccessTools.TypeByName("rjw.Modules.Bondage.bondage_gear_extensions")
                 ?? AccessTools.TypeByName("rjw.bondage_gear_extensions");
        _target = t != null ? AccessTools.Method(t, "has_lock", new[] { typeof(Apparel) }) : null;
        return _target != null;
    }

    public static MethodBase TargetMethod() => _target;

    public static void Postfix(Apparel __0, ref bool __result)
    {
        if (!__result && Comp_LockableApparel.IsLockedApparel(__0))
            __result = true;
    }
}

/// <summary>让原版 Pawn_ApparelTracker.IsLocked 识别动态加锁的 Comp_LockableApparel。</summary>
[HarmonyPatch(typeof(Pawn_ApparelTracker), nameof(Pawn_ApparelTracker.IsLocked))]
public static class Patch_Pawn_ApparelTracker_IsLocked_Lockable
{
    public static void Postfix(Apparel apparel, ref bool __result)
    {
        if (!__result && Comp_LockableApparel.IsLockedApparel(apparel))
            __result = true;
    }
}

/// <summary>实体 Holokey 解锁任何匹配的 Comp_LockableApparel：销毁钥匙、脱下衣物、保留锁芯（不退还散装 Hololock）。束臂与双生互锁会拒绝开锁。</summary>
[HarmonyPatch]
public static class Patch_CompUnlockBondageGear_DoEffect_Lockable
{
    static MethodBase _target;
    static JobDef unlockJobDef;

    public static bool Prepare()
    {
        if (!RjwBondageHelper.Active) return false;
        Type t = AccessTools.TypeByName("rjw.Modules.Bondage.CompUnlockBondageGear")
                 ?? AccessTools.TypeByName("rjw.CompUnlockBondageGear");
        _target = t != null ? AccessTools.Method(t, "DoEffect", new[] { typeof(Pawn) }) : null;
        unlockJobDef = DefDatabase<JobDef>.GetNamedSilentFail("UnlockBondageGear");
        return _target != null;
    }

    public static MethodBase TargetMethod() => _target;

    public static bool Prefix(CompUnlockBondageGear __instance, Pawn p)
    {
        if (p?.apparel?.WornApparel == null || __instance?.parent == null) return true;
        Pawn actor = ResolveUnlockActor(p, __instance.parent);
        if (BodyPortResolver.IsWearingArmbinder(actor))
        {
            Messages.Message("BodyFluid.FailArmbinderHolokey".Translate(), actor, MessageTypeDefOf.RejectInput, false);
            return false;
        }
        if (BodyPortResolver.IsBlockedBySiblingMutualLock(actor, p, isEmergency: false))
        {
            Messages.Message("BodyFluid.SiblingBond.RejectUnlockOnlyYou".Translate(), p, MessageTypeDefOf.RejectInput, false);
            return false;
        }
        if (!RjwBondageHelper.TryReadPhysicalHolokey(__instance.parent, out _, out string key))
            return true;

        bool anyLockableLocked = false;
        bool hasRjwMatch = false;
        var worn = p.apparel.WornApparel;
        for (int i = 0; i < worn.Count; i++)
        {
            Apparel app = worn[i];
            if (app == null) continue;

            Comp_LockableApparel lockComp = app.TryGetComp<Comp_LockableApparel>();
            if (lockComp != null && lockComp.IsLocked)
            {
                anyLockableLocked = true;
                if (string.Equals(lockComp.LockKey, key, StringComparison.Ordinal))
                {
                    lockComp.UnlockAndRemove(actor ?? p, usedPhysicalKey: __instance.parent, dropApparel: true, allowNeuralKey: false);
                    return false;
                }
            }
            else if (RjwBondageHelper.ApparelMatchesCryptoKey(app, key))
            {
                hasRjwMatch = true;
            }
        }

        if (anyLockableLocked && !hasRjwMatch)
        {
            Messages.Message("RJW_BG_Message_WrongKey".Translate(), p, MessageTypeDefOf.NegativeEvent);
            return false;
        }
        return true;
    }

    /// <summary>DoEffect 的 pawn 是被解锁者。代开时从 UnlockBondageGear 任务找出持钥人。</summary>
    static Pawn ResolveUnlockActor(Pawn wearer, Thing key)
    {
        if (wearer == null) return null;
        if (IsUnlockJob(wearer.CurJob, key, wearer, wearer))
            return wearer;

        Map map = wearer.MapHeld;
        if (map?.mapPawns == null) return wearer;
        IReadOnlyList<Pawn> pawns = map.mapPawns.AllPawnsSpawned;
        for (int i = 0; i < pawns.Count; i++)
        {
            Pawn candidate = pawns[i];
            if (candidate == null || candidate == wearer) continue;
            if (IsUnlockJob(candidate.CurJob, key, wearer, candidate))
                return candidate;
        }
        return wearer;
    }

    static bool IsUnlockJob(Job job, Thing key, Pawn wearer, Pawn actor)
    {
        if (job == null || wearer == null || actor == null) return false;
        if (unlockJobDef != null && job.def != unlockJobDef) return false;
        if (unlockJobDef == null && job.def?.defName != "UnlockBondageGear") return false;
        if (key != null && job.targetA.Thing != null && job.targetA.Thing != key) return false;
        Thing target = job.targetB.Thing;
        if (target == null) return actor == wearer;
        if (target == wearer) return true;
        return target is Corpse corpse && corpse.InnerPawn == wearer;
    }
}

/// <summary>未穿戴的已锁或带锁芯 Comp_LockableApparel，以及导尿管 / 肛塞类装备，评分 -1e5f，防止小人自动换穿。</summary>
[HarmonyPatch(typeof(JobGiver_OptimizeApparel), nameof(JobGiver_OptimizeApparel.ApparelScoreRaw))]
public static class Patch_JobGiver_OptimizeApparel_LockableScore
{
    public static void Postfix(Pawn pawn, Apparel ap, ref float __result)
    {
        if (ap == null || ap.Wearer == pawn) return;
        Comp_LockableApparel lc = ap.TryGetComp<Comp_LockableApparel>();
        if ((lc != null && (lc.IsLocked || lc.HasLockHardware)) || IsAiAvoidedGear(ap))
            __result -= 1e5f;
    }

    /// <summary>导尿管与肛塞类装备：未穿戴时不让衣橱优化自动穿上（方案 A 第三节第 5 条）。已穿戴的不受影响。</summary>
    static bool IsAiAvoidedGear(Apparel ap)
    {
        if (ap.def is BodyFluid.Gear.anal_plug_def) return true;
        return ap.TryGetComp<BodyFluid.Fluids.Comp_Catheter>() != null;
    }
}

/// <summary>通用改装配方 BodyFluid_FitHololockCore 选料过滤：仅允许无锁芯且未上锁的可锁服装。</summary>
[HarmonyPatch(typeof(Bill), nameof(Bill.IsFixedOrAllowedIngredient), typeof(Thing))]
public static class Patch_Bill_IsFixedOrAllowedIngredient_FitHololock
{
    public static void Postfix(Bill __instance, Thing thing, ref bool __result)
    {
        if (!__result || __instance?.recipe?.defName != "BodyFluid_FitHololockCore") return;
        if (thing is not Apparel ap) return;
        Comp_LockableApparel lc = ap.TryGetComp<Comp_LockableApparel>();
        if (lc == null || lc.HasLockHardware || lc.IsLocked)
            __result = false;
    }
}

internal static class LockableBlockHelper
{
    public static bool AnyLockedFlag(Pawn pawn, Func<Apparel, CompProperties_LockableApparel, bool> predicate)
    {
        var worn = pawn?.apparel?.WornApparel;
        if (worn == null) return false;
        for (int i = 0; i < worn.Count; i++)
        {
            Apparel a = worn[i];
            Comp_LockableApparel lockComp = a?.TryGetComp<Comp_LockableApparel>();
            if (lockComp == null || !lockComp.IsLocked) continue;
            if (predicate(a, lockComp.LockProps))
                return true;
        }
        return false;
    }

    public static bool BreastsBlocked(Apparel a, CompProperties_LockableApparel p)
        => p.blocksBreastsWhenLocked;

    public static bool PenisBlocked(Apparel a, CompProperties_LockableApparel p)
        => p.blocksPenisWhenLocked;

    public static bool VaginaBlocked(Apparel a, CompProperties_LockableApparel p)
        => p.blocksVaginaWhenLocked;

    public static bool GenitalsBlocked(Apparel a, CompProperties_LockableApparel p)
        => PenisBlocked(a, p) || VaginaBlocked(a, p);
}

[HarmonyPatch]
public static class Patch_GenitalHelper_BreastsBlocked
{
    static MethodBase _target;
    public static bool Prepare()
    {
        if (!RjwBondageHelper.Active) return false;
        _target = AccessTools.Method(AccessTools.TypeByName("rjw.Genital_Helper"), "breasts_blocked", new[] { typeof(Pawn) });
        return _target != null;
    }
    public static MethodBase TargetMethod() => _target;
    public static void Postfix(Pawn pawn, ref bool __result)
    {
        if (!__result && (LockableBlockHelper.AnyLockedFlag(pawn, LockableBlockHelper.BreastsBlocked)
            || BodyPortResolver.IsPortBlocked(pawn, UnifiedBodyPort.Breasts)))
            __result = true;
    }
}

[HarmonyPatch]
public static class Patch_GenitalHelper_PenisBlocked
{
    static MethodBase _target;
    public static bool Prepare()
    {
        if (!RjwBondageHelper.Active) return false;
        _target = AccessTools.Method(AccessTools.TypeByName("rjw.Genital_Helper"), "penis_blocked", new[] { typeof(Pawn) });
        return _target != null;
    }
    public static MethodBase TargetMethod() => _target;
    public static void Postfix(Pawn pawn, ref bool __result)
    {
        if (!__result && (LockableBlockHelper.AnyLockedFlag(pawn, LockableBlockHelper.PenisBlocked)
            || BodyPortResolver.IsPortBlocked(pawn, UnifiedBodyPort.Penis)))
            __result = true;
    }
}

[HarmonyPatch]
public static class Patch_GenitalHelper_VaginaBlocked
{
    static MethodBase _target;
    public static bool Prepare()
    {
        if (!RjwBondageHelper.Active) return false;
        _target = AccessTools.Method(AccessTools.TypeByName("rjw.Genital_Helper"), "vagina_blocked", new[] { typeof(Pawn) });
        return _target != null;
    }
    public static MethodBase TargetMethod() => _target;
    public static void Postfix(Pawn pawn, ref bool __result)
    {
        if (!__result && (LockableBlockHelper.AnyLockedFlag(pawn, LockableBlockHelper.VaginaBlocked)
            || BodyPortResolver.IsPortBlocked(pawn, UnifiedBodyPort.Vagina)))
            __result = true;
    }
}

[HarmonyPatch]
public static class Patch_GenitalHelper_AnusBlocked
{
    static MethodBase _target;
    public static bool Prepare()
    {
        if (!RjwBondageHelper.Active) return false;
        _target = AccessTools.Method(AccessTools.TypeByName("rjw.Genital_Helper"), "anus_blocked", new[] { typeof(Pawn) });
        return _target != null;
    }
    public static MethodBase TargetMethod() => _target;
    public static void Postfix(Pawn pawn, ref bool __result)
    {
        if (!__result && (LockableBlockHelper.AnyLockedFlag(pawn, (_, p) => p.blocksAnusWhenLocked)
            || BodyPortResolver.IsPortBlocked(pawn, UnifiedBodyPort.Anus)))
            __result = true;
    }
}

[HarmonyPatch]
public static class Patch_GenitalHelper_GenitalsBlocked
{
    static MethodBase _target;
    public static bool Prepare()
    {
        if (!RjwBondageHelper.Active) return false;
        _target = AccessTools.Method(AccessTools.TypeByName("rjw.Genital_Helper"), "genitals_blocked", new[] { typeof(Pawn) });
        return _target != null;
    }
    public static MethodBase TargetMethod() => _target;
    public static void Postfix(Pawn pawn, ref bool __result)
    {
        if (!__result && (LockableBlockHelper.AnyLockedFlag(pawn, LockableBlockHelper.GenitalsBlocked)
            || BodyPortResolver.IsPortBlocked(pawn, UnifiedBodyPort.Genitals)))
            __result = true;
    }
}

[HarmonyPatch]
public static class Patch_GenitalHelper_OralBlocked
{
    static MethodBase _target;
    public static bool Prepare()
    {
        if (!RjwBondageHelper.Active) return false;
        _target = AccessTools.Method(AccessTools.TypeByName("rjw.Genital_Helper"), "oral_blocked", new[] { typeof(Pawn) });
        return _target != null;
    }
    public static MethodBase TargetMethod() => _target;
    public static void Postfix(Pawn pawn, ref bool __result)
    {
        if (!__result && (LockableBlockHelper.AnyLockedFlag(pawn, (_, p) => p.blocksOralWhenLocked)
            || BodyPortResolver.IsPortBlocked(pawn, UnifiedBodyPort.Head)))
            __result = true;
    }
}

[HarmonyPatch]
public static class Patch_GenitalHelper_HandsBlocked
{
    static MethodBase _target;
    public static bool Prepare()
    {
        if (!RjwBondageHelper.Active) return false;
        _target = AccessTools.Method(AccessTools.TypeByName("rjw.Genital_Helper"), "hands_blocked", new[] { typeof(Pawn) });
        return _target != null;
    }
    public static MethodBase TargetMethod() => _target;
    public static void Postfix(Pawn pawn, ref bool __result)
    {
        if (!__result && LockableBlockHelper.AnyLockedFlag(pawn, (_, p) => p.blocksHandsWhenLocked))
            __result = true;
    }
}

/// <summary>上锁且配置 givesBoundMoodletWhenLocked 的衣物触发 RJW 束缚心情（stage 0=束缚，stage 1=堵嘴，stage 2=双态）。</summary>
[HarmonyPatch]
public static class Patch_ThoughtWorker_Bound_Lockable
{
    static MethodBase _target;
    public static bool Prepare()
    {
        if (!RjwBondageHelper.Active) return false;
        _target = AccessTools.Method(AccessTools.TypeByName("rjw.ThoughtWorker_Bound"), "CurrentStateInternal", new[] { typeof(Pawn) });
        return _target != null;
    }
    public static MethodBase TargetMethod() => _target;
    public static void Postfix(Pawn p, ref ThoughtState __result)
    {
        if (__result.Active && __result.StageIndex != 1) return;
        if (!LockableBlockHelper.AnyLockedFlag(p, (_, lp) => lp.givesBoundMoodletWhenLocked)) return;
        __result = __result.Active ? ThoughtState.ActiveAtStage(2) : ThoughtState.ActiveAtStage(0);
    }
}
