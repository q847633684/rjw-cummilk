using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Reflection;
using HarmonyLib;
using MilkCum.Core;
using Verse;

namespace MilkCum.Compat;

/// <summary>
/// RJW Quirks（rjw.quirks）：恋乳/体液相关 quirk 时心情倍率只读。
/// 现行 API 为 <c>ThingComp_QuirkTracker.HasQuirk(QuirkDef)</c>（非旧 QuirkUtility(Pawn,string)）。
/// </summary>
public static class QuirksCompat
{
    static bool _resolved;
    static readonly object ResolveGate = new object();
    static Type _quirkDefType;
    static Type _trackerType;
    static MethodInfo _trackerHasQuirk;
    static Func<object, Def, bool> _hasQuirk;
    static readonly object[] _hasQuirkArgs = new object[1];
    /// <summary>Ensure 时一次性收集的恋乳/体液相关 QuirkDef；高频 HasLactationQuirk 只扫此表。</summary>
    static Def[] _lactationQuirkDefs = Array.Empty<Def>();

    /// <summary>优先按 defName；含旧恋乳名 + 现行体液相关 quirk。</summary>
    static readonly string[] PreferredDefNames =
    {
        "Breasts", "Lactation", "Milk", "Breastplay",
        "Cumslut", "Buttslut", "Messy",
    };

    static void Ensure()
    {
        if (_resolved) return;
        lock (ResolveGate)
        {
            if (_resolved) return;
            try
            {
                if (!ModsConfig.IsActive("rjw.quirks"))
                {
                    _resolved = true;
                    return;
                }

                _quirkDefType = AccessTools.TypeByName("RJWQuirks.QuirkDef");
                _trackerType = AccessTools.TypeByName("RJWQuirks.ThingComp_QuirkTracker");
                if (_quirkDefType == null || _trackerType == null)
                {
                    _resolved = true;
                    return;
                }

                _trackerHasQuirk = AccessTools.Method(_trackerType, "HasQuirk", new[] { _quirkDefType });
                if (_trackerHasQuirk == null)
                {
                    _resolved = true;
                    return;
                }
                _hasQuirk = BindHasQuirk(_trackerHasQuirk);

                // Def 库尚未就绪时不要把空表当成最终结果
                bool anyDef = false;
                foreach (Def _ in GenDefDatabase.GetAllDefsInDatabaseForDef(_quirkDefType))
                {
                    anyDef = true;
                    break;
                }
                if (!anyDef) return;

                BuildLactationQuirkDefs();
                _resolved = true;
            }
            catch (Exception e)
            {
                _trackerHasQuirk = null;
                _hasQuirk = null;
                _lactationQuirkDefs = Array.Empty<Def>();
                _resolved = true;
                Log.WarningOnce($"[MilkCum] QuirksCompat.Ensure failed: {e.Message}", 0x4D434606);
            }
        }
    }

    static void BuildLactationQuirkDefs()
    {
        var list = new List<Def>(PreferredDefNames.Length + 8);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (string name in PreferredDefNames)
        {
            if (!seen.Add(name)) continue;
            Def def = GenDefDatabase.GetDef(_quirkDefType, name, errorOnFail: false);
            if (def != null) list.Add(def);
        }

        // 扩展包可能另加恋乳 quirk：按 defName 子串扫一遍（仅 Ensure 时）
        foreach (Def d in GenDefDatabase.GetAllDefsInDatabaseForDef(_quirkDefType))
        {
            if (d == null || string.IsNullOrEmpty(d.defName)) continue;
            string n = d.defName;
            if (!seen.Add(n)) continue;
            if (n.IndexOf("Breast", StringComparison.OrdinalIgnoreCase) < 0
                && n.IndexOf("Lactat", StringComparison.OrdinalIgnoreCase) < 0
                && n.IndexOf("Milk", StringComparison.OrdinalIgnoreCase) < 0)
                continue;
            list.Add(d);
        }

        _lactationQuirkDefs = list.ToArray();
    }

    public static bool ApiAvailable
    {
        get
        {
            Ensure();
            return _trackerHasQuirk != null && _quirkDefType != null && _trackerType != null;
        }
    }

    public static bool HasLactationQuirk(Pawn pawn)
    {
        if (!MilkCumSettings.enableQuirksLactationBridge || pawn == null) return false;
        Ensure();
        if (_trackerHasQuirk == null || _lactationQuirkDefs.Length == 0) return false;

        try
        {
            object tracker = null;
            var comps = pawn.AllComps;
            if (comps == null) return false;
            for (int i = 0; i < comps.Count; i++)
            {
                if (_trackerType.IsInstanceOfType(comps[i]))
                {
                    tracker = comps[i];
                    break;
                }
            }
            if (tracker == null) return false;

            for (int i = 0; i < _lactationQuirkDefs.Length; i++)
            {
                if (InvokeHasQuirk(tracker, _lactationQuirkDefs[i]))
                    return true;
            }
        }
        catch (Exception e)
        {
            Log.WarningOnce($"[MilkCum] QuirksCompat.HasLactationQuirk failed: {e.Message}", 0x4D434606);
        }
        return false;
    }

    static Func<object, Def, bool> BindHasQuirk(MethodInfo method)
    {
        try
        {
            var trackerParam = Expression.Parameter(typeof(object), "tracker");
            var defParam = Expression.Parameter(typeof(Def), "def");
            var call = Expression.Call(
                Expression.Convert(trackerParam, _trackerType),
                method,
                Expression.Convert(defParam, _quirkDefType));
            return Expression.Lambda<Func<object, Def, bool>>(call, trackerParam, defParam).Compile();
        }
        catch (Exception e)
        {
            Log.WarningOnce($"[MilkCum] QuirksCompat.BindHasQuirk failed: {e.Message}", 0x4D434607);
            return null;
        }
    }

    static bool InvokeHasQuirk(object tracker, Def def)
    {
        if (_hasQuirk != null)
            return _hasQuirk(tracker, def);
        _hasQuirkArgs[0] = def;
        try
        {
            object r = _trackerHasQuirk.Invoke(tracker, _hasQuirkArgs);
            return r is bool b && b;
        }
        finally
        {
            _hasQuirkArgs[0] = null;
        }
    }

    /// <summary>心情效果倍率：有相关 quirk 时轻微放大正面、缩小负面挤奶相关。</summary>
    public static float MoodFactor(Pawn pawn, bool positive)
    {
        if (!HasLactationQuirk(pawn)) return 1f;
        return positive ? 1.25f : 0.85f;
    }

    /// <summary>按 defName 软查单个 quirk（Messy / Breeder 等）。</summary>
    public static bool HasNamedQuirk(Pawn pawn, string defName)
    {
        if (!MilkCumSettings.enableQuirksLactationBridge || pawn == null || string.IsNullOrEmpty(defName))
            return false;
        Ensure();
        if (_trackerHasQuirk == null || _quirkDefType == null) return false;
        Def def = GenDefDatabase.GetDef(_quirkDefType, defName, errorOnFail: false);
        if (def == null) return false;
        try
        {
            object tracker = null;
            var comps = pawn.AllComps;
            if (comps == null) return false;
            for (int i = 0; i < comps.Count; i++)
            {
                if (_trackerType.IsInstanceOfType(comps[i]))
                {
                    tracker = comps[i];
                    break;
                }
            }
            return tracker != null && InvokeHasQuirk(tracker, def);
        }
        catch
        {
            return false;
        }
    }
}
