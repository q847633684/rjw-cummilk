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

        if (!seen)
            pawn.needs?.mood?.thoughts?.memories?.TryGainMemory(MilkCumDefOf.MilkCum_MilkTheftThrill);
        else
        {
            Pawn offended = witness ?? producer;
            if (producer != null && MilkCumDefOf.MilkCum_StrangerAteMyProduct != null)
                producer.needs?.mood?.thoughts?.memories?.TryGainMemory(MilkCumDefOf.MilkCum_StrangerAteMyProduct, pawn);
            if (offended != null && pawn.relations != null)
                pawn.needs?.mood?.thoughts?.memories?.TryGainMemory(MilkCumDefOf.MilkCum_AteStrangersMilk, offended);
        }
    }
}
