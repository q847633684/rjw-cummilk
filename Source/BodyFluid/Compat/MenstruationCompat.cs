using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Reflection;
using HarmonyLib;
using BodyFluid.Core;
using BodyFluid.RJW;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Compat;

/// <summary>
/// RJW Menstruation / Menstruation Fluids 软桥：周期流速、挤奶乳头进度、漏奶图双池、清洗阴道封堵（浮菜单+FailOn）。
/// 未装模组 no-op；不写对方存档字段以外的状态。边界见 记忆库/兼容.md「月经两套精液」。
/// </summary>
public static class MenstruationCompat
{
    static bool _resolved;
    static bool? _isFluidsOverridingCumpilation;
    static MethodInfo _getFirstComp;
    static FieldInfo _curStageField;
    static Func<Pawn, object> _getFirstCompDelegate;
    static Func<object, int> _curStageGetter;
    static Dictionary<int, float> _stageFlow;
    static MethodInfo _getBreastComp;
    static MethodInfo _adjustNippleProgress;
    static FieldInfo _maxNippleIncrementFactor;

    // 真实医学解剖 X 光可视化只读属性缓存
    static bool _visResolved;
    static PropertyInfo _pTotalCum;
    static PropertyInfo _pTotalFertCum;
    static PropertyInfo _pCumCapacity;
    static PropertyInfo _pTotalCumPercent;
    static PropertyInfo _pGetCumColor;
    static PropertyInfo _pOvulationChance;
    static PropertyInfo _pImplantChance;
    static PropertyInfo _pEggHealth;
    static PropertyInfo _pStageLabel;
    static FieldInfo _fEggStack;
    static PropertyInfo _pStageProgress;
    static FieldInfo _fCurStageTicks;
    static PropertyInfo _pCurStageIntervalTicks;
    static PropertyInfo _pIsDangerDay;
    static PropertyInfo _pIsEggFertilizing;
    static PropertyInfo _pEggFertilizedTime;
    static PropertyInfo _pGetNumOfEggs;
    static PropertyInfo _pStageDesc;
    static PropertyInfo _pFertilizingInfo;
    static PropertyInfo _pGetCumsInfo;
    static MethodInfo _mGetFertilityChance;
    static FieldInfo _fDoCleanWomb;
    static MethodInfo _mToggleWombWindow;

    // OPT-05：放气/漏精路径（60Hz 热路径）的反射一次性解析缓存。
    static bool _drainResolved;
    static MethodInfo _getMenstruationComps;
    static Type _menstruationCumType;
    static readonly Dictionary<Type, MethodInfo> _cumOutByCompType = new();

    static bool ResolveDrainReflection()
    {
        if (_drainResolved) return _getMenstruationComps != null && _menstruationCumType != null;
        _drainResolved = true;
        var util = AccessTools.TypeByName("RJW_Menstruation.MenstruationUtility");
        _getMenstruationComps = AccessTools.Method(util, "GetMenstruationComps", new[] { typeof(Pawn) });
        _menstruationCumType = AccessTools.TypeByName("RJW_Menstruation.Cum");
        return _getMenstruationComps != null && _menstruationCumType != null;
    }

    static void Ensure()
    {
        if (_resolved) return;
        _resolved = true;
        if (!ModsConfig.IsActive("rjw.menstruation")) return;

        var util = AccessTools.TypeByName("RJW_Menstruation.MenstruationUtility");
        _getFirstComp = AccessTools.Method(util, "GetFirstMenstruationComp", new[] { typeof(Pawn) });
        var compType = AccessTools.TypeByName("RJW_Menstruation.HediffComp_Menstruation");
        _curStageField = AccessTools.Field(compType, "curStage");
        BindMenstruationFlowAccessors(compType);

        // 1.7+：GetBreastComp 在 Utility；旧版曾在 MenstruationUtility。
        var breastHost = AccessTools.TypeByName("RJW_Menstruation.Utility") ?? util;
        _getBreastComp = AccessTools.Method(breastHost, "GetBreastComp", new[] { typeof(Pawn) })
            ?? AccessTools.Method(util, "GetBreastComp", new[] { typeof(Pawn) });
        var breastCompType = AccessTools.TypeByName("RJW_Menstruation.HediffComp_Breast");
        _adjustNippleProgress = AccessTools.Method(breastCompType, "AdjustNippleProgress", new[] { typeof(float) });
        var configs = AccessTools.TypeByName("RJW_Menstruation.Configurations");
        _maxNippleIncrementFactor = AccessTools.Field(configs, "MaxNippleIncrementFactor");
    }

