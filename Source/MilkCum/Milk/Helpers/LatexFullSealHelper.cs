using MilkCum.Milk.Comps;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.Helpers;

/// <summary>全密封乳胶（有导流密封、无胸/裆泵口、非露口款）额外闷热与穿脱惩罚。</summary>
public static class LatexFullSealHelper
{
    public const float ComfyTemperatureMaxPerPiece = -1.35f;
    public const float ComfyTemperatureMaxCap = -7f;
    public const float InsulationHeatPerPiece = 0.075f;
    public const float InsulationHeatCap = 0.4f;
    public const float MoveSpeedPerPiece = -0.014f;
    public const float MoveSpeedCap = -0.055f;
    public const float EquipDelayMultiplier = 1.42f;
    public const float EquipDelayFlatAdd = 3.5f;

    public static bool IsFullSealApparel(Thing thing)
    {
        if (thing is not Apparel) return false;
        if (thing.TryGetComp<Comp_ApparelLatexPort>() != null) return false;
        if (thing.TryGetComp<Comp_ApparelFluidSeal>() == null) return false;
        string defName = thing.def.defName;
        if (defName.Contains("OpenMouth")) return false;
        if (defName.Contains("OpenChest")) return false;
        if (defName.Contains("OpenCrotch")) return false;
        if (defName.Contains("OpenBoth")) return false;
        if (defName.Contains("ZipPorts")) return false;
        return true;
    }

    public static int CountWornFullSeal(Pawn pawn)
    {
        if (pawn?.apparel == null) return 0;
        var worn = pawn.apparel.WornApparel;
        int count = 0;
        for (int i = 0; i < worn.Count; i++)
        {
            if (IsFullSealApparel(worn[i])) count++;
        }

        return count;
    }

    public static float ThicknessWeight(Thing apparel)
    {
        if (apparel.TryGetComp<Comp_ApparelLatexThickness>() is not { } comp) return 1f;
        if (comp.props is not CompProperties_ApparelLatexThickness props) return 1f;
        return Mathf.Lerp(0.88f, 1.28f, Mathf.InverseLerp(0.08f, 0.2f, props.insulationHeat));
    }

    public static float SumWornThicknessWeight(Pawn pawn)
    {
        if (pawn?.apparel == null) return 0f;
        var worn = pawn.apparel.WornApparel;
        float sum = 0f;
        for (int i = 0; i < worn.Count; i++)
        {
            if (IsFullSealApparel(worn[i])) sum += ThicknessWeight(worn[i]);
        }

        return sum;
    }

    public static float WornComfyTemperatureMaxOffset(Pawn pawn)
    {
        int n = CountWornFullSeal(pawn);
        if (n <= 0) return 0f;
        float weighted = SumWornThicknessWeight(pawn);
        float raw = ComfyTemperatureMaxPerPiece * weighted;
        return Mathf.Max(ComfyTemperatureMaxCap, raw);
    }

    public static float WornInsulationHeatBonus(Pawn pawn)
    {
        int n = CountWornFullSeal(pawn);
        if (n <= 0) return 0f;
        float weighted = SumWornThicknessWeight(pawn);
        return Mathf.Min(InsulationHeatCap, InsulationHeatPerPiece * weighted);
    }

    public static float WornMoveSpeedOffset(Pawn pawn)
    {
        int n = CountWornFullSeal(pawn);
        if (n <= 0) return 0f;
        float weighted = SumWornThicknessWeight(pawn);
        float raw = MoveSpeedPerPiece * weighted;
        return Mathf.Max(MoveSpeedCap, raw);
    }

    public static void AdjustEquipDelay(ref float seconds, Thing apparel)
    {
        if (!IsFullSealApparel(apparel)) return;
        float w = ThicknessWeight(apparel);
        seconds = seconds * EquipDelayMultiplier * w + EquipDelayFlatAdd * w;
    }
}