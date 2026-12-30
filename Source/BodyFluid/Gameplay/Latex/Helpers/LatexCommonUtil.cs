using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Latex;

/// <summary>
/// Shared drawing, hediff, active-latex apparel, fluid stack, and producer-menu utilities
/// used across the active latex ecosystem buildings and components.
/// </summary>
[StaticConstructorOnStartup]
public static class LatexCommonUtil
{
    static readonly Dictionary<Texture2D, Material> TransparentLayerMats = new();
    static MaterialPropertyBlock _mpb;

    public static Material GetTransparentMat(Texture2D tex)
    {
        if (tex == null) return null;
        if (!TransparentLayerMats.TryGetValue(tex, out Material mat) || mat == null)
        {
            mat = MaterialPool.MatFrom(tex, ShaderDatabase.Transparent, Color.white);
            TransparentLayerMats[tex] = mat;
        }
        return mat;
    }

    public static void DrawLayer(Texture2D tex, Vector3 pos, float y, Vector2 size)
    {
        Material mat = GetTransparentMat(tex);
        if (mat == null) return;
        pos.y = y;
        Matrix4x4 matrix = Matrix4x4.TRS(pos, Quaternion.identity, new Vector3(size.x, 1f, size.y));
        Graphics.DrawMesh(MeshPool.plane10, matrix, mat, 0);
    }

    public static void DrawLayer(Texture2D tex, Vector3 pos, float y, Vector2 size, Color tint)
    {
        Material mat = GetTransparentMat(tex);
        if (mat == null) return;
        _mpb ??= new MaterialPropertyBlock();
        _mpb.Clear();
        _mpb.SetColor(ShaderPropertyIDs.Color, tint);
        pos.y = y;
        Matrix4x4 matrix = Matrix4x4.TRS(pos, Quaternion.identity, new Vector3(size.x, 1f, size.y));
        Graphics.DrawMesh(MeshPool.plane10, matrix, mat, 0, null, 0, _mpb);
    }

    public static void DrawLayerRotated(Texture2D tex, Vector3 pos, float y, Vector2 size, Quaternion rot)
    {
        Material mat = GetTransparentMat(tex);
        if (mat == null) return;
        pos.y = y;
        Matrix4x4 matrix = Matrix4x4.TRS(pos, rot, new Vector3(size.x, 1f, size.y));
        Graphics.DrawMesh(MeshPool.plane10, matrix, mat, 0);
    }

    public static void DrawLayerRotated(Texture2D tex, Vector3 pos, float y, Vector2 size, Quaternion rot, Color tint)
    {
        Material mat = GetTransparentMat(tex);
        if (mat == null) return;
        _mpb ??= new MaterialPropertyBlock();
        _mpb.Clear();
        _mpb.SetColor(ShaderPropertyIDs.Color, tint);
        pos.y = y;
        Matrix4x4 matrix = Matrix4x4.TRS(pos, rot, new Vector3(size.x, 1f, size.y));
        Graphics.DrawMesh(MeshPool.plane10, matrix, mat, 0, null, 0, _mpb);
    }

    public static void SetHediff(Pawn pawn, HediffDef def, bool active)
    {
        if (def == null || pawn?.health?.hediffSet == null) return;
        Hediff existing = pawn.health.hediffSet.GetFirstHediffOfDef(def);
        if (active && existing == null)
            pawn.health.AddHediff(def);
        else if (!active && existing != null)
            pawn.health.RemoveHediff(existing);
    }

    public static void RemoveHediff(Pawn pawn, HediffDef def) => SetHediff(pawn, def, false);

    public static void ApplyTimedHediff(Pawn pawn, HediffDef def, int ticksToDisappear)
    {
        if (pawn?.health?.hediffSet == null || def == null) return;
        Hediff existing = pawn.health.hediffSet.GetFirstHediffOfDef(def)
            ?? pawn.health.AddHediff(def);
        HediffComp_Disappears disp = (existing as HediffWithComps)?.TryGetComp<HediffComp_Disappears>();
        if (disp != null)
            disp.ticksToDisappear = ticksToDisappear;
    }

    public static bool HasAnyLatexApparelTag(Pawn pawn)
    {
        List<Apparel> worn = pawn?.apparel?.WornApparel;
        if (worn == null) return false;
        for (int i = 0; i < worn.Count; i++)
        {
            List<string> tags = worn[i]?.def?.apparel?.tags;
            if (tags != null && tags.Contains("BodyFluid_LatexApparel"))
                return true;
        }
        return false;
    }

    public static bool TryFindMismatchedActiveSuitProducer(Pawn pawn, Pawn requiredProducer, out Pawn mismatchedProducer)
    {
        mismatchedProducer = null;
        if (pawn == null || requiredProducer == null) return false;

        List<Apparel> worn = pawn.apparel?.WornApparel;
        if (worn == null) return false;
        for (int i = 0; i < worn.Count; i++)
        {
            Apparel ap = worn[i];
            if (ap?.TryGetComp<Comp_LivingLatexSuit>() == null) continue;
            Pawn suitProd = ap.TryGetComp<Comp_ShowProducer>()?.producer;
            if (suitProd != null && suitProd != requiredProducer)
            {
                mismatchedProducer = suitProd;
                return true;
            }
        }
        return false;
    }