    public static bool MenstruationLoaded
    {
        get
        {
            Ensure();
            return _getFirstComp != null || _getBreastComp != null;
        }
    }

    /// <summary>
    /// 当 eltoro.rjw.menstruation.fluids 激活并加载其 Cumpilation_Integration（CumpilationSettingsOverride）接管
    /// Cumpilation 开关时为 true，供 BodyFluidSettings 防污染落盘与 UI 提示条显示。
    /// </summary>
    public static bool IsFluidsOverridingCumpilation
    {
        get
        {
            if (!_isFluidsOverridingCumpilation.HasValue)
            {
                bool fluidsActive = ModsConfig.IsActive("eltoro.rjw.menstruation.fluids");
                if (!fluidsActive)
                {
                    _isFluidsOverridingCumpilation = false;
                }
                else
                {
                    // Fluids 1.7 通过 LoadFolders 在 IfModActive="vegapnk.cumpilation" 时加载 CumpilationSettingsOverride，
                    // 若程序集尚未或已加载该类，或同时启用了 vegapnk.cumpilation 空壳，均视为接管 Cumpilation 开关。
                    _isFluidsOverridingCumpilation =
                        AccessTools.TypeByName("Cumpilation_Integration.CumpilationSettingsOverride") != null
                        || ModsConfig.IsActive("vegapnk.cumpilation");
                }
            }
            return _isFluidsOverridingCumpilation.Value;
        }
    }

    static void BindMenstruationFlowAccessors(Type compType)
    {
        if (_getFirstComp == null || _curStageField == null || compType == null) return;
        try
        {
            var pawnParam = Expression.Parameter(typeof(Pawn), "pawn");
            var call = Expression.Call(_getFirstComp, pawnParam);
            var asObject = Expression.Convert(call, typeof(object));
            _getFirstCompDelegate = Expression.Lambda<Func<Pawn, object>>(asObject, pawnParam).Compile();

            if (!_curStageField.FieldType.IsEnum) return;
            var compParam = Expression.Parameter(typeof(object), "comp");
            var typed = Expression.Convert(compParam, compType);
            var field = Expression.Field(typed, _curStageField);
            var asInt = Expression.Convert(field, typeof(int));
            _curStageGetter = Expression.Lambda<Func<object, int>>(asInt, compParam).Compile();

            _stageFlow = new Dictionary<int, float>();
            foreach (object value in Enum.GetValues(_curStageField.FieldType))
            {
                string name = Enum.GetName(_curStageField.FieldType, value);
                float flow = name switch
                {
                    "Follicular" => 0.97f,
                    "Ovulatory" => 0.94f,
                    "Luteal" => 0.96f,
                    "Bleeding" => 1.00f,
                    "Pregnant" => 0.90f,
                    "Recover" => 1.00f,
                    _ => 1f
                };
                _stageFlow[Convert.ToInt32(value)] = flow;
            }
        }
        catch (Exception ex)
        {
            _getFirstCompDelegate = null;
            _curStageGetter = null;
            _stageFlow = null;
            Log.WarningOnce($"[BodyFluid] Menstruation flow bridge bind failed: {ex.Message}", 0x4D454E52);
        }
    }

    /// <summary>月经模组软反射快照（零硬引用；未装 rjw_menstruation 时 Available=false）。</summary>
    public struct MenstruationVisualSnapshot
    {
        public bool Available;
        public string StageName;
        public string StageLabel;
        public float TotalCumMl;
        public float FertileCumMl;
        public float CumCapacityMl;
        public float TotalCumPercent;
        public Color MixtureColor;
        public float OvulationChance;
        public float ImplantChance;
        public float EggHealth;
        public int EggStack;
        public bool IsOvulating;
        public bool IsBleeding;
        public float StageProgress01;
        public int CurStageTicks;
        public int CurStageIntervalTicks;
        public bool IsDangerDay;
        public bool IsEggFertilizing;
        public int EggFertilizedTime;
        public int NumOfEggs;
        public string StageDesc;
        public string FertilizingInfo;
        public float FertilityChance;
        public bool DoCleanWomb;
        public List<string> CumsInfoLines;
        public int BirthHumanCount;
        public int BirthAnimalCount;
        public int BirthEggCount;
    }

