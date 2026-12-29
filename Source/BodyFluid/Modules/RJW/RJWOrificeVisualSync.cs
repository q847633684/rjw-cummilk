using System.Collections.Generic;
using BodyFluid.Core;
using rjw;
using UnityEngine;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.RJW;

/// <summary>
/// 阴道/肛门灌满 → RJW ForceSize 可逆临时撑大（排空/吸收后自动 UnforceSize 还原 baseSize）。
/// 容量始终读取静息 baseSize，避免撑大造成正反馈。
/// </summary>
public static class RJWOrificeVisualSync
{
    public const float DeltaApplyThreshold = 0.01f;

    static readonly HashSet<int> ScratchSeenIds = new();
    static readonly List<int> ScratchOrphanIds = new();

    public static void Sync(Pawn pawn)
    {
        if (pawn?.health?.hediffSet == null) return;
        Comp_BodyFluidMilkable milk = pawn.Comp_BodyFluidMilkable();
        if (milk == null) return;

        bool allow = BodyFluidSettings.enableRjwBreastVisualSync && BodyFluidSettings.rjwBreastSizeEnabled;
        if (!allow)
        {
            ClearOwnedForces(pawn, dirty: true);
            return;
        }

        List<Hediff> allParts;
        try { allParts = Genital_Helper.get_AllPartsHediffList(pawn); }
        catch { return; }
        if (allParts == null || allParts.Count == 0)
        {
            ClearOwnedForces(pawn, dirty: true);
            return;
        }

        milk.EnsureVisualSyncMaps();
        float wombFill01 = ComputeWombFill01(pawn);
        float anusFill01 = ComputeAnusFill01(pawn);
        float body = Mathf.Max(0.01f, pawn.BodySize);

        bool anyDirty = false;
        ScratchSeenIds.Clear();

        for (int i = 0; i < allParts.Count; i++)
        {
            Hediff h = allParts[i];
            if (h?.def is not HediffDef_SexPart d) continue;
            if (d.genitalFamily != GenitalFamily.Vagina && d.genitalFamily != GenitalFamily.Anus) continue;
            if (h.loadID < 0) continue;
            if (h is not ISexPartHediff isp) continue;
            HediffComp_SexPart comp = isp.GetPartComp();
            if (comp == null) continue;
            if (ShouldSkipExternalOverride(h, comp, pawn, milk)) continue;

            int id = h.loadID;
            ScratchSeenIds.Add(id);
            milk.visualLastOrificeDelta.TryGetValue(id, out float lastDelta);

            float fill01 = d.genitalFamily == GenitalFamily.Vagina ? wombFill01 : anusFill01;
            float mult = RjwOrificeMath.ComputeOrificeStretchGirthMultiplier(fill01, RJWSexPartExtensions.HasPartTag(h, "Resizable"));
            float targetDelta = 0f;

            if (mult > 1.001f)
            {
                float restingSev = Mathf.Max(0f, comp.baseSize / body);
                if (PartSizeCalculator.Internal.TryGetGirth(h.def, restingSev, body, out float restingGirth) && restingGirth > 0.01f)
                {
                    if (PartSizeCalculator.Inversion.TryInvertGirth(h.def, restingGirth * mult, body, out float targetSev))
                        targetDelta = Mathf.Max(0f, targetSev - restingSev);
                }
            }

            if (targetDelta <= 1e-4f)
            {
                if (milk.visualForcedOrificeIds.Contains(id) || lastDelta > 0f)
                {
                    if (comp.HasForcedSize)
                        comp.UnforceSize();
                    milk.visualForcedOrificeIds.Remove(id);
                    milk.visualLastOrificeDelta.Remove(id);
                    anyDirty = true;
                }
                continue;
            }

            if (Mathf.Abs(targetDelta - lastDelta) < DeltaApplyThreshold
                && milk.visualForcedOrificeIds.Contains(id)
                && comp.HasForcedSize)
                continue;

            comp.ForceSize(comp.baseSize + targetDelta * body);
            milk.visualForcedOrificeIds.Add(id);
            milk.visualLastOrificeDelta[id] = targetDelta;
            anyDirty = true;
        }

        if (milk.visualForcedOrificeIds.Count > 0)
        {
            ScratchOrphanIds.Clear();
            foreach (int id in milk.visualForcedOrificeIds)
            {
                if (!ScratchSeenIds.Contains(id))
                    ScratchOrphanIds.Add(id);
            }
            for (int o = 0; o < ScratchOrphanIds.Count; o++)
            {
                int id = ScratchOrphanIds[o];
                TryUnforceById(allParts, id);
                milk.visualForcedOrificeIds.Remove(id);
                milk.visualLastOrificeDelta.Remove(id);
                anyDirty = true;
            }
        }

        if (anyDirty)
            DirtyGraphics(pawn);
    }

