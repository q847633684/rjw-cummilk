using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace KCDsPiercings;

/// <summary>
/// Adds clean piercings to the count behind Body Modder's and Body Purist's thoughts, the
/// purist's disgust at other pawns, and the body modification precepts. Each piercing adds the
/// larger of its site's and its jewelry's implantEquivalent, and the total is rounded down, so
/// ordinary piercings only register in groups. Vanilla counts any hediff flagged
/// countsAsAddedPartOrImplant as one whole implant, which is why piercings leave that flag off
/// and come in here instead.
/// </summary>
[HarmonyPatch(typeof(GeneUtility), nameof(GeneUtility.AddedAndImplantedPartsWithXenogenesCount))]
public static class ImplantCountPatch
{
    /// <summary>Absorbs float error, so five 0.2 piercings make one implant and not 0.99999.</summary>
    private const float RoundingTolerance = 0.001f;

    public static void Postfix(Pawn pawn, ref int __result)
    {
        __result += PiercingImplantCount(pawn);
    }

    private static int PiercingImplantCount(Pawn pawn)
    {
        List<Hediff> hediffs = pawn?.health?.hediffSet?.hediffs;
        if (hediffs == null)
        {
            return 0;
        }

        float total = 0f;
        foreach (Hediff hediff in hediffs)
        {
            if (!(hediff is Hediff_Piercing piercing))
            {
                continue;
            }

            BodyModExtension site = piercing.def.GetModExtension<BodyModExtension>();
            if (site?.botched ?? false)
            {
                continue;
            }

            float siteEquivalent = site?.implantEquivalent ?? BodyModExtension.DefaultImplantEquivalent;
            float jewelryEquivalent = piercing.HasJewelry
                ? piercing.jewelryDef?.GetModExtension<JewelryExtension>()?.implantEquivalent ?? 0f
                : 0f;
            total += Mathf.Max(siteEquivalent, jewelryEquivalent);
        }

        return Mathf.FloorToInt(total + RoundingTolerance);
    }
}