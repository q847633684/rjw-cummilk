using System.Collections.Generic;
using Cumpilation.Gathering;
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

/// <summary>假阳具工位会话：抬性需求、娱乐，扣休息。见 记忆库/要点.md。</summary>
public class JobDriver_UseFuckMachine : JobDriver
{
    const int TicksMin = 416;   // ~10 min
    const int TicksMax = 15000; // ~6 h
    const int TickStats = 60;

    const float RestFallTick = 1f / (2500f * 2f);
    const float SexTick = 1f / 2500f;

    Building_FuckMachine Machine => (Building_FuckMachine)job.GetTarget(TargetIndex.A).Thing;

    int ticksElapsed;
    int ticksDuration = 7500;
    int ticksBetweenHearts = 60;
    int ticksBetweenThrusts = 60;
    float restFallMult = 1f;
    float sexMult = 1f;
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
        Scribe_Values.Look(ref ticksElapsed, "BodyFluid.FM.ticksElapsed", 0);
        Scribe_Values.Look(ref ticksDuration, "BodyFluid.FM.ticksDuration", 7500);
        Scribe_Values.Look(ref ticksBetweenHearts, "BodyFluid.FM.hearts", 60);
        Scribe_Values.Look(ref ticksBetweenThrusts, "BodyFluid.FM.thrusts", 60);
        Scribe_Values.Look(ref restFallMult, "BodyFluid.FM.restFall", 1f);
        Scribe_Values.Look(ref sexMult, "BodyFluid.FM.sexMult", 1f);
        Scribe_Values.Look(ref orifice, "BodyFluid.FM.jobOrifice", FuckMachineOrifice.Anus);
        Scribe_Values.Look(ref sessionSetupDone, "BodyFluid.FM.sessionSetupDone", false);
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
        this.FailOn(() => !FuckMachineAccess.CanUseMachine(pawn, fm, out _));

        // BUG-08：仅首次启动随机初始化；读档后保留 ExposeData 读回的 ticksDuration/orifice 等。
        if (!sessionSetupDone)
        {
            orifice = fm.ResolveOrificeFor(pawn);
            restFallMult = fm.RestFallMult() * (orifice == FuckMachineOrifice.Both ? 1.25f : 1f);
            sexMult = fm.SexMult() * (orifice == FuckMachineOrifice.Both ? 1.4f : 1f);
            ticksDuration = fm.intensityMode switch
            {
                MilkingIntensityMode.Gentle => Rand.RangeInclusive(2500, 5000),
                MilkingIntensityMode.Force => Rand.RangeInclusive(1000, 2500),
                _ => Rand.RangeInclusive(1500, 4000)
            };
            ticksBetweenThrusts = fm.intensityMode == MilkingIntensityMode.Force ? 45 : 70;
            ticksBetweenHearts = ticksBetweenThrusts;
            sessionSetupDone = true;
        }

        needRest = pawn.needs?.TryGetNeed<Need_Rest>();
        needSex = pawn.needs?.TryGetNeed<Need_Sex>();
        needJoy = pawn.needs?.TryGetNeed<Need_Joy>();

        yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.OnCell);

        foreach (Toil prep in BodyFluid.Lactation.AccessExecutor.PreparePortToils(pawn, pawn, FuckMachineTankInject.ResolveTankAccessPort(orifice), this))
            yield return prep;

        Toil riding = ToilMaker.MakeToil("BodyFluid_UseFuckMachine");
        riding.initAction = () =>
        {
            pawn.rotationTracker?.FaceCell(fm.Position);
            pawn.Rotation = fm.Rotation;
            SexUtility.DrawNude(pawn);
            fm.currentRideInfo = "";
            fm.lastRideInfo = "";
            fm.SetVisualUser(pawn);
            if (orifice == FuckMachineOrifice.Vagina || orifice == FuckMachineOrifice.Both)
                pawn.GetAnatomyComp()?.BreakHymen(fromSex: false);
        };
        riding.tickAction = () => TickSession(fm, props);
        riding.AddFinishAction(() =>
        {
            fm.ClearVisualUser(pawn);
            pawn.GetCompRJW()?.drawNude = false;
            pawn.Drawer?.renderer?.renderTree?.SetDirty();
            GlobalTextureAtlasManager.TryMarkPawnFrameSetDirty(pawn);
            fm.currentRideInfo = "";
            fm.lastRideInfo = "BodyFluid.FM.LastUsedBy".Translate(pawn.LabelShort);

            if (pawn != null && !pawn.Dead)
            {
                int now = Find.TickManager.TicksGame;
                if (pawn.mindState != null && pawn.mindState.canLovinTick <= now)
                    pawn.mindState.canLovinTick = now + SexUtility.GenerateMinTicksToNextLovin(pawn);

                // 潮吹液只收不灌：有 FluidGatheringBuilding 且有效会话时走 Gathering（须在 CumFilth 前，流体量仍在）。
                TryGatherFluidsOnRideEnd(fm);

                // 骑乘会话结束：有效会话（高潮或满时长，与流体收集同口径）按「非胸部接触」触发性爱后泌乳联动（设置门控）。
                if (ticksElapsed > TicksMin)
                {
                    float sexLevel = needSex?.CurLevel ?? 0f;
                    float ahegao = needSex?.thresh_ahegao() ?? 0.95f;
                    if (sexLevel >= ahegao || ticksElapsed >= ticksDuration)
                    {
                        RJWSexAndFertility.ApplyForPair(pawn, null);
                        BodyFluid.Compat.RjwGenesCompat.NotifyElectricSatisfaction(pawn);
                    }
                }

                // 自动椅精液罐不再骑乘抽 Cumflation。灌入见 ReceiveFM。
                SexUtility.CumFilthGenerator(pawn, null);
            }
        });
        riding.defaultCompleteMode = ToilCompleteMode.Never;
        riding.socialMode = RandomSocialMode.Off;
        riding.handlingFacing = true;
        yield return riding;
    }

    void TickSession(Building_FuckMachine fm, FuckMachineProps props)
    {
        fm.SetVisualUser(pawn);
        ticksElapsed++;

        if (pawn.IsHashIntervalTick(ticksBetweenHearts))
            FleckMaker.ThrowMetaIcon(pawn.Position, pawn.Map, FleckDefOf.Heart);

        if (pawn.IsHashIntervalTick(ticksBetweenThrusts))
        {
            FuckMachineThrustVisualHelper.NotifyThrustBeat(pawn, ticksBetweenThrusts);
            if (RJWSettings.sounds_enabled)
            {
                string sound = props.powered ? "FMThrust" : "Sex";
                SoundDef sd = DefDatabase<SoundDef>.GetNamedSilentFail(sound);
                sd?.PlayOneShot(new TargetInfo(pawn.Position, pawn.Map));
            }
        }

        if (pawn.IsHashIntervalTick(TickStats))
        {
            float restFall = RestFallTick * restFallMult * TickStats
                * BodyFluid.Fluids.GirlCumDownstreamHelper.FuckMachineRestFallFactor(pawn);
            float sexGain = SexTick * sexMult * TickStats;
            float joy = Mathf.Max(sexGain - restFall, 0f) + sexGain * 0.25f;

            if (needRest != null) needRest.CurLevel -= restFall;
            if (needSex != null) needSex.CurLevel += sexGain;
            if (needJoy != null) needJoy.CurLevel += joy;

            fm.currentRideInfo = "BodyFluid.FM.InUseBy".Translate(
                pawn.LabelShort,
                Building_FuckMachine.OrificeLabel(orifice));
        }

        if (ticksElapsed <= TicksMin) return;

        bool forced = props.forced;
        float sexLevel = needSex?.CurLevel ?? 1f;
        float restLevel = needRest?.CurLevel ?? 1f;
        float ahegao = needSex?.thresh_ahegao() ?? 0.95f;

        // forced：须达到时长且（高潮或累垮）才结束；勿把 ticksDuration 单独短路。
        bool done = ticksElapsed > TicksMax
            || (!forced && (ticksElapsed >= ticksDuration || sexLevel >= ahegao || restLevel <= 0.2f))
            || (forced && ticksElapsed >= ticksDuration && (sexLevel >= ahegao || restLevel <= 0.2f));
        if (done)
            ReadyForNextToil();
    }

    /// <summary>
    /// 骑乘结束：若建筑带 FluidGatheringBuilding（如自动椅潮吹液），在高潮/有效会话后装瓶。
    /// 不经 SatisfyPersonal；直接 HandleFluidGatherer，复用 CumpilationIntegration 产主盖章。
    /// </summary>
    void TryGatherFluidsOnRideEnd(Building_FuckMachine fm)
    {
        if (fm?.def?.GetModExtension<FluidGatheringBuilding>() == null) return;
        if (ticksElapsed <= TicksMin) return;

        float sexLevel = needSex?.CurLevel ?? 0f;
        float ahegao = needSex?.thresh_ahegao() ?? 0.95f;
        bool climaxOrFullSession = sexLevel >= ahegao || ticksElapsed >= ticksDuration;
        if (!climaxOrFullSession) return;

        var props = RJWSexAndFertility.MakeSelfMasturbationProps(pawn);
        if (props.dictionaryKey == null) return;
        GatheringUtility.HandleFluidGatherer(fm, props, 1);
    }
}
