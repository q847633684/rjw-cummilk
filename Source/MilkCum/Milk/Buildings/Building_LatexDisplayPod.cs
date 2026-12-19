using System.Collections.Generic;
using System.Text;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.Buildings;

/// <summary>
/// Active latex display pod (1x1 showcase &amp; standby hangar).
/// Freezes hunger (0.05x) and mood, pauses active suit decay (0x), projects dynamic room beauty (+8 to +35)
/// via StatPart_LatexDisplayBeauty, gently suppresses nearby slaves in the same room, and lets producers
/// holding a brain neural key remotely deploy a 100%-assimilated occupant into combat.
/// </summary>
[StaticConstructorOnStartup]
public class Building_LatexDisplayPod : Building, IThingHolder
{
    static readonly Texture2D TexBase = ContentFinder<Texture2D>.Get("Things/Building/LatexDisplayPod/DisplayPod_Base", false);
    static readonly Texture2D TexFront = ContentFinder<Texture2D>.Get("Things/Building/LatexDisplayPod/DisplayPod_FrontOverlay", false);
    static readonly Texture2D TexActive = ContentFinder<Texture2D>.Get("Things/Building/LatexDisplayPod/DisplayPod_ActiveOverlay", false);
    static readonly Texture2D TexResting = ContentFinder<Texture2D>.Get("Things/Building/LatexDisplayPod/DisplayPod_RestingOverlay", false);
    static readonly Texture2D TexUnpowered = ContentFinder<Texture2D>.Get("Things/Building/LatexDisplayPod/DisplayPod_UnpoweredOverlay", false);
    static readonly Dictionary<Texture2D, Material> LayerMats = new();

    ThingOwner<Thing> innerContainer;
    CompPowerTrader powerComp;
    CompBreakdownable breakdownComp;
    float moodSnapshot = -1f;

    public Building_LatexDisplayPod()
    {
        innerContainer = new ThingOwner<Thing>(this, oneStackOnly: false, LookMode.Deep);
    }

    public Pawn Occupant => innerContainer != null && innerContainer.Count > 0 ? innerContainer[0] as Pawn : null;
    public bool HasOccupant => Occupant != null;
    public bool IsPowered => (powerComp == null || powerComp.PowerOn) && (breakdownComp == null || !breakdownComp.BrokenDown);

    public override void SpawnSetup(Map map, bool respawningAfterLoad)
    {
        base.SpawnSetup(map, respawningAfterLoad);
        powerComp = GetComp<CompPowerTrader>();
        breakdownComp = GetComp<CompBreakdownable>();
    }

    public ThingOwner GetDirectlyHeldThings() => innerContainer;

    public void GetChildHolders(List<IThingHolder> outChildren)
    {
        ThingOwnerUtility.AppendThingHoldersFromThings(outChildren, GetDirectlyHeldThings());
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Deep.Look(ref innerContainer, "innerContainer", this);
        Scribe_Values.Look(ref moodSnapshot, "moodSnapshot", -1f);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
            innerContainer ??= new ThingOwner<Thing>(this, oneStackOnly: false, LookMode.Deep);
    }

    public bool TryAcceptPawn(Pawn pawn)
    {
        if (pawn == null || pawn.Destroyed || pawn.Dead || HasOccupant) return false;
        moodSnapshot = pawn.needs?.mood?.CurLevel ?? -1f;
        if (pawn.Spawned)
            pawn.DeSpawn(DestroyMode.WillReplace);
        pawn.holdingOwner?.Remove(pawn);
        if (!innerContainer.TryAdd(pawn, canMergeWithExistingStacks: false))
        {
            if (Map != null)
                GenSpawn.Spawn(pawn, InteractionCell.IsValid ? InteractionCell : Position, Map);
            return false;
        }
        ApplyStasis(pawn);
        Map?.mapDrawer?.MapMeshDirty(Position, MapMeshFlagDefOf.Things);
        return true;
    }

    public void EjectContents()
    {
        Pawn occ = Occupant;
        if (occ != null)
            RemoveStasis(occ);
        moodSnapshot = -1f;

        if (innerContainer != null && innerContainer.Count > 0 && Map != null)
        {
            IntVec3 dropCell = def.hasInteractionCell && InteractionCell.Walkable(Map) ? InteractionCell : Position;
            innerContainer.TryDropAll(dropCell, Map, ThingPlaceMode.Near);
        }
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

        ApplyStasis(occ);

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
        if (myRoom != null && !myRoom.PsychologicallyOutdoors && Map?.mapPawns?.AllPawnsSpawned != null)
        {
            var pawns = Map.mapPawns.AllPawnsSpawned;
            for (int i = 0; i < pawns.Count; i++)
            {
                Pawn other = pawns[i];
                if (other == null || other.Dead || !other.IsSlaveOfColony) continue;
                if (other.GetRoom() != myRoom) continue;
                Need_Suppression sup = other.needs?.TryGetNeed<Need_Suppression>();
                if (sup != null)
                    sup.CurLevel = Mathf.Min(1f, sup.CurLevel + 0.008f);
            }
        }
    }

