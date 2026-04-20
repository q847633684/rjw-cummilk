using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using RimWorld;
using rjw;
using UnityEngine;
using Verse;

namespace MilkCum.Fluids.Cum.Common;

/// <summary>
/// 运行时反射访问 RJW Menstruation Fluids（<c>RJW_Menstruation_Fluids.dll</c>），避免 MilkCum 对该程序集产生编译期 typeref，
/// 从而在 MF 未启用或版本不一致时仍能完成本程序集类型加载。
/// 阴道列表与 <c>HediffComp_Menstruation</c> / <c>Cum</c> 相关字段通过 <see cref="RjwMenstruationCoreReflection"/> 解析，避免对 <c>RJW_Menstruation.dll</c> 的编译期引用（见该类注释）。
/// </summary>
internal static class MenstruationFluidsReflection
{
    private static bool _resolved;
    private static Assembly _mfAsm;
    private static Type _compType;
    private static Type _fluidsCumType;
    private static FieldInfo _fiCumListAnal;
    private static FieldInfo _fiTotalCumVolAnal;
    private static MethodInfo _miSetAnalStage;
    private static FieldInfo _fcSourcePawn;
    private static FieldInfo _fcSexFluid;
    private static FieldInfo _fcFluidVolume;
    private static FieldInfo _fcFluidColor;
    private static MethodInfo _miSetVaginalCumflatedStage;
    private static FieldInfo _fiVaginalCums;
    private static FieldInfo _fiVaginalCumVolume;

