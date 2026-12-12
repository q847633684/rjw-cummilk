using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;
using MilkCum.Milk.HarmonyPatches;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.RJW;

/// <summary>RJW PostBirth：乳池/Lactating 同 tick 幂等 + 每婴吸奶名单。</summary>
public static class RjwBirthHelper
{
    static int _lastBirthPoolTick = -1;
    static int _lastBirthPoolMotherId = -1;

    public static void NotifyPostBirth(Pawn mother, Pawn baby)
    {
        if (mother?.health?.hediffSet == null) return;
        if (mother.IsMilkable())
        {
            int tick = Find.TickManager?.TicksGame ?? -1;
            int motherId = mother.thingIDNumber;
            bool firstThisTick = tick < 0 || motherId != _lastBirthPoolMotherId || tick != _lastBirthPoolTick;
            if (firstThisTick)
            {
                _lastBirthPoolTick = tick;
                _lastBirthPoolMotherId = motherId;
                Hediff lactating = mother.health.GetOrAddHediff(HediffDefOf.Lactating, mother.GetBreastOrChestPart());
                if (lactating != null)
                    lactating.Severity = Mathf.Max(lactating.Severity, 0.9999f);
                PoolModelBirthHelper.ApplyBirthPoolValues(mother);
                PawnBodyUtilExtensions.TryGiveFirstLactationBirthMemory(mother);
                LactationPhysiologyHelper.NotifyBirthLactation(mother);
            }
        }

        if (baby != null && !baby.Destroyed
            && mother.CompEquallyMilkable() is CompEquallyMilkable comp
            && mother.CanBreastfeedEver(baby))
        {
            comp.EnsureAllowedLists();
            if (!comp.allowedSucklers.Contains(baby))
                comp.allowedSucklers.Add(baby);
        }
    }
}