    static void EnsureVisualProps()
    {
        if (_visResolved) return;
        _visResolved = true;
        Ensure();
        var compType = AccessTools.TypeByName("RJW_Menstruation.HediffComp_Menstruation");
        if (compType == null) return;
        _pTotalCum = AccessTools.Property(compType, "TotalCum");
        _pTotalFertCum = AccessTools.Property(compType, "TotalFertCum");
        _pCumCapacity = AccessTools.Property(compType, "CumCapacity");
        _pTotalCumPercent = AccessTools.Property(compType, "TotalCumPercent");
        _pGetCumColor = AccessTools.Property(compType, "GetCumMixtureColor");
        _pOvulationChance = AccessTools.Property(compType, "OvulationChance");
        _pImplantChance = AccessTools.Property(compType, "ImplantChance");
        _pEggHealth = AccessTools.Property(compType, "EggHealth");
        _pStageLabel = AccessTools.Property(compType, "GetCurStageLabel");
        _fEggStack = AccessTools.Field(compType, "eggstack");
        _pStageProgress = AccessTools.Property(compType, "StageProgress");
        _fCurStageTicks = AccessTools.Field(compType, "curStageTicks");
        _pCurStageIntervalTicks = AccessTools.Property(compType, "CurStageIntervalTicks");
        _pIsDangerDay = AccessTools.Property(compType, "IsDangerDay");
        _pIsEggFertilizing = AccessTools.Property(compType, "IsEggFertilizing");
        _pEggFertilizedTime = AccessTools.Property(compType, "EggFertilizedTime");
        _pGetNumOfEggs = AccessTools.Property(compType, "GetNumOfEggs");
        _pStageDesc = AccessTools.Property(compType, "GetCurStageDesc");
        _pFertilizingInfo = AccessTools.Property(compType, "GetFertilizingInfo");
        _pGetCumsInfo = AccessTools.Property(compType, "GetCumsInfo");
        _mGetFertilityChance = AccessTools.Method(compType, "GetFertilityChance");
        _fDoCleanWomb = AccessTools.Field(compType, "DoCleanWomb");
        var dialogType = AccessTools.TypeByName("RJW_Menstruation.Dialog_WombStatus");
        _mToggleWombWindow = dialogType != null
            ? AccessTools.Method(dialogType, "ToggleWindow", new[] { typeof(Pawn), compType })
            : null;
    }

    public static bool TryToggleWombWindow(Pawn pawn)
    {
        if (pawn == null || !ModsConfig.IsActive("rjw.menstruation")) return false;
        EnsureVisualProps();
        if (_getFirstComp == null || _mToggleWombWindow == null) return false;
        try
        {
            object comp = _getFirstCompDelegate != null
                ? _getFirstCompDelegate(pawn)
                : _getFirstComp.Invoke(null, new object[] { pawn });
            if (comp == null) return false;
            _mToggleWombWindow.Invoke(null, new object[] { pawn, comp });
            return true;
        }
        catch (Exception ex)
        {
            Log.WarningOnce($"[BodyFluid] Menstruation ToggleWindow failed: {ex.Message}", 0x4D454E61);
            return false;
        }
    }

    public static bool TryToggleCleanWomb(Pawn pawn)
    {
        if (pawn == null || !ModsConfig.IsActive("rjw.menstruation")) return false;
        if (BodyFluid.Lactation.BodyPortResolver.IsPortBlocked(pawn, BodyFluid.Data.UnifiedBodyPort.Genitals))
        {
            Messages.Message("BodyFluid.MenstruationWashBlocked".Translate(), pawn, MessageTypeDefOf.RejectInput, false);
            return false;
        }
        EnsureVisualProps();
        if (_getFirstComp == null || _fDoCleanWomb == null) return false;
        try
        {
            object comp = _getFirstCompDelegate != null
                ? _getFirstCompDelegate(pawn)
                : _getFirstComp.Invoke(null, new object[] { pawn });
            if (comp == null) return false;
            bool cur = Convert.ToBoolean(_fDoCleanWomb.GetValue(comp));
            _fDoCleanWomb.SetValue(comp, !cur);
            return true;
        }
        catch (Exception ex)
        {
            Log.WarningOnce($"[BodyFluid] Menstruation DoCleanWomb toggle failed: {ex.Message}", 0x4D454E62);
            return false;
        }
    }

