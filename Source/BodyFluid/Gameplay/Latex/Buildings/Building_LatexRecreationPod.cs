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

public class DefModExtension_LatexRecreationPod : DefModExtension
{
    public float joyPerHour = 0.40f;
    public float sexPerHour = 0.35f;
    public float milkDrainPerHour = 0.25f;
    public int sootheDurationTicks = 30000;
}

/// <summary>
/// Active latex recreation pod (VacuumCube assets).
/// Restores joy &amp; RJW sex need, applies a 12h soothing buff to ease assimilation rejection pain/mood,
/// optionally simulates donor resonance via syncProducer, and gently harvests excess human milk.
/// </summary>
[StaticConstructorOnStartup]
public class Building_LatexRecreationPod : Building_LatexOccupantPod
{
    const int PulseTicks = 60;
    const float HoursPerPulse = PulseTicks / 2500f;

    DefModExtension_LatexRecreationPod RecExt => def.GetModExtension<DefModExtension_LatexRecreationPod>();
    float JoyPerHour => RecExt?.joyPerHour ?? 0.40f;
    float SexPerHour => RecExt?.sexPerHour ?? 0.35f;
    float MilkDrainPerHour => RecExt?.milkDrainPerHour ?? 0.25f;
    int SootheDurationTicks => RecExt?.sootheDurationTicks ?? 30000;

    static readonly Texture2D TexUnpowered = ContentFinder<Texture2D>.Get("Things/Building/LatexRecreationPod/VacuumCube_Unpowered", false);
    static readonly Texture2D TexReady = ContentFinder<Texture2D>.Get("Things/Building/LatexRecreationPod/VacuumCube_Ready", false);
    static readonly Texture2D TexActive = ContentFinder<Texture2D>.Get("Things/Building/LatexRecreationPod/VacuumCube_Active", false);
    static readonly Texture2D TexFront = ContentFinder<Texture2D>.Get("Things/Building/LatexRecreationPod/VacuumCube_FrontOverlay", false);
    static readonly List<string> ScratchKeys = new();
    static readonly Dictionary<string, float> ScratchAmounts = new();

    static NeedDef _sexNeedDef;
    static bool _sexNeedResolved;

