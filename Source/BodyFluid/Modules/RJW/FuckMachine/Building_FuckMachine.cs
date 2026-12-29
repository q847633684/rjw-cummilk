using System.Collections.Generic;
using System.Text;
using BodyFluid.Lactation;
using BodyFluid.Core;
using RimWorld;
using Verse;
using Verse.AI;

namespace BodyFluid.RJW;

/// <summary>自动椅精液罐模式：灌精 / 泻精。</summary>
public enum FuckMachineTankMode : byte
{
    Inject = 0,
    Drain = 1
}

/// <summary>假阳具坐骑工位。性需求/娱乐/休息；孔位与强度。自动椅可带精液储位。</summary>
public class Building_FuckMachine : Building_Storage
{
    public bool Private;
    /// <summary>自动椅：AI 可主动使用精液罐（灌精/泻精）。默认关。</summary>
    public bool allowAutoInject;
    /// <summary>自动椅精液罐工作模式：灌精或泻精。</summary>
    public FuckMachineTankMode tankMode = FuckMachineTankMode.Inject;

    /// <summary>储位是否启用（可灌精，或仅泻精）。</summary>
    public bool HasTank => Props.collectCumToTank || Props.allowDrainTank;
    /// <summary>是否可灌精（仅自动椅）。</summary>
    public bool CanInjectTank => Props.collectCumToTank;
    /// <summary>实际生效的罐模式：仅泻精的机器恒为泻精。</summary>
    public FuckMachineTankMode EffectiveTankMode => CanInjectTank ? tankMode : FuckMachineTankMode.Drain;
    public MilkingIntensityMode intensityMode = MilkingIntensityMode.Normal;
    /// <summary>女性默认孔；男性忽略，固定肛。</summary>
    public FuckMachineOrifice preferredOrifice = FuckMachineOrifice.Vagina;

    public string lastRideInfo = "";
    public string currentRideInfo = "";
    [Unsaved] Pawn visualUser;

    public Pawn VisualUser => visualUser;

    public void SetVisualUser(Pawn pawn) => visualUser = pawn;

    public void ClearVisualUser(Pawn pawn)
    {
        if (visualUser == pawn) visualUser = null;
    }

    // OPT-05：无扩展时共用默认实例，避免每次访问都 new FuckMachineProps()。
    static readonly FuckMachineProps DefaultProps = new FuckMachineProps();
    public FuckMachineProps Props => def.GetModExtension<FuckMachineProps>() ?? DefaultProps;

    /// <summary>私人模式：是否房间主人。直接扫 Room.Owners，不 new List。</summary>
    public bool IsOwner(Pawn pawn)
    {
        if (!Private || pawn == null) return false;
        IEnumerable<Pawn> owners = this.GetRoom()?.Owners;
        if (owners == null) return false;
        foreach (Pawn o in owners)
        {
            if (o == pawn) return true;
        }
        return false;
    }

    public bool CanUse(Pawn pawn)
    {
        if (pawn == null) return false;
        if (!Private) return true;
        IEnumerable<Pawn> owners = this.GetRoom()?.Owners;
        if (owners == null) return false;
        foreach (Pawn o in owners)
        {
            if (o == pawn) return true;
        }
        return false;
    }

    public FuckMachineOrifice ResolveOrificeFor(Pawn pawn)
    {
        if (pawn == null) return FuckMachineOrifice.Anus;
        // 无阴道 → 只能肛；有阴道时用建筑偏好（可被 Gizmo 切换）
        if (!rjw.Genital_Helper.has_vagina(pawn))
            return FuckMachineOrifice.Anus;
        if (preferredOrifice == FuckMachineOrifice.Both && !Props.allowDualOrifice)
            return FuckMachineOrifice.Vagina;
        return preferredOrifice;
    }

    public float SexMult()
    {
        float q = Props.quality;
        return intensityMode switch
        {
            MilkingIntensityMode.Gentle => 0.75f * q,
            MilkingIntensityMode.Force => 1.5f * q,
            _ => 1f * q
        };
    }