    public static MenstruationVisualSnapshot ReadVisualSnapshot(Pawn pawn)
    {
        MenstruationVisualSnapshot snap = default;
        if (pawn == null || !ModsConfig.IsActive("rjw.menstruation")) return snap;
        EnsureVisualProps();
        if (_getFirstComp == null) return snap;
        try
        {
            object comp = _getFirstCompDelegate != null
                ? _getFirstCompDelegate(pawn)
                : _getFirstComp.Invoke(null, new object[] { pawn });
            if (comp == null) return snap;

            snap.Available = true;
            if (_curStageField != null)
            {
                object stVal = _curStageField.GetValue(comp);
                snap.StageName = stVal?.ToString() ?? "";
            }
            if (_pStageLabel != null)
                snap.StageLabel = _pStageLabel.GetValue(comp, null) as string ?? snap.StageName;
            else
                snap.StageLabel = snap.StageName;

            if (_pTotalCum != null) snap.TotalCumMl = Convert.ToSingle(_pTotalCum.GetValue(comp, null));
            if (_pTotalFertCum != null) snap.FertileCumMl = Convert.ToSingle(_pTotalFertCum.GetValue(comp, null));
            if (_pCumCapacity != null) snap.CumCapacityMl = Convert.ToSingle(_pCumCapacity.GetValue(comp, null));
            if (_pTotalCumPercent != null) snap.TotalCumPercent = Mathf.Clamp01(Convert.ToSingle(_pTotalCumPercent.GetValue(comp, null)));
            if (_pGetCumColor != null && _pGetCumColor.GetValue(comp, null) is Color col)
                snap.MixtureColor = col;
            else
                snap.MixtureColor = new Color(0.95f, 0.94f, 0.88f, 0.92f);

            if (_pOvulationChance != null) snap.OvulationChance = Mathf.Clamp01(Convert.ToSingle(_pOvulationChance.GetValue(comp, null)));
            if (_pImplantChance != null) snap.ImplantChance = Mathf.Clamp01(Convert.ToSingle(_pImplantChance.GetValue(comp, null)));
            if (_pEggHealth != null) snap.EggHealth = Mathf.Clamp01(Convert.ToSingle(_pEggHealth.GetValue(comp, null)));
            if (_fEggStack != null) snap.EggStack = Convert.ToInt32(_fEggStack.GetValue(comp));
            if (_pStageProgress != null) snap.StageProgress01 = Mathf.Clamp01(Convert.ToSingle(_pStageProgress.GetValue(comp, null)));
            if (_fCurStageTicks != null) snap.CurStageTicks = Convert.ToInt32(_fCurStageTicks.GetValue(comp));
            if (_pCurStageIntervalTicks != null) snap.CurStageIntervalTicks = Convert.ToInt32(_pCurStageIntervalTicks.GetValue(comp, null));
            if (_pIsDangerDay != null) snap.IsDangerDay = Convert.ToBoolean(_pIsDangerDay.GetValue(comp, null));
            if (_pIsEggFertilizing != null) snap.IsEggFertilizing = Convert.ToBoolean(_pIsEggFertilizing.GetValue(comp, null));
            if (_pEggFertilizedTime != null) snap.EggFertilizedTime = Convert.ToInt32(_pEggFertilizedTime.GetValue(comp, null));
            if (_pGetNumOfEggs != null) snap.NumOfEggs = Convert.ToInt32(_pGetNumOfEggs.GetValue(comp, null));
            if (snap.NumOfEggs > snap.EggStack) snap.EggStack = snap.NumOfEggs;
            if (_pStageDesc != null) snap.StageDesc = _pStageDesc.GetValue(comp, null) as string;
            if (_pFertilizingInfo != null) snap.FertilizingInfo = _pFertilizingInfo.GetValue(comp, null) as string;
            if (_mGetFertilityChance != null) snap.FertilityChance = Mathf.Clamp01(Convert.ToSingle(_mGetFertilityChance.Invoke(comp, null)));
            if (_fDoCleanWomb != null) snap.DoCleanWomb = Convert.ToBoolean(_fDoCleanWomb.GetValue(comp));
            if (_pGetCumsInfo != null && _pGetCumsInfo.GetValue(comp, null) is System.Collections.IEnumerable lines)
            {
                var list = new List<string>(6);
                foreach (object item in lines)
                {
                    if (item is string str && !string.IsNullOrEmpty(str))
                    {
                        list.Add(str);
                        if (list.Count >= 6) break;
                    }
                }
                if (list.Count > 0) snap.CumsInfoLines = list;
            }

            snap.IsBleeding = string.Equals(snap.StageName, "Bleeding", StringComparison.OrdinalIgnoreCase);
            snap.IsOvulating = string.Equals(snap.StageName, "Ovulatory", StringComparison.OrdinalIgnoreCase) || snap.EggStack > 0;
            if (pawn.records != null)
            {
                try { snap.BirthHumanCount = Mathf.RoundToInt(pawn.records.GetValue(rjw.xxx.CountOfBirthHuman)); } catch { }
                try { snap.BirthAnimalCount = Mathf.RoundToInt(pawn.records.GetValue(rjw.xxx.CountOfBirthAnimal)); } catch { }
                try { snap.BirthEggCount = Mathf.RoundToInt(pawn.records.GetValue(rjw.xxx.CountOfBirthEgg)); } catch { }
            }
        }
        catch (Exception ex)
        {
            Log.WarningOnce($"[BodyFluid] Menstruation visual snapshot failed: {ex.Message}", 0x4D454E59);
        }
        return snap;
    }

