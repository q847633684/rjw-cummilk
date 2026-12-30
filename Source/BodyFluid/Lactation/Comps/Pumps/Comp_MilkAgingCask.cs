using System.Collections.Generic;
using System.Text;
using BodyFluid.Data;
using BodyFluid.Gear;
using RimWorld;
using UnityEngine;
using Verse;

namespace BodyFluid.Lactation;

/// <summary>
/// 4.2 恒温熟成乳桶输出类型（纯无酒精）。
/// </summary>
public enum MilkAgingOutputMode : byte
{
    ReserveMilk = 0,
    ReserveCheese = 1
}

public class CompProperties_MilkAgingCask : CompProperties
{
    public int maxCapacity = 10;

    public CompProperties_MilkAgingCask()
    {
        compClass = typeof(Comp_MilkAgingCask);
    }
}

/// <summary>
/// 恒温熟成乳桶组件：
/// 1. 仅接收同一产主且品质达到 Excellent（>= 0.95）的母乳/后奶（纯无酒精）；
/// 2. 熟成 5–7 天（后奶比例越高熟成越快）；通电维持理想恒温（1.0×），断电按室温降速；
/// 3. 产出无酒精臻选乳品（BodyFluid_AgedReserveMilk 或 BodyFluid_AgedReserveCheese），完整保留 Comp_ShowProducer。
/// </summary>
[StaticConstructorOnStartup]
public class Comp_MilkAgingCask : ThingComp
{
    static readonly Texture2D ModeIcon = ContentFinder<Texture2D>.Get("UI/Commands/DesirePower", false) ?? BaseContent.BadTex;

    int milkCount;
    float progress;
    Pawn lockedProducer;
    PawnKindDef lockedProducerKind;
    float averageHindmilkRatio = 0.5f;
    MilkFlavorOrigin flavorOrigin = MilkFlavorOrigin.None;
    bool hadColostrum;
    MilkAgingOutputMode outputMode = MilkAgingOutputMode.ReserveMilk;

    public CompProperties_MilkAgingCask Props => (CompProperties_MilkAgingCask)props;
    public int MaxCapacity => Mathf.Max(1, Props.maxCapacity);
    public int MilkCount => milkCount;
    public int SpaceLeft => Mathf.Max(0, MaxCapacity - milkCount);
    public bool Empty => milkCount <= 0;
    public bool ReadyToHarvest => milkCount > 0 && progress >= 1f - 1e-4f;
    public float Progress => Mathf.Clamp01(progress);
    public Pawn LockedProducer => lockedProducer;
    public MilkAgingOutputMode OutputMode => outputMode;

    public bool IsPowered => BuildingPowerUtility.IsPowered(parent, checkBreakdown: true);

    public float TargetAgingDays => MilkAgingMath.ComputeTargetAgingDays(averageHindmilkRatio);

    public float CurrentSpeedFactor
    {
        get
        {
            float ambient = parent?.Spawned == true ? parent.AmbientTemperature : 15f;
            return MilkAgingMath.ComputeTemperatureSpeedFactor(IsPowered, ambient);
        }
    }

    public bool CanAcceptMilk(Thing milk, out string failKey)
    {
        failKey = null;
        if (milk?.def == null || milk.Destroyed)
        {
            failKey = "BodyFluid.AgingCaskInvalidMilk";
            return false;
        }
        if (ReadyToHarvest)
        {
            failKey = "BodyFluid.AgingCaskReadyToHarvest";
            return false;
        }
        if (SpaceLeft <= 0)
        {
            failKey = "BodyFluid.AgingCaskFull";
            return false;
        }
        if (!IsEligibleRawMilkDef(milk.def))
        {
            failKey = "BodyFluid.AgingCaskInvalidMilk";
            return false;
        }
        var show = milk.TryGetComp<Comp_ShowProducer>();
        if (show == null || show.producer == null || show.mixedProducer)
        {
            failKey = "BodyFluid.AgingCaskRequiresSingleProducer";
            return false;
        }
        if (!MilkAgingMath.QualifiesForReserveAging(show.milkQuality, hasProducer: true))
        {
            failKey = "BodyFluid.AgingCaskRequiresExcellent";
            return false;
        }
        if (lockedProducer != null && show.producer != lockedProducer)
        {
            failKey = "BodyFluid.AgingCaskProducerMismatch";
            return false;
        }
        return true;
    }

