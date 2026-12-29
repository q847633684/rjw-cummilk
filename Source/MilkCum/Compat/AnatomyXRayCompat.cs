using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using MilkCum.Compat;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Cultivation;
using MilkCum.Milk.Data;
using MilkCum.Milk.Fluids;
using MilkCum.Milk.Helpers;
using MilkCum.Milk.Permissions;
using MilkCum.Milk.SiblingBond;
using MilkCum.RJW;
using MilkCum.UI;
using RimWorld;
using rjw;
using rjwex;
using Verse;

namespace MilkCum.Compat;

/// <summary>
/// 独立模组 <c>TianTian.AnatomyXRay</c> 的无硬引用反射软桥。
/// 当 <c>TianTian.AnatomyXRay</c> 加载时自动注册乳井实时数据提供者与端口右键菜单回调；未加载时所有调用安全降级为空操作。
/// </summary>
internal static class AnatomyXRayCompat
{
    static bool _checked;
    static bool _active;
    static bool _registered;
    static MethodInfo _openWindow;
    static MethodInfo _notifyChanged;
    static MethodInfo _recordStroke;
    static MethodInfo _registerData;
    static MethodInfo _registerMenu;
    static readonly List<BreastPoolEntry> ScratchPools = new(8);

    public static bool IsActive
    {
        get
        {
            if (!_checked)
            {
                _checked = true;
                Type bridge = GenTypes.GetTypeInAnyAssembly("AnatomyXRay.API.AnatomyXRayBridge");
                if (bridge != null)
                {
                    _openWindow = AccessTools.Method(bridge, "OpenWindow", [typeof(Pawn), typeof(string), typeof(bool?), typeof(bool?)]);
                    _notifyChanged = AccessTools.Method(bridge, "NotifyStateChanged", [typeof(Pawn)]);
                    _recordStroke = AccessTools.Method(bridge, "RecordSexStroke", [typeof(Pawn), typeof(Pawn)]);
                    _registerData = AccessTools.Method(bridge, "RegisterDataProvider", [typeof(Func<Pawn, object>)]);
                    _registerMenu = AccessTools.Method(bridge, "RegisterPortMenuHandler", [typeof(Action<Pawn, string, bool>)]);
                    _active = _openWindow != null;
                }
            }
            return _active;
        }
    }

    public static void ApplyPatches()
    {
        if (!IsActive || _registered) return;
        _registered = true;
        try
        {
            Func<Pawn, object> provider = BuildPawnOverlayDict;
            _registerData?.Invoke(null, [provider]);
            Action<Pawn, string, bool> menuHandler = HandlePortMenu;
            _registerMenu?.Invoke(null, [menuHandler]);
            Log.Message("[MilkCum] Connected to TianTian.AnatomyXRay via AnatomyXRayCompat soft-bridge.");
        }
        catch (Exception ex)
        {
            Log.Warning($"[MilkCum] AnatomyXRayCompat registration skipped: {ex.Message}");
        }
    }

    public static bool TryOpenWindow(Pawn target, string tabName = "Mammary", bool? preferLeftBreast = null, bool? openExterior = null)
    {
        if (!IsActive || target == null || target.Destroyed || !target.IsAdult()) return false;
        try
        {
            _openWindow.Invoke(null, [target, tabName, preferLeftBreast, openExterior]);
            return true;
        }
        catch { return false; }
    }

    public static void NotifyStateChanged(Pawn target)
    {
        if (!IsActive || target == null) return;
        try { _notifyChanged?.Invoke(null, [target]); } catch { }
    }

    public static void RecordSexStroke(Pawn pawn, Pawn partner)
    {
        if (!IsActive || pawn == null) return;
        try { _recordStroke?.Invoke(null, [pawn, partner]); } catch { }
    }

    static void HandlePortMenu(Pawn target, string portName, bool fromXRay)
    {
        if (target == null) return;
        if (!Enum.TryParse(portName, ignoreCase: true, out UnifiedBodyPort port))
            port = UnifiedBodyPort.Breasts;
        Pawn actor = Find.Selector?.SingleSelectedThing as Pawn;
        NiceHealthTabQuickMenu.OpenForPort(target, port, actor, fromXRay);
    }