    public float RestFallMult()
    {
        float q = Props.quality <= 0.01f ? 0.01f : Props.quality;
        return intensityMode switch
        {
            MilkingIntensityMode.Gentle => 0.6f / q,
            MilkingIntensityMode.Force => 1.4f / q,
            _ => 1f / q
        };
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref Private, "BodyFluid.FM.Private", false);
        Scribe_Values.Look(ref allowAutoInject, "BodyFluid.FM.AllowAutoInject", false);
        Scribe_Values.Look(ref tankMode, "BodyFluid.FM.TankMode", FuckMachineTankMode.Inject);
        Scribe_Values.Look(ref intensityMode, "BodyFluid.FM.Intensity", MilkingIntensityMode.Normal);
        Scribe_Values.Look(ref preferredOrifice, "BodyFluid.FM.Orifice", FuckMachineOrifice.Vagina);
        Scribe_Values.Look(ref lastRideInfo, "BodyFluid.FM.LastRide", "");
        Scribe_Values.Look(ref currentRideInfo, "BodyFluid.FM.CurrentRide", "");
    }

    public override void SpawnSetup(Map map, bool respawningAfterLoad)
    {
        base.SpawnSetup(map, respawningAfterLoad);
        FuckMachineRegistry.Register(this);
    }

    public override void DeSpawn(DestroyMode mode = DestroyMode.Vanish)
    {
        FuckMachineRegistry.Unregister(this);
        base.DeSpawn(mode);
    }

    public override string GetInspectString()
    {
        StringBuilder sb = new();
        string bas = base.GetInspectString();
        if (!bas.NullOrEmpty()) sb.AppendLine(bas);
        sb.AppendLine("BodyFluid.FM.Access".Translate(Private ? "BodyFluid.FM.Private".Translate() : "BodyFluid.FM.Public".Translate()));
        if (HasTank)
        {
            if (CanInjectTank)
                sb.AppendLine("BodyFluid.FM.TankModeLine".Translate(TankModeLabel()));
            sb.AppendLine(allowAutoInject ? "BodyFluid.FM.AutoInjectOn".Translate() : "BodyFluid.FM.AutoInjectOff".Translate());
        }
        if (Props.allowIntensityGizmo)
            sb.AppendLine("BodyFluid.FM.IntensityLine".Translate(IntensityLabel()));
        sb.AppendLine("BodyFluid.FM.OrificeLine".Translate(OrificeLabel(preferredOrifice)));
        if (!currentRideInfo.NullOrEmpty())
            sb.AppendLine(currentRideInfo);
        else if (!lastRideInfo.NullOrEmpty())
            sb.AppendLine(lastRideInfo);
        return sb.ToString().TrimEndNewlines();
    }

    string IntensityLabel() => intensityMode switch
    {
        MilkingIntensityMode.Gentle => "BodyFluid.MilkingModeGentle".Translate(),
        MilkingIntensityMode.Force => "BodyFluid.MilkingModeForce".Translate(),
        _ => "BodyFluid.MilkingModeNormal".Translate()
    };

    public string TankModeLabel() => tankMode == FuckMachineTankMode.Drain
        ? "BodyFluid.FM.TankModeDrain".Translate()
        : "BodyFluid.FM.TankModeInject".Translate();

    public static string OrificeLabel(FuckMachineOrifice o) => o switch
    {
        FuckMachineOrifice.Vagina => "BodyFluid.FM.OrificeVagina".Translate(),
        FuckMachineOrifice.Both => "BodyFluid.FM.OrificeBoth".Translate(),
        _ => "BodyFluid.FM.OrificeAnus".Translate()
    };

    public override IEnumerable<Gizmo> GetGizmos()
    {
        foreach (Gizmo g in base.GetGizmos())
            yield return g;

        yield return new Command_Toggle
        {
            defaultLabel = "BodyFluid.FM.PrivateToggle".Translate(),
            defaultDesc = "BodyFluid.FM.PrivateToggleDesc".Translate(),
            isActive = () => Private,
            toggleAction = () => Private = !Private,
            icon = TexCommand.ForbidOn
        };

        if (CanInjectTank)
        {
            yield return new Command_Action
            {
                defaultLabel = "BodyFluid.FM.TankModeToggle".Translate(TankModeLabel()),
                defaultDesc = "BodyFluid.FM.TankModeToggleDesc".Translate(),
                icon = TexCommand.RearmTrap,
                action = () =>
                {
                    tankMode = tankMode == FuckMachineTankMode.Inject
                        ? FuckMachineTankMode.Drain
                        : FuckMachineTankMode.Inject;
                }
            };
        }

        if (HasTank)
        {
            yield return new Command_Toggle
            {
                defaultLabel = "BodyFluid.FM.AutoInjectToggle".Translate(),
                defaultDesc = "BodyFluid.FM.AutoInjectToggleDesc".Translate(),
                isActive = () => allowAutoInject,
                toggleAction = () => allowAutoInject = !allowAutoInject,
                icon = TexCommand.ForbidOff
            };
        }

        if (Props.allowIntensityGizmo)
        {
            yield return new Command_Action
            {
                defaultLabel = IntensityLabel(),
                defaultDesc = "BodyFluid.FM.IntensityDesc".Translate(),
                icon = TexCommand.Attack,
                action = () =>
                {
                    intensityMode = intensityMode switch
                    {
                        MilkingIntensityMode.Normal => MilkingIntensityMode.Gentle,
                        MilkingIntensityMode.Gentle => MilkingIntensityMode.Force,
                        _ => MilkingIntensityMode.Normal
                    };
                }
            };
        }

        yield return new Command_Action
        {
            defaultLabel = "BodyFluid.FM.OrificeToggle".Translate(OrificeLabel(preferredOrifice)),
            defaultDesc = "BodyFluid.FM.OrificeToggleDesc".Translate(),
            icon = TexCommand.Install,
            action = () =>
            {
                if (Props.allowDualOrifice)
                {
                    preferredOrifice = preferredOrifice switch
                    {
                        FuckMachineOrifice.Vagina => FuckMachineOrifice.Anus,
                        FuckMachineOrifice.Anus => FuckMachineOrifice.Both,
                        _ => FuckMachineOrifice.Vagina
                    };
                }
                else
                {
                    preferredOrifice = preferredOrifice == FuckMachineOrifice.Vagina
                        ? FuckMachineOrifice.Anus
                        : FuckMachineOrifice.Vagina;
                }
            }
        };
    }

    public override IEnumerable<FloatMenuOption> GetFloatMenuOptions(Pawn selPawn)
    {
        foreach (FloatMenuOption opt in base.GetFloatMenuOptions(selPawn))
            yield return opt;

        if (selPawn?.Faction != Faction.OfPlayer) yield break;

        if (!selPawn.CanReserve(this))
        {
            yield return new FloatMenuOption("BodyFluid.FM.Reserved".Translate(), null);
            yield break;
        }
        if (!selPawn.CanReach(this, PathEndMode.OnCell, Danger.Deadly))
        {
            yield return new FloatMenuOption("NoPath".Translate(), null);
            yield break;
        }

        // 骑乘与灌入分开评估：封精时 CanUseMachine 失败不应截断 ReceiveFM（持钥可 Prepare 临时开锁）。
        if (!FuckMachineAccess.CanUseMachine(selPawn, this, out string failKey))
            yield return new FloatMenuOption(failKey.Translate(), null);
        else
        {
            yield return new FloatMenuOption("BodyFluid.FM.Use".Translate(), () =>
            {
                JobDef useDef = DefDatabase<JobDef>.GetNamedSilentFail("UseFM");
                if (useDef == null) return;
                selPawn.jobs?.TryTakeOrderedJob(JobMaker.MakeJob(useDef, this), JobTag.SatisfyingNeeds);
            });
        }

        if (!HasTank) yield break;

        JobDef receiveDef = DefDatabase<JobDef>.GetNamedSilentFail("ReceiveFM");
        if (receiveDef == null)
        {
            yield return new FloatMenuOption("BodyFluid.FM.FailUnavailable".Translate(), null);
            yield break;
        }

        if (EffectiveTankMode == FuckMachineTankMode.Drain)
        {
            if (!FuckMachineTankInject.CanStartDrain(selPawn, this, out string drainFail))
            {
                yield return new FloatMenuOption(drainFail.Translate(), null);
                yield break;
            }

            yield return new FloatMenuOption("BodyFluid.FM.DrainCum".Translate(), () =>
            {
                selPawn.jobs?.TryTakeOrderedJob(JobMaker.MakeJob(receiveDef, this), JobTag.SatisfyingNeeds);
            });
            yield break;
        }

        // 灌精：按孔位列出可选项；不适用的孔（如男性的阴道、未开双孔的机器）不显示，
        // 适用但被阻止的孔显示为不可点，并附带原因。
        bool hasVagina = rjw.Genital_Helper.has_vagina(selPawn);
        bool hasAnus = rjw.Genital_Helper.has_anus(selPawn);

        if (hasVagina)
            yield return InjectOption(selPawn, receiveDef, FuckMachineOrifice.Vagina, "BodyFluid.FM.ReceiveInjectVagina");
        if (hasAnus)
            yield return InjectOption(selPawn, receiveDef, FuckMachineOrifice.Anus, "BodyFluid.FM.ReceiveInjectAnus");
        if (hasVagina && Props.allowDualOrifice)
            yield return InjectOption(selPawn, receiveDef, FuckMachineOrifice.Both, "BodyFluid.FM.ReceiveInjectBoth");
    }

    FloatMenuOption InjectOption(Pawn selPawn, JobDef receiveDef, FuckMachineOrifice orifice, string labelKey)
    {
        string label = labelKey.Translate();
        if (!FuckMachineTankInject.CanStartInject(selPawn, this, orifice, out string failKey))
            return new FloatMenuOption(label + "（" + failKey.Translate() + "）", null);

        return new FloatMenuOption(label, () =>
        {
            selPawn.jobs?.TryTakeOrderedJob(
                FuckMachineTankInject.MakeReceiveJob(receiveDef, this, orifice),
                JobTag.SatisfyingNeeds);
        });
    }
}

