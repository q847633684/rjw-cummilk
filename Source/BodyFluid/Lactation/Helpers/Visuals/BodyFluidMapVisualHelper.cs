using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace BodyFluid.Lactation;

/// <summary>地图叠层贴图：软管段、活塞杆、液位罐（替代 GenDraw 色线）。</summary>
[StaticConstructorOnStartup]
public static class BodyFluidMapVisualHelper
{
    const string VisualRoot = "Things/Misc/BodyFluidVisual/";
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

    public static void DrawHose(Vector3 a, Vector3 b, float altitude, float wigglePhase = 0f)
        => DrawHose(a, b, altitude, wigglePhase, 0.14f, Color.white);

    public static void DrawHose(Vector3 a, Vector3 b, float altitude, float wigglePhase, float width, Color color)
    {
        if (Hose == null) return;
        a.y = altitude;
        b.y = altitude;
        Vector3 delta = b - a;
        float len = delta.MagnitudeHorizontal();
        if (len < 0.02f) return;
        Vector3 dir = delta / len;
        Vector3 perp = new Vector3(-dir.z, 0f, dir.x);
        float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
        float seg = 0.2f;
        int n = Mathf.Max(1, Mathf.CeilToInt(len / seg));
        float step = len / n;
        for (int i = 0; i < n; i++)
        {
            float along = (i + 0.5f) / n;
            float sway = Mathf.Sin(wigglePhase + i * 1.15f) * 0.024f * (0.35f + 0.65f * Mathf.Sin(along * Mathf.PI));
            Vector3 mid = a + dir * (step * (i + 0.5f)) + perp * sway;
            DrawBillboard(Hose, mid, new Vector2(len / n * 1.05f, width), yaw, color, altitude);
        }
    }