    static object BuildPawnOverlayDict(Pawn pawn)
    {
        if (pawn == null) return null;
        var d = new Dictionary<string, object>(48);
        var milk = pawn.CompMilkCumMilkable();
        bool lactating = pawn.IsLactating();
        d["IsLactating"] = lactating;

        float lFull = 0f, lBase = 0f, lStretch = 0f, rFull = 0f, rBase = 0f, rStretch = 0f;
        bool lMast = false, rMast = false;
        if (milk != null && lactating)
        {
            pawn.GetBreastPoolEntries(ScratchPools);
            for (int i = 0; i < ScratchPools.Count; i++)
            {
                var e = ScratchPools[i];
                float fMl = BreastVolumeMath.PoolUnitsToMl(milk.GetFullnessForKey(e.Key));
                float bMl = BreastVolumeMath.PoolUnitsToMl(e.Capacity);
                float sMl = BreastVolumeMath.PoolUnitsToMl(e.Capacity * Math.Max(1f, e.StretchCapFactor));
                bool mast = milk.MastitisInflamedSides != null && milk.MastitisInflamedSides.Contains(e.Key);
                if (e.IsLeft) { lFull += fMl; lBase += bMl; lStretch += sMl; lMast |= mast; }
                else { rFull += fMl; rBase += bMl; rStretch += sMl; rMast |= mast; }
            }
        }
        d["LeftMilkFullnessMl"] = lFull;
        d["LeftMilkBaseCapMl"] = lBase;
        d["LeftMilkStretchCapMl"] = lStretch;
        d["LeftMastitis"] = lMast;
        d["RightMilkFullnessMl"] = rFull;
        d["RightMilkBaseCapMl"] = rBase;
        d["RightMilkStretchCapMl"] = rStretch;
        d["RightMastitis"] = rMast;

        bool leaf = pawn.HasRealBreastLeafParts();
        d["LeftBreastMissing"] = leaf && pawn.IsBreastSideMissing(true);
        d["RightBreastMissing"] = leaf && pawn.IsBreastSideMissing(false);
        d["LeftNippleMissing"] = leaf && pawn.IsNippleSideMissing(true);
        d["RightNippleMissing"] = leaf && pawn.IsNippleSideMissing(false);

        var pump = Comp_PortableBreastPump.GetWornBreastPump(pawn)?.TryGetComp<Comp_PortableBreastPump>();
        d["PortableBreastPumpWorn"] = pump != null;
        d["BreastPumpActive"] = pump != null && pump.AutoPump;

        var levels = BodyFluidVisualHelper.Read(pawn);
        d["MilkOverflow01"] = levels.Milk01;
        d["CumOverflow01"] = levels.Cum01;
        d["GirlCumOverflow01"] = levels.GirlCum01;
        d["UrineOverflow01"] = DubsBadHygieneCompat.GetBladderNeed01(pawn);

        bool chastityBelt = false;
        try { chastityBelt = RjwBondageHelper.WearingVaginaChastity(pawn); } catch { }
        d["ChastityBelt"] = chastityBelt;

        bool cage = false, pPump = false, condom = false, plug = false;
        var worn = pawn.apparel?.WornApparel;
        if (worn != null)
        {
            for (int i = 0; i < worn.Count; i++)
            {
                var a = worn[i];
                string dn = a?.def?.defName;
                if (dn == null) continue;
                if (a.TryGetComp<Comp_ChastityCageSize>() != null || dn.IndexOf("ChastityCage", StringComparison.OrdinalIgnoreCase) >= 0) cage = true;
                if (dn.IndexOf("PenisPump", StringComparison.OrdinalIgnoreCase) >= 0 || dn.IndexOf("VacuumPump", StringComparison.OrdinalIgnoreCase) >= 0) pPump = true;
                if (dn.IndexOf("Condom", StringComparison.OrdinalIgnoreCase) >= 0) condom = true;
                if (dn.IndexOf("AnalPlug", StringComparison.OrdinalIgnoreCase) >= 0 || dn.IndexOf("ButtPlug", StringComparison.OrdinalIgnoreCase) >= 0) plug = true;
            }
        }
        d["PenisChastityCage"] = cage;
        d["PenisPump"] = pPump;
        d["PenisCondom"] = condom;
        d["AnalPlugWorn"] = plug;

