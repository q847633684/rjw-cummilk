using MilkCum.Core;
using MilkCum.Milk.Helpers;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.Comps;

/// <summary>Lactating / 药物增益与负担 Hediff 维护（无序列化键变更）。</summary>
public partial class CompMilkCumMilkable
{
    /// <summary>根据基因/物种/设置维护 Lactating Hediff（增删与 Severity），仅在池间隔更新调用，避免 Active getter 产生副作用。</summary>
    private void EnsureLactatingHediffFromConditions()
    {
        if (parent is not Pawn pawn || !pawn.SpawnedOrAnyParentSpawned || !pawn.IsColonyPawn() || pawn.Faction == null)
            return;
        if (pawn.genes?.HasActiveGene(MilkCumDefOf.MilkCum_Permanent_Lactation) == true)
        {
            Hediff lactating = pawn.health.GetOrAddHediff(HediffDefOf.Lactating, pawn.GetBreastOrChestPart());
            if (lactating.Severity < 0.5f)
                lactating.Severity = 0.5f;
            return;
        }
        if (!pawn.RaceProps.Humanlike && !pawn.IsMilkable())
        {
            if (pawn.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.Lactating) is Hediff lactating)
                pawn.health.RemoveHediff(lactating);
            return;
        }
        if (MilkCumSettings.femaleAnimalAdultAlwaysLactating && pawn.IsAdultFemaleAnimalOfColony())
        {
            Hediff lactating = pawn.health.GetOrAddHediff(HediffDefOf.Lactating, pawn.GetBreastOrChestPart());
            // Severity 守卫留在写入侧：判定本身须稳定为真，供免衰减路径识别常开
            if (lactating.Severity < 0.5f)
                lactating.Severity = 0.5f;
        }
    }

    /// <summary>药物诱发泌乳时同步 MilkCum_DrugLactationBurden；MilkCum_LactatingGain 仅在设置开启时挂上。状态变化才增删。</summary>
    private void ApplyDrugInducedLactationEffects()
    {
        if (Pawn == null || !Pawn.RaceProps.Humanlike) return;
        var lactComp = Pawn.LactatingHediffComp();
        bool nowLactatingWithDrug = Pawn.IsLactating() && lactComp?.DrugInducedLactation == true;
        bool wantBurden = nowLactatingWithDrug && (lactComp?.DrugLactationApplyBurden ?? true);
        float gainPct = lactComp?.ResolvedDrugLactationGainCapModPercent() ?? 0f;
        bool wantGain = nowLactatingWithDrug && MilkCumSettings.lactatingGainEnabled && gainPct > 0f;
        // 负担与增益开关独立：用组合缓存避免关增益后负担漏切
        int stamp = (nowLactatingWithDrug ? 1 : 0) | (wantBurden ? 2 : 0) | (wantGain ? 4 : 0);
        if (cachedDrugLactationEffectStamp == stamp)
            return;
        cachedDrugLactationEffectStamp = stamp;
        cachedWasLactatingWithDrugInduced = nowLactatingWithDrug;

        BodyPartRecord part = Pawn.GetBreastOrChestPart();
        SyncDrugLactationHediff(MilkCumDefOf.MilkCum_DrugLactationBurden, wantBurden, part);
        SyncDrugLactationHediff(MilkCumDefOf.MilkCum_LactatingGain, wantGain, part);
    }

    void SyncDrugLactationHediff(HediffDef def, bool want, BodyPartRecord part)
    {
        if (def == null) return;
        Hediff existing = Pawn.health.hediffSet.GetFirstHediffOfDef(def);
        if (want)
        {
            if (existing == null)
                Pawn.health.AddHediff(def, part);
        }
        else if (existing != null)
            Pawn.health.RemoveHediff(existing);
    }
}
