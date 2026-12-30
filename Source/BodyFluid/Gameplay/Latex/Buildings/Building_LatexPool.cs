using System;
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
/// Ordinary Latex mode: social joy bath, 12h gloss film buff, and Dip-Mold a BodyFluid_NanoSuit for 60 Latex.
/// Active Essence mode: strict single (producer, lineage) per fill; group active suit repair (120 HP / 1.0 essence)
/// and Layer 1 (Skin) assimilation only (0.55 essence/h). Deep layers 2-5 still require the single-occupant Immersion Tube.
/// </summary>
[StaticConstructorOnStartup]
public class Building_LatexPool : Building, IProducerFluidTank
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
    static readonly Texture2D IconModeLatex = ContentFinder<Texture2D>.Get("Things/Item/Resource/BodyFluid_LivingLatex/BodyFluid_LivingLatex_b", false) ?? BaseContent.BadTex;
    static readonly Texture2D IconTargetProducer = ContentFinder<Texture2D>.Get("Things/Item/Resource/BodyFluid_LivingLatex/BodyFluid_LivingLatex_a", false) ?? BaseContent.BadTex;
    static readonly Texture2D IconDrain = ContentFinder<Texture2D>.Get("UI/Commands/Cancel", false) ?? BaseContent.BadTex;
    static readonly Texture2D IconAutoRefuel = ContentFinder<Texture2D>.Get("Things/Item/Resource/BodyFluid_LivingLatex/BodyFluid_LivingLatex_c", false) ?? BaseContent.BadTex;

    DefModExtension_LatexPool PoolExt => def.GetModExtension<DefModExtension_LatexPool>();

    public PoolFluidMode fluidMode = PoolFluidMode.OrdinaryLatex;
    public float storedAmount;
    public Pawn storedProducer;
    public PawnKindDef storedProducerKind;
    public LivingLatexLineage storedLineage;
    public Pawn targetProducer;
    public bool allowAutoRefuel = true;
    public bool AllowAutoRefuel { get => allowAutoRefuel; set => allowAutoRefuel = value; }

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
        ProducerFluidTankUi.ExposeProducer(ref storedProducer, ref storedProducerKind, "storedProducer", "storedProducerKind");
        Scribe_Values.Look(ref storedLineage, "storedLineage", LivingLatexLineage.None);
        Scribe_References.Look(ref targetProducer, "targetProducer", saveDestroyedThings: true);
        ProducerFluidTankUi.ExposeAutoRefuel(ref allowAutoRefuel);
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

        if (BodyFluidDefOf.BodyFluid_LivingLatex == null || thing.def != BodyFluidDefOf.BodyFluid_LivingLatex)
            return false;
        Comp_LivingLatexFluid fluid = thing.TryGetComp<Comp_LivingLatexFluid>();
        if (fluid == null) return false;
        Pawn producer = thing.TryGetComp<Comp_ShowProducer>()?.producer;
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
            Comp_ShowProducer show = thing.TryGetComp<Comp_ShowProducer>();
            float perUnit = Comp_LivingLatexFluid.EssencePerUnit(fluid.lineage);
            if (storedAmount <= 0.01f)
            {
                storedProducer = show?.producer;
                storedProducerKind = show?.producerKind ?? storedProducer?.kindDef;
                storedLineage = fluid.lineage;
            }
            storedAmount = Mathf.Min(MaxCapacity, storedAmount + take * perUnit);
        }

        LatexCommonUtil.ConsumeThingStack(thing, take);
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
                LatexCommonUtil.SpawnStampedStacks(latexDef, qty, dropCell, Map, null, null, LivingLatexLineage.None);
        }
        else if (BodyFluidDefOf.BodyFluid_LivingLatex != null)
        {
            float perUnit = Comp_LivingLatexFluid.EssencePerUnit(storedLineage);
            int qty = Mathf.FloorToInt((storedAmount + 0.001f) / perUnit);
            if (qty > 0)
                LatexCommonUtil.SpawnStampedStacks(BodyFluidDefOf.BodyFluid_LivingLatex, qty, dropCell, Map, storedProducer, storedProducerKind, storedLineage);
        }
        ResetPool();
    }

    public override void Destroy(DestroyMode mode = DestroyMode.Vanish)
    {
        if (mode == DestroyMode.Deconstruct)
            DrainAndReclaim();
        base.Destroy(mode);
    }

    public IntVec3 GetSoakCellFor(Pawn pawn)
    {
        IntVec3 bestCell = Position;
        int bestCount = int.MaxValue;
        foreach (IntVec3 c in this.OccupiedRect().Cells)
        {
            if (!c.InBounds(Map)) continue;
            int count = CountOtherPawnsAt(c, pawn);
            if (count < bestCount)
            {
                bestCount = count;
                bestCell = c;
                if (bestCount == 0) break;
            }
        }
        return bestCell;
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
                if (things[i] is Pawn p && p.CurJobDef == BodyFluidDefOf.BodyFluid_SoakLatexPool)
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

        // 4.6 乳胶温泉浸泡清除腺体郁结并转为舒缓增益
        pawn.GetAnatomyComp()?.RelieveGlandCongestion(grantReliefEvenIfMild: false);

        if (fluidMode == PoolFluidMode.OrdinaryLatex)
        {
            LatexCommonUtil.ApplyTimedHediff(pawn, BodyFluidDefOf.BodyFluid_LatexGlossCoating, GlossFilmTicks);
            return;
        }

        // Active Essence mode: strict producer match
        if (storedProducer == null) return;
        Pawn assimProd = LatexAssimilationSystem.GetPawnAssimilationProducer(pawn);
        if (assimProd != null && assimProd != storedProducer)
            return;

        // Repair worn matching active suits (120 HP / 1.0 essence)
        LatexCommonUtil.RepairActiveSuitsWithFluid(pawn, storedProducer, 2, ActiveHpPerEssence, TryConsumeFluid);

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
        => LatexCommonUtil.DrawLayer(tex, pos, y, size, tint);

    public override string GetInspectString()
    {
        var sb = new StringBuilder();
        string baseStr = base.GetInspectString();
        if (!baseStr.NullOrEmpty())
            sb.AppendLine(baseStr);

        string modeLabel = fluidMode == PoolFluidMode.ActiveEssence
            ? "BodyFluid.LatexPool.ModeActive".Translate().ToString()
            : "BodyFluid.LatexPool.ModeOrdinary".Translate().ToString();
        sb.AppendLine("BodyFluid.LatexPool.InspectMode".Translate(modeLabel));
        sb.AppendLine("BodyFluid.LatexPool.InspectFill".Translate(storedAmount.ToString("F1"), MaxCapacity.ToString("F0")));
        if (fluidMode == PoolFluidMode.ActiveEssence && storedAmount > 0.01f)
        {
            string prodName = storedProducer?.LabelShort ?? "-";
            string linName = Comp_LivingLatexFluid.LineageLabel(storedLineage);
            sb.Append("BodyFluid.LatexPool.InspectProducer".Translate(prodName, linName));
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
                ? "BodyFluid.LatexPool.ModeActive".Translate()
                : "BodyFluid.LatexPool.ModeOrdinary".Translate(),
            defaultDesc = "BodyFluid.LatexPool.ToggleModeDesc".Translate(),
            icon = IconModeLatex,
            Disabled = storedAmount > 0.01f,
            disabledReason = "BodyFluid.LatexPool.DrainBeforeSwitch".Translate(),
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
                defaultLabel = "BodyFluid.LatexPool.TargetProducerLabel".Translate(),
                defaultDesc = "BodyFluid.LatexPool.TargetProducerDesc".Translate(),
                icon = IconTargetProducer,
                action = OpenTargetProducerMenu,
            };
        }

        if (storedAmount > 0.01f)
        {
            yield return new Command_Action
            {
                defaultLabel = "BodyFluid.LatexPool.DrainLabel".Translate(),
                defaultDesc = "BodyFluid.LatexPool.DrainDesc".Translate(),
                icon = IconDrain,
                action = DrainAndReclaim,
            };
        }

        yield return ProducerFluidTankUi.AutoRefuelToggle(this, "BodyFluid.LatexPool.AutoRefuelLabel", "BodyFluid.LatexPool.AutoRefuelDesc", IconAutoRefuel);
    }

    void OpenTargetProducerMenu()
    {
        LatexCommonUtil.OpenColonistProducerMenu(
            Map,
            "BodyFluid.LatexPool.TargetAny".Translate(),
            p => targetProducer = p);
    }
}
