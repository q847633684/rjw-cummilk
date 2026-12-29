using System;
using System.Reflection;
using HarmonyLib;
using BodyFluid.Core;
using Verse;

namespace BodyFluid.Compat;

/// <summary>Privacy Please 软联动：挤奶/哺乳进行中按半径触发 PrivacyCheckForPawn。</summary>
public static class PrivacyPleaseCompat
{
    static bool _resolved;
    static MethodInfo _privacyCheck;

    public static bool IsActive()
    {
        Ensure();
        return _privacyCheck != null;
    }

    static void Ensure()
    {
        if (_resolved) return;
        _resolved = true;
        if (!ModsConfig.IsActive("abscon.privacy.please")
            && !ModsConfig.IsActive("Abscon.Privacy.Please"))
            return;
        var t = AccessTools.TypeByName("Privacy_Please.PrivacyUtility");
        _privacyCheck = AccessTools.Method(t, "PrivacyCheckForPawn", new[] { typeof(Pawn), typeof(float) });
    }

    /// <summary>挤奶进行中周期性调用；无 Privacy Please 时 no-op。</summary>
    public static void CheckMilkingPrivacy(Pawn milkee, float radius = 8f)
    {
        if (!BodyFluidSettings.enableMilkingPrivacyBridge || milkee == null) return;
        Ensure();
        if (_privacyCheck == null) return;
        try
        {
            _privacyCheck.Invoke(null, new object[] { milkee, radius });
        }
        catch (Exception ex)
        {
            Log.WarningOnce($"[BodyFluid] Privacy Please bridge failed: {ex.Message}", 0x4D494C4B);
        }
    }
}