    /// <summary>流速倍率：雌激素或孕激素偏高时略降，激素回落时回到基准。无模组或关闭时 1。</summary>
    public static float GetFlowMultiplier(Pawn pawn)
    {
        if (!BodyFluidSettings.enableMenstruationFlowBridge || pawn == null) return 1f;
        Ensure();
        if (_getFirstComp == null || _curStageField == null) return 1f;
        try
        {
            object comp = _getFirstCompDelegate != null
                ? _getFirstCompDelegate(pawn)
                : _getFirstComp.Invoke(null, new object[] { pawn });
            if (comp == null) return 1f;
            if (_curStageGetter != null && _stageFlow != null)
            {
                int stage = _curStageGetter(comp);
                float mapped = _stageFlow.TryGetValue(stage, out float found) ? found : 1f;
                return Mathf.Clamp(mapped, 0.85f, 1.2f);
            }
            object stageValue = _curStageField.GetValue(comp);
            if (stageValue == null) return 1f;
            float m = stageValue.ToString() switch
            {
                "Follicular" => 0.97f,
                "Ovulatory" => 0.94f,
                "Luteal" => 0.96f,
                "Bleeding" => 1.00f,
                "Pregnant" => 0.90f,
                "Recover" => 1.00f,
                _ => 1f
            };
            return Mathf.Clamp(m, 0.85f, 1.2f);
        }
        catch (Exception ex)
        {
            Log.WarningOnce($"[BodyFluid] Menstruation flow bridge failed: {ex.Message}", 0x4D454E53);
            return 1f;
        }
    }

    /// <summary>
    /// 挤奶完成：推进月经模组乳头进度（对齐旧 MilkModule 对 Gathered 的 Postfix）。
    /// amountScale：自行挤奶可用 1；工单挤奶略小。
    /// </summary>
    public static void NotifyGathered(Pawn milked, float amountScale = 1f)
    {
        if (!BodyFluidSettings.enableMenstruationMilkBridge || milked == null) return;
        Ensure();
        if (_getBreastComp == null || _adjustNippleProgress == null) return;
        try
        {
            object breast = _getBreastComp.Invoke(null, new object[] { milked });
            if (breast == null) return;
            float factor = 1f;
            if (_maxNippleIncrementFactor != null)
                factor = Convert.ToSingle(_maxNippleIncrementFactor.GetValue(null));
            float delta = Rand.Range(0f, 0.005f) * Mathf.Max(0.1f, factor) * Mathf.Clamp(amountScale, 0.1f, 2f);
            _adjustNippleProgress.Invoke(breast, new object[] { delta });
        }
        catch (Exception ex)
        {
            Log.WarningOnce($"[BodyFluid] Menstruation nipple bridge failed: {ex.Message}", 0x4D454E54);
        }
    }

    /// <summary>挂 Fluids 漏奶图 + 清洗阴道封堵 + cums↔Cumflation 轻度同步。</summary>
    public static void ApplyPatches(Harmony harmony)
    {
        ApplyFluidsMilkFullnessPatch(harmony);
        ApplyVaginaWashingSealPatch(harmony);
        ApplyCumflationSyncPatches(harmony);
    }

