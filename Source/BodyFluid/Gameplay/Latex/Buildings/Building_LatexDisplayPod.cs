using System.Collections.Generic;
using System.Text;
using BodyFluid.Core;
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
/// Active latex display pod (1x1 showcase &amp; standby hangar).
/// Freezes hunger (0.05x) and mood, pauses active suit decay (0x), projects dynamic room beauty (+8 to +35)
/// via StatPart_LatexDisplayBeauty, gently suppresses nearby slaves in the same room, and lets producers
/// holding a brain neural key remotely deploy a 100%-assimilated occupant into combat.
/// </summary>
[StaticConstructorOnStartup]
public class Building_LatexDisplayPod : Building_LatexOccupantPod
{
    static readonly Texture2D TexBase = ContentFinder<Texture2D>.Get("Things/Building/LatexDisplayPod/DisplayPod_Base", false);
    static readonly Texture2D TexFront = ContentFinder<Texture2D>.Get("Things/Building/LatexDisplayPod/DisplayPod_FrontOverlay", false);
    static readonly Texture2D TexActive = ContentFinder<Texture2D>.Get("Things/Building/LatexDisplayPod/DisplayPod_ActiveOverlay", false);
    static readonly Texture2D TexResting = ContentFinder<Texture2D>.Get("Things/Building/LatexDisplayPod/DisplayPod_RestingOverlay", false);
    static readonly Texture2D TexUnpowered = ContentFinder<Texture2D>.Get("Things/Building/LatexDisplayPod/DisplayPod_UnpoweredOverlay", false);