    private static void TryResolve()
    {
        if (_resolved) return;
        _resolved = true;
        try
        {
            foreach (var a in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (a.GetName().Name == "RJW_Menstruation_Fluids")
                {
                    _mfAsm = a;
                    break;
                }
            }

            if (_mfAsm == null) return;

            _compType = _mfAsm.GetType("RJW_Menstruation_Fluids.HediffComp_FluidsCumComp")
                ?? _mfAsm.GetTypes().FirstOrDefault(t => t.Name == "HediffComp_FluidsCumComp");
            _fluidsCumType = _mfAsm.GetType("RJW_Menstruation_Fluids.FluidsCum")
                ?? _mfAsm.GetTypes().FirstOrDefault(t => t.Name == "FluidsCum");

            if (_compType != null)
            {
                _fiCumListAnal = _compType.GetField("cumListAnal", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                _fiTotalCumVolAnal = _compType.GetField("totalCumVolumeAnal", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                _miSetAnalStage = _compType.GetMethod("SetAnalCumflatedStage", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
            }

            if (_fluidsCumType != null)
            {
                _fcSourcePawn = _fluidsCumType.GetField("sourcePawn", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                _fcSexFluid = _fluidsCumType.GetField("sexFluid", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                _fcFluidVolume = _fluidsCumType.GetField("fluidVolume", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                _fcFluidColor = _fluidsCumType.GetField("fluidColor", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            }

            RjwMenstruationCoreReflection.TryResolve();
            var menType = RjwMenstruationCoreReflection.HediffCompMenstruationType;
            var cumType = RjwMenstruationCoreReflection.CumType;

            var cumflationHelperType = _mfAsm.GetType("RJW_Menstruation_Fluids.CumflationHelper");
            if (cumflationHelperType != null && menType != null)
            {
                const BindingFlags st = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
                _miSetVaginalCumflatedStage = cumflationHelperType.GetMethod(
                    "SetVaginalCumflatedStage",
                    st,
                    null,
                    new[] { menType },
                    null);
            }

            if (menType != null)
            {
                _fiVaginalCums = menType.GetField("cums", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            }

            if (cumType != null)
            {
                _fiVaginalCumVolume = cumType.GetField("volume", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            }
        }
        catch
        {
            // leave partial nulls
        }
    }

    public static bool IsMenstruationFluidsAssemblyPresent
    {
        get
        {
            TryResolve();
            return _mfAsm != null && _compType != null;
        }
    }

    public static bool TryGetFluidsCumComp(Hediff h, out HediffComp comp)
    {
        comp = null;
        TryResolve();
        if (h is not HediffWithComps hwc || _compType == null) return false;
        foreach (var c in hwc.comps)
        {
            if (c != null && _compType.IsInstanceOfType(c))
            {
                comp = c;
                return true;
            }
        }

        return false;
    }

    public static float TryGetL1AnalCumCapacityOrDefault(float fallback = 1f)
    {
        TryResolve();
        if (_mfAsm == null) return fallback;
        var settingsType = _mfAsm.GetType("RJW_Menstruation_Fluids.Settings");
        if (settingsType == null) return fallback;
        const BindingFlags st = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        try
        {
            var f = settingsType.GetField("L1AnalCumCapacity", st);
            if (f != null)
            {
                var v = f.GetValue(null);
                if (v is float ff) return ff;
                if (v is double dd) return (float)dd;
            }

            var p = settingsType.GetProperty("L1AnalCumCapacity", st);
            if (p != null)
            {
                var v = p.GetValue(null, null);
                if (v is float ff) return ff;
                if (v is double dd) return (float)dd;
            }
        }
        catch
        {
            /* ignore */
        }

        return fallback;
    }

    public static IEnumerable<object> EnumerateAnalCumEntries(HediffComp mfComp)
    {
        TryResolve();
        if (mfComp == null || _fiCumListAnal == null) yield break;
        var list = _fiCumListAnal.GetValue(mfComp);
        if (list is not IEnumerable en) yield break;
        foreach (object o in en)
        {
            if (o != null) yield return o;
        }
    }

    public static void ReadFluidsCumEntry(object entry, out Pawn sourcePawn, out SexFluidDef sexFluid, out float fluidVolume, out Color fluidColor)
    {
        sourcePawn = null;
        sexFluid = null;
        fluidVolume = 0f;
        fluidColor = Color.white;
        if (entry == null) return;
        TryResolve();
        try
        {
            sourcePawn = _fcSourcePawn?.GetValue(entry) as Pawn;
            sexFluid = _fcSexFluid?.GetValue(entry) as SexFluidDef;
            var fv = _fcFluidVolume?.GetValue(entry);
            if (fv is float ff) fluidVolume = ff;
            else if (fv is double dd) fluidVolume = (float)dd;
            var fc = _fcFluidColor?.GetValue(entry);
            if (fc is Color c) fluidColor = c;
        }
        catch
        {
            /* ignore */
        }
    }

    public static void SetFluidVolume(object entry, float value)
    {
        if (entry == null || _fcFluidVolume == null) return;
        try
        {
            _fcFluidVolume.SetValue(entry, value);
        }
        catch
        {
            /* ignore */
        }
    }

    public static void AddToTotalCumVolumeAnal(HediffComp mfComp, float delta)
    {
        if (mfComp == null || _fiTotalCumVolAnal == null) return;
        try
        {
            var cur = _fiTotalCumVolAnal.GetValue(mfComp);
            float v = cur is float f ? f : cur is double d ? (float)d : 0f;
            _fiTotalCumVolAnal.SetValue(mfComp, v + delta);
        }
        catch
        {
            /* ignore */
        }
    }

    public static Hediff InvokeSetAnalCumflatedStage(HediffComp mfComp)
    {
        if (mfComp == null || _miSetAnalStage == null) return null;
        try
        {
            return _miSetAnalStage.Invoke(mfComp, null) as Hediff;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>MF 中 <c>CumflationHelper.SetVaginalCumflatedStage</c>；无 MF 或未解析时返回 null。</summary>
    public static Hediff InvokeSetVaginalCumflatedStage(HediffComp comp)
    {
        if (comp == null || _miSetVaginalCumflatedStage == null) return null;
        try
        {
            return _miSetVaginalCumflatedStage.Invoke(null, new object[] { comp }) as Hediff;
        }
        catch
        {
            return null;
        }
    }

    public static object FindAnalEntryBySourcePawn(HediffComp mfComp, Pawn sourcePawn, bool highestVolume)
    {
        if (sourcePawn == null) return null;
        object best = null;
        float bestVol = -1f;
        foreach (var e in EnumerateAnalCumEntries(mfComp))
        {
            ReadFluidsCumEntry(e, out var sp, out _, out var vol, out _);
            if (sp != sourcePawn) continue;
            if (highestVolume)
            {
                if (vol > bestVol)
                {
                    bestVol = vol;
                    best = e;
                }
            }
            else
            {
                return e;
            }
        }

        return best;
    }

    public static object FindAnalEntryBySourceAndVolume(HediffComp mfComp, Pawn sourcePawn, float fluidVolume)
    {
        foreach (var e in EnumerateAnalCumEntries(mfComp))
        {
            ReadFluidsCumEntry(e, out var sp, out _, out var vol, out _);
            if (sp == sourcePawn && Mathf.Approximately(vol, fluidVolume)) return e;
        }

        return null;
    }

    public static IEnumerable<object> EnumerateVaginalCumEntries(HediffComp comp)
    {
        TryResolve();
        if (comp == null || _fiVaginalCums == null) yield break;
        if (_fiVaginalCums.GetValue(comp) is not IEnumerable en) yield break;
        foreach (object o in en)
        {
            if (o != null) yield return o;
        }
    }

    public static object FindVaginalEntryBySourcePawn(HediffComp comp, Pawn sourcePawn, bool highestVolume)
    {
        if (sourcePawn == null) return null;
        object best = null;
        float bestVol = -1f;
        foreach (object c in EnumerateVaginalCumEntries(comp))
        {
            if (RjwMenstruationCoreReflection.GetCumPawn(c) != sourcePawn) continue;
            float vol = RjwMenstruationCoreReflection.GetCumVolume(c);
            if (!highestVolume) return c;
            if (vol > bestVol)
            {
                bestVol = vol;
                best = c;
            }
        }

        return best;
    }

    public static object FindVaginalEntryBySourceAndVolume(HediffComp comp, Pawn sourcePawn, float fluidVolume)
    {
        foreach (object c in EnumerateVaginalCumEntries(comp))
        {
            if (RjwMenstruationCoreReflection.GetCumPawn(c) == sourcePawn
                && Mathf.Approximately(RjwMenstruationCoreReflection.GetCumVolume(c), fluidVolume))
            {
                return c;
            }
        }

        return null;
    }

    public static void SetVaginalCumVolume(object entry, float value)
    {
        TryResolve();
        if (entry == null || _fiVaginalCumVolume == null) return;
        try
        {
            _fiVaginalCumVolume.SetValue(entry, Mathf.Max(0f, value));
        }
        catch
        {
            /* ignore */
        }
    }

    public static void ReduceVaginalCumVolume(object entry, float amount)
    {
        if (entry == null) return;
        SetVaginalCumVolume(entry, RjwMenstruationCoreReflection.GetCumVolume(entry) - amount);
    }
}
