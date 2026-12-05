using System;
using RimWorld;
using Verse;
using Verse.AI;

namespace MilkCum.Milk.Helpers;

internal static class VersionDiffHelper
{
	internal static bool IsNormalAnimal(this Pawn pawn) => pawn.IsAnimal && !pawn.IsMutant;

	internal static void AddSuckleTickAction(this Toil toil, Pawn pawn, Pawn baby, Action readyForNextToil)
	{
		toil.tickIntervalAction = delegate (int interval)
		{
			pawn.GainComfortFromCellIfPossible(interval);
			if (!ChildcareUtility.SuckleFromLactatingPawn(baby, pawn, interval))
				readyForNextToil.Invoke();
		};
	}
}