    public static void ClearOwnedForces(Pawn pawn, bool dirty)
    {
        Comp_BodyFluidMilkable milk = pawn?.Comp_BodyFluidMilkable();
        if (milk == null) return;
        milk.EnsureVisualSyncMaps();
        if (milk.visualForcedOrificeIds.Count == 0)
        {
            milk.visualLastOrificeDelta.Clear();
            return;
        }
        List<Hediff> allParts = null;
        try { allParts = Genital_Helper.get_AllPartsHediffList(pawn); }
        catch { }
        if (allParts != null)
        {
            foreach (int id in milk.visualForcedOrificeIds)
                TryUnforceById(allParts, id);
        }
        milk.visualForcedOrificeIds.Clear();
        milk.visualLastOrificeDelta.Clear();
        if (dirty)
            DirtyGraphics(pawn);
    }

    public static bool IsBodyFluidOwnedForce(Pawn pawn, Hediff h)
    {
        if (pawn == null || h == null || h.loadID < 0) return false;
        Comp_BodyFluidMilkable milk = pawn.Comp_BodyFluidMilkable();
        return milk?.visualForcedOrificeIds != null && milk.visualForcedOrificeIds.Contains(h.loadID);
    }

    static bool ShouldSkipExternalOverride(Hediff h, HediffComp_SexPart comp, Pawn pawn, Comp_BodyFluidMilkable milk)
    {
        bool owned = h.loadID >= 0 && milk.visualForcedOrificeIds.Contains(h.loadID);
        if (!owned)
        {
            if (comp.HasForcedSize) return true;
            float expectedSev = Mathf.Max(0f, comp.baseSize / Mathf.Max(0.01f, pawn.BodySize));
            if (Mathf.Abs(h.Severity - expectedSev) > 0.01f) return true;
        }
        return false;
    }

    static float ComputeWombFill01(Pawn pawn)
    {
        float inf = FluidInfusionUtility.TryGet(pawn, FluidInfusionChamber.Womb)?.TotalAmount ?? 0f;
        float cumf = (pawn.health.hediffSet.GetFirstHediffOfDef(Cumpilation.DefOfs.Cumpilation_Cumflation)?.Severity ?? 0f) / 1.05f;
        return Mathf.Clamp01(inf + cumf);
    }

    static float ComputeAnusFill01(Pawn pawn)
    {
        float inf = FluidInfusionUtility.TryGet(pawn, FluidInfusionChamber.Anus)?.TotalAmount ?? 0f;
        HediffDef stuffDef = DefDatabase<HediffDef>.GetNamedSilentFail("Cumpilation_Cumstuffed");
        float stuff = stuffDef != null ? (pawn.health.hediffSet.GetFirstHediffOfDef(stuffDef)?.Severity ?? 0f) : 0f;
        return Mathf.Clamp01(inf + stuff);
    }

    static void TryUnforceById(List<Hediff> allParts, int id)
    {
        for (int i = 0; i < allParts.Count; i++)
        {
            Hediff h = allParts[i];
            if (h == null || h.loadID != id) continue;
            if (h is ISexPartHediff isp && isp.GetPartComp() is { HasForcedSize: true } comp)
                comp.UnforceSize();
            return;
        }
    }

    static void DirtyGraphics(Pawn pawn)
    {
        try { pawn?.Drawer?.renderer?.SetAllGraphicsDirty(); }
        catch (System.Exception e)
        {
            Log.WarningOnce($"[BodyFluid] RJWOrificeVisualSync DirtyGraphics failed: {e.Message}", 0x4D434619);
        }
    }
}
