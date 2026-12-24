using System.Collections.Generic;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using RimWorld;
using Verse;

namespace MilkCum.Milk.SiblingBond;

/// <summary>排他总闸 + 危急自动豁免 + Job 重试冷却（防饥饿死循环）。</summary>
public static class SiblingExclusivityHelper
{
    public enum BlockContext
    {
        IngestFluid,
        SexInteraction,
        Medical,
        Gift,
        Strip,
    }

    static readonly Dictionary<int, int> JobRetryCooldownUntil = new();

    public static bool IsOutsiderBlocked(Pawn subject, Pawn actor, BlockContext context, Thing product = null)
    {
        if (!SiblingBondUtility.FeatureEnabled || subject == null || actor == null || subject == actor)
            return false;
        if (!SiblingBondUtility.TryGetAdultSiblingPartner(subject, out Pawn partner) || partner == actor)
            return false;
        var rec = GameComponent_SiblingBond.Ensure()?.GetOrCreate(subject, partner);
        if (rec == null) return false;
        bool contracted = SiblingBondState.GetStage(subject, partner) >= SiblingBondStage.Contracted;
        if (!contracted && !rec.twinMutualLock) return false;
        if (SiblingBondUtility.MutualHolokeys(subject, partner) && context is BlockContext.Medical or BlockContext.Strip)
            return false;
        if (IsEmergencyBypass(subject, context))
            return false;
        return true;
    }

    public static bool IsEmergencyBypass(Pawn subject, BlockContext context)
    {
        if (subject == null) return false;
        if (subject.needs?.food != null && subject.needs.food.Starving) return true;
        if (subject.health != null
            && subject.health.summaryHealth.SummaryHealthPercent < 0.18f
            && subject.health.hediffSet.BleedRateTotal > 0.25f)
            return true;
        if (subject.Downed && !subject.Awake())
        {
            if (!SiblingBondUtility.TryGetAdultSiblingPartner(subject, out Pawn partner)
                || partner.Dead || partner.Destroyed
                || partner.Map != subject.Map || partner.Downed)
                return true;
        }
        return false;
    }

    public static void NoteForcedBypass(Pawn subject, Pawn actor)
    {
        if (subject?.needs?.mood?.thoughts?.memories == null || MilkCumDefOf.MilkCum_SiblingForcedNecessity == null)
            return;
        subject.needs.mood.thoughts.memories.TryGainMemory(MilkCumDefOf.MilkCum_SiblingForcedNecessity, actor);
    }

    public static bool TryConsumeJobRetrySlot(int pawnId, int cooldownTicks = 900)
    {
        int now = Find.TickManager.TicksGame;
        if (JobRetryCooldownUntil.TryGetValue(pawnId, out int until) && until > now)
            return false;
        JobRetryCooldownUntil[pawnId] = now + cooldownTicks;
        return true;
    }

    public static int ProducerIdFromProduct(Thing product)
    {
        if (product == null) return -1;
        CompShowProducer c = product.TryGetComp<CompShowProducer>();
        return c?.producer?.thingIDNumber ?? -1;
    }
}