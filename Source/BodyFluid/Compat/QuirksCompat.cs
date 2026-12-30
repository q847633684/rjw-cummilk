using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Reflection;
using HarmonyLib;
using BodyFluid.Core;
using Verse;

namespace BodyFluid.Compat;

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
    /// <summary>Ensure 时一次性收集的恋乳/体液相关 QuirkDef；高频 HasLactationQuirk 只扫此表。</summary>
    static Def[] _lactationQuirkDefs = Array.Empty<Def>();

    /// <summary>优先按 defName；含旧恋乳名 + 现行体液相关 quirk（对照 rjw-quirks BaseQuirks.xml）。</summary>
    static readonly string[] PreferredDefNames =
    {
        "Breasts", "Lactation", "Milk", "Breastplay",
        "Cumslut", "Buttslut", "Messy",
        "ImpregnationFetish", "PregnancyFetish",
    };

    static readonly Dictionary<string, Def> _namedQuirkDefCache = new(StringComparer.OrdinalIgnoreCase);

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
                Log.WarningOnce($"[BodyFluid] QuirksCompat.Ensure failed: {e.Message}", 0x4D434606);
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
        if (!BodyFluidSettings.enableQuirksLactationBridge || pawn == null) return false;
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
            Log.WarningOnce($"[BodyFluid] QuirksCompat.HasLactationQuirk failed: {e.Message}", 0x4D434606);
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
            Log.WarningOnce($"[BodyFluid] QuirksCompat.BindHasQuirk failed: {e.Message}", 0x4D434607);
            return null;
        }
    }

    static bool InvokeHasQuirk(object tracker, Def def)
    {
        if (_hasQuirk != null)
            return _hasQuirk(tracker, def);
        // RISK-03：不再共享静态可变数组，改用局部数组，避免跨线程/重入串值。
        object[] args = { def };
        try
        {
            object r = _trackerHasQuirk.Invoke(tracker, args);
            return r is bool b && b;
        }
        finally
        {
            args[0] = null;
        }
    }

    /// <summary>心情效果倍率：有相关 quirk 时轻微放大正面、缩小负面挤奶相关。</summary>
    public static float MoodFactor(Pawn pawn, bool positive)
    {
        if (!HasLactationQuirk(pawn)) return 1f;
        return positive ? 1.25f : 0.85f;
    }

    /// <summary>按 defName 软查单个 quirk（Messy / Breeder / Exhibitionist / ImpregnationFetish / PregnancyFetish / SlimeLover / RobotLover / DemonLover / Endytophile 等）。</summary>
    public static bool HasNamedQuirk(Pawn pawn, string defName)
    {
        if (!BodyFluidSettings.enableQuirksLactationBridge || pawn == null || string.IsNullOrEmpty(defName))
            return false;
        Ensure();
        if (_trackerHasQuirk == null || _quirkDefType == null) return false;
        if (!_namedQuirkDefCache.TryGetValue(defName, out Def def))
        {
            def = GenDefDatabase.GetDef(_quirkDefType, defName, errorOnFail: false);
            _namedQuirkDefCache[defName] = def;
        }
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

    /// <summary>暴露癖（Exhibitionist）：透明衣/裸露/公共挤奶偏好。</summary>
    public static bool IsExhibitionist(Pawn pawn) => HasNamedQuirk(pawn, "Exhibitionist");

    /// <summary>衣着癖（Endytophile）：穿衣/紧身乳胶衣互动偏好。</summary>
    public static bool IsEndytophile(Pawn pawn) => HasNamedQuirk(pawn, "Endytophile");

    /// <summary>授精癖（ImpregnationFetish）：精液灌注/授精相关偏好。</summary>
    public static bool HasImpregnationFetish(Pawn pawn) => HasNamedQuirk(pawn, "ImpregnationFetish");

    /// <summary>孕期癖（PregnancyFetish）：孕期/胀腹/哺乳相关偏好。</summary>
    public static bool HasPregnancyFetish(Pawn pawn) => HasNamedQuirk(pawn, "PregnancyFetish");

    /// <summary>史莱姆爱好者（SlimeLover）：粘液/史莱姆系体液与乳胶互动偏好。</summary>
    public static bool IsSlimeLover(Pawn pawn) => HasNamedQuirk(pawn, "SlimeLover");

    /// <summary>机械爱好者（RobotLover）：机械挤奶机/便携泵/赛博乳胶装偏好。</summary>
    public static bool IsRobotLover(Pawn pawn) => HasNamedQuirk(pawn, "RobotLover");

    /// <summary>恶魔爱好者（DemonLover）：恶魔系种族/体液互动偏好。</summary>
    public static bool IsDemonLover(Pawn pawn) => HasNamedQuirk(pawn, "DemonLover");
}
