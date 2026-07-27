using System;
using System.Reflection;
using RimWorld;
using Verse;

namespace MilkCum.Fluids.Cum.Common;

/// <summary>
/// 运行时解析 <c>RJW_Menstruation.dll</c>，避免 MilkCum 对该程序集产生编译期 typeref。
/// 官方 <c>rjw.menstruation</c> 声明 <c>loadAfter TianTian.MilkCum</c>，该程序集会晚于 MilkCum 加载；
/// 若 MilkCum.dll 元数据引用 <c>RJW_Menstruation.Cum</c> 等类型，则在 <c>Assembly.GetTypes()</c>（含 Verse/CE 的程序集扫描）阶段会触发 ReflectionTypeLoadException。
/// </summary>
internal static class RjwMenstruationCoreReflection
{
    private static bool _resolved;
    private static Assembly _asm;
    private static FieldInfo _fiCumPawn;
    private static FieldInfo _fiCumVolume;
    private static PropertyInfo _piCumVolume;
    private static PropertyInfo _piCumThing;
    private static PropertyInfo _piCumFilthDef;
    private static PropertyInfo _piMenstruationProps;
    private static PropertyInfo _piCurrentVisibleStage;
    private static FieldInfo _fiCurStage;

    internal static Type HediffCompMenstruationType { get; private set; }
    internal static Type CumType { get; private set; }

    internal static void TryResolve()
    {
        if (_resolved) return;
        _resolved = true;
        try
        {
            foreach (var a in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (a.GetName().Name == "RJW_Menstruation")
                {
                    _asm = a;
                    break;
                }
            }

            if (_asm == null) return;

            HediffCompMenstruationType = _asm.GetType("RJW_Menstruation.HediffComp_Menstruation");
            CumType = _asm.GetType("RJW_Menstruation.Cum");
            if (CumType != null)
            {
                const BindingFlags inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                _fiCumPawn = CumType.GetField("pawn", inst);
                _fiCumVolume = CumType.GetField("volume", inst);
                _piCumVolume = CumType.GetProperty("Volume", inst);
                _piCumThing = CumType.GetProperty("CumThing", inst);
                _piCumFilthDef = CumType.GetProperty("FilthDef", inst);
            }

            if (HediffCompMenstruationType != null)
            {
                const BindingFlags inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                _piMenstruationProps = HediffCompMenstruationType.GetProperty("Props", BindingFlags.Instance | BindingFlags.Public);
                _piCurrentVisibleStage = HediffCompMenstruationType.GetProperty("CurrentVisibleStage", inst);
                _fiCurStage = HediffCompMenstruationType.GetField("curStage", inst);
            }
        }
        catch
        {
            // leave nulls
        }
    }

    internal static bool IsAssemblyPresent
    {
        get
        {
            TryResolve();
            return HediffCompMenstruationType != null && CumType != null;
        }
    }

    internal static HediffComp TryGetMenstruationComp(Hediff h)
    {
        TryResolve();
        if (h is not HediffWithComps hwc || HediffCompMenstruationType == null) return null;
        foreach (var c in hwc.comps)
        {
            if (c != null && HediffCompMenstruationType.IsInstanceOfType(c)) return c;
        }

        return null;
    }

    internal static float GetCumVolume(object cum)
    {
        if (cum == null) return 0f;
        TryResolve();
        try
        {
            if (_piCumVolume != null)
            {
                var v = _piCumVolume.GetValue(cum);
                if (v is float f) return f;
                if (v is double d) return (float)d;
            }

            if (_fiCumVolume != null)
            {
                var v = _fiCumVolume.GetValue(cum);
                if (v is float f) return f;
                if (v is double d) return (float)d;
            }
        }
        catch
        {
            /* ignore */
        }

        return 0f;
    }

    internal static Pawn GetCumPawn(object cum)
    {
        if (cum == null) return null;
        TryResolve();
        return _fiCumPawn?.GetValue(cum) as Pawn;
    }

    internal static Thing GetCumThing(object cum)
    {
        if (cum == null) return null;
        TryResolve();
        try
        {
            return _piCumThing?.GetValue(cum) as Thing;
        }
        catch
        {
            return null;
        }
    }

    internal static ThingDef GetCumFilthDef(object cum)
    {
        if (cum == null) return null;
        TryResolve();
        try
        {
            return _piCumFilthDef?.GetValue(cum) as ThingDef;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// 读月经 Comp 的可见阶段名（如 Ovulatory / Bleeding）；失败返回 false。
    /// 用于妹汁周期基线（ADR-013）；无编译期引用月经程序集。
    /// </summary>
    internal static bool TryGetVisibleStageName(Pawn pawn, out string stageName)
    {
        stageName = null;
        if (pawn?.health?.hediffSet?.hediffs == null) return false;
        TryResolve();
        if (HediffCompMenstruationType == null) return false;
        if (_piCurrentVisibleStage == null && _fiCurStage == null) return false;

        foreach (Hediff h in pawn.health.hediffSet.hediffs)
        {
            HediffComp comp = TryGetMenstruationComp(h);
            if (comp == null) continue;
            try
            {
                object stage = _piCurrentVisibleStage?.GetValue(comp) ?? _fiCurStage?.GetValue(comp);
                if (stage == null) continue;
                stageName = stage.ToString();
                return !string.IsNullOrEmpty(stageName);
            }
            catch
            {
                /* try next hediff */
            }
        }

        return false;
    }

    /// <summary>对应 <c>CompProperties_Menstruation.maxCumCapacity</c>（毫升基准）。</summary>
    internal static bool TryGetMaxCumCapacityMl(HediffComp menstruationComp, out float maxCumCapacity)
    {
        maxCumCapacity = 0f;
        if (menstruationComp == null) return false;
        TryResolve();
        try
        {
            var props = _piMenstruationProps?.GetValue(menstruationComp);
            if (props == null) return false;
            var f = props.GetType().GetField(
                "maxCumCapacity",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (f == null) return false;
            var v = f.GetValue(props);
            if (v is float ff)
            {
                maxCumCapacity = ff;
                return true;
            }

            if (v is double dd)
            {
                maxCumCapacity = (float)dd;
                return true;
            }
        }
        catch
        {
            /* ignore */
        }

        return false;
    }
}
