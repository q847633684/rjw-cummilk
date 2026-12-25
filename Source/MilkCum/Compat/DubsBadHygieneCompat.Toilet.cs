using System;
using System.Reflection;
using HarmonyLib;
using rjwex;
using Verse;
using Verse.AI;

namespace MilkCum.Compat;

/// <summary>DBH 如厕：肛塞（Plugged）时阻断 JobGiver_UseToilet。反射挂接，无 DBH DLL 引用。</summary>
public static partial class DubsBadHygieneCompat
{
    public static void ApplyToiletPlugPatches(Harmony harmony)
    {
        if (harmony == null) return;
        if (!IsDubsBadHygieneModPresent()) return;
        try
        {
            PatchToiletGiver(harmony, "JobGiver_UseToilet");
            PatchToiletGiver(harmony, "JobGiver_UseToiletUrgent");
        }
        catch (Exception ex)
        {
            Log.Warning($"[MilkCum] DBH toilet plug patch failed: {ex.Message}");
        }
    }

    static void PatchToiletGiver(Harmony harmony, string typeName)
    {
        Type giver = AccessTools.TypeByName(typeName);
        if (giver == null) return;
        MethodInfo tryGive = AccessTools.DeclaredMethod(giver, "TryGiveJob", new[] { typeof(Pawn) });
        if (tryGive == null) return;
        harmony.Patch(tryGive,
            prefix: new HarmonyMethod(typeof(DubsBadHygieneCompat), nameof(ToiletTryGiveJob_Prefix)));
    }

    public static bool ToiletTryGiveJob_Prefix(ref Job __result, Pawn pawn)
    {
        bool anusBlocked = MilkCum.Milk.Permissions.BodyPortResolver.IsPortBlocked(pawn, MilkCum.Milk.Data.UnifiedBodyPort.Anus);
        bool urethraBlocked = MilkCum.Milk.Permissions.BodyPortResolver.IsPortBlocked(pawn, MilkCum.Milk.Data.UnifiedBodyPort.Urethra);
        if (anusBlocked && urethraBlocked)
        {
            __result = null;
            return false;
        }
        if (PluggedHediffUtil.BlocksToilet(pawn))
        {
            __result = null;
            return false;
        }
        return true;
    }
}