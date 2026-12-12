using System;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using MilkCum.Core;
using Verse;

namespace MilkCum.Compat;

/// <summary>RJW Quirks：恋乳相关 quirk 时心情倍率只读（挤奶/吸奶 Thought 强度）。</summary>
public static class QuirksCompat
{
    static bool _resolved;
    static MethodInfo _hasQuirk;

    static void Ensure()
    {
        if (_resolved) return;
        _resolved = true;
        if (!ModsConfig.IsActive("rjw.quirks")) return;
        // 仅绑 (Pawn, string)；勿回退到 (Pawn, Quirk) 以免每帧 ArgumentException
        foreach (var typeName in new[] { "rjw.QuirkUtility", "RJW_Quirks.QuirkUtility", "rjw.Modules.Quirks.QuirkUtility" })
        {
            var t = AccessTools.TypeByName(typeName);
            if (t == null) continue;
            _hasQuirk = AccessTools.Method(t, "HasQuirk", new[] { typeof(Pawn), typeof(string) });
            if (_hasQuirk != null) break;
        }
    }

    public static bool HasLactationQuirk(Pawn pawn)
    {
        if (!EqualMilkingSettings.enableQuirksLactationBridge || pawn == null) return false;
        Ensure();
        if (_hasQuirk == null) return false;
        try
        {
            foreach (var q in new[] { "Breasts", "Lactation", "Milk", "Breastplay" })
            {
                object r = _hasQuirk.GetParameters().Length == 2
                    ? _hasQuirk.Invoke(null, new object[] { pawn, q })
                    : null;
                if (r is bool b && b) return true;
            }
        }
        catch (Exception e)
        {
            Log.WarningOnce($"[MilkCum] QuirksCompat.HasLactationQuirk failed: {e.Message}", 0x4D434606);
        }
        return false;
    }

    /// <summary>心情效果倍率：有恋乳 quirk 时轻微放大正面、缩小负面挤奶相关（调用方可选用）。</summary>
    public static float MoodFactor(Pawn pawn, bool positive)
    {
        if (!HasLactationQuirk(pawn)) return 1f;
        return positive ? 1.25f : 0.85f;
    }
}
