using System.Collections.Generic;
using Cumpilation.Cumflation;
using BodyFluid.Core;
using RimWorld;
using rjw;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.Sound;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.RJW;

/// <summary>坐自动椅：消耗罐内盖章精液瓶，按孔灌入（阴 Cumflation / 肛 Stuffing）。见 记忆库/要点.md、逻辑.md §12.17。</summary>
public class JobDriver_ReceiveFuckMachineInject : JobDriver
{
    const int TicksMin = 300;
    const int TicksMax = 10000;
    const int TickStats = 60;
    const int InjectInterval = 90;

    Building_FuckMachine Machine => (Building_FuckMachine)job.GetTarget(TargetIndex.A).Thing;

    int ticksElapsed;
    int ticksDuration = 4000;
    int bottlesInjected;
    float drainBuffer;
    bool isDrainMode;
    FuckMachineOrifice orifice;

    Need_Rest needRest;
    Need_Sex needSex;
    Need_Joy needJoy;
    /// <summary>BUG-08：会话随机参数仅首次初始化；读档后保留已序列化的时长/孔位。</summary>
    bool sessionSetupDone;

    public override bool TryMakePreToilReservations(bool errorOnFailed)
        => pawn.Reserve(Machine, job, 1, -1, null, errorOnFailed);

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref ticksElapsed, "BodyFluid.FM.inj.ticks", 0);
        Scribe_Values.Look(ref ticksDuration, "BodyFluid.FM.inj.duration", 4000);
        Scribe_Values.Look(ref bottlesInjected, "BodyFluid.FM.inj.bottles", 0);
        Scribe_Values.Look(ref drainBuffer, "BodyFluid.FM.inj.drainBuf", 0f);
        Scribe_Values.Look(ref isDrainMode, "BodyFluid.FM.inj.isDrain", false);
        Scribe_Values.Look(ref orifice, "BodyFluid.FM.inj.orifice", FuckMachineOrifice.Vagina);
        Scribe_Values.Look(ref sessionSetupDone, "BodyFluid.FM.inj.sessionSetupDone", false);
    }

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedOrNull(TargetIndex.A);
        Building_FuckMachine fm = Machine;
        if (fm == null)
            yield break; // BUG-08：机器被毁瞬间防御，避免 fm.Props 空引用。
        FuckMachineProps props = fm.Props;
        if (!props.forced)
        {
            this.FailOn(() => pawn.Drafted);
            this.FailOn(() => pawn.IsFighting());
        }

        // BUG-08：仅首次启动初始化；读档后保留 ExposeData 读回的 isDrainMode/orifice/ticksDuration。
        if (!sessionSetupDone)
        {
            isDrainMode = fm.EffectiveTankMode == FuckMachineTankMode.Drain;
            orifice = FuckMachineTankInject.ReadReceiveOrifice(job, fm, pawn);
            ticksDuration = fm.intensityMode switch
            {
                MilkingIntensityMode.Gentle => Rand.RangeInclusive(2500, 4500),
                MilkingIntensityMode.Force => Rand.RangeInclusive(1200, 2500),
                _ => Rand.RangeInclusive(1800, 3500)
            };
            sessionSetupDone = true;
        }
        // 断电/禁孔/封精/无瓶：TickInject 里 ReadyForNextToil（保留已灌瓶数与完成文案），不 FailOn。

        needRest = pawn.needs?.TryGetNeed<Need_Rest>();
        needSex = pawn.needs?.TryGetNeed<Need_Sex>();
        needJoy = pawn.needs?.TryGetNeed<Need_Joy>();

        yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.OnCell);

        foreach (Toil prep in BodyFluid.Lactation.AccessExecutor.PreparePortToils(pawn, pawn, FuckMachineTankInject.ResolveTankAccessPort(orifice), this))
            yield return prep;

        Toil sitting = ToilMaker.MakeToil("BodyFluid_ReceiveFuckMachineInject");
        sitting.initAction = () =>
        {
            pawn.rotationTracker?.FaceCell(fm.Position);
            pawn.Rotation = fm.Rotation;
            SexUtility.DrawNude(pawn);
            fm.currentRideInfo = "";
            fm.lastRideInfo = "";
            fm.SetVisualUser(pawn);
        };
        sitting.tickAction = () => TickInject(fm, props);
        sitting.AddFinishAction(() =>
        {
            fm.ClearVisualUser(pawn);
            pawn.GetCompRJW()?.drawNude = false;
            pawn.Drawer?.renderer?.renderTree?.SetDirty();
            GlobalTextureAtlasManager.TryMarkPawnFrameSetDirty(pawn);
            fm.currentRideInfo = "";
            string doneKey = isDrainMode ? "BodyFluid.FM.DrainDone" : "BodyFluid.FM.InjectDone";
            fm.lastRideInfo = bottlesInjected > 0
                ? doneKey.Translate(pawn.LabelShort, bottlesInjected)
                : "BodyFluid.FM.LastUsedBy".Translate(pawn.LabelShort);
            if (bottlesInjected > 0)
                Messages.Message(
                    doneKey.Translate(pawn.LabelShort, bottlesInjected),
                    fm,
                    MessageTypeDefOf.PositiveEvent);
            // 自动椅会话结束：有效会话（高潮或满时长）触发性爱后泌乳联动（非胸部接触口径，设置门控）。
            if (ticksElapsed > TicksMin && !pawn.Dead)
            {
                float sexLevel = needSex?.CurLevel ?? 0f;
                float ahegao = needSex?.thresh_ahegao() ?? 0.95f;
                if (sexLevel >= ahegao || ticksElapsed >= ticksDuration)
                {
                    RJWSexAndFertility.ApplyForPair(pawn, null);
                    BodyFluid.Compat.RjwGenesCompat.NotifyElectricSatisfaction(pawn);
                }
            }
        });
        sitting.defaultCompleteMode = ToilCompleteMode.Never;
        sitting.socialMode = RandomSocialMode.Off;
        sitting.handlingFacing = true;
        yield return sitting;
    }

    void TickInject(Building_FuckMachine fm, FuckMachineProps props)
    {
        fm.SetVisualUser(pawn);
        ticksElapsed++;

        if (pawn.IsHashIntervalTick(InjectInterval) && CanKeepWorking(fm))
        {
            if (isDrainMode)
            {
                if (FuckMachineTankInject.TryDrainStep(fm, pawn, orifice, ref drainBuffer, out int spawned))
                {
                    bottlesInjected += spawned;
                    FuckMachineThrustVisualHelper.NotifyThrustBeat(pawn, InjectInterval);
                    if (RJWSettings.sounds_enabled)
                    {
                        SoundDef sd = DefDatabase<SoundDef>.GetNamedSilentFail(props.powered ? "FMThrust" : "Sex");
                        sd?.PlayOneShot(new TargetInfo(pawn.Position, pawn.Map));
                    }
                    FleckMaker.ThrowMetaIcon(pawn.Position, pawn.Map, FleckDefOf.Heart);
                }
            }
            else
            {
                int injected = FuckMachineTankInject.TryInjectStep(fm, pawn, orifice);
                if (injected > 0)
                {
                    bottlesInjected += injected;
                    FuckMachineThrustVisualHelper.NotifyThrustBeat(pawn, InjectInterval);
                    if (RJWSettings.sounds_enabled)
                    {
                        SoundDef sd = DefDatabase<SoundDef>.GetNamedSilentFail(props.powered ? "FMThrust" : "Sex");
                        sd?.PlayOneShot(new TargetInfo(pawn.Position, pawn.Map));
                    }
                    FleckMaker.ThrowMetaIcon(pawn.Position, pawn.Map, FleckDefOf.Heart);
                }
            }
        }

        if (pawn.IsHashIntervalTick(TickStats))
        {
            float restFall = (1f / (2500f * 2f)) * fm.RestFallMult() * TickStats
                * BodyFluid.Fluids.GirlCumDownstreamHelper.FuckMachineRestFallFactor(pawn);
            float sexGain = (1f / 2500f) * fm.SexMult() * TickStats * 0.5f;
            if (needRest != null) needRest.CurLevel -= restFall;
            if (needSex != null) needSex.CurLevel += sexGain;
            if (needJoy != null) needJoy.CurLevel += sexGain * 0.5f;

            fm.currentRideInfo = isDrainMode
                ? "BodyFluid.FM.Draining".Translate(pawn.LabelShort, bottlesInjected)
                : "BodyFluid.FM.Injecting".Translate(
                    pawn.LabelShort,
                    Building_FuckMachine.OrificeLabel(orifice),
                    bottlesInjected);
        }

        if (ticksElapsed <= TicksMin) return;

        bool noMore = !isDrainMode && !FuckMachineTankInject.HasInjectableBottles(fm, pawn);
        float sexLevel = needSex?.CurLevel ?? 1f;
        float restLevel = needRest?.CurLevel ?? 1f;
        float ahegao = needSex?.thresh_ahegao() ?? 0.95f;

        if (!CanKeepWorking(fm)
            || noMore
            || ticksElapsed > TicksMax
            || (!isDrainMode && (ticksElapsed >= ticksDuration || sexLevel >= ahegao))
            || restLevel <= 0.2f)
        {
            ReadyForNextToil();
        }
    }

    bool CanKeepWorking(Building_FuckMachine fm)
    {
        if (fm == null || !fm.Spawned) return false;
        if (!fm.CanUse(pawn) || fm.IsForbidden(pawn)) return false;
        CompPowerTrader power = fm.TryGetComp<CompPowerTrader>();
        if (power != null && !power.PowerOn) return false;
        if (!BodyFluid.Lactation.AccessPolicy.CanUsePort(pawn, pawn, FuckMachineTankInject.ResolveTankAccessPort(orifice), out _)) return false;
        if ((fm.EffectiveTankMode == FuckMachineTankMode.Drain) != isDrainMode) return false;

        if (isDrainMode)
        {
            if (orifice == FuckMachineOrifice.Both)
            {
                if (!FuckMachineAccess.CanUseOrifice(pawn, FuckMachineOrifice.Vagina, out _, requireAccessibleSeal: false)
                    && !FuckMachineAccess.CanUseOrifice(pawn, FuckMachineOrifice.Anus, out _, requireAccessibleSeal: false))
                    return false;
            }
            else if (!FuckMachineAccess.CanUseOrifice(pawn, orifice, out _, requireAccessibleSeal: false))
            {
                return false;
            }
            return FuckMachineTankInject.HasDrainableFluid(pawn, orifice, 0.001f);
        }

        if (!FuckMachineAccess.CanUseOrifice(pawn, orifice, out _, requireAccessibleSeal: false)) return false;

        if (orifice == FuckMachineOrifice.Both)
            return CumflationUtility.CanBeCumflated(pawn) || StuffingUtility.CanBeStuffed(pawn);
        if (orifice == FuckMachineOrifice.Vagina)
            return CumflationUtility.CanBeCumflated(pawn);
        return StuffingUtility.CanBeStuffed(pawn);
    }
}
