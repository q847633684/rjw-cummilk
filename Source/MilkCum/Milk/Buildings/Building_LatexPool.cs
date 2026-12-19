using System;
using System.Collections.Generic;
using System.Text;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.Buildings;

public enum PoolFluidMode : byte
{
    OrdinaryLatex = 0,
    ActiveEssence = 1,
}

public class DefModExtension_LatexPool : DefModExtension
{
    public float maxOrdinaryCapacity = 120f;
    public float maxActiveCapacity = 68f;
    public int maxSoakers = 4;
    public bool isHotTub;
}

/// <summary>
/// Dual-mode communal latex pool (9x5) and latex hot tub (2x2).
/// Ordinary Latex mode: social joy bath, 12h gloss film buff, and Dip-Mold a MilkCum_NanoSuit for 60 Latex.
/// Active Essence mode: strict single (producer, lineage) per fill; group active suit repair (120 HP / 1.0 essence)
/// and Layer 1 (Skin) assimilation only (0.55 essence/h). Deep layers 2-5 still require the single-occupant Immersion Tube.
/// </summary>
[StaticConstructorOnStartup]
public class Building_LatexPool : Building
{
    public const float DipMoldLatexCost = 60f;
    public const float ActiveHpPerEssence = 120f;
    public const float SkinEssencePerHour = 0.55f;
    const float SkinEssencePerDay = SkinEssencePerHour * 24f;
    const int GlossFilmTicks = 30000; // 12h
    const int PulseTicks = 60;
    const float DaysPerPulse = PulseTicks / 60000f;

    static readonly Color OrdinaryPoolColor = new(0.14f, 0.14f, 0.17f, 0.92f);

    static readonly Texture2D TexPoolBaseSouth = ContentFinder<Texture2D>.Get("Things/Building/LatexPool/Base_south", false);
    static readonly Texture2D TexPoolLiquidSouth = ContentFinder<Texture2D>.Get("Things/Building/LatexPool/Liquid_south", false);
    static readonly Texture2D TexPoolFrameSouth = ContentFinder<Texture2D>.Get("Things/Building/LatexPool/Frame_south", false);
    static readonly Texture2D TexPoolBaseEast = ContentFinder<Texture2D>.Get("Things/Building/LatexPool/Base_east", false);
    static readonly Texture2D TexPoolLiquidEast = ContentFinder<Texture2D>.Get("Things/Building/LatexPool/Liquid_east", false);
    static readonly Texture2D TexPoolFrameEast = ContentFinder<Texture2D>.Get("Things/Building/LatexPool/Frame_east", false);
    static readonly Texture2D TexHotTubBase = ContentFinder<Texture2D>.Get("Things/Building/LatexPool/LatexHotTub", false);
    static readonly Texture2D TexHotTubLiquid = ContentFinder<Texture2D>.Get("Things/Building/LatexPool/LatexHotTub_Liquid", false);

    static readonly Dictionary<Texture2D, Material> LayerMats = new();
    static MaterialPropertyBlock _mpb;

    DefModExtension_LatexPool PoolExt => def.GetModExtension<DefModExtension_LatexPool>();

    public PoolFluidMode fluidMode = PoolFluidMode.OrdinaryLatex;
    public float storedAmount;
    public Pawn storedProducer;
    public PawnKindDef storedProducerKind;
    public LivingLatexLineage storedLineage;
    public Pawn targetProducer;
    public bool allowAutoRefuel = true;

    public float MaxCapacity => fluidMode == PoolFluidMode.ActiveEssence
        ? (PoolExt?.maxActiveCapacity ?? 68f)
        : (PoolExt?.maxOrdinaryCapacity ?? 120f);

