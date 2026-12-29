using System;
using System.Reflection;
using BodyFluid.Core;
using RimWorld;
using Verse;

namespace BodyFluid.Compat;

/// <summary>DBH 污水管网排污反射软桥（DubsBadHygieneCompat 分部）。</summary>
public static partial class DubsBadHygieneCompat
{
    private static Type _cachedCompPipeType;
    private static PropertyInfo _cachedPipeNetProp;
    private static FieldInfo _cachedPipeNetField;
    private static MethodInfo _cachedPushSewageMethod;
    private static bool _sewageReflectionResolved;

    /// <summary>向接入 DBH 管网的马桶/淋浴/水槽推送等量污水（Sewage）；缓存反射签名，缺签名时 WarningOnce。</summary>
    public static void TryPushSewageToBuilding(Building building, float sewageAmount)
    {
        if (!BodyFluidSettings.enableDbhSewagePush || building?.AllComps == null || sewageAmount <= 0f || !IsDubsBadHygieneModPresent())
            return;
        try
        {
            ThingComp pipeComp = null;
            for (int i = 0; i < building.AllComps.Count; i++)
            {
                ThingComp comp = building.AllComps[i];
                if (comp == null) continue;
                if (_cachedCompPipeType != null)
                {
                    if (_cachedCompPipeType.IsInstanceOfType(comp)) { pipeComp = comp; break; }
                }
                else if (comp.GetType().Name.IndexOf("CompPipe", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    pipeComp = comp;
                    break;
                }
            }
            if (pipeComp == null) return;

            if (!_sewageReflectionResolved)
            {
                _sewageReflectionResolved = true;
                _cachedCompPipeType = pipeComp.GetType();
                const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
                _cachedPipeNetProp = _cachedCompPipeType.GetProperty("pipeNet", flags);
                _cachedPipeNetField = _cachedPipeNetProp == null ? _cachedCompPipeType.GetField("pipeNet", flags) : null;
                Type netType = _cachedPipeNetProp?.PropertyType ?? _cachedPipeNetField?.FieldType;
                if (netType != null)
                {
                    MethodInfo m = netType.GetMethod("PushSewage", flags);
                    if (m != null)
                    {
                        ParameterInfo[] ps = m.GetParameters();
                        if (ps.Length == 1 && ps[0].ParameterType == typeof(float))
                            _cachedPushSewageMethod = m;
                    }
                }
                if (_cachedPushSewageMethod == null)
                    Log.WarningOnce("[BodyFluid] Found DBH CompPipe but no matching pipeNet.PushSewage(float); sewage push skipped.", 78431201);
            }

            if (_cachedPushSewageMethod == null) return;
            object pipeNet = _cachedPipeNetProp != null ? _cachedPipeNetProp.GetValue(pipeComp) : _cachedPipeNetField?.GetValue(pipeComp);
            if (pipeNet == null) return;
            _cachedPushSewageMethod.Invoke(pipeNet, new object[] { sewageAmount });
        }
        catch (Exception ex)
        {
            Log.WarningOnce($"[BodyFluid] DBH sewage push failed (skipped safely): {ex.Message}", 78431202);
        }
    }
}