    static void ApplyCumflationSyncPatches(Harmony harmony)
    {
        if (!ModsConfig.IsActive("rjw.menstruation")) return;
        try
        {
            var compType = AccessTools.TypeByName("RJW_Menstruation.HediffComp_Menstruation");
            var cumType = AccessTools.TypeByName("RJW_Menstruation.Cum");
            var cumOutForce = compType != null && cumType != null
                ? AccessTools.Method(compType, "CumOut", new[] { cumType, typeof(float) })
                : null;
            if (cumOutForce != null)
                harmony.Patch(cumOutForce, postfix: new HarmonyMethod(typeof(MenstruationCompat), nameof(CumOut_Force_Postfix)));
            else
                Log.WarningOnce("[BodyFluid] HediffComp_Menstruation.CumOut(Cum,float) not found; wash→Cumflation sync skipped.", 0x5741534B);
        }
        catch (Exception ex)
        {
            Log.WarningOnce($"[BodyFluid] Menstruation cums↔Cumflation sync bridge failed: {ex.Message}", 0x5741534C);
        }
    }

    /// <summary>放气→cums 路径调 CumOut 时置位，避免 CumOut_Force_Postfix 再扣 Cumflation。</summary>
    [ThreadStatic]
    static bool _suppressCumOutSync;

    /// <summary>清洗等强制 CumOut(Cum, float) 后，按实际排出量消退已有 Cumflation（不创建）；使用位置参数 __1 避免外部 Mod 形参改名。</summary>
    public static void CumOut_Force_Postfix(HediffComp __instance, float __1, float __result)
    {
        if (_suppressCumOutSync) return;
        if (!BodyFluidSettings.enableMenstruationWashCumflationDrain) return;
        Pawn pawn = __instance?.parent?.pawn;
        if (pawn == null || __1 <= 0f || __result <= 0f) return;
        try
        {
            var hed = Cumpilation.Cumflation.CumflationUtility.TryGetCumflationHediff(pawn);
            if (hed == null || hed.Severity <= 0f) return;
            float drain = Mathf.Clamp(__1, 0.05f, 1f) * 0.35f;
            hed.Severity = Mathf.Max(0f, hed.Severity - drain);
            if (hed.Severity <= 0.001f)
                pawn.health.RemoveHediff(hed);
        }
        catch (Exception ex)
        {
            Log.WarningOnce($"[BodyFluid] wash→Cumflation drain failed: {ex.Message}", 0x5741534D);
        }
    }

    /// <summary>Cumflation 减轻时轻度强制排出宫腔 cums（放气/漏精调用）。</summary>
    public static void NotifyCumflationSeverityReduced(Pawn pawn, float severityDelta)
    {
        if (!BodyFluidSettings.enableDeflateDrainMenstrualCums || pawn == null || severityDelta <= 0f) return;
        if (!ModsConfig.IsActive("rjw.menstruation")) return;
        // OPT-05：反射一次性解析（60Hz 热路径不再逐调用 TypeByName/Method）。
        if (!ResolveDrainReflection()) return;
        _suppressCumOutSync = true;
        try
        {
            float portion = Mathf.Clamp(severityDelta * 2.5f, 0.02f, 0.15f);
            if (_getMenstruationComps.Invoke(null, new object[] { pawn }) is not System.Collections.IEnumerable all) return;
            foreach (object c in all)
            {
                if (c == null) continue;
                Type compType = c.GetType();
                if (!_cumOutByCompType.TryGetValue(compType, out MethodInfo cumOut))
                {
                    cumOut = AccessTools.Method(compType, "CumOut", new[] { _menstruationCumType, typeof(float) });
                    _cumOutByCompType[compType] = cumOut;
                }
                cumOut?.Invoke(c, new object[] { null, portion });
            }
        }
        catch (Exception ex)
        {
            Log.WarningOnce($"[BodyFluid] deflate→cums drain failed: {ex.Message}", 0x5741534E);
        }
        finally
        {
            _suppressCumOutSync = false;
        }
    }

