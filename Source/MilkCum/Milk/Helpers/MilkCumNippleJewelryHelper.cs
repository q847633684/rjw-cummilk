using RimWorld;
using Verse;

namespace MilkCum.Milk.Helpers;

/// <summary>乳井胸口乳头饰品（与 S16 同类互斥）。</summary>
public static class MilkCumNippleJewelryHelper
{
    public const string JewelryTag = "MilkCum_NippleJewelry";

    const string S16PackageId = "Euclidean.s16.core";

    public static bool IsMilkCumNippleJewelry(ThingDef def) =>
        def?.IsApparel == true && def.apparel.tags != null && def.apparel.tags.Contains(JewelryTag);

    public static bool PawnWearsMilkCumNippleJewelry(Pawn pawn)
    {
        var worn = pawn?.apparel?.WornApparel;
        if (worn == null) return false;
        for (int i = 0; i < worn.Count; i++)
        {
            if (IsMilkCumNippleJewelry(worn[i].def)) return true;
        }
        return false;
    }

    public static bool IsS16ConflictingNippleApparel(ThingDef def)
    {
        if (!ModsConfig.IsActive(S16PackageId) || def?.apparel == null) return false;
        var tags = def.apparel.tags;
        if (tags == null) return def.defName == "S16_WiredNippleVibrators";
        if (tags.Contains("S16_NipplePiercing") || tags.Contains("S16_Stickers")) return true;
        return def.defName == "S16_WiredNippleVibrators";
    }

    /// <summary>穿上乳井饰品时卸下同类的 S16 胸口饰品（保留在库存）。</summary>
    public static void DropS16Conflicts(Pawn pawn)
    {
        if (pawn?.apparel == null || !ModsConfig.IsActive(S16PackageId)) return;
        var worn = pawn.apparel.WornApparel;
        if (worn == null || worn.Count == 0) return;
        for (int i = worn.Count - 1; i >= 0; i--)
        {
            var a = worn[i];
            if (a == null || !IsS16ConflictingNippleApparel(a.def)) continue;
            if (!pawn.Spawned || pawn.Map == null) continue;
            pawn.apparel.TryDrop(a, out _, pawn.Position, true);
        }
    }
}