    float moodSnapshot = -1f;

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref moodSnapshot, "moodSnapshot", -1f);
    }

    protected override void OnPawnAccepted(Pawn pawn)
    {
        moodSnapshot = pawn.needs?.mood?.CurLevel ?? -1f;
        LatexCommonUtil.SetHediff(pawn, BodyFluidDefOf.BodyFluid_LatexDisplayStasis, true);
        Map?.mapDrawer?.MapMeshDirty(Position, MapMeshFlagDefOf.Things);
    }

    public void EjectContents()
    {
        Pawn occ = Occupant;
        if (occ != null)
            LatexCommonUtil.SetHediff(occ, BodyFluidDefOf.BodyFluid_LatexDisplayStasis, false);
        moodSnapshot = -1f;
        DropInnerContents();
    }

    public override void Destroy(DestroyMode mode = DestroyMode.Vanish)
    {
        EjectContents();
        base.Destroy(mode);
    }

    public float ComputeDynamicBeauty()
    {
        Pawn occ = Occupant;
        if (occ == null || !IsPowered) return 0f;

        float beauty = 8f;
        float pawnBeauty = Mathf.Clamp(occ.GetStatValue(StatDefOf.PawnBeauty, true), -2f, 4f);
        beauty += Mathf.Max(0f, pawnBeauty * 3.5f);

        // Best active latex suit quality bonus
        float suitBonus = 0f;
        List<Apparel> worn = occ.apparel?.WornApparel;
        if (worn != null)
        {
            for (int i = 0; i < worn.Count; i++)
            {
                Apparel ap = worn[i];
                if (ap?.TryGetComp<Comp_LivingLatexSuit>() == null) continue;
                CompQuality q = ap.TryGetComp<CompQuality>();
                float qMult = q != null ? ((int)q.Quality + 1) / 7f : 0.4f;
                suitBonus = Mathf.Max(suitBonus, 2f + qMult * 6f);
            }
        }
        beauty += suitBonus;

        // Assimilation completion bonus
        HediffComp_LatexAssimilation ctrl = LatexAssimilationSystem.GetController(occ);
        if (ctrl != null)
            beauty += ctrl.cachedOverallProgress * 8f;

        return Mathf.Clamp(beauty, 8f, 35f);
    }

    public override void TickRare()
    {
        base.TickRare();
        if (!Spawned || !HasOccupant) return;

        if (!IsPowered)
        {
            EjectContents();
            return;
        }

        Pawn occ = Occupant;
        if (occ == null || occ.Dead || occ.Destroyed)
        {
            EjectContents();
            return;
        }

        LatexCommonUtil.SetHediff(occ, BodyFluidDefOf.BodyFluid_LatexDisplayStasis, true);

        // Freeze mood snapshot
        if (occ.needs?.mood != null)
        {
            if (moodSnapshot < 0f)
                moodSnapshot = occ.needs.mood.CurLevel;
            else
                occ.needs.mood.CurLevel = moodSnapshot;
        }

        // Gently suppress nearby slaves in the same room
        Room myRoom = this.GetRoom();
        if (myRoom != null && !myRoom.PsychologicallyOutdoors && Map?.mapPawns?.SlavesOfColonySpawned != null)
        {
            var slaves = Map.mapPawns.SlavesOfColonySpawned;
            for (int i = 0; i < slaves.Count; i++)
            {
                Pawn other = slaves[i];
                if (other == null || other.Dead) continue;
                if (other.GetRoom() != myRoom) continue;
                Need_Suppression sup = other.needs?.TryGetNeed<Need_Suppression>();
                if (sup != null)
                    sup.CurLevel = Mathf.Min(1f, sup.CurLevel + 0.008f);
            }
        }
    }

    protected override void DrawAt(Vector3 drawLoc, bool flip = false)
    {
        Vector2 size = def.graphicData != null ? def.graphicData.drawSize : new Vector2(1.6f, 2.2f);
        if (TexBase != null)
            LatexCommonUtil.DrawLayer(TexBase, drawLoc, AltitudeLayer.Building.AltitudeFor(), size);

        Pawn occ = Occupant;
        if (occ != null)
        {
            Vector3 pawnPos = drawLoc + new Vector3(0f, 0f, 0.1f);
            pawnPos.y = AltitudeLayer.MoteOverheadLow.AltitudeFor() - 0.05f;
            occ.Drawer.renderer.RenderPawnAt(pawnPos, Rot4.South);
        }

        Texture2D state = !IsPowered ? TexUnpowered : (HasOccupant ? TexActive : TexResting);
        if (state != null)
            LatexCommonUtil.DrawLayer(state, drawLoc, AltitudeLayer.BuildingOnTop.AltitudeFor(), size);
        if (TexFront != null)
            LatexCommonUtil.DrawLayer(TexFront, drawLoc, AltitudeLayer.BuildingOnTop.AltitudeFor() + 0.02f, size);
    }

    public static IEnumerable<Building_LatexDisplayPod> AllPodsOnMap(Map map)
    {
        if (map?.listerBuildings == null || BodyFluidDefOf.BodyFluid_LatexDisplayPod == null) yield break;
        foreach (Building b in map.listerBuildings.AllBuildingsColonistOfDef(BodyFluidDefOf.BodyFluid_LatexDisplayPod))
        {
            if (b is Building_LatexDisplayPod pod)
                yield return pod;
        }
    }

    public override string GetInspectString()
    {
        var sb = new StringBuilder();
        string baseStr = base.GetInspectString();
        if (!baseStr.NullOrEmpty())
            sb.AppendLine(baseStr);

        if (HasOccupant)
        {
            sb.AppendLine("BodyFluid.LatexDisplayPod.InspectOccupant".Translate(Occupant.LabelShort));
            sb.Append("BodyFluid.LatexDisplayPod.InspectBeauty".Translate(ComputeDynamicBeauty().ToString("F0")));
        }
        else
        {
            sb.Append("BodyFluid.LatexDisplayPod.InspectEmpty".Translate());
        }
        return sb.ToString();
    }

    public override IEnumerable<Gizmo> GetGizmos()
    {
        foreach (Gizmo g in base.GetGizmos())
            yield return g;

        if (HasOccupant)
        {
            yield return new Command_Action
            {
                defaultLabel = "BodyFluid.LatexDisplayPod.EjectLabel".Translate(),
                defaultDesc = "BodyFluid.LatexDisplayPod.EjectDesc".Translate(),
                icon = EjectIcon,
                action = EjectContents,
            };
        }
    }

    static Texture2D _cachedEjectIcon;
    static Texture2D EjectIcon => _cachedEjectIcon ??= ContentFinder<Texture2D>.Get("UI/Commands/PodEject", false) ?? BaseContent.BadTex;
}

/// <summary>
/// StatPart adding dynamic showcase beauty (+8..+35) to an occupied powered Building_LatexDisplayPod.
/// </summary>
public class StatPart_LatexDisplayBeauty : StatPart
{
    public override void TransformValue(StatRequest req, ref float val)
    {
        if (req.Thing is Building_LatexDisplayPod pod && pod.HasOccupant && pod.IsPowered)
            val += pod.ComputeDynamicBeauty();
    }

    public override string ExplanationPart(StatRequest req)
    {
        if (req.Thing is Building_LatexDisplayPod pod && pod.HasOccupant && pod.IsPowered)
        {
            float bonus = pod.ComputeDynamicBeauty();
            return "BodyFluid.LatexDisplayPod.BeautyExplain".Translate(pod.Occupant.LabelShort, bonus.ToString("F0"));
        }
        return null;
    }
}
