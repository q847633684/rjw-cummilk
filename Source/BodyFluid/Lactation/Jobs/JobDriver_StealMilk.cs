using System.Collections.Generic;
using Cumpilation.Leaking;
using BodyFluid.Core;
using RimWorld;
using Verse;
using Verse.AI;
using BodyFluid.Compat;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

public class JobDriver_StealMilk : JobDriver
{
    Thing Milk => TargetA.Thing;

    public override bool TryMakePreToilReservations(bool errorOnFailed)
        => pawn.Reserve(Milk, job, 1, -1, null, errorOnFailed);

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDestroyedNullOrForbidden(TargetIndex.A);
        this.FailOn(() => BodyFluid.Lactation.BodyPortResolver.IsMouthBlocked(pawn, out _));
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
        var show = Milk.TryGetComp<Comp_ShowProducer>();
        Pawn producer = show?.producer;
        var excludes = new List<Pawn> { pawn };
        bool seen = LeakCum_PrivacyUtil.CanSeeDeflateSpot(excludes, pawn.Position, pawn.Map, out _);
        if (!seen && producer != null && producer.Spawned && producer.Map == pawn.Map
            && producer.Position.DistanceTo(pawn.Position) <= 8f
            && GenSight.LineOfSight(producer.Position, pawn.Position, pawn.Map))
        {
            seen = true;
        }

        if (Milk.def.ingestible != null)
        {
            // BUG-10 + BUG-15：走标准 Ingested 链路。1.7 的 Thing.Ingested 自带堆叠处理（SplitOff/Destroy）
            // 但【不】写饱食度——返回值须由调用方累加（与 Toils_Ingest.FinalizeIngest 同口径），且不得再手动扣堆叠。
            // 质量心情/理念/DBH 补水由 Patch_MilkQualityIngest、社交由 Comp_ShowProducer.PostIngested 统一处理。
            float nutri = Milk.GetStatValue(StatDefOf.Nutrition);
            if (nutri > 0f)
            {
                float gained = Milk.Ingested(pawn, nutri);
                if (pawn.needs?.food != null)
                    pawn.needs.food.CurLevel = UnityEngine.Mathf.Min(pawn.needs.food.MaxLevel, pawn.needs.food.CurLevel + gained);
            }
        }
        else
        {
            // 无 ingestible 的物无法走 Ingested，保留旧直灌，并仅在此时手动扣堆叠。
            float nutri = Milk.GetStatValue(StatDefOf.Nutrition);
            if (pawn.needs?.food != null && nutri > 0f)
                pawn.needs.food.CurLevel = UnityEngine.Mathf.Min(pawn.needs.food.MaxLevel, pawn.needs.food.CurLevel + nutri);
            if (Milk.stackCount > 1) Milk.stackCount--;
            else Milk.Destroy();
        }

        // 刺激/双情绪仅夜间；锁乳胀满时产主释压+羞耻（偷喝特有，不与 PostIngested 重复）
        bool lockedEngorged = producer != null
            && BodyFluid.RJW.RjwBondageHelper.IsBreastChastityLocked(producer)
            && (producer.needs?.mood?.thoughts?.memories?.GetFirstMemoryOfDef(BodyFluidDefOf.BodyFluid_LockedEngorgedRestless) != null
                || (producer.Comp_BodyFluidMilkable()?.Fullness ?? 0f)
                    >= (producer.Comp_BodyFluidMilkable()?.maxFullness ?? 1f) * 0.85f);
        if (night && lockedEngorged && producer != null)
        {
            if (BodyFluidDefOf.BodyFluid_BreastCareRelief != null)
                producer.needs?.mood?.thoughts?.memories?.TryGainMemory(BodyFluidDefOf.BodyFluid_BreastCareRelief);
        }

        if (!night) return;

        // 未被目击的偷喝刺激（社交羞耻已由 PostIngested 补丁处理）
        if (!seen && BodyFluidDefOf.BodyFluid_MilkTheftThrill != null)
            pawn.needs?.mood?.thoughts?.memories?.TryGainMemory(BodyFluidDefOf.BodyFluid_MilkTheftThrill);
    }
}
