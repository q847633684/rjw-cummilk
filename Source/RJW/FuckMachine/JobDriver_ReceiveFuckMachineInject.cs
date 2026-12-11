using System.Collections.Generic;
using Cumpilation.Cumflation;
using MilkCum.Core;
using RimWorld;
using rjw;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.Sound;

namespace MilkCum.RJW;

/// <summary>坐自动椅：消耗罐内盖章精液瓶，按孔灌入（阴 Cumflation / 肛 Stuffing）。见 记忆库/要点.md。</summary>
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
	FuckMachineOrifice orifice;

	Need_Rest needRest;
	Need_Sex needSex;
	Need_Joy needJoy;

	public override bool TryMakePreToilReservations(bool errorOnFailed)
		=> pawn.Reserve(Machine, job, 1, -1, null, errorOnFailed);

	public override void ExposeData()
	{
		base.ExposeData();
		Scribe_Values.Look(ref ticksElapsed, "EM.FM.inj.ticks", 0);
		Scribe_Values.Look(ref ticksDuration, "EM.FM.inj.duration", 4000);
		Scribe_Values.Look(ref bottlesInjected, "EM.FM.inj.bottles", 0);
		Scribe_Values.Look(ref orifice, "EM.FM.inj.orifice", FuckMachineOrifice.Vagina);
	}

	protected override IEnumerable<Toil> MakeNewToils()
	{
		this.FailOnDespawnedOrNull(TargetIndex.A);
		Building_FuckMachine fm = Machine;
		FuckMachineProps props = fm.Props;
		this.FailOn(() => pawn.Drafted);
		this.FailOn(() => pawn.IsFighting());
		// 瓶耗尽由 TickInject 正常结束；FailOn 只拦权限/孔位/断电，避免最后一瓶灌完被判失败。
		this.FailOn(() => !FuckMachineAccess.CanUseMachine(pawn, fm, out _));
		this.FailOn(() =>
		{
			FuckMachineOrifice o = fm.ResolveOrificeFor(pawn);
			return o == FuckMachineOrifice.Vagina
				? !CumflationUtility.CanBeCumflated(pawn)
				: !StuffingUtility.CanBeStuffed(pawn);
		});

		orifice = fm.ResolveOrificeFor(pawn);
		needRest = pawn.needs?.TryGetNeed<Need_Rest>();
		needSex = pawn.needs?.TryGetNeed<Need_Sex>();
		needJoy = pawn.needs?.TryGetNeed<Need_Joy>();

		ticksDuration = fm.intensityMode switch
		{
			MilkingIntensityMode.Gentle => Rand.RangeInclusive(2500, 4500),
			MilkingIntensityMode.Force => Rand.RangeInclusive(1200, 2500),
			_ => Rand.RangeInclusive(1800, 3500)
		};

		yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.OnCell);

		Toil sitting = ToilMaker.MakeToil("EM_ReceiveFuckMachineInject");
		sitting.initAction = () =>
		{
			pawn.rotationTracker?.FaceCell(fm.Position);
			pawn.Rotation = fm.Rotation;
			SexUtility.DrawNude(pawn);
			fm.currentRideInfo = "";
			fm.lastRideInfo = "";
		};
		sitting.tickAction = () => TickInject(fm, props);
		sitting.AddFinishAction(() =>
		{
			pawn.GetCompRJW()?.drawNude = false;
			pawn.Drawer?.renderer?.renderTree?.SetDirty();
			GlobalTextureAtlasManager.TryMarkPawnFrameSetDirty(pawn);
			fm.currentRideInfo = "";
			fm.lastRideInfo = bottlesInjected > 0
				? "EM.FM.InjectDone".Translate(pawn.LabelShort, bottlesInjected)
				: "EM.FM.LastUsedBy".Translate(pawn.LabelShort);
			if (bottlesInjected > 0)
				Messages.Message(
					"EM.FM.InjectDone".Translate(pawn.LabelShort, bottlesInjected),
					fm,
					MessageTypeDefOf.PositiveEvent);
		});
		sitting.defaultCompleteMode = ToilCompleteMode.Never;
		sitting.socialMode = RandomSocialMode.Off;
		sitting.handlingFacing = true;
		yield return sitting;
	}

	void TickInject(Building_FuckMachine fm, FuckMachineProps props)
	{
		pawn.GetCompRJW()?.drawNude = true;
		ticksElapsed++;

		if (pawn.IsHashIntervalTick(InjectInterval))
		{
			if (FuckMachineTankInject.TryInjectOne(fm, pawn, orifice))
			{
				bottlesInjected++;
				if (RJWSettings.sounds_enabled)
				{
					SoundDef sd = DefDatabase<SoundDef>.GetNamedSilentFail(props.powered ? "FMThrust" : "Sex");
					sd?.PlayOneShot(new TargetInfo(pawn.Position, pawn.Map));
				}
				FleckMaker.ThrowMetaIcon(pawn.Position, pawn.Map, FleckDefOf.Heart);
			}
		}

		if (pawn.IsHashIntervalTick(TickStats))
		{
			float restFall = (1f / (2500f * 2f)) * fm.RestFallMult() * TickStats;
			float sexGain = (1f / 2500f) * fm.SexMult() * TickStats * 0.5f;
			if (needRest != null) needRest.CurLevel -= restFall;
			if (needSex != null) needSex.CurLevel += sexGain;
			if (needJoy != null) needJoy.CurLevel += sexGain * 0.5f;

			fm.currentRideInfo = "EM.FM.Injecting".Translate(
				pawn.LabelShort,
				Building_FuckMachine.OrificeLabel(orifice),
				bottlesInjected);
		}

		if (ticksElapsed <= TicksMin) return;

		bool noMore = !FuckMachineTankInject.HasInjectableBottles(fm, pawn);
		float sexLevel = needSex?.CurLevel ?? 1f;
		float restLevel = needRest?.CurLevel ?? 1f;
		float ahegao = needSex?.thresh_ahegao() ?? 0.95f;

		if (noMore
			|| ticksElapsed > TicksMax
			|| ticksElapsed >= ticksDuration
			|| sexLevel >= ahegao
			|| restLevel <= 0.2f)
		{
			ReadyForNextToil();
		}
	}
}
