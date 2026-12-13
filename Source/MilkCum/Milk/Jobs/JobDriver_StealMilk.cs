using System.Collections.Generic;
using Cumpilation.Leaking;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;
using RimWorld;
using Verse;
using Verse.AI;
using MilkCum.Compat;

namespace MilkCum.Milk.Jobs;

public class JobDriver_StealMilk : JobDriver
{
    Thing Milk => TargetA.Thing;

    public override bool TryMakePreToilReservations(bool errorOnFailed)
        => pawn.Reserve(Milk, job, 1, -1, null, errorOnFailed);

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDestroyedNullOrForbidden(TargetIndex.A);
        yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.ClosestTouch);
        Toil drink = Toils_General.Wait(450);
        drink.WithProgressBarToilDelay(TargetIndex.A);
        yield return drink;
        yield return Toils_General.Do(FinishTheft);
    }

    void FinishTheft()
    {
        if (Milk == null || Milk.Destroyed) return;
        // 夜间限制：白天偷喝不给刺激/双情绪，直接吃完
        int hour = GenLocalDate.HourOfDay(pawn);
        bool night = hour >= 20 || hour < 5;
        var show = Milk.TryGetComp<CompShowProducer>();
        Pawn producer = show?.producer;
        var excludes = new List<Pawn> { pawn };
        bool seen = LeakCum_PrivacyUtil.CanSeeDeflateSpot(excludes, pawn.Position, pawn.Map, out Pawn witness);
        if (!seen && producer != null && producer.Spawned && producer.Map == pawn.Map
            && producer.Position.DistanceTo(pawn.Position) <= 8f
            && GenSight.LineOfSight(producer.Position, pawn.Position, pawn.Map))
        {
            seen = true;
            witness = producer;
        }

        if (Milk.def.ingestible != null)
        {
            MilkQualityHelper.ApplyIngestThoughtsFromThing(pawn, Milk);
            IdeoCompat.NotifyIngestedHumanMilkProduct(pawn, Milk);
            if (producer != null)
                LactationSocialHelper.NotifyMilkConsumed(pawn, producer);
        }
        float nutri = Milk.GetStatValue(StatDefOf.Nutrition);
        if (pawn.needs?.food != null && nutri > 0f)
            pawn.needs.food.CurLevel = UnityEngine.Mathf.Min(pawn.needs.food.MaxLevel, pawn.needs.food.CurLevel + nutri);
        if (Milk.stackCount > 1) Milk.stackCount--;
        else Milk.Destroy();

        // 刺激/双情绪仅夜间；锁乳胀满时产主释压+羞耻
        bool lockedEngorged = producer != null
            && MilkCum.RJW.RjwBondageHelper.IsBreastChastityLocked(producer)
            && (producer.needs?.mood?.thoughts?.memories?.GetFirstMemoryOfDef(MilkCumDefOf.MilkCum_LockedEngorgedRestless) != null
                || (producer.CompMilkCumMilkable()?.Fullness ?? 0f)
                    >= (producer.CompMilkCumMilkable()?.maxFullness ?? 1f) * 0.85f);
        if (night && lockedEngorged && producer != null)
        {
            if (MilkCumDefOf.MilkCum_BreastCareRelief != null)
                producer.needs?.mood?.thoughts?.memories?.TryGainMemory(MilkCumDefOf.MilkCum_BreastCareRelief);
            if (MilkCumDefOf.MilkCum_StrangerAteMyProduct != null)
                producer.needs?.mood?.thoughts?.memories?.TryGainMemory(MilkCumDefOf.MilkCum_StrangerAteMyProduct, pawn);
        }

        if (!night) return;

        if (!seen)
            pawn.needs?.mood?.thoughts?.memories?.TryGainMemory(MilkCumDefOf.MilkCum_MilkTheftThrill);
        else
        {
            Pawn offended = witness ?? producer;
            if (producer != null && MilkCumDefOf.MilkCum_StrangerAteMyProduct != null && !lockedEngorged)
                producer.needs?.mood?.thoughts?.memories?.TryGainMemory(MilkCumDefOf.MilkCum_StrangerAteMyProduct, pawn);
            if (offended != null && pawn.relations != null)
                pawn.needs?.mood?.thoughts?.memories?.TryGainMemory(MilkCumDefOf.MilkCum_AteStrangersMilk, offended);
        }
    }
}
