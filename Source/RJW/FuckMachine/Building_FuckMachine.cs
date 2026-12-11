using System.Collections.Generic;
using System.Text;
using MilkCum.Core;
using RimWorld;
using Verse;
using Verse.AI;

namespace MilkCum.RJW;

/// <summary>假阳具坐骑工位。性需求/娱乐/休息；孔位与强度。自动椅可带精液储位。</summary>
public class Building_FuckMachine : Building_Storage
{
	public bool Private;
	/// <summary>自动椅：AI 可主动 ReceiveFM。默认关。</summary>
	public bool allowAutoInject;
	public MilkingIntensityMode intensityMode = MilkingIntensityMode.Normal;
	/// <summary>女性默认孔；男性忽略，固定肛。</summary>
	public FuckMachineOrifice preferredOrifice = FuckMachineOrifice.Vagina;

	public string lastRideInfo = "";
	public string currentRideInfo = "";

	public FuckMachineProps Props => def.GetModExtension<FuckMachineProps>() ?? new FuckMachineProps();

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
		Scribe_Values.Look(ref Private, "EM.FM.Private", false);
		Scribe_Values.Look(ref allowAutoInject, "EM.FM.AllowAutoInject", false);
		Scribe_Values.Look(ref intensityMode, "EM.FM.Intensity", MilkingIntensityMode.Normal);
		Scribe_Values.Look(ref preferredOrifice, "EM.FM.Orifice", FuckMachineOrifice.Vagina);
		Scribe_Values.Look(ref lastRideInfo, "EM.FM.LastRide", "");
		Scribe_Values.Look(ref currentRideInfo, "EM.FM.CurrentRide", "");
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
		sb.AppendLine("EM.FM.Access".Translate(Private ? "EM.FM.Private".Translate() : "EM.FM.Public".Translate()));
		if (Props.collectCumToTank)
			sb.AppendLine(allowAutoInject ? "EM.FM.AutoInjectOn".Translate() : "EM.FM.AutoInjectOff".Translate());
		if (Props.allowIntensityGizmo)
			sb.AppendLine("EM.FM.IntensityLine".Translate(IntensityLabel()));
		sb.AppendLine("EM.FM.OrificeLine".Translate(OrificeLabel(preferredOrifice)));
		if (!currentRideInfo.NullOrEmpty())
			sb.AppendLine(currentRideInfo);
		else if (!lastRideInfo.NullOrEmpty())
			sb.AppendLine(lastRideInfo);
		return sb.ToString().TrimEndNewlines();
	}

	string IntensityLabel() => intensityMode switch
	{
		MilkingIntensityMode.Gentle => "EM.MilkingModeGentle".Translate(),
		MilkingIntensityMode.Force => "EM.MilkingModeForce".Translate(),
		_ => "EM.MilkingModeNormal".Translate()
	};

	public static string OrificeLabel(FuckMachineOrifice o)
		=> o == FuckMachineOrifice.Vagina
			? "EM.FM.OrificeVagina".Translate()
			: "EM.FM.OrificeAnus".Translate();

	public override IEnumerable<Gizmo> GetGizmos()
	{
		foreach (Gizmo g in base.GetGizmos())
			yield return g;

		yield return new Command_Toggle
		{
			defaultLabel = "EM.FM.PrivateToggle".Translate(),
			defaultDesc = "EM.FM.PrivateToggleDesc".Translate(),
			isActive = () => Private,
			toggleAction = () => Private = !Private,
			icon = TexCommand.ForbidOn
		};

		if (Props.collectCumToTank)
		{
			yield return new Command_Toggle
			{
				defaultLabel = "EM.FM.AutoInjectToggle".Translate(),
				defaultDesc = "EM.FM.AutoInjectToggleDesc".Translate(),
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
				defaultDesc = "EM.FM.IntensityDesc".Translate(),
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
			defaultLabel = "EM.FM.OrificeToggle".Translate(OrificeLabel(preferredOrifice)),
			defaultDesc = "EM.FM.OrificeToggleDesc".Translate(),
			action = () =>
			{
				preferredOrifice = preferredOrifice == FuckMachineOrifice.Vagina
					? FuckMachineOrifice.Anus
					: FuckMachineOrifice.Vagina;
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
			yield return new FloatMenuOption("EM.FM.Reserved".Translate(), null);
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
			yield return new FloatMenuOption("EM.FM.Use".Translate(), () =>
			{
				JobDef useDef = DefDatabase<JobDef>.GetNamedSilentFail("UseFM");
				if (useDef == null) return;
				selPawn.jobs?.TryTakeOrderedJob(JobMaker.MakeJob(useDef, this), JobTag.SatisfyingNeeds);
			});
		}

		if (!Props.collectCumToTank) yield break;

		JobDef receiveDef = DefDatabase<JobDef>.GetNamedSilentFail("ReceiveFM");
		if (receiveDef == null)
		{
			yield return new FloatMenuOption("EM.FM.FailUnavailable".Translate(), null);
			yield break;
		}

		if (!FuckMachineTankInject.CanStartInject(selPawn, this, out string injectFail))
		{
			yield return new FloatMenuOption(injectFail.Translate(), null);
			yield break;
		}

		yield return new FloatMenuOption("EM.FM.ReceiveInject".Translate(), () =>
		{
			selPawn.jobs?.TryTakeOrderedJob(JobMaker.MakeJob(receiveDef, this), JobTag.SatisfyingNeeds);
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
			if (!fm.allowAutoInject || !fm.Props.collectCumToTank) continue;
			if (!FuckMachineTankInject.CanStartInject(pawn, fm, out _)) continue;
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