    public static bool IsEligibleRawMilkDef(ThingDef def)
    {
        if (def == null) return false;
        string n = def.defName;
        return n == "BodyFluid_HumanMilk"
            || n == "BodyFluid_PhytokinSapMilk"
            || n == "BodyFluid_FungoidSporeMilk"
            || n == "BodyFluid_CrimsonBloodMilk"
            || n == "BodyFluid_HighmateNectarMilk"
            || n == "BodyFluid_ImpidSpiceMilk"
            || n == "BodyFluid_DirtmoleMineralMilk";
    }

    public int AddMilk(Thing milk)
    {
        if (!CanAcceptMilk(milk, out _)) return 0;
        int take = Mathf.Min(milk.stackCount, SpaceLeft);
        if (take <= 0) return 0;

        var show = milk.TryGetComp<Comp_ShowProducer>();
        if (milkCount <= 0)
        {
            lockedProducer = show.producer;
            lockedProducerKind = show.producerKind ?? show.producer?.kindDef;
            averageHindmilkRatio = show.hindmilkRatio >= 0f ? Mathf.Clamp01(show.hindmilkRatio) : 0.5f;
            flavorOrigin = show.flavorOrigin != MilkFlavorOrigin.None
                ? show.flavorOrigin
                : Comp_ShowProducer.FlavorFromDef(milk.def);
            hadColostrum = show.isColostrum;
            progress = 0f;
            milkCount = take;
        }
        else
        {
            progress = MilkAgingMath.ScaleProgressOnAdd(progress, milkCount, take);
            averageHindmilkRatio = MilkAgingMath.BlendHindmilkRatio(milkCount, averageHindmilkRatio, take, show.hindmilkRatio);
            if (show.isColostrum) hadColostrum = true;
            if (flavorOrigin == MilkFlavorOrigin.None)
            {
                var fo = show.flavorOrigin != MilkFlavorOrigin.None
                    ? show.flavorOrigin
                    : Comp_ShowProducer.FlavorFromDef(milk.def);
                if (fo != MilkFlavorOrigin.None) flavorOrigin = fo;
            }
            milkCount += take;
        }

        milk.SplitOff(take).Destroy();
        return take;
    }

    public Thing TakeOutAgedProduct()
    {
        if (!ReadyToHarvest) return null;

        ThingDef outDef = ResolveOutputDef();
        if (outDef == null) return null;

        Thing result = ThingMaker.MakeThing(outDef);
        result.stackCount = Mathf.Clamp(milkCount, 1, outDef.stackLimit);

        if (result.TryGetComp<Comp_ShowProducer>() is Comp_ShowProducer show)
        {
            show.producer = lockedProducer;
            show.producerKind = lockedProducerKind ?? lockedProducer?.kindDef;
            show.milkQuality = MilkAgingMath.ComputeAgedQuality(averageHindmilkRatio);
            show.hindmilkRatio = Mathf.Clamp01(averageHindmilkRatio);
            show.isColostrum = hadColostrum;
            if (flavorOrigin != MilkFlavorOrigin.None)
                show.ApplyFlavorStamp(flavorOrigin);
        }

        ResetCask();
        return result;
    }

    ThingDef ResolveOutputDef()
    {
        if (outputMode == MilkAgingOutputMode.ReserveCheese)
        {
            ThingDef cheese = DefDatabase<ThingDef>.GetNamedSilentFail("BodyFluid_AgedReserveCheese");
            if (cheese != null) return cheese;
        }
        return DefDatabase<ThingDef>.GetNamedSilentFail("BodyFluid_AgedReserveMilk");
    }

    void ResetCask()
    {
        milkCount = 0;
        progress = 0f;
        lockedProducer = null;
        lockedProducerKind = null;
        averageHindmilkRatio = 0.5f;
        flavorOrigin = MilkFlavorOrigin.None;
        hadColostrum = false;
    }

