using System.Collections.Generic;
using MilkCum.Milk.Helpers;
using MilkCum.Milk.SiblingBond;
using MilkCum.UI;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.Fluids;

/// <summary>对连双方之间画细半透明贴地垂弧软管（零全图扫描、视口裁剪、按液种微着色、同胞伴侣呼吸流光）。</summary>
public class MapComponent_CatheterHose : MapComponent
{
    static readonly Color HoseTint = new(0.72f, 0.86f, 0.92f, 0.40f);
    static readonly Color MilkHoseTint = new(0.96f, 0.94f, 0.88f, 0.46f);
    static readonly Color CumHoseTint = new(0.95f, 0.96f, 0.99f, 0.44f);
    static readonly Color GirlCumHoseTint = new(0.98f, 0.86f, 0.90f, 0.45f);
    static readonly Color LatexHoseTint = new(0.84f, 0.74f, 0.94f, 0.48f);
    static readonly Color TwinBondHoseTint = new(1f, 0.88f, 0.92f, 0.52f);
    static readonly Color TwinBondPulseTint = new(1f, 0.97f, 0.98f, 0.64f);
    static readonly Color TaijiGoldTint = new(0.98f, 0.85f, 0.42f, 0.78f);
    static readonly Color TaijiPurpleTint = new(0.76f, 0.56f, 0.98f, 0.78f);
    static readonly Color StretchWarnTint = new(0.98f, 0.45f, 0.25f, 0.72f);
    static readonly Vector3 WaistOffset = new(0f, 0f, -0.18f);

    readonly List<(Pawn a, Pawn b)> linkedPairsScratch = new(8);

    public MapComponent_CatheterHose(Map map) : base(map) { }

    public override void MapComponentUpdate()
    {
        if (!CatheterLinkUtility.HasAnyActiveLinks) return;
        CatheterLinkUtility.CollectLinkedPairsOnMap(map, linkedPairsScratch);
        if (linkedPairsScratch.Count == 0) return;

        CellRect viewRect = Find.CameraDriver != null
            ? Find.CameraDriver.CurrentViewRect.ExpandedBy(2)
            : CellRect.WholeMap(map);
        float alt = AltitudeLayer.FloorEmplacement.AltitudeFor();
        int ticks = Find.TickManager?.TicksGame ?? 0;

        for (int i = 0; i < linkedPairsScratch.Count; i++)
        {
            var (a, b) = linkedPairsScratch[i];
            if (!viewRect.Contains(a.Position) && !viewRect.Contains(b.Position)) continue;

            Vector3 pa = a.DrawPos + WaistOffset;
            Vector3 pb = b.DrawPos + WaistOffset;
            float dist = (pb - pa).MagnitudeHorizontal();
            float sag = Mathf.Clamp(dist * 0.16f, 0.10f, 0.55f);
            bool sameBed = a.CurrentBed() != null && a.CurrentBed() == b.CurrentBed();
            float stretch01 = (!sameBed && dist > 6f) ? Mathf.Clamp01((dist - 6f) / 4f) : 0f;
            if (stretch01 > 0f)
                sag *= Mathf.Lerp(1f, 0.35f, stretch01);

            bool isRetreating = MilkCum.Milk.Cultivation.BioTaijiResonanceSystem.IsRetreatingOnBed(a, b);
            bool isTwin = SiblingBondUtility.IsAdultSiblingRomancePair(a, b);
            Color tint;
            float width;
            if (isRetreating)
            {
                float pulse01 = 0.5f + 0.5f * Mathf.Sin(ticks * 0.06f + a.thingIDNumber);
                tint = Color.Lerp(TaijiGoldTint, TaijiPurpleTint, pulse01);
                width = 0.068f + 0.018f * pulse01;
            }
            else if (isTwin)
            {
                float pulse01 = 0.5f + 0.5f * Mathf.Sin(ticks * 0.045f + a.thingIDNumber);
                tint = Color.Lerp(TwinBondHoseTint, TwinBondPulseTint, pulse01);
                width = 0.055f + 0.015f * pulse01;
            }
            else
            {
                tint = ResolveFluidTint(a, b);
                width = 0.06f;
            }
            if (stretch01 > 0f)
                tint = Color.Lerp(tint, StretchWarnTint, stretch01);

            float phase = ticks * 0.05f + a.thingIDNumber * 0.13f;
            MilkCumMapVisualHelper.DrawArcHose(pa, pb, alt, sag, phase, width, tint);

            if (isRetreating)
            {
                AnatomyXRayTextures.EnsureInitialized();
                Texture2D glow = AnatomyXRayTextures.SoftGlow;
                if (glow != null)
                {
                    Vector3 control = 0.5f * (pa + pb) + new Vector3(0f, 0f, -sag);
                    control.y = alt + 0.01f;
                    float u1 = Mathf.Repeat(Time.realtimeSinceStartup * 0.45f, 1f);
                    float u2 = 1f - u1;
                    Vector3 pos1 = EvalQuadBezier(pa, control, pb, u1);
                    Vector3 pos2 = EvalQuadBezier(pa, control, pb, u2);
                    pos1.y = alt + 0.01f;
                    pos2.y = alt + 0.01f;
                    MilkCumMapVisualHelper.DrawBillboardPublic(glow, pos1, new Vector2(0.14f, 0.14f), 0f, TaijiGoldTint, alt + 0.01f);
                    MilkCumMapVisualHelper.DrawBillboardPublic(glow, pos2, new Vector2(0.14f, 0.14f), 0f, TaijiPurpleTint, alt + 0.01f);
                }
            }
        }
    }

    static Vector3 EvalQuadBezier(Vector3 p0, Vector3 p1, Vector3 p2, float t)
    {
        float omt = 1f - t;
        return omt * omt * p0 + 2f * omt * t * p1 + t * t * p2;
    }

    static Color ResolveFluidTint(Pawn a, Pawn b)
    {
        InfusedFluidKind kind = DominantBladderFluid(a);
        if (kind == InfusedFluidKind.None) kind = DominantBladderFluid(b);
        return kind switch
        {
            InfusedFluidKind.Milk => MilkHoseTint,
            InfusedFluidKind.Cum => CumHoseTint,
            InfusedFluidKind.GirlCum => GirlCumHoseTint,
            InfusedFluidKind.LivingLatex => LatexHoseTint,
            _ => HoseTint
        };
    }

    static InfusedFluidKind DominantBladderFluid(Pawn p)
    {
        var comp = FluidInfusionUtility.TryGet(p, FluidInfusionChamber.Bladder);
        if (comp?.entries == null || comp.entries.Count == 0) return InfusedFluidKind.None;
        InfusedFluidKind best = InfusedFluidKind.None;
        float bestAmt = 0f;
        for (int i = 0; i < comp.entries.Count; i++)
        {
            var e = comp.entries[i];
            if (e != null && e.amount > bestAmt)
            {
                bestAmt = e.amount;
                best = e.kind;
            }
        }
        return best;
    }
}
