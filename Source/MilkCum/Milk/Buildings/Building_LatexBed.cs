using System.Collections.Generic;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.Buildings;

/// <summary>
/// Active latex nursing bed (Single 1x2 and Double 2x2).
/// Pauses active suit decay during sleep (wired via LatexAssimilationSystem.ShouldPauseSuitDecay),
/// gently restores HP on damaged active latex suits, gives comfort to skin-assimilated or latex-clad sleepers
/// (mild mugginess to bare unassimilated pawns), and provides surgical bonus via XML statOffsets.
/// Never advances deep assimilation.
/// </summary>
[StaticConstructorOnStartup]
public class Building_LatexBed : Building_Bed
{
    static readonly Texture2D TexBed1Membrane = ContentFinder<Texture2D>.Get("Things/Building/LatexBed/Bed1_Membrane", false);
    static readonly Texture2D TexBed2Ready = ContentFinder<Texture2D>.Get("Things/Building/LatexBed/Bed2_Ready", false);
    static readonly Texture2D TexBed2Sealed = ContentFinder<Texture2D>.Get("Things/Building/LatexBed/Bed2_Sealed", false);
    static readonly Texture2D TexBed2Unpowered = ContentFinder<Texture2D>.Get("Things/Building/LatexBed/Bed2_Unpowered", false);
    static readonly Dictionary<Texture2D, Material> LayerMats = new();

    CompPowerTrader powerComp;

    public bool IsDouble => def.size.x >= 2 || def.size.z >= 2;
    public bool IsPowered => powerComp == null || powerComp.PowerOn;

    public override void SpawnSetup(Map map, bool respawningAfterLoad)
    {
        base.SpawnSetup(map, respawningAfterLoad);
        powerComp = GetComp<CompPowerTrader>();
    }

    protected override void DrawAt(Vector3 drawLoc, bool flip = false)
    {
        base.DrawAt(drawLoc, flip);

        Texture2D overlay = SelectMembraneTexture();
        if (overlay == null) return;

        Material mat = GetTransparentMat(overlay);
        if (mat == null) return;

        Vector3 pos = drawLoc;
        pos.y = AltitudeLayer.BuildingOnTop.AltitudeFor() + 0.01f;
        Vector2 size = def.graphicData != null ? def.graphicData.drawSize : new Vector2(def.size.x, def.size.z);
        Matrix4x4 matrix = Matrix4x4.TRS(pos, Rotation.AsQuat, new Vector3(size.x, 1f, size.y));
        Graphics.DrawMesh(MeshPool.plane10, matrix, mat, 0);
    }

    Texture2D SelectMembraneTexture()
    {
        if (!IsDouble)
            return TexBed1Membrane;
        if (!IsPowered)
            return TexBed2Unpowered ?? TexBed2Ready;
        return AnyOccupants ? (TexBed2Sealed ?? TexBed2Ready) : TexBed2Ready;
    }

    static Material GetTransparentMat(Texture2D tex)
    {
        if (tex == null) return null;
        if (!LayerMats.TryGetValue(tex, out Material mat) || mat == null)
        {
            mat = MaterialPool.MatFrom(tex, ShaderDatabase.Transparent, Color.white);
            LayerMats[tex] = mat;
        }
        return mat;
    }

    public override void TickRare()
    {
        base.TickRare();
        if (!Spawned || !AnyOccupants) return;

        int healAmount = IsPowered ? 2 : 1;
        int slots = SleepingSlotsCount;
        for (int i = 0; i < slots; i++)
        {
            Pawn sleeper = GetCurOccupant(i);
            if (sleeper == null || sleeper.Dead || sleeper.Destroyed) continue;

            bool hasLatexSuit = false;
            List<Apparel> worn = sleeper.apparel?.WornApparel;
            if (worn != null)
            {
                for (int w = 0; w < worn.Count; w++)
                {
                    Apparel ap = worn[w];
                    if (ap?.TryGetComp<Comp_LivingLatexSuit>() == null) continue;
                    hasLatexSuit = true;
                    if (ap.HitPoints < ap.MaxHitPoints)
                        ap.HitPoints = Mathf.Min(ap.MaxHitPoints, ap.HitPoints + healAmount);
                }
            }

            float skinSev = GetSkinSeverity(sleeper);
            bool hasAnyLatexApparel = hasLatexSuit || HasAnyLatexApparelTag(sleeper);

            if (hasLatexSuit || skinSev >= 0.50f)
            {
                ApplyTimedHediff(sleeper, MilkCumDefOf.MilkCum_LatexBedRested, 15000);
                RemoveHediff(sleeper, MilkCumDefOf.MilkCum_LatexBedMuggy);
            }
            else if (skinSev < 0.25f && !hasAnyLatexApparel)
            {
                ApplyTimedHediff(sleeper, MilkCumDefOf.MilkCum_LatexBedMuggy, 10000);
            }
        }
    }

    static float GetSkinSeverity(Pawn pawn)
    {
        if (pawn?.health?.hediffSet == null || MilkCumDefOf.MilkCum_LatexPart_Skin == null)
            return 0f;
        Hediff h = pawn.health.hediffSet.GetFirstHediffOfDef(MilkCumDefOf.MilkCum_LatexPart_Skin);
        return h?.Severity ?? 0f;
    }

    static bool HasAnyLatexApparelTag(Pawn pawn)
    {
        List<Apparel> worn = pawn?.apparel?.WornApparel;
        if (worn == null) return false;
        for (int i = 0; i < worn.Count; i++)
        {
            List<string> tags = worn[i]?.def?.apparel?.tags;
            if (tags != null && tags.Contains("MilkCum_LatexApparel"))
                return true;
        }
        return false;
    }

    static void ApplyTimedHediff(Pawn pawn, HediffDef def, int ticks)
    {
        if (pawn?.health == null || def == null) return;
        Hediff existing = pawn.health.hediffSet.GetFirstHediffOfDef(def);
        if (existing == null)
            existing = pawn.health.AddHediff(def);
        HediffComp_Disappears disp = (existing as HediffWithComps)?.TryGetComp<HediffComp_Disappears>();
        if (disp != null)
            disp.ticksToDisappear = ticks;
    }

    static void RemoveHediff(Pawn pawn, HediffDef def)
    {
        if (pawn?.health?.hediffSet == null || def == null) return;
        Hediff h = pawn.health.hediffSet.GetFirstHediffOfDef(def);
        if (h != null)
            pawn.health.RemoveHediff(h);
    }
}