/// <summary>地图上的假阳具工位列表，供 AI 查找。</summary>
public static class FuckMachineRegistry
{
    static readonly List<Building_FuckMachine> All = new();

    public static void Register(Building_FuckMachine b)
    {
        if (b != null && !All.Contains(b)) All.Add(b);
    }

    public static void Unregister(Building_FuckMachine b) => All.Remove(b);

    /// <summary>读档/新局：清全局表，避免残留他图引用。</summary>
    public static void ClearTransientCaches() => All.Clear();

    public static Building_FuckMachine FindFor(Pawn pawn)
    {
        if (pawn?.Map == null) return null;
        Building_FuckMachine best = null;
        float bestScore = float.MinValue;
        for (int i = All.Count - 1; i >= 0; i--)
        {
            Building_FuckMachine fm = All[i];
            if (fm == null || !fm.Spawned)
            {
                All.RemoveAt(i);
                continue;
            }
            if (fm.Map != pawn.Map) continue;
            if (!FuckMachineAccess.CanUseMachine(pawn, fm, out _)) continue;
            if (!pawn.CanReserveAndReach(fm, PathEndMode.OnCell, Danger.Some)) continue;
            float score = fm.Props.quality * 10f - pawn.Position.DistanceTo(fm.Position);
            if (fm.IsOwner(pawn)) score += 20f;
            if (score > bestScore)
            {
                bestScore = score;
                best = fm;
            }
        }
        return best;
    }

