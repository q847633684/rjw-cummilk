using UnityEngine;
using Verse;

namespace Cumpilation.Bukkake.Visuals;

/// <summary>T3 覆层随 <see cref="HediffComp_BukkakeSurfaceWet"/> 风干：分桶调 alpha/色相，不重画贴图。</summary>
public static class BukkakeOverlayDryMaterial
{
    public const int DryBuckets = 12;

    public static Material ApplySurfaceDry(Material mat, Hediff controller, bool isHead, int tier)
    {
        if (mat == null || controller == null || tier < 3) return mat;

        var wetComp = controller.TryGetComp<HediffComp_BukkakeSurfaceWet>();
        if (wetComp == null) return mat;

        float wet01 = wetComp.Wet01ForOverlay(isHead);
        float dry = 1f - Mathf.Clamp01(wet01);
        if (dry <= 0.001f) return mat;

        Color c = mat.color;
        int dryBucket = Mathf.Clamp(Mathf.FloorToInt(dry * DryBuckets), 0, DryBuckets - 1);
        float effect = (dryBucket + 0.5f) / DryBuckets;
        float alphaMult = Mathf.Lerp(1f, 0.32f, effect);
        Color dried = new Color(
            Mathf.Lerp(c.r, 0.50f, effect * 0.9f),
            Mathf.Lerp(c.g, 0.46f, effect * 0.9f),
            Mathf.Lerp(c.b, 0.40f, effect * 0.9f),
            c.a * alphaMult);
        if (mat.mainTexture is Texture2D tex)
            return MaterialPool.MatFrom(tex, mat.shader, dried);
        return mat;
    }
}