    public override void CompTickRare()
    {
        base.CompTickRare();
        if (Empty || ReadyToHarvest) return;
        float deltaDays = GenTicks.TickRareInterval / (float)GenDate.TicksPerDay;
        progress = MilkAgingMath.AdvanceProgress(progress, deltaDays, TargetAgingDays, CurrentSpeedFactor);
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref milkCount, "BodyFluid.AgingCask.MilkCount", 0);
        Scribe_Values.Look(ref progress, "BodyFluid.AgingCask.Progress", 0f);
        Scribe_References.Look(ref lockedProducer, "BodyFluid.AgingCask.Producer", saveDestroyedThings: true);
        Scribe_Defs.Look(ref lockedProducerKind, "BodyFluid.AgingCask.ProducerKind");
        Scribe_Values.Look(ref averageHindmilkRatio, "BodyFluid.AgingCask.HindmilkRatio", 0.5f);
        Scribe_Values.Look(ref flavorOrigin, "BodyFluid.AgingCask.FlavorOrigin", MilkFlavorOrigin.None);
        Scribe_Values.Look(ref hadColostrum, "BodyFluid.AgingCask.HadColostrum", false);
        Scribe_Values.Look(ref outputMode, "BodyFluid.AgingCask.OutputMode", MilkAgingOutputMode.ReserveMilk);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            milkCount = Mathf.Clamp(milkCount, 0, MaxCapacity);
            progress = Mathf.Clamp01(progress);
        }
    }

    public override string CompInspectStringExtra()
    {
        var sb = new StringBuilder();
        string modeLabel = outputMode == MilkAgingOutputMode.ReserveCheese
            ? "BodyFluid.AgingCaskModeCheese".Translate()
            : "BodyFluid.AgingCaskModeMilk".Translate();

        if (Empty)
        {
            sb.Append("BodyFluid.AgingCaskEmpty".Translate(MaxCapacity));
            sb.AppendLine();
            sb.Append("BodyFluid.AgingCaskOutputLine".Translate(modeLabel));
            return sb.ToString();
        }

        string producerName = lockedProducer?.LabelShort ?? "BodyFluid.UnknownProducer".Translate().ToString();
        sb.AppendLine("BodyFluid.AgingCaskContents".Translate(milkCount, MaxCapacity, producerName));
        sb.AppendLine("BodyFluid.AgingCaskOutputLine".Translate(modeLabel));

        if (ReadyToHarvest)
        {
            sb.Append("BodyFluid.AgingCaskReady".Translate());
            return sb.ToString();
        }

        float speed = CurrentSpeedFactor;
        if (speed <= 0.001f)
        {
            sb.Append("BodyFluid.AgingCaskPausedTemp".Translate(progress.ToStringPercent()));
        }
        else
        {
            float daysLeft = Mathf.Max(0f, (1f - progress) * TargetAgingDays / speed);
            sb.Append("BodyFluid.AgingCaskProgress".Translate(progress.ToStringPercent(), daysLeft.ToString("F1")));
        }
        return sb.ToString();
    }

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo g in base.CompGetGizmosExtra())
            yield return g;

        if (parent.Faction != Faction.OfPlayer) yield break;

        yield return new Command_Action
        {
            defaultLabel = outputMode == MilkAgingOutputMode.ReserveCheese
                ? "BodyFluid.AgingCaskToggleToMilk".Translate()
                : "BodyFluid.AgingCaskToggleToCheese".Translate(),
            defaultDesc = "BodyFluid.AgingCaskToggleDesc".Translate(),
            icon = ModeIcon,
            action = () =>
            {
                outputMode = outputMode == MilkAgingOutputMode.ReserveMilk
                    ? MilkAgingOutputMode.ReserveCheese
                    : MilkAgingOutputMode.ReserveMilk;
            }
        };

        if (DebugSettings.ShowDevGizmos && !Empty && !ReadyToHarvest)
        {
            yield return new Command_Action
            {
                defaultLabel = "DEV: Finish aging",
                action = () => progress = 1f
            };
        }
    }
}