    /// <summary>贴地自然垂弧软管（二次贝塞尔曲线 + 逐段切线旋转，弯折处零断缝）。</summary>
    public static void DrawArcHose(Vector3 a, Vector3 b, float altitude, float sag, float wigglePhase, float width, Color color)
    {
        if (Hose == null) return;
        a.y = altitude;
        b.y = altitude;
        Vector3 delta = b - a;
        float len = delta.MagnitudeHorizontal();
        if (len < 0.02f) return;
        Vector3 control = 0.5f * (a + b) + new Vector3(0f, 0f, -sag);
        control.y = altitude;
        int n = Mathf.Clamp(Mathf.CeilToInt(len / 0.22f), 4, 48);
        Vector3 prev = a;
        for (int i = 1; i <= n; i++)
        {
            float t = (float)i / n;
            float omt = 1f - t;
            Vector3 cur = omt * omt * a + 2f * omt * t * control + t * t * b;
            cur.y = altitude;
            Vector3 segDelta = cur - prev;
            float segLen = segDelta.MagnitudeHorizontal();
            if (segLen > 0.005f)
            {
                Vector3 segDir = segDelta / segLen;
                Vector3 perp = new Vector3(-segDir.z, 0f, segDir.x);
                float sway = Mathf.Sin(wigglePhase + i * 0.85f) * 0.014f * Mathf.Sin(t * Mathf.PI);
                Vector3 mid = 0.5f * (prev + cur) + perp * sway;
                float yaw = Mathf.Atan2(segDir.x, segDir.z) * Mathf.Rad2Deg;
                DrawBillboard(Hose, mid, new Vector2(segLen * 1.12f, width), yaw, color, altitude);
            }
            prev = cur;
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

    public static void DrawWetStain(Pawn pawn, float wetLeft, float wetRight, float altitude, Vector3 worldOffset = default)
    {
        if (pawn == null) return;
        float max = Mathf.Max(wetLeft, wetRight);
        if (max < 0.08f) return;
        Rot4 facing = PawnRenderPoseVisualHelper.OverlayFacing(pawn);
        Texture2D tex = WetForRotation(facing);
        if (tex == null) return;
        Vector3 basePos = pawn.DrawPos + worldOffset;
        basePos.y = altitude;
        float chestZ = PawnRenderPoseVisualHelper.ChestZ;
        float spread = PawnRenderPoseVisualHelper.ChestSpread;
        if (facing == Rot4.South || facing == Rot4.North)
        {
            float aL = Mathf.Clamp01(wetLeft) * 0.92f;
            float aR = Mathf.Clamp01(wetRight) * 0.92f;
            if (aL > 0.05f)
            {
                Vector3 p = basePos + ChestOffset(pawn, -spread, chestZ);
                DrawBillboard(tex, p, new Vector2(0.22f, 0.26f), RotationYaw(facing), new Color(1f, 1f, 1f, aL), altitude);
            }
            if (aR > 0.05f)
            {
                Vector3 p = basePos + ChestOffset(pawn, spread, chestZ);
                DrawBillboard(tex, p, new Vector2(0.22f, 0.26f), RotationYaw(facing), new Color(1f, 1f, 1f, aR), altitude);
            }
            return;
        }
        float sideA = facing == Rot4.East ? wetRight : wetLeft;
        sideA = Mathf.Clamp01(sideA) * 0.9f;
        if (sideA < 0.05f) return;
        float xOff = facing == Rot4.East ? spread : -spread;
        DrawBillboard(tex, basePos + ChestOffset(pawn, xOff, chestZ), new Vector2(0.24f, 0.28f), RotationYaw(facing),
            new Color(1f, 1f, 1f, sideA), altitude);
    }

    static Vector3 ChestOffset(Pawn pawn, float x, float z)
    {
        Vector3 local = new Vector3(x, 0f, z);
        return PawnRenderPoseVisualHelper.ShouldAlign(pawn)
            ? PawnRenderPoseVisualHelper.ChestLocalToWorldDelta(pawn, local)
            : local;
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

    /// <summary>裸体/上机时：胸前奶、腹股精液等挂液叠层；activityFlash 为活动闪动系数。</summary>
    public static void DrawBodyFluidRemind(Pawn pawn, BodyFluidVisualHelper.Levels levels, float activityFlash, float altitude)
    {
        if (pawn == null) return;
        float boost = 1f + activityFlash * 0.85f;
        Vector3 sway = BodyFluidVisualHelper.ActivitySwayOffset(pawn, activityFlash);
        if (levels.Milk01 > 0.05f)
        {
            float m = Mathf.Clamp01(levels.Milk01 * boost);
            DrawWetStain(pawn, m, m, altitude, sway);
        }

        Rot4 facing = PawnRenderPoseVisualHelper.OverlayFacing(pawn);
        Texture2D tex = WetForRotation(facing);
        if (tex == null) return;
        Vector3 basePos = pawn.DrawPos + sway;
        basePos.y = altitude;
        float yaw = RotationYaw(facing);

        if (levels.Cum01 > 0.05f && !BodyFluidOverlayDedup.PreferExternalBodyCumOverlay(pawn))
        {
            float a = Mathf.Clamp01(levels.Cum01 * boost) * 0.88f;
            Vector3 pelvis = basePos + MapLocalOffset(pawn, PelvisOffset(facing));
            DrawBillboard(tex, pelvis, new Vector2(0.2f, 0.22f), yaw, new Color(1f, 0.96f, 0.82f, a), altitude);
        }

        if (levels.GirlCum01 > 0.05f)
        {
            float a = Mathf.Clamp01(levels.GirlCum01 * boost) * 0.82f;
            Vector3 groin = basePos + MapLocalOffset(pawn, PelvisOffset(facing) + new Vector3(0.04f, 0f, -0.02f));
            DrawBillboard(tex, groin, new Vector2(0.16f, 0.18f), yaw, new Color(1f, 0.72f, 0.86f, a), altitude);
        }
    }

    static Vector3 MapLocalOffset(Pawn pawn, Vector3 local) =>
        PawnRenderPoseVisualHelper.ShouldAlign(pawn)
            ? PawnRenderPoseVisualHelper.PelvisLocalToWorldDelta(pawn, local)
            : local;

    static Vector3 PelvisOffset(Rot4 rot)
    {
        if (rot == Rot4.North) return new Vector3(0f, 0f, -0.1f);
        if (rot == Rot4.East) return new Vector3(0.1f, 0f, -0.04f);
        if (rot == Rot4.West) return new Vector3(-0.1f, 0f, -0.04f);
        return new Vector3(0f, 0f, -0.12f);
    }

    static readonly Dictionary<Texture2D, Material> BillboardMats = new();
    static MaterialPropertyBlock _billboardMpb;

    static Material BillboardMaterial(Texture2D tex)
    {
        if (!BillboardMats.TryGetValue(tex, out Material mat))
        {
            mat = MaterialPool.MatFrom(tex, ShaderDatabase.Transparent, Color.white);
            BillboardMats[tex] = mat;
        }
        return mat;
    }

    public static void DrawBillboardPublic(Texture2D tex, Vector3 worldPos, Vector2 size, float yawDeg, Color color, float altitude)
        => DrawBillboard(tex, worldPos, size, yawDeg, color, altitude);

    static void DrawBillboard(Texture2D tex, Vector3 worldPos, Vector2 size, float yawDeg, Color color, float altitude)
    {
        if (tex == null) return;
        worldPos.y = altitude;
        Material mat = BillboardMaterial(tex);
        _billboardMpb ??= new MaterialPropertyBlock();
        _billboardMpb.SetColor(ShaderPropertyIDs.Color, color);
        Quaternion q = Quaternion.AngleAxis(yawDeg, Vector3.up);
        Matrix4x4 matrix = Matrix4x4.TRS(worldPos, q, new Vector3(size.x, 1f, size.y));
        Graphics.DrawMesh(MeshPool.plane10, matrix, mat, 0, null, 0, _billboardMpb);
    }
}