        bool nipPierc = false, vulvaPierc = false;
        var hediffs = pawn.health?.hediffSet?.hediffs;
        if (hediffs != null)
        {
            for (int i = 0; i < hediffs.Count; i++)
            {
                Hediff h = hediffs[i];
                string hn = h?.def?.defName;
                if (hn == null || hn.IndexOf("Piercing", StringComparison.OrdinalIgnoreCase) < 0) continue;
                string pn = h.Part?.def?.defName ?? string.Empty;
                if (pn.IndexOf("Nipple", StringComparison.OrdinalIgnoreCase) >= 0 || pn.IndexOf("Breast", StringComparison.OrdinalIgnoreCase) >= 0 || hn.IndexOf("Nipple", StringComparison.OrdinalIgnoreCase) >= 0)
                    nipPierc = true;
                else if (pn.IndexOf("Genital", StringComparison.OrdinalIgnoreCase) >= 0 || hn.IndexOf("Vulva", StringComparison.OrdinalIgnoreCase) >= 0 || hn.IndexOf("Clit", StringComparison.OrdinalIgnoreCase) >= 0)
                    vulvaPierc = true;
            }
        }
        d["NipplePiercing"] = nipPierc;
        d["VulvaPiercing"] = vulvaPierc;

        bool hasCath = CatheterUtility.TryGetActiveCatheter(pawn, out bool vOpen, out bool infusing, out _, out BagHangPosition hang);
        d["HasCatheter"] = hasCath;
        d["CatheterValveOpen"] = vOpen;
        d["CatheterInfusing"] = infusing;
        d["CatheterHangLabel"] = hasCath ? Comp_Catheter.HangLabel(hang) : null;
        d["HasLinkedTransfer"] = hasCath && infusing;

        var blad = FluidInfusionUtility.TryGet(pawn, FluidInfusionChamber.Bladder);
        var womb = FluidInfusionUtility.TryGet(pawn, FluidInfusionChamber.Womb);
        var rect = FluidInfusionUtility.TryGet(pawn, FluidInfusionChamber.Anus);
        float bCap = FluidInfusionUtility.GetChamberCapacityMl(pawn, FluidInfusionChamber.Bladder);
        float wCap = FluidInfusionUtility.GetChamberCapacityMl(pawn, FluidInfusionChamber.Womb);
        float rCap = FluidInfusionUtility.GetChamberCapacityMl(pawn, FluidInfusionChamber.Anus);
        d["BladderCapacityMl"] = bCap > 0f ? bCap : 500f;
        d["WombCapacityMl"] = wCap > 0f ? wCap : 400f;
        d["RectumCapacityMl"] = rCap > 0f ? rCap : 350f;
        d["BladderOccupiedMl"] = (blad?.TotalAmount ?? 0f) * (bCap > 0f ? bCap : 500f);
        d["WombOccupiedMl"] = (womb?.TotalAmount ?? 0f) * (wCap > 0f ? wCap : 400f);
        d["RectumOccupiedMl"] = (rect?.TotalAmount ?? 0f) * (rCap > 0f ? rCap : 350f);
        d["BladderFluidDistension"] = blad?.TotalAmount ?? 0f;
        d["WombFluidDistension"] = womb?.TotalAmount ?? 0f;
        d["RectumFluidDistension"] = rect?.TotalAmount ?? 0f;

        d["HeadMouthBlocked"] = BodyPortResolver.IsMouthBlocked(pawn, out _);
        d["BreastsLocked"] = BodyPortResolver.IsPortLocked(pawn, UnifiedBodyPort.Breasts);
        d["UrethraLocked"] = BodyPortResolver.IsPortLocked(pawn, UnifiedBodyPort.Urethra);
        d["GenitalsLocked"] = BodyPortResolver.IsPortLocked(pawn, UnifiedBodyPort.Genitals);
        d["AnusLocked"] = BodyPortResolver.IsPortLocked(pawn, UnifiedBodyPort.Anus);
        d["HeadLocked"] = BodyPortResolver.IsPortLocked(pawn, UnifiedBodyPort.Head);
        d["HasBioTaijiOrSiblingBond"] = (BioTaijiResonanceSystem.IsEnabled && BioTaijiResonanceSystem.ResolveContract(pawn, out _) != DualContractKind.None)
            || (SiblingBondUtility.TryGetAdultSiblingPartner(pawn, out Pawn sib) && sib != null);
        return d;
    }
}
