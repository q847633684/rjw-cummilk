using UnityEngine;
using Verse;

namespace MilkCum.Milk.Helpers;

/// <summary>地图叠层贴图：软管段、活塞杆、液位罐（替代 GenDraw 色线）。</summary>
public static class MilkCumMapVisualHelper
{
    const string VisualRoot = "Things/Misc/MilkCumVisual/";
    const string WetRoot = "Things/Pawn/Humanlike/Apparel/WetStain/WetStain";

    static Texture2D _hose;
    static Texture2D _piston;
    static Texture2D _tankFrame;
    static Texture2D _tankFill;
    static Texture2D _wetSouth;
    static Texture2D _wetNorth;
    static Texture2D _wetEast;
    static Texture2D _wetWest;
    static Texture2D Hose => _hose ??= ContentFinder<Texture2D>.Get($"{VisualRoot}HoseSegment");
    static Texture2D Piston => _piston ??= ContentFinder<Texture2D>.Get($"{VisualRoot}PistonRod");
    static Texture2D TankFrame => _tankFrame ??= ContentFinder<Texture2D>.Get($"{VisualRoot}TankGaugeEmpty");
    static Texture2D TankFill => _tankFill ??= ContentFinder<Texture2D>.Get($"{VisualRoot}TankGaugeFill");

    public static void DrawHose(Vector3 a, Vector3 b, float altitude)
    {
        if (Hose == null) return;
        a.y = altitude;
        b.y = altitude;
        Vector3 delta = b - a;
        float len = delta.MagnitudeHorizontal();
        if (len < 0.02f) return;
        Vector3 dir = delta / len;
        float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
        float seg = 0.2f;
        int n = Mathf.Max(1, Mathf.CeilToInt(len / seg));
        float step = len / n;
        float width = 0.14f;
        for (int i = 0; i < n; i++)
        {
            Vector3 mid = a + dir * (step * (i + 0.5f));
            DrawBillboard(Hose, mid, new Vector2(len / n * 1.05f, width), yaw, Color.white, altitude);
        }
    }

    public static void DrawPiston(Vector3 machine, Vector3 tip, float altitude)
    {
        if (Piston == null) return;
        machine.y = altitude;
        tip.y = altitude;
        Vector3 mid = (machine + tip) * 0.5f;
        Vector3 delta = tip - machine;
        float len = delta.MagnitudeHorizontal();
        if (len < 0.02f) return;
        Vector3 dir = delta / len;
        float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
        DrawBillboard(Piston, mid, new Vector2(len * 0.55f, 0.16f), yaw, Color.white, altitude);
    }

    public static void DrawMiniFill(Vector3 center, float fill01, float altitude)
    {
        fill01 = Mathf.Clamp01(fill01);
        if (TankFill == null || fill01 < 0.01f) return;
        if (TankFrame != null)
            DrawBillboard(TankFrame, center, new Vector2(0.045f, 0.12f), 0f, new Color(1f, 1f, 1f, 0.85f), altitude);
        Color c = new Color(0.92f, 0.9f, 0.84f, 0.9f);
        var size = new Vector2(0.038f, 0.1f * fill01);
        Vector3 fillCenter = center + new Vector3(0f, 0f, -0.05f * (1f - fill01));
        DrawBillboard(TankFill, fillCenter, size, 0f, c, altitude);
    }

    public static void DrawTankGauge(Vector3 center, float fill01, float altitude)
    {
        fill01 = Mathf.Clamp01(fill01);
        center.y = altitude;
        if (TankFrame != null)
            DrawBillboard(TankFrame, center, new Vector2(0.11f, 0.34f), 0f, Color.white, altitude);
        if (TankFill != null && fill01 > 0.01f)
        {
            Color c = Color.Lerp(new Color(0.9f, 0.88f, 0.82f, 0.85f), new Color(0.95f, 0.93f, 0.88f, 0.95f), fill01);
            var size = new Vector2(0.09f, 0.3f * fill01);
            Vector3 fillCenter = center + new Vector3(0f, 0f, -0.15f * (1f - fill01));
            DrawBillboard(TankFill, fillCenter, size, 0f, c, altitude);
        }
    }

    public static void DrawWetStain(Pawn pawn, float wetLeft, float wetRight, float altitude)
    {
        if (pawn == null) return;
        float max = Mathf.Max(wetLeft, wetRight);
        if (max < 0.08f) return;
        Texture2D tex = WetForRotation(pawn.Rotation);
        if (tex == null) return;
        Vector3 basePos = pawn.DrawPos;
        basePos.y = altitude;
        float chestZ = 0.12f;
        float spread = 0.07f;
        if (pawn.Rotation == Rot4.South || pawn.Rotation == Rot4.North)
        {
            float aL = Mathf.Clamp01(wetLeft) * 0.92f;
            float aR = Mathf.Clamp01(wetRight) * 0.92f;
            if (aL > 0.05f)
            {
                Vector3 p = basePos + new Vector3(-spread, 0f, chestZ);
                DrawBillboard(tex, p, new Vector2(0.22f, 0.26f), RotationYaw(pawn.Rotation), new Color(1f, 1f, 1f, aL), altitude);
            }
            if (aR > 0.05f)
            {
                Vector3 p = basePos + new Vector3(spread, 0f, chestZ);
                DrawBillboard(tex, p, new Vector2(0.22f, 0.26f), RotationYaw(pawn.Rotation), new Color(1f, 1f, 1f, aR), altitude);
            }
            return;
        }
        float sideA = pawn.Rotation == Rot4.East ? wetRight : wetLeft;
        sideA = Mathf.Clamp01(sideA) * 0.9f;
        if (sideA < 0.05f) return;
        float xOff = pawn.Rotation == Rot4.East ? spread : -spread;
        DrawBillboard(tex, basePos + new Vector3(xOff, 0f, chestZ), new Vector2(0.24f, 0.28f), RotationYaw(pawn.Rotation),
            new Color(1f, 1f, 1f, sideA), altitude);
    }

    static Texture2D WetForRotation(Rot4 rot)
    {
        if (rot == Rot4.North)
            return _wetNorth ??= ContentFinder<Texture2D>.Get($"{WetRoot}_north");
        if (rot == Rot4.East)
            return _wetEast ??= ContentFinder<Texture2D>.Get($"{WetRoot}_east");
        if (rot == Rot4.West)
            return _wetWest ??= ContentFinder<Texture2D>.Get($"{WetRoot}_west");
        return _wetSouth ??= ContentFinder<Texture2D>.Get($"{WetRoot}_south");
    }

    static float RotationYaw(Rot4 rot)
    {
        if (rot == Rot4.East) return 90f;
        if (rot == Rot4.West) return 270f;
        if (rot == Rot4.North) return 180f;
        return 0f;
    }

    static void DrawBillboard(Texture2D tex, Vector3 worldPos, Vector2 size, float yawDeg, Color color, float altitude)
    {
        if (tex == null) return;
        worldPos.y = altitude;
        Material mat = MaterialPool.MatFrom(tex, ShaderDatabase.Transparent, color);
        Quaternion q = Quaternion.AngleAxis(yawDeg, Vector3.up);
        Matrix4x4 matrix = Matrix4x4.TRS(worldPos, q, new Vector3(size.x, 1f, size.y));
        Graphics.DrawMesh(MeshPool.plane10, matrix, mat, 0);
    }
}