    /// <summary>开启「允许自动灌入」且 CanStartInject 的最佳自动椅。</summary>
    public static Building_FuckMachine FindInjectFor(Pawn pawn)
    {
        if (pawn?.Map == null) return null;
        Building_FuckMachine best = null;
        float bestScore = float.MinValue;
        for (int i = All.Count - 1; i >= 0; i--)
        {
            Building_FuckMachine fm = All[i];
            if (fm == null || !fm.Spawned)
            {
                All.RemoveAt(i);
                continue;
            }
            if (fm.Map != pawn.Map) continue;
            if (!fm.allowAutoInject || !fm.HasTank) continue;
            bool canStart = fm.EffectiveTankMode == FuckMachineTankMode.Drain
                ? FuckMachineTankInject.CanStartDrain(pawn, fm, out _)
                : FuckMachineTankInject.CanStartInject(pawn, fm, out _);
            if (!canStart) continue;
            if (!pawn.CanReserveAndReach(fm, PathEndMode.OnCell, Danger.Some)) continue;
            float score = fm.Props.quality * 10f - pawn.Position.DistanceTo(fm.Position);
            if (fm.IsOwner(pawn)) score += 20f;
            if (score > bestScore)
            {
                bestScore = score;
                best = fm;
            }
        }
        return best;
    }
}