    public static void RepairActiveSuitsFree(Pawn pawn, int healPerSuit, out bool anyActiveSuit)
    {
        anyActiveSuit = false;
        List<Apparel> worn = pawn?.apparel?.WornApparel;
        if (worn == null) return;
        for (int i = 0; i < worn.Count; i++)
        {
            Apparel ap = worn[i];
            if (ap?.TryGetComp<Comp_LivingLatexSuit>() == null) continue;
            anyActiveSuit = true;
            if (healPerSuit > 0 && ap.def?.useHitPoints == true && ap.HitPoints < ap.MaxHitPoints)
                ap.HitPoints = Mathf.Min(ap.MaxHitPoints, ap.HitPoints + healPerSuit);
        }
    }

    public static void RepairActiveSuitsWithFluid(
        Pawn pawn,
        Pawn requiredProducer,
        int maxHpPerSuit,
        float hpPerEssence,
        Func<float, bool> tryConsumeFluid)
    {
        if (pawn == null || requiredProducer == null || tryConsumeFluid == null || maxHpPerSuit <= 0 || hpPerEssence <= 0f)
            return;

        List<Apparel> worn = pawn.apparel?.WornApparel;
        if (worn == null) return;
        for (int i = 0; i < worn.Count; i++)
        {
            Apparel ap = worn[i];
            if (ap?.TryGetComp<Comp_LivingLatexSuit>() == null) continue;
            Pawn sp = ap.TryGetComp<Comp_ShowProducer>()?.producer;
            if (sp != null && sp != requiredProducer) continue;
            if (ap.def?.useHitPoints != true || ap.HitPoints >= ap.MaxHitPoints) continue;

            int needHp = Math.Min(maxHpPerSuit, ap.MaxHitPoints - ap.HitPoints);
            float cost = needHp / hpPerEssence;
            if (tryConsumeFluid(cost))
                ap.HitPoints = Math.Min(ap.MaxHitPoints, ap.HitPoints + needHp);
        }
    }

    public static void ConsumeThingStack(Thing thing, int take)
    {
        if (thing == null || take <= 0) return;
        if (take < thing.stackCount)
        {
            thing.SplitOff(take).Destroy(DestroyMode.Vanish);
        }
        else
        {
            thing.holdingOwner?.Remove(thing);
            thing.Destroy(DestroyMode.Vanish);
        }
    }

    public static void SpawnStampedStacks(
        ThingDef def,
        int totalUnits,
        IntVec3 pos,
        Map map,
        Pawn producer,
        PawnKindDef kind,
        LivingLatexLineage lineage)
    {
        if (def == null || map == null || totalUnits <= 0) return;

        int remaining = totalUnits;
        int limit = Math.Max(1, def.stackLimit);
        while (remaining > 0)
        {
            int count = Math.Min(remaining, limit);
            remaining -= count;
            Thing stack = ThingMaker.MakeThing(def);
            stack.stackCount = count;

            Comp_ShowProducer show = stack.TryGetComp<Comp_ShowProducer>();
            if (show != null)
            {
                show.producer = producer;
                show.producerKind = kind ?? producer?.kindDef;
                show.milkQuality = -1f;
                show.isColostrum = false;
                show.flavorOrigin = MilkFlavorOrigin.None;
                show.mixedProducer = false;
            }
            Comp_LivingLatexFluid fluid = stack.TryGetComp<Comp_LivingLatexFluid>();
            if (fluid != null)
                fluid.lineage = lineage;

            GenPlace.TryPlaceThing(stack, pos, map, ThingPlaceMode.Near);
        }
    }

    public static void OpenColonistProducerMenu(
        Map map,
        string clearLabel,
        Action<Pawn> onSelect,
        bool includePrisoners = false,
        Func<Pawn, string> conflictLabel = null)
    {
        var opts = new List<FloatMenuOption>
        {
            new FloatMenuOption(clearLabel, () => onSelect?.Invoke(null)),
        };

        if (map?.mapPawns != null)
        {
            IEnumerable<Pawn> pool = includePrisoners
                ? map.mapPawns.FreeColonistsAndPrisonersSpawned
                : map.mapPawns.FreeColonists;
            if (pool != null)
            {
                var seen = new HashSet<Pawn>();
                foreach (Pawn p in pool)
                {
                    if (p == null || p.Dead || !seen.Add(p)) continue;
                    Pawn captured = p;
                    string conflict = conflictLabel?.Invoke(captured);
                    opts.Add(new FloatMenuOption(
                        conflict ?? captured.LabelShort,
                        conflict != null ? null : () => onSelect?.Invoke(captured)));
                }
            }
        }

        Find.WindowStack?.Add(new FloatMenu(opts));
    }
}