    void ApplyStasis(Pawn pawn)
    {
        if (pawn?.health == null || MilkCumDefOf.MilkCum_LatexDisplayStasis == null) return;
        if (pawn.health.hediffSet.GetFirstHediffOfDef(MilkCumDefOf.MilkCum_LatexDisplayStasis) == null)
            pawn.health.AddHediff(MilkCumDefOf.MilkCum_LatexDisplayStasis);
    }

    void RemoveStasis(Pawn pawn)
    {
        if (pawn?.health?.hediffSet == null || MilkCumDefOf.MilkCum_LatexDisplayStasis == null) return;
        Hediff h = pawn.health.hediffSet.GetFirstHediffOfDef(MilkCumDefOf.MilkCum_LatexDisplayStasis);
        if (h != null)
            pawn.health.RemoveHediff(h);
    }

    protected override void DrawAt(Vector3 drawLoc, bool flip = false)
    {
        Vector2 size = def.graphicData != null ? def.graphicData.drawSize : new Vector2(1.6f, 2.2f);
        if (TexBase != null)
            DrawLayer(TexBase, drawLoc, AltitudeLayer.Building.AltitudeFor(), size);

        Pawn occ = Occupant;
        if (occ != null)
        {
            Vector3 pawnPos = drawLoc + new Vector3(0f, 0f, 0.1f);
            pawnPos.y = AltitudeLayer.MoteOverheadLow.AltitudeFor() - 0.05f;
            occ.Drawer.renderer.RenderPawnAt(pawnPos, Rot4.South);
        }

        Texture2D state = !IsPowered ? TexUnpowered : (HasOccupant ? TexActive : TexResting);
        if (state != null)
            DrawLayer(state, drawLoc, AltitudeLayer.BuildingOnTop.AltitudeFor(), size);
        if (TexFront != null)
            DrawLayer(TexFront, drawLoc, AltitudeLayer.BuildingOnTop.AltitudeFor() + 0.02f, size);
    }

    static void DrawLayer(Texture2D tex, Vector3 pos, float y, Vector2 size)
    {
        if (!LayerMats.TryGetValue(tex, out Material mat) || mat == null)
        {
            mat = MaterialPool.MatFrom(tex, ShaderDatabase.Transparent, Color.white);
            LayerMats[tex] = mat;
        }
        pos.y = y;
        Matrix4x4 matrix = Matrix4x4.TRS(pos, Quaternion.identity, new Vector3(size.x, 1f, size.y));
        Graphics.DrawMesh(MeshPool.plane10, matrix, mat, 0);
    }

    public static Building_LatexDisplayPod TryFindDisplayPodFor(Pawn target)
        => target?.ParentHolder as Building_LatexDisplayPod;

    public static IEnumerable<Building_LatexDisplayPod> AllPodsOnMap(Map map)
    {
        if (map?.listerBuildings == null || MilkCumDefOf.MilkCum_LatexDisplayPod == null) yield break;
        foreach (Building b in map.listerBuildings.AllBuildingsColonistOfDef(MilkCumDefOf.MilkCum_LatexDisplayPod))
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
            sb.AppendLine("MilkCum.LatexDisplayPod.InspectOccupant".Translate(Occupant.LabelShort));
            sb.Append("MilkCum.LatexDisplayPod.InspectBeauty".Translate(ComputeDynamicBeauty().ToString("F0")));
        }
        else
        {
            sb.Append("MilkCum.LatexDisplayPod.InspectEmpty".Translate());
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
                defaultLabel = "MilkCum.LatexDisplayPod.EjectLabel".Translate(),
                defaultDesc = "MilkCum.LatexDisplayPod.EjectDesc".Translate(),
                icon = ContentFinder<Texture2D>.Get("UI/Commands/PodEject", false) ?? BaseContent.BadTex,
                action = EjectContents,
            };
        }
    }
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
            return "MilkCum.LatexDisplayPod.BeautyExplain".Translate(pod.Occupant.LabelShort, bonus.ToString("F0"));
        }
        return null;
    }
}
