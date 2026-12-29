using HarmonyLib;
using RimWorld;
using rjw;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.RJW;

/// <summary>RJW PostBirth：乳池/Lactating 同 tick 幂等 + 每婴吸奶名单。</summary>
[HarmonyPatch(typeof(Hediff_BasePregnancy), nameof(Hediff_BasePregnancy.PostBirth))]
public static class Patch_Hediff_BasePregnancy
{
    static int _lastBirthPoolTick = -1;
    static int _lastBirthPoolMotherId = -1;

    [HarmonyPrefix]
    public static void PostBirth_Prefix(Pawn mother, Pawn baby)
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
                if (lactating != null && lactating.Severity < 0.5f)
                    lactating.Severity = 0.5f;
                PoolModelBirthHelper.ApplyBirthPoolValues(mother);
                PawnBodyUtilExtensions.TryGiveFirstLactationBirthMemory(mother);
                LactationPhysiologyHelper.NotifyBirthLactation(mother, 1);
            }
        }

        if (baby != null && !baby.Destroyed
            && mother.Comp_BodyFluidMilkable() is Comp_BodyFluidMilkable comp
            && mother.CanBreastfeedEver(baby))
        {
            comp.EnsureAllowedLists();
            if (!comp.allowedSucklers.Contains(baby))
                comp.allowedSucklers.Add(baby);
        }
    }
}