    public Pawn syncProducer;
    public bool allowHarvestFluids = true;
    float milkBuffer;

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

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_References.Look(ref syncProducer, "syncProducer", saveDestroyedThings: true);
        Scribe_Values.Look(ref allowHarvestFluids, "allowHarvestFluids", true);
        Scribe_Values.Look(ref milkBuffer, "milkBuffer", 0f);
    }

    protected override void OnPawnAccepted(Pawn pawn)
    {
        milkBuffer = 0f;
    }

    public void EjectContents()
    {
        DropInnerContents();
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
        LatexCommonUtil.ApplyTimedHediff(occ, BodyFluidDefOf.BodyFluid_LatexRecPodSoothe, SootheDurationTicks);

        // Simulated donor resonance when syncProducer matches (or is set)
        Pawn assimProd = LatexAssimilationSystem.GetPawnAssimilationProducer(occ);
        if (syncProducer != null && !syncProducer.Dead && !syncProducer.Destroyed
            && (assimProd == null || assimProd == syncProducer))
        {
            LatexCommonUtil.ApplyTimedHediff(occ, BodyFluidDefOf.BodyFluid_LatexRecPodResonance, SootheDurationTicks);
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
        Comp_BodyFluidMilkable milkComp = occ.Comp_BodyFluidMilkable();
        if (milkComp == null || milkComp.TotalPoolEquivalent() < 0.25f) return;

        ScratchKeys.Clear();
        ScratchAmounts.Clear();
        float drained = milkComp.DrainDualStore(MilkDrainPerHour * HoursPerPulse, ScratchKeys, ignoreBreastLock: false, ScratchAmounts, wantIsNutrition: false);
        if (drained <= 0f) return;

        milkBuffer += drained;
        while (milkBuffer >= 1f)
        {
            milkBuffer -= 1f;
            LatexCommonUtil.SpawnStampedStacks(BodyFluidDefOf.BodyFluid_HumanMilk, 1, DropCell, Map, occ, occ.kindDef, LivingLatexLineage.None);
        }
    }

    protected override void DrawAt(Vector3 drawLoc, bool flip = false)
    {
        Vector2 size = def.graphicData != null ? def.graphicData.drawSize : new Vector2(2f, 2f);
        Texture2D bg = !IsPowered ? TexUnpowered : (HasOccupant ? TexActive : TexReady);
        if (bg != null)
            LatexCommonUtil.DrawLayer(bg, drawLoc, AltitudeLayer.Building.AltitudeFor(), size);

        Pawn occ = Occupant;
        if (occ != null)
        {
            Vector3 pawnPos = drawLoc + new Vector3(0f, 0f, -0.05f);
            pawnPos.y = AltitudeLayer.MoteOverheadLow.AltitudeFor() - 0.05f;
            occ.Drawer.renderer.RenderPawnAt(pawnPos, Rot4.South);
        }

        if (TexFront != null)
            LatexCommonUtil.DrawLayer(TexFront, drawLoc, AltitudeLayer.BuildingOnTop.AltitudeFor() + 0.02f, size);
    }

    public override string GetInspectString()
    {
        var sb = new StringBuilder();
        string baseStr = base.GetInspectString();
        if (!baseStr.NullOrEmpty())
            sb.AppendLine(baseStr);

        if (HasOccupant)
        {
            sb.Append("BodyFluid.LatexRecPod.InspectOccupant".Translate(Occupant.LabelShort));
            if (Occupant.needs?.joy != null)
                sb.Append(" (" + Occupant.needs.joy.CurLevelPercentage.ToStringPercent() + ")");
            sb.AppendLine();
        }
        else
        {
            sb.AppendLine("BodyFluid.LatexRecPod.InspectEmpty".Translate());
        }

        string syncName = syncProducer?.LabelShort ?? "BodyFluid.LatexRecPod.SyncNone".Translate().ToString();
        sb.Append("BodyFluid.LatexRecPod.InspectSync".Translate(syncName));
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
                defaultLabel = "BodyFluid.LatexRecPod.EjectLabel".Translate(),
                defaultDesc = "BodyFluid.LatexRecPod.EjectDesc".Translate(),
                icon = IconPodEject,
                action = EjectContents,
            };
        }

        yield return new Command_Action
        {
            defaultLabel = "BodyFluid.LatexRecPod.SyncLabel".Translate(),
            defaultDesc = "BodyFluid.LatexRecPod.SyncDesc".Translate(),
            icon = IconSyncProducer,
            action = OpenSyncProducerMenu,
        };

        yield return new Command_Toggle
        {
            defaultLabel = "BodyFluid.LatexRecPod.HarvestLabel".Translate(),
            defaultDesc = "BodyFluid.LatexRecPod.HarvestDesc".Translate(),
            icon = IconHarvestFluids,
            isActive = () => allowHarvestFluids,
            toggleAction = () => allowHarvestFluids = !allowHarvestFluids,
        };
    }

    static Texture2D _iconPodEject;
    static Texture2D _iconSyncProducer;
    static Texture2D _iconHarvestFluids;
    static Texture2D IconPodEject => _iconPodEject ??= ContentFinder<Texture2D>.Get("UI/Commands/PodEject", false) ?? BaseContent.BadTex;
    static Texture2D IconSyncProducer => _iconSyncProducer ??= ContentFinder<Texture2D>.Get("Things/Item/Resource/BodyFluid_LivingLatex/BodyFluid_LivingLatex_a", false) ?? BaseContent.BadTex;
    static Texture2D IconHarvestFluids => _iconHarvestFluids ??= ContentFinder<Texture2D>.Get("Things/Item/Ingestible/HumanMilk/HumanMilk_a", false) ?? BaseContent.BadTex;

    void OpenSyncProducerMenu()
    {
        LatexCommonUtil.OpenColonistProducerMenu(
            Map,
            "BodyFluid.LatexRecPod.SyncNone".Translate(),
            p => syncProducer = p);
    }
}
