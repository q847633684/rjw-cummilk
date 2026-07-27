using System;
using System.Collections;
using System.Reflection;
using HarmonyLib;
using MilkCum.Fluids.Shared.Comps;
using MilkCum.Integration;
using RimWorld;
using Verse;

namespace MilkCum.Integration.VNPE;

/// <summary>
/// Optional compatibility for VNPE nutrient tap conversion:
/// when output is dispensed from EM_HumanMilkNet, mark the item as human-sourced.
/// Apply 与调试「可选模组」列表均经 <see cref="ModIntegrationGates.VnpeActive"/>。
/// </summary>
internal static class VnpeNutrientPasteCompat
{
	/// <summary>Apply 时 SilentFail 解析；缺 Def 则不打补丁。</summary>
	private static Def _humanMilkNetDef;

	public static void ApplyIfPossible(HarmonyLib.Harmony harmony)
	{
		if (harmony == null || !ModIntegrationGates.VnpeActive)
		{
			Log.Message("[MilkCum][VNPECompat] Skipped: VNPE mod not active.");
			return;
		}

		_humanMilkNetDef = ResolvePipeNetDefSilent("EM_HumanMilkNet");
		if (_humanMilkNetDef == null)
		{
			Log.Warning("[MilkCum][VNPECompat] Missing PipeNetDef 'EM_HumanMilkNet'; skip VNPE paste producer patch.");
			return;
		}

		Type tapType = AccessTools.TypeByName("VNPE.Building_NutrientPasteTap");
		if (tapType == null)
		{
			Log.Warning("[MilkCum][VNPECompat] Target type not found: VNPE.Building_NutrientPasteTap");
			return;
		}

		MethodInfo target = AccessTools.Method(tapType, "TryDispenseFoodOverride");
		if (target == null)
		{
			Log.Warning("[MilkCum][VNPECompat] Target not found: Building_NutrientPasteTap.TryDispenseFoodOverride");
			return;
		}

		harmony.Patch(target, postfix: new HarmonyMethod(typeof(VnpeNutrientPasteCompat), nameof(Postfix)));
		Log.Message("[MilkCum][VNPECompat] Patched VNPE.Building_NutrientPasteTap.TryDispenseFoodOverride.");
	}

	/// <summary>
	/// PipeNetDef 仅在引用 PipeSystem DLL 时编译可见；此处反射 + GetNamedSilentFail，避免硬 GetNamed 炸启动。
	/// </summary>
	private static Def ResolvePipeNetDefSilent(string defName)
	{
		Type pipeNetDefType = AccessTools.TypeByName("PipeSystem.PipeNetDef");
		if (pipeNetDefType == null)
		{
			return null;
		}

		MethodInfo getNamedSilentFail = AccessTools.Method(
			typeof(DefDatabase<>).MakeGenericType(pipeNetDefType),
			"GetNamedSilentFail",
			new[] { typeof(string) });
		return getNamedSilentFail?.Invoke(null, new object[] { defName }) as Def;
	}

	private static void Postfix(object __instance, ref Thing __result)
	{
		if (__instance == null || __result == null || _humanMilkNetDef == null)
		{
			return;
		}

		var comp = __result.TryGetComp<CompShowProducer>();
		if (comp == null || comp.producer != null || comp.producerKind != null)
		{
			return;
		}

		object resourceComp = Traverse.Create(__instance).Field("resourceComp").GetValue()
			?? Traverse.Create(__instance).Property("resourceComp").GetValue();
		if (resourceComp == null)
		{
			return;
		}

		object pipeNet = Traverse.Create(resourceComp).Property("PipeNet").GetValue()
			?? Traverse.Create(resourceComp).Field("PipeNet").GetValue();
		if (pipeNet == null)
		{
			return;
		}

		Def pipeNetDef = Traverse.Create(pipeNet).Field("def").GetValue<Def>()
			?? Traverse.Create(pipeNet).Property("def").GetValue<Def>();
		if (pipeNetDef != _humanMilkNetDef)
		{
			return;
		}

		Pawn producer = TryResolveProducerFromPipeNet(pipeNet);
		if (producer != null)
		{
			comp.producer = producer;
			comp.producerKind = producer.kindDef;
		}
		else
		{
			// fallback: keep "human-sourced" tag when exact producer cannot be traced.
			comp.producerKind = PawnKindDefOf.Colonist;
		}
	}

	private static Pawn TryResolveProducerFromPipeNet(object pipeNet)
	{
		if (pipeNet == null)
		{
			return null;
		}

		object storagesObj = Traverse.Create(pipeNet).Field("storages").GetValue()
			?? Traverse.Create(pipeNet).Property("storages").GetValue();
		if (storagesObj is not IEnumerable storages)
		{
			return null;
		}

		Pawn best = null;
		foreach (object storage in storages)
		{
			if (storage == null)
			{
				continue;
			}

			ThingWithComps parent = Traverse.Create(storage).Field("parent").GetValue<ThingWithComps>()
				?? Traverse.Create(storage).Property("parent").GetValue<ThingWithComps>();
			if (parent == null)
			{
				continue;
			}

			// Case 1: storage parent itself is a produced item holder with producer metadata.
			CompShowProducer parentProducer = parent.TryGetComp<CompShowProducer>();
			if (parentProducer?.producer?.RaceProps.Humanlike == true)
			{
				best = parentProducer.producer;
			}

			// Case 2: storage parent is a container building (e.g., onahole bed storage), inspect held items.
			if (parent is IThingHolder holder)
			{
				ThingOwner things = holder.GetDirectlyHeldThings();
				if (things == null)
				{
					continue;
				}

				for (int i = things.Count - 1; i >= 0; i--)
				{
					Thing t = things[i];
					if (t == null)
					{
						continue;
					}
					CompShowProducer show = t.TryGetComp<CompShowProducer>();
					if (show?.producer?.RaceProps.Humanlike == true)
					{
						best = show.producer;
						break;
					}
				}
			}
		}

		return best;
	}
}
