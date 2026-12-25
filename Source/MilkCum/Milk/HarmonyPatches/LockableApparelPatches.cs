using System;
using System.Reflection;
using HarmonyLib;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Data;
using MilkCum.Milk.Permissions;
using MilkCum.RJW;
using RimWorld;
using rjw;
using Verse;

namespace MilkCum.Milk.HarmonyPatches;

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

/// <summary>合并原 Patch_NanoBodysuitHolokey：实体 Holokey 解锁任何匹配的 Comp_LockableApparel，销毁钥匙并退还 1 枚干净 Hololock。</summary>
[HarmonyPatch]
public static class Patch_CompUnlockBondageGear_DoEffect_Lockable
{
    static MethodBase _target;

    public static bool Prepare()
    {
        if (!RjwBondageHelper.Active) return false;
        Type t = AccessTools.TypeByName("rjw.Modules.Bondage.CompUnlockBondageGear")
                 ?? AccessTools.TypeByName("rjw.CompUnlockBondageGear");
        _target = t != null ? AccessTools.Method(t, "DoEffect", new[] { typeof(Pawn) }) : null;
        return _target != null;
    }

    public static MethodBase TargetMethod() => _target;

    public static bool Prefix(CompUnlockBondageGear __instance, Pawn p)
    {
        if (p?.apparel?.WornApparel == null || __instance?.parent == null) return true;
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
                    lockComp.UnlockAndReturnLock(p, usedPhysicalKey: __instance.parent, dropApparel: false);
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
}

/// <summary>未穿戴的已锁 Comp_LockableApparel，以及导尿管 / 肛塞类装备，评分 -1e5f，防止小人自动换穿。</summary>
[HarmonyPatch(typeof(JobGiver_OptimizeApparel), nameof(JobGiver_OptimizeApparel.ApparelScoreRaw))]
public static class Patch_JobGiver_OptimizeApparel_LockableScore
{
    public static void Postfix(Pawn pawn, Apparel ap, ref float __result)
    {
        if (ap == null || ap.Wearer == pawn) return;
        if (Comp_LockableApparel.IsLockedApparel(ap) || IsAiAvoidedGear(ap))
            __result -= 1e5f;
    }

    /// <summary>导尿管与肛塞类装备：未穿戴时不让衣橱优化自动穿上（方案 A 第三节第 5 条）。已穿戴的不受影响。</summary>
    static bool IsAiAvoidedGear(Apparel ap)
    {
        if (ap.def is rjwex.anal_plug_def) return true;
        return ap.TryGetComp<MilkCum.Milk.Fluids.Comp_Catheter>() != null;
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
            if (RjwBondageHelper.IsTemporarilyUnlockedAny(a)) continue;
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