    public int MaxSoakers => PoolExt?.maxSoakers ?? 4;
    public bool IsHotTub => PoolExt?.isHotTub ?? false;
    public float FillRatio => Mathf.Clamp01(storedAmount / Mathf.Max(0.01f, MaxCapacity));

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref fluidMode, "fluidMode", PoolFluidMode.OrdinaryLatex);
        Scribe_Values.Look(ref storedAmount, "storedAmount", 0f);
        Scribe_References.Look(ref storedProducer, "storedProducer", saveDestroyedThings: true);
        Scribe_Defs.Look(ref storedProducerKind, "storedProducerKind");
        Scribe_Values.Look(ref storedLineage, "storedLineage", LivingLatexLineage.None);
        Scribe_References.Look(ref targetProducer, "targetProducer", saveDestroyedThings: true);
        Scribe_Values.Look(ref allowAutoRefuel, "allowAutoRefuel", true);
    }

    public int SpaceRemainingFor(Thing thing)
    {
        if (thing == null || thing.Destroyed || thing.stackCount <= 0) return 0;
        float free = MaxCapacity - storedAmount;
        if (free <= 0.001f) return 0;
        if (fluidMode == PoolFluidMode.OrdinaryLatex)
        {
            return Math.Max(0, Mathf.FloorToInt(free + 0.001f));
        }
        Comp_LivingLatexFluid fluid = thing.TryGetComp<Comp_LivingLatexFluid>();
        if (fluid == null) return 0;
        float perUnit = Comp_LivingLatexFluid.EssencePerUnit(fluid.lineage);
        return Math.Max(0, Mathf.FloorToInt((free + 0.001f) / perUnit));
    }

    public bool AcceptsFluidThing(Thing thing)
    {
        if (thing == null || thing.Destroyed || thing.stackCount <= 0) return false;
        if (SpaceRemainingFor(thing) <= 0) return false;

        if (fluidMode == PoolFluidMode.OrdinaryLatex)
            return thing.def.defName == "Latex";

        if (MilkCumDefOf.MilkCum_LivingLatex == null || thing.def != MilkCumDefOf.MilkCum_LivingLatex)
            return false;
        Comp_LivingLatexFluid fluid = thing.TryGetComp<Comp_LivingLatexFluid>();
        if (fluid == null) return false;
        Pawn producer = thing.TryGetComp<CompShowProducer>()?.producer;
        if (producer == null) return false;

        if (storedAmount > 0.01f)
            return producer == storedProducer && fluid.lineage == storedLineage;
        if (targetProducer != null && producer != targetProducer)
            return false;
        return true;
    }

    public int AddFluidFromThing(Thing thing)
    {
        if (!AcceptsFluidThing(thing)) return 0;
        int take = Math.Min(thing.stackCount, SpaceRemainingFor(thing));
        if (take <= 0) return 0;

        if (fluidMode == PoolFluidMode.OrdinaryLatex)
        {
            storedAmount = Mathf.Min(MaxCapacity, storedAmount + take);
        }
        else
        {
            Comp_LivingLatexFluid fluid = thing.TryGetComp<Comp_LivingLatexFluid>();
            CompShowProducer show = thing.TryGetComp<CompShowProducer>();
            float perUnit = Comp_LivingLatexFluid.EssencePerUnit(fluid.lineage);
            if (storedAmount <= 0.01f)
            {
                storedProducer = show?.producer;
                storedProducerKind = show?.producerKind ?? storedProducer?.kindDef;
                storedLineage = fluid.lineage;
            }
            storedAmount = Mathf.Min(MaxCapacity, storedAmount + take * perUnit);
        }

        if (take < thing.stackCount)
            thing.SplitOff(take).Destroy(DestroyMode.Vanish);
        else
        {
            thing.holdingOwner?.Remove(thing);
            thing.Destroy(DestroyMode.Vanish);
        }
        return take;
    }

    public bool TryConsumeFluid(float amount)
    {
        if (amount <= 0f) return true;
        if (storedAmount < amount - 0.0001f) return false;
        storedAmount = Mathf.Max(0f, storedAmount - amount);
        if (storedAmount <= 0.01f)
            ResetPool();
        return true;
    }

    void ResetPool()
    {
        storedAmount = 0f;
        storedProducer = null;
        storedProducerKind = null;
        storedLineage = LivingLatexLineage.None;
    }

    public void DrainAndReclaim()
    {
        if (storedAmount <= 0.01f || Map == null)
        {
            ResetPool();
            return;
        }
        IntVec3 dropCell = def.hasInteractionCell && InteractionCell.Walkable(Map) ? InteractionCell : Position;
        if (fluidMode == PoolFluidMode.OrdinaryLatex)
        {
            ThingDef latexDef = DefDatabase<ThingDef>.GetNamedSilentFail("Latex");
            int qty = Mathf.FloorToInt(storedAmount + 0.001f);
            if (latexDef != null && qty > 0)
                SpawnStacks(latexDef, qty, dropCell, null, null, LivingLatexLineage.None);
        }
        else if (MilkCumDefOf.MilkCum_LivingLatex != null)
        {
            float perUnit = Comp_LivingLatexFluid.EssencePerUnit(storedLineage);
            int qty = Mathf.FloorToInt((storedAmount + 0.001f) / perUnit);
            if (qty > 0)
                SpawnStacks(MilkCumDefOf.MilkCum_LivingLatex, qty, dropCell, storedProducer, storedProducerKind, storedLineage);
        }
        ResetPool();
    }

    void SpawnStacks(ThingDef tdef, int total, IntVec3 cell, Pawn prod, PawnKindDef kind, LivingLatexLineage lin)
    {
        int rem = total;
        while (rem > 0)
        {
            int take = Math.Min(rem, tdef.stackLimit);
            rem -= take;
            Thing t = ThingMaker.MakeThing(tdef);
            t.stackCount = take;
            CompShowProducer show = t.TryGetComp<CompShowProducer>();
            if (show != null)
            {
                show.producer = prod;
                show.producerKind = kind ?? prod?.kindDef;
            }
            Comp_LivingLatexFluid fluid = t.TryGetComp<Comp_LivingLatexFluid>();
            if (fluid != null)
                fluid.lineage = lin;
            GenPlace.TryPlaceThing(t, cell, Map, ThingPlaceMode.Near);
        }
    }

    public override void Destroy(DestroyMode mode = DestroyMode.Vanish)
    {
        if (mode == DestroyMode.Deconstruct)
            DrainAndReclaim();
        base.Destroy(mode);
    }

    public IntVec3 GetSoakCellFor(Pawn pawn)
    {
        CellRect rect = this.OccupiedRect();
        var candidates = new List<IntVec3>();
        foreach (IntVec3 c in rect.Cells)
        {
            if (c.InBounds(Map))
                candidates.Add(c);
        }
        // Prefer edge-interior cells away from busy pawns.
        candidates.Sort((a, b) =>
        {
            int oa = CountOtherPawnsAt(a, pawn);
            int ob = CountOtherPawnsAt(b, pawn);
            return oa.CompareTo(ob);
        });
        return candidates.Count > 0 ? candidates[0] : Position;
    }

    int CountOtherPawnsAt(IntVec3 c, Pawn self)
    {
        List<Thing> things = c.GetThingList(Map);
        int count = 0;
        for (int i = 0; i < things.Count; i++)
        {
            if (things[i] is Pawn p && p != self)
                count++;
        }
        return count;
    }

    public int CurrentSoakerCount()
    {
        if (Map == null) return 0;
        int count = 0;
        foreach (IntVec3 c in this.OccupiedRect().Cells)
        {
            List<Thing> things = c.GetThingList(Map);
            for (int i = 0; i < things.Count; i++)
            {
                if (things[i] is Pawn p && p.CurJobDef == MilkCumDefOf.MilkCum_SoakLatexPool)
                    count++;
            }
        }
        return count;
    }

    public void TickSoakerPulse(Pawn pawn)
    {
        if (pawn == null || pawn.Dead || pawn.Destroyed) return;
        if (storedAmount <= 0.01f) return;

        // Social & joy gain
        if (pawn.needs?.joy != null)
            pawn.needs.joy.CurLevel = Mathf.Min(1f, pawn.needs.joy.CurLevel + 0.008f);

        if (fluidMode == PoolFluidMode.OrdinaryLatex)
        {
            ApplyTimedHediff(pawn, MilkCumDefOf.MilkCum_LatexGlossCoating, GlossFilmTicks);
            return;
        }

        // Active Essence mode: strict producer match
        if (storedProducer == null) return;
        Pawn assimProd = LatexAssimilationSystem.GetPawnAssimilationProducer(pawn);
        if (assimProd != null && assimProd != storedProducer)
            return;

        // Repair worn matching active suits (120 HP / 1.0 essence)
        List<Apparel> worn = pawn.apparel?.WornApparel;
        if (worn != null)
        {
            for (int i = 0; i < worn.Count; i++)
            {
                Apparel ap = worn[i];
                if (ap?.TryGetComp<Comp_LivingLatexSuit>() == null) continue;
                Pawn sp = ap.TryGetComp<CompShowProducer>()?.producer;
                if (sp != null && sp != storedProducer) continue;
                if (ap.HitPoints >= ap.MaxHitPoints) continue;
                int needHp = Math.Min(2, ap.MaxHitPoints - ap.HitPoints);
                float cost = needHp / ActiveHpPerEssence;
                if (TryConsumeFluid(cost))
                    ap.HitPoints = Math.Min(ap.MaxHitPoints, ap.HitPoints + needHp);
            }
        }

        // Advance ONLY Layer 1 (Skin) assimilation
        LatexAssimilationSystem.HandlePoolSkinAssimilationTick(
            pawn, storedProducer, storedLineage, DaysPerPulse, SkinEssencePerDay, TryConsumeFluid);
    }

    protected override void DrawAt(Vector3 drawLoc, bool flip = false)
    {
        Vector2 size = def.graphicData != null ? def.graphicData.drawSize : new Vector2(def.size.x, def.size.z);
        Color liquidColor = fluidMode == PoolFluidMode.ActiveEssence && storedAmount > 0.01f
            ? Comp_LivingLatexFluid.LineageColor(storedLineage)
            : OrdinaryPoolColor;

        if (IsHotTub)
        {
            DrawLayer(TexHotTubBase, drawLoc, AltitudeLayer.Building.AltitudeFor(), size, Color.white);
            if (storedAmount > 0.01f && TexHotTubLiquid != null)
            {
                liquidColor.a = Mathf.Lerp(0.35f, 0.92f, FillRatio);
                DrawLayer(TexHotTubLiquid, drawLoc, AltitudeLayer.Building.AltitudeFor() + 0.01f, size, liquidColor);
            }
            return;
        }

        bool horiz = Rotation == Rot4.South || Rotation == Rot4.North;
        Texture2D texBase = horiz ? TexPoolBaseSouth : TexPoolBaseEast;
        Texture2D texLiq = horiz ? TexPoolLiquidSouth : TexPoolLiquidEast;
        Texture2D texFrame = horiz ? TexPoolFrameSouth : TexPoolFrameEast;

        if (texBase != null)
            DrawLayer(texBase, drawLoc, AltitudeLayer.FloorEmplacement.AltitudeFor(), size, Color.white);
        if (storedAmount > 0.01f && texLiq != null)
        {
            liquidColor.a = Mathf.Lerp(0.30f, 0.92f, FillRatio);
            DrawLayer(texLiq, drawLoc, AltitudeLayer.FloorEmplacement.AltitudeFor() + 0.015f, size, liquidColor);
        }
        if (texFrame != null)
            DrawLayer(texFrame, drawLoc, AltitudeLayer.BuildingOnTop.AltitudeFor() + 0.01f, size, Color.white);
    }

    static void DrawLayer(Texture2D tex, Vector3 pos, float y, Vector2 size, Color tint)
    {
        if (tex == null) return;
        if (!LayerMats.TryGetValue(tex, out Material mat) || mat == null)
        {
            mat = MaterialPool.MatFrom(tex, ShaderDatabase.Transparent, Color.white);
            LayerMats[tex] = mat;
        }
        _mpb ??= new MaterialPropertyBlock();
        _mpb.Clear();
        _mpb.SetColor(ShaderPropertyIDs.Color, tint);
        pos.y = y;
        Matrix4x4 matrix = Matrix4x4.TRS(pos, Quaternion.identity, new Vector3(size.x, 1f, size.y));
        Graphics.DrawMesh(MeshPool.plane10, matrix, mat, 0, null, 0, _mpb);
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

        string modeLabel = fluidMode == PoolFluidMode.ActiveEssence
            ? "MilkCum.LatexPool.ModeActive".Translate().ToString()
            : "MilkCum.LatexPool.ModeOrdinary".Translate().ToString();
        sb.AppendLine("MilkCum.LatexPool.InspectMode".Translate(modeLabel));
        sb.AppendLine("MilkCum.LatexPool.InspectFill".Translate(storedAmount.ToString("F1"), MaxCapacity.ToString("F0")));
        if (fluidMode == PoolFluidMode.ActiveEssence && storedAmount > 0.01f)
        {
            string prodName = storedProducer?.LabelShort ?? "-";
            string linName = Comp_LivingLatexFluid.LineageLabel(storedLineage);
            sb.Append("MilkCum.LatexPool.InspectProducer".Translate(prodName, linName));
        }
        return sb.ToString();
    }

    public override IEnumerable<Gizmo> GetGizmos()
    {
        foreach (Gizmo g in base.GetGizmos())
            yield return g;

        yield return new Command_Action
        {
            defaultLabel = fluidMode == PoolFluidMode.ActiveEssence
                ? "MilkCum.LatexPool.ModeActive".Translate()
                : "MilkCum.LatexPool.ModeOrdinary".Translate(),
            defaultDesc = "MilkCum.LatexPool.ToggleModeDesc".Translate(),
            icon = ContentFinder<Texture2D>.Get("Things/Item/Resource/MilkCum_LivingLatex/MilkCum_LivingLatex_b", false) ?? BaseContent.BadTex,
            Disabled = storedAmount > 0.01f,
            disabledReason = "MilkCum.LatexPool.DrainBeforeSwitch".Translate(),
            action = () =>
            {
                fluidMode = fluidMode == PoolFluidMode.OrdinaryLatex
                    ? PoolFluidMode.ActiveEssence
                    : PoolFluidMode.OrdinaryLatex;
                ResetPool();
            },
        };

        if (fluidMode == PoolFluidMode.ActiveEssence)
        {
            yield return new Command_Action
            {
                defaultLabel = "MilkCum.LatexPool.TargetProducerLabel".Translate(),
                defaultDesc = "MilkCum.LatexPool.TargetProducerDesc".Translate(),
                icon = ContentFinder<Texture2D>.Get("Things/Item/Resource/MilkCum_LivingLatex/MilkCum_LivingLatex_a", false) ?? BaseContent.BadTex,
                action = OpenTargetProducerMenu,
            };
        }

        if (storedAmount > 0.01f)
        {
            yield return new Command_Action
            {
                defaultLabel = "MilkCum.LatexPool.DrainLabel".Translate(),
                defaultDesc = "MilkCum.LatexPool.DrainDesc".Translate(),
                icon = ContentFinder<Texture2D>.Get("UI/Commands/Cancel", false) ?? BaseContent.BadTex,
                action = DrainAndReclaim,
            };
        }

        yield return new Command_Toggle
        {
            defaultLabel = "MilkCum.LatexPool.AutoRefuelLabel".Translate(),
            defaultDesc = "MilkCum.LatexPool.AutoRefuelDesc".Translate(),
            icon = ContentFinder<Texture2D>.Get("Things/Item/Resource/MilkCum_LivingLatex/MilkCum_LivingLatex_c", false) ?? BaseContent.BadTex,
            isActive = () => allowAutoRefuel,
            toggleAction = () => allowAutoRefuel = !allowAutoRefuel,
        };
    }

    void OpenTargetProducerMenu()
    {
        var opts = new List<FloatMenuOption>
        {
            new FloatMenuOption("MilkCum.LatexPool.TargetAny".Translate(), () => targetProducer = null),
        };
        if (Map?.mapPawns?.FreeColonists != null)
        {
            foreach (Pawn p in Map.mapPawns.FreeColonists)
            {
                if (p == null || p.Dead) continue;
                Pawn captured = p;
                opts.Add(new FloatMenuOption(captured.LabelShort, () => targetProducer = captured));
            }
        }
        Find.WindowStack?.Add(new FloatMenu(opts));
    }
}