    /// <summary>贞操 / 阴道塞 / 关着的带锁吸阴泵（及同类 blocks_vagina）。</summary>
    public static bool IsVaginaWashBlocked(Pawn pawn)
    {
        if (pawn == null) return false;
        if (FuckMachineAccess.VaginaBlocked(pawn, checkBondageSeal: true)) return true;
        if (RjwBondageHelper.WearingVaginaChastity(pawn)) return true;
        return false;
    }

    static void ApplyFluidsMilkFullnessPatch(Harmony harmony)
    {
        if (!ModsConfig.IsActive("eltoro.rjw.menstruation.fluids")) return;
        try
        {
            var t = AccessTools.TypeByName("RJW_Menstruation_Fluids.Patch_Utility_DrawBreastIcon_MilkLeakOverlay");
            var m = t != null ? AccessTools.Method(t, "MilkFullness", new[] { typeof(Pawn) }) : null;
            if (m == null)
            {
                Log.WarningOnce("[BodyFluid] Menstruation Fluids MilkFullness not found; milk drip overlay may ignore dual pools.", 0x464C5544);
                return;
            }
            harmony.Patch(m, prefix: new HarmonyMethod(typeof(MenstruationCompat), nameof(MilkFullness_Prefix)));
        }
        catch (Exception ex)
        {
            Log.WarningOnce($"[BodyFluid] Menstruation Fluids bridge failed: {ex.Message}", 0x464C5545);
        }
    }

    /// <summary>有双池时返回 0～1 合计满度（含 Charge 池当量容量），跳过对方算法。视觉仍只读池。</summary>
    public static bool MilkFullness_Prefix(Pawn pawn, ref float __result)
    {
        if (!BodyFluidSettings.enableMenstruationFluidsBridge || pawn == null) return true;
        var milk = pawn.Comp_BodyFluidMilkable();
        if (milk == null || !pawn.IsLactating()) return true;
        __result = milk.GetCombinedFill01();
        return false;
    }

    static void ApplyVaginaWashingSealPatch(Harmony harmony)
    {
        if (!ModsConfig.IsActive("rjw.menstruation")) return;
        try
        {
            var driver = AccessTools.TypeByName("RJW_Menstruation.JobDriver_VaginaWashing");
            var makeToils = driver != null ? AccessTools.Method(driver, "MakeNewToils") : null;
            if (makeToils != null)
                harmony.Patch(makeToils, postfix: new HarmonyMethod(typeof(MenstruationCompat), nameof(VaginaWashing_MakeNewToils_Postfix)));
            else
                Log.WarningOnce("[BodyFluid] JobDriver_VaginaWashing.MakeNewToils not found; wash seal FailOn skipped.", 0x57415348);

            var menu = AccessTools.TypeByName("RJW_Menstruation.FloatMenuOptionVaginalWashing");
            var getOpt = menu != null
                ? AccessTools.Method(menu, "GetSingleOptionFor", new[] { typeof(Pawn), typeof(FloatMenuContext) })
                : null;
            if (getOpt != null)
                harmony.Patch(getOpt, postfix: new HarmonyMethod(typeof(MenstruationCompat), nameof(VaginaWashing_GetSingleOptionFor_Postfix)));
            else
                Log.WarningOnce("[BodyFluid] FloatMenuOptionVaginalWashing.GetSingleOptionFor not found; wash menu greying skipped.", 0x5741534A);
        }
        catch (Exception ex)
        {
            Log.WarningOnce($"[BodyFluid] Menstruation vagina wash seal bridge failed: {ex.Message}", 0x57415349);
        }
    }

    /// <summary>贞操带 / 阴道塞 / 关着的带锁吸阴泵时 FailOn，避免绕过封堵清洗宫腔 cums。</summary>
    public static void VaginaWashing_MakeNewToils_Postfix(JobDriver __instance)
    {
        if (__instance?.pawn == null) return;
        Pawn p = __instance.pawn;
        __instance.FailOn(() => IsVaginaWashBlocked(p));
    }

    /// <summary>右键「清洗阴道」在封堵时灰显并附原因，避免看起来还能点。</summary>
    public static void VaginaWashing_GetSingleOptionFor_Postfix(Pawn clickedPawn, FloatMenuContext context, ref FloatMenuOption __result)
    {
        if (__result == null || clickedPawn == null || !IsVaginaWashBlocked(clickedPawn)) return;
        string label = __result.Label;
        __result = new FloatMenuOption(label + ": " + "BodyFluid.FM.FailVaginaBlocked".Translate(), null);
    }
}
