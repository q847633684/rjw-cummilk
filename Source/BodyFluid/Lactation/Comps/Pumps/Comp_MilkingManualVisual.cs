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

public class CompProperties_MilkingManualVisual : CompProperties
{
    public CompProperties_MilkingManualVisual() => compClass = typeof(Comp_MilkingManualVisual);
}

/// <summary>
/// Visual overlay for the manual milking pump (BodyFluid_MilkingPump):
/// tank liquid gauge, single gently swaying drainage hose, slow hand-pump
/// suction micro-pulse at the jar mouth, and throttled milk drop flecks.
/// </summary>
[StaticConstructorOnStartup]
public class Comp_MilkingManualVisual : ThingComp
{
    const float ManualStrokeCount = 4f;
    const int FleckIntervalTicks = 35;

    static readonly Vector3 TankGaugeOffset = new(-0.18f, 0f, 0.14f);
    static readonly Vector3 JarMouthOffset = new(-0.15f, 0f, 0.16f);

    static readonly Texture2D PulseTex;
    static readonly Material PulseMat;
    static MaterialPropertyBlock _pulseMpb;

    Pawn _cachedUser;
    int _lastFleckTick = -99999;

    static Comp_MilkingManualVisual()
    {
        const int w = 24;
        const int h = 12;
        PulseTex = new Texture2D(w, h, TextureFormat.RGBA32, mipChain: false)
        {
            name = "BodyFluid_ManualPumpPulse",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
        };
        var pixels = new Color[w * h];
        for (int y = 0; y < h; y++)
        {
            float ny = (y + 0.5f) / h * 2f - 1f;
            for (int x = 0; x < w; x++)
            {
                float nx = (x + 0.5f) / w * 2f - 1f;
                float distSq = nx * nx + ny * ny;
                float alpha = Mathf.Clamp01(1f - distSq);
                alpha *= alpha;
                pixels[y * w + x] = new Color(1f, 1f, 1f, alpha);
            }
        }
        PulseTex.SetPixels(pixels);
        PulseTex.Apply(updateMipmaps: false, makeNoLongerReadable: true);
        PulseMat = MaterialPool.MatFrom(PulseTex, ShaderDatabase.Transparent, Color.white);
    }

    public override void PostDraw()
    {
        base.PostDraw();
        if (parent is not Building_Milking bench || !bench.Spawned) return;

        float altitude = AltitudeLayer.BuildingOnTop.AltitudeFor();
        Vector3 root = bench.DrawPos;
        root.y = altitude;

        MilkingElectricVisualHelper.DrawTankGauge(bench, root + TankGaugeOffset, altitude);

        Pawn user = ResolveActiveUser(bench);
        if (user == null) return;

        Vector3 userPos = user.DrawPos;
        userPos.y = altitude;
        Vector3 toUser = userPos - root;
        toUser.y = 0f;
        if (toUser.sqrMagnitude < 1e-4f) toUser = Vector3.forward;
        toUser.Normalize();

        Vector3 jarMouth = root + JarMouthOffset;
        Vector3 chestHub = userPos + toUser * 0.1f;

        float phaseAngle = bench.MilkingVisualProgress01 * Mathf.PI * 2f * ManualStrokeCount;
        float swayPhase = phaseAngle + bench.thingIDNumber * 0.05f;
        BodyFluidMapVisualHelper.DrawHose(jarMouth, chestHub, altitude, swayPhase);

        float pulse = Mathf.Sin(phaseAngle);
        float pulse01 = 0.5f + 0.5f * pulse;
        Vector3 pulsePos = jarMouth + new Vector3(0f, 0f, 0.024f * pulse);
        pulsePos.y = altitude + 0.005f;

        Color barColor = new(0.98f, 0.96f, 0.90f, Mathf.Lerp(0.28f, 0.62f, pulse01));
        _pulseMpb ??= new MaterialPropertyBlock();
        _pulseMpb.SetColor(ShaderPropertyIDs.Color, barColor);
        Vector3 scale = new(Mathf.Lerp(0.085f, 0.115f, pulse01), 1f, Mathf.Lerp(0.032f, 0.048f, pulse01));
        Matrix4x4 matrix = Matrix4x4.TRS(pulsePos, Quaternion.identity, scale);
        Graphics.DrawMesh(MeshPool.plane10, matrix, PulseMat, 0, null, 0, _pulseMpb);
    }

    public override void CompTick()
    {
        base.CompTick();
        if (parent is not Building_Milking bench || !bench.Spawned) return;

        if (parent.IsHashIntervalTick(15))
        {
            _cachedUser = bench.MilkingVisualUser;
            if (!IsValidSessionUser(bench, _cachedUser))
                _cachedUser = null;
        }

        if (Find.TickManager == null || bench.Map == null) return;
        int now = Find.TickManager.TicksGame;
        if (now - _lastFleckTick < FleckIntervalTicks) return;

        Pawn user = ResolveActiveUser(bench);
        if (user == null || user.Map != bench.Map) return;

        _lastFleckTick = now;
        SpawnJarMouthFleck(bench, user);
    }

    Pawn ResolveActiveUser(Building_Milking bench)
    {
        Pawn user = bench.MilkingVisualUser ?? _cachedUser;
        return IsValidSessionUser(bench, user) ? user : null;
    }

    static bool IsValidSessionUser(Building_Milking bench, Pawn user)
    {
        return user != null
            && user.Spawned
            && !user.Dead
            && user.RaceProps.Humanlike
            && bench.VisualSessionMatches(user);
    }

    static void SpawnJarMouthFleck(Building_Milking bench, Pawn user)
    {
        FleckDef fleck = BodyFluidDefOf.BodyFluid_MilkChestDrop;
        if (fleck == null || bench.Map == null) return;

        Vector3 jarMouth = bench.DrawPos + JarMouthOffset;
        jarMouth.x += Rand.Range(-0.025f, 0.025f);
        jarMouth.z += Rand.Range(-0.015f, 0.02f);
        jarMouth.y = AltitudeLayer.MoteOverhead.AltitudeFor();

        Vector3 toUser = user.DrawPos - jarMouth;
        toUser.y = 0f;
        Vector3 driftDir = toUser.sqrMagnitude > 1e-4f
            ? (Vector3.forward * 0.65f + toUser.normalized * 0.35f).normalized
            : Vector3.forward;

        FleckCreationData data = FleckMaker.GetDataStatic(jarMouth, bench.Map, fleck, Rand.Range(0.25f, 0.42f));
        data.velocityAngle = Mathf.Atan2(driftDir.x, driftDir.z) * Mathf.Rad2Deg + Rand.Range(-22f, 22f);
        data.velocitySpeed = Rand.Range(0.10f, 0.22f);
        data.rotation = Rand.Range(0f, 360f);
        bench.Map.flecks.CreateFleck(data);
    }
}
