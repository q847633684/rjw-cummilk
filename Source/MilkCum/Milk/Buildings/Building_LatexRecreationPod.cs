using System.Collections.Generic;
using System.Text;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.Buildings;

/// <summary>
/// Active latex recreation pod (VacuumCube assets).
/// Restores joy &amp; RJW sex need, applies a 12h soothing buff to ease assimilation rejection pain/mood,
/// optionally simulates donor resonance via syncProducer, and gently harvests excess human milk.
/// </summary>
[StaticConstructorOnStartup]
public class Building_LatexRecreationPod : Building, IThingHolder
{
    const float JoyPerHour = 0.40f;
    const float SexPerHour = 0.35f;
    const float MilkDrainPerHour = 0.25f;
    const int PulseTicks = 60;
    const float HoursPerPulse = PulseTicks / 2500f;
    const int SootheDurationTicks = 30000; // 12 in-game hours

    static readonly Texture2D TexUnpowered = ContentFinder<Texture2D>.Get("Things/Building/LatexRecreationPod/VacuumCube_Unpowered", false);
    static readonly Texture2D TexReady = ContentFinder<Texture2D>.Get("Things/Building/LatexRecreationPod/VacuumCube_Ready", false);
    static readonly Texture2D TexActive = ContentFinder<Texture2D>.Get("Things/Building/LatexRecreationPod/VacuumCube_Active", false);
    static readonly Texture2D TexFront = ContentFinder<Texture2D>.Get("Things/Building/LatexRecreationPod/VacuumCube_FrontOverlay", false);
    static readonly Dictionary<Texture2D, Material> LayerMats = new();

    static NeedDef _sexNeedDef;
    static bool _sexNeedResolved;

    ThingOwner<Thing> innerContainer;
    CompPowerTrader powerComp;
    CompBreakdownable breakdownComp;

    public Pawn syncProducer;
    public bool allowHarvestFluids = true;
    float milkBuffer;

    public Building_LatexRecreationPod()
    {
        innerContainer = new ThingOwner<Thing>(this, oneStackOnly: false, LookMode.Deep);
    }

    public Pawn Occupant => innerContainer != null && innerContainer.Count > 0 ? innerContainer[0] as Pawn : null;
    public bool HasOccupant => Occupant != null;
    public bool IsPowered => (powerComp == null || powerComp.PowerOn) && (breakdownComp == null || !breakdownComp.BrokenDown);

