using System.Collections.Generic;
using BodyFluid.Core;
using RimWorld;
using UnityEngine;
using Verse;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

/// <summary>
/// Pure C# translucent milk-fill and suction micro-pulse overlay for worn BodyFluid_PortableBreastPump.
/// Uses a single procedural capsule Texture2D generated at startup (zero PNG/DDS assets).
/// </summary>
[StaticConstructorOnStartup]
public static class PortablePumpCupOverlayHelper
{
    const float PulseHz = 1.2f;
    const float MinVisibleFill = 0.02f;

    static readonly Texture2D CapsuleTex;
    static readonly Material CapsuleMat;
    static MaterialPropertyBlock _mpb;

    static PortablePumpCupOverlayHelper()
    {
        const int w = 24;
        const int h = 32;
        CapsuleTex = new Texture2D(w, h, TextureFormat.RGBA32, mipChain: false)
        {
            name = "BodyFluid_PortablePumpCupFill",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
        };
        var pixels = new Color[w * h];
        for (int y = 0; y < h; y++)
        {
            float v = (y + 0.5f) / h; // 0 = bottom, 1 = top
            float ny = v * 2f - 1f;
            float capY = Mathf.Abs(ny) > 0.35f ? (Mathf.Abs(ny) - 0.35f) / 0.65f : 0f;
            for (int x = 0; x < w; x++)
            {
                float nx = (x + 0.5f) / w * 2f - 1f;
                float distSq = nx * nx + capY * capY;
                float edge = Mathf.Clamp01((1f - distSq) * 2.2f);
                edge = Mathf.SmoothStep(0f, 1f, edge);

                // Slightly brighter meniscus near the top surface and softer bottom edge.
                float verticalTone = Mathf.Lerp(0.86f, 1f, v);
                float meniscus = Mathf.Exp(-Mathf.Pow((v - 0.84f) * 7f, 2f)) * 0.16f;
                float lum = Mathf.Clamp01(verticalTone + meniscus);
                pixels[y * w + x] = new Color(lum, lum, lum * 0.99f, edge * Mathf.Lerp(0.85f, 1f, v));
            }
        }
        CapsuleTex.SetPixels(pixels);
        CapsuleTex.Apply(updateMipmaps: false, makeNoLongerReadable: true);
        CapsuleMat = MaterialPool.MatFrom(CapsuleTex, ShaderDatabase.Transparent, Color.white);
    }

    public static void Draw(Pawn pawn, float altitude)
    {
        if (pawn?.apparel?.WornApparel == null || CapsuleMat == null) return;

        Rot4 facing = PawnRenderPoseVisualHelper.OverlayFacing(pawn);
        if (facing == Rot4.North) return;

        Comp_PortableBreastPump pumpComp = FindPortableBreastPumpComp(pawn.apparel.WornApparel);
        if (pumpComp == null) return;

        float fill = Mathf.Clamp01(pumpComp.MaxSideStoredUnits());
        if (!pumpComp.AutoPump && fill <= MinVisibleFill) return;

        bool activePump = pumpComp.AutoPump && pawn.IsLactating() && !pawn.Downed;
        float pulse = activePump
            ? 0.5f + 0.5f * Mathf.Sin(Time.realtimeSinceStartup * Mathf.PI * 2f * PulseHz + pawn.thingIDNumber * 0.37f)
            : 0.5f;

        float width;
        float height;
        float zShift;
        float alpha;

        if (fill > MinVisibleFill)
        {
            width = Mathf.Lerp(0.062f, 0.080f, fill);
            height = Mathf.Lerp(0.036f, 0.108f, fill);
            zShift = -0.034f * (1f - fill);
            alpha = Mathf.Lerp(0.28f, 0.72f, fill);
        }
        else
        {
            width = 0.064f;
            height = 0.038f;
            zShift = -0.032f;
            alpha = 0.18f;
        }

        if (activePump)
        {
            width *= Mathf.Lerp(0.93f, 1.08f, pulse);
            height *= Mathf.Lerp(0.92f, 1.09f, pulse);
            alpha = Mathf.Clamp(alpha * Mathf.Lerp(0.80f, 1.20f, pulse), 0.10f, 0.85f);
        }

        Color color = new(0.98f, 0.96f, 0.90f, alpha);
        _mpb ??= new MaterialPropertyBlock();
        _mpb.SetColor(ShaderPropertyIDs.Color, color);

        Vector3 basePos = pawn.DrawPos;
        basePos.y = altitude;
        float chestZ = PawnRenderPoseVisualHelper.ChestZ + zShift;
        float spread = PawnRenderPoseVisualHelper.ChestSpread;
        Vector3 size = new(width, 1f, height);

        if (facing == Rot4.South)
        {
            DrawCup(pawn, basePos, -spread, chestZ, size, altitude);
            DrawCup(pawn, basePos, spread, chestZ, size, altitude);
        }
        else
        {
            float xOff = facing == Rot4.East ? spread : -spread;
            DrawCup(pawn, basePos, xOff, chestZ, size, altitude);
        }
    }

    static Comp_PortableBreastPump FindPortableBreastPumpComp(List<Apparel> worn)
    {
        ThingDef pumpDef = BodyFluidDefOf.BodyFluid_PortableBreastPump;
        if (pumpDef == null) return null;
        for (int i = 0; i < worn.Count; i++)
        {
            Apparel ap = worn[i];
            if (ap?.def == pumpDef)
                return ap.TryGetComp<Comp_PortableBreastPump>();
        }
        return null;
    }

    static void DrawCup(Pawn pawn, Vector3 basePos, float localX, float localZ, Vector3 size, float altitude)
    {
        Vector3 local = new(localX, 0f, localZ);
        Vector3 delta = PawnRenderPoseVisualHelper.ShouldAlign(pawn)
            ? PawnRenderPoseVisualHelper.ChestLocalToWorldDelta(pawn, local)
            : local;
        Vector3 pos = basePos + delta;
        pos.y = altitude;
        Matrix4x4 matrix = Matrix4x4.TRS(pos, Quaternion.identity, size);
        Graphics.DrawMesh(MeshPool.plane10, matrix, CapsuleMat, 0, null, 0, _mpb);
    }
}