    static NeedDef SexNeedDef
    {
        get
        {
            if (!_sexNeedResolved)
            {
                _sexNeedResolved = true;
                _sexNeedDef = DefDatabase<NeedDef>.GetNamedSilentFail("Sex");
            }
            return _sexNeedDef;
        }
    }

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
        Scribe_References.Look(ref syncProducer, "syncProducer", saveDestroyedThings: true);
        Scribe_Values.Look(ref allowHarvestFluids, "allowHarvestFluids", true);
        Scribe_Values.Look(ref milkBuffer, "milkBuffer", 0f);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
            innerContainer ??= new ThingOwner<Thing>(this, oneStackOnly: false, LookMode.Deep);
    }

    public bool TryAcceptPawn(Pawn pawn)
    {
        if (pawn == null || pawn.Destroyed || pawn.Dead || HasOccupant) return false;
        if (pawn.Spawned)
            pawn.DeSpawn(DestroyMode.WillReplace);
        pawn.holdingOwner?.Remove(pawn);
        if (!innerContainer.TryAdd(pawn, canMergeWithExistingStacks: false))
        {
            if (Map != null)
                GenSpawn.Spawn(pawn, InteractionCell.IsValid ? InteractionCell : Position, Map);
            return false;
        }
        milkBuffer = 0f;
        return true;
    }

    public void EjectContents()
    {
        if (innerContainer != null && innerContainer.Count > 0 && Map != null)
        {
            IntVec3 dropCell = def.hasInteractionCell && InteractionCell.Walkable(Map) ? InteractionCell : Position;
            innerContainer.TryDropAll(dropCell, Map, ThingPlaceMode.Near);
        }
        milkBuffer = 0f;
    }

    public override void Destroy(DestroyMode mode = DestroyMode.Vanish)
    {
        EjectContents();
        base.Destroy(mode);
    }

    protected override void Tick()
    {
        base.Tick();
        if (!Spawned || !HasOccupant) return;

        if (!IsPowered)
        {
            EjectContents();
            return;
        }

        if (!this.IsHashIntervalTick(PulseTicks)) return;

        Pawn occ = Occupant;
        if (occ == null || occ.Dead || occ.Destroyed)
        {
            EjectContents();
            return;
        }

        // Refill Joy
        if (occ.needs?.joy != null)
            occ.needs.joy.CurLevel = Mathf.Min(1f, occ.needs.joy.CurLevel + JoyPerHour * HoursPerPulse);

        // Relieve RJW Sex need gently if present
        if (SexNeedDef != null && occ.needs != null)
        {
            Need sexNeed = occ.needs.TryGetNeed(SexNeedDef);
            if (sexNeed != null)
                sexNeed.CurLevel = Mathf.Min(1f, sexNeed.CurLevel + SexPerHour * HoursPerPulse);
        }

        // Apply soothing buff (eases assimilation rejection pain/mood)
        ApplyTimedHediff(occ, MilkCumDefOf.MilkCum_LatexRecPodSoothe, SootheDurationTicks);

        // Simulated donor resonance when syncProducer matches (or is set)
        Pawn assimProd = LatexAssimilationSystem.GetPawnAssimilationProducer(occ);
        if (syncProducer != null && !syncProducer.Dead && !syncProducer.Destroyed
            && (assimProd == null || assimProd == syncProducer))
        {
            ApplyTimedHediff(occ, MilkCumDefOf.MilkCum_LatexRecPodResonance, SootheDurationTicks);
        }

        // Gentle milk harvesting while relaxing
        if (allowHarvestFluids)
            HarvestExcessMilk(occ);

        // Auto-eject once fully entertained (keep prisoners/slaves only if explicitly released? Auto-eject keeps colony flowing cleanly).
        if (occ.needs?.joy != null && occ.needs.joy.CurLevel >= 0.95f)
            EjectContents();
    }

    void HarvestExcessMilk(Pawn occ)
    {
        if (occ == null || !occ.IsLactating()) return;
        CompMilkCumMilkable milkComp = occ.CompMilkCumMilkable();
        if (milkComp == null || milkComp.TotalPoolEquivalent() < 0.25f) return;

        var keys = new List<string>();
        var amounts = new Dictionary<string, float>();
        float drained = milkComp.DrainDualStore(MilkDrainPerHour * HoursPerPulse, keys, ignoreBreastLock: false, amounts, wantIsNutrition: false);
        if (drained <= 0f) return;

        milkBuffer += drained;
        while (milkBuffer >= 1f)
        {
            milkBuffer -= 1f;
            Thing bottle = ThingMaker.MakeThing(MilkCumDefOf.MilkCum_HumanMilk);
            bottle.stackCount = 1;
            CompShowProducer show = bottle.TryGetComp<CompShowProducer>();
            if (show != null)
            {
                show.producer = occ;
                show.producerKind = occ.kindDef;
            }
            IntVec3 dropCell = def.hasInteractionCell && InteractionCell.Walkable(Map) ? InteractionCell : Position;
            GenPlace.TryPlaceThing(bottle, dropCell, Map, ThingPlaceMode.Near);
        }
    }

    protected override void DrawAt(Vector3 drawLoc, bool flip = false)
    {
        Vector2 size = def.graphicData != null ? def.graphicData.drawSize : new Vector2(2f, 2f);
        Texture2D bg = !IsPowered ? TexUnpowered : (HasOccupant ? TexActive : TexReady);
        if (bg != null)
            DrawLayer(bg, drawLoc, AltitudeLayer.Building.AltitudeFor(), size);

        Pawn occ = Occupant;
        if (occ != null)
        {
            Vector3 pawnPos = drawLoc + new Vector3(0f, 0f, -0.05f);
            pawnPos.y = AltitudeLayer.MoteOverheadLow.AltitudeFor() - 0.05f;
            occ.Drawer.renderer.RenderPawnAt(pawnPos, Rot4.South);
        }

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

    public override string GetInspectString()
    {
        var sb = new StringBuilder();
        string baseStr = base.GetInspectString();
        if (!baseStr.NullOrEmpty())
            sb.AppendLine(baseStr);

        if (HasOccupant)
        {
            sb.Append("MilkCum.LatexRecPod.InspectOccupant".Translate(Occupant.LabelShort));
            if (Occupant.needs?.joy != null)
                sb.Append(" (" + Occupant.needs.joy.CurLevelPercentage.ToStringPercent() + ")");
            sb.AppendLine();
        }
        else
        {
            sb.AppendLine("MilkCum.LatexRecPod.InspectEmpty".Translate());
        }

        string syncName = syncProducer?.LabelShort ?? "MilkCum.LatexRecPod.SyncNone".Translate().ToString();
        sb.Append("MilkCum.LatexRecPod.InspectSync".Translate(syncName));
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
                defaultLabel = "MilkCum.LatexRecPod.EjectLabel".Translate(),
                defaultDesc = "MilkCum.LatexRecPod.EjectDesc".Translate(),
                icon = ContentFinder<Texture2D>.Get("UI/Commands/PodEject", false) ?? BaseContent.BadTex,
                action = EjectContents,
            };
        }

        yield return new Command_Action
        {
            defaultLabel = "MilkCum.LatexRecPod.SyncLabel".Translate(),
            defaultDesc = "MilkCum.LatexRecPod.SyncDesc".Translate(),
            icon = ContentFinder<Texture2D>.Get("Things/Item/Resource/MilkCum_LivingLatex/MilkCum_LivingLatex_a", false) ?? BaseContent.BadTex,
            action = OpenSyncProducerMenu,
        };

        yield return new Command_Toggle
        {
            defaultLabel = "MilkCum.LatexRecPod.HarvestLabel".Translate(),
            defaultDesc = "MilkCum.LatexRecPod.HarvestDesc".Translate(),
            icon = ContentFinder<Texture2D>.Get("Things/Item/Ingestible/HumanMilk/HumanMilk_a", false) ?? BaseContent.BadTex,
            isActive = () => allowHarvestFluids,
            toggleAction = () => allowHarvestFluids = !allowHarvestFluids,
        };
    }

    void OpenSyncProducerMenu()
    {
        var opts = new List<FloatMenuOption>
        {
            new FloatMenuOption("MilkCum.LatexRecPod.SyncNone".Translate(), () => syncProducer = null),
        };
        if (Map?.mapPawns?.FreeColonists != null)
        {
            foreach (Pawn p in Map.mapPawns.FreeColonists)
            {
                if (p == null || p.Dead) continue;
                Pawn captured = p;
                opts.Add(new FloatMenuOption(captured.LabelShort, () => syncProducer = captured));
            }
        }
        Find.WindowStack?.Add(new FloatMenu(opts));
    }
}
