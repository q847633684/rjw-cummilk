using BodyFluid.Core;
using RimWorld;
using UnityEngine;
using Verse;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

/// <summary>Lactating / 药物增益与负担 Hediff 维护（无序列化键变更）。</summary>
public partial class Comp_BodyFluidMilkable
{
    /// <summary>根据基因/物种/设置维护 Lactating Hediff（增删与 Severity），仅在池间隔更新调用，避免 Active getter 产生副作用。</summary>
    private void EnsureLactatingHediffFromConditions()
    {
        if (parent is not Pawn pawn || !pawn.SpawnedOrAnyParentSpawned || !pawn.IsColonyPawn() || pawn.Faction == null)
            return;
        if (pawn.RaceProps.Humanlike && !pawn.IsAdult())
            return;
        if (pawn.RaceProps.Humanlike && !pawn.HasAnyIntactBreast())
        {
            if (pawn.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.Lactating) is Hediff lostLact)
                pawn.health.RemoveHediff(lostLact);
            return;
        }
        if (pawn.genes?.HasActiveGene(BodyFluidDefOf.BodyFluid_Permanent_Lactation) == true)
        {
            EnsureLactatingSeverityFloor(pawn);
            return;
        }
        if (!pawn.RaceProps.Humanlike && !pawn.IsMilkable())
        {
            if (pawn.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.Lactating) is Hediff lactating)
                pawn.health.RemoveHediff(lactating);
            return;
        }
        // Severity 守卫留在写入侧：判定本身须稳定为真，供免衰减路径识别常开
        if (BodyFluidSettings.femaleAnimalAdultAlwaysLactating && pawn.IsAdultFemaleAnimalOfColony())
            EnsureLactatingSeverityFloor(pawn);
    }

    static void EnsureLactatingSeverityFloor(Pawn pawn)
    {
        Hediff lactating = pawn.health.GetOrAddHediff(HediffDefOf.Lactating, pawn.GetBreastOrChestPart());
        if (lactating.Severity < 0.5f)
            lactating.Severity = 0.5f;
    }

    /// <summary>药物诱发泌乳时同步 BodyFluid_DrugLactationBurden；BodyFluid_LactatingGain 仅在设置开启时挂上。</summary>
    private void ApplyDrugInducedLactationEffects()
    {
        if (Pawn == null || !Pawn.RaceProps.Humanlike) return;
        var lactComp = Pawn.LactatingHediffComp();
        bool lactating = Pawn.IsLactating();
        bool nowLactatingWithDrug = lactating && lactComp?.DrugInducedLactation == true;
        bool wantBurden = nowLactatingWithDrug && (lactComp?.DrugLactationApplyBurden ?? true);
        float gainPct = lactComp?.ResolvedDrugLactationGainCapModPercent() ?? 0f;
        bool wantGain = nowLactatingWithDrug && BodyFluidSettings.lactatingGainEnabled && gainPct > 0f;

        // 增产型 / 诱导标志：仍泌乳时开停药窗（同 tick 只脉冲一次）；断奶后跳过
        bool hasMammaries = HasActiveMammariesHediff(Pawn);
        bool wantWithdraw = cachedHadActiveMammaries && !hasMammaries && lactating;
        cachedHadActiveMammaries = hasMammaries;

        int stamp = (nowLactatingWithDrug ? 1 : 0) | (wantBurden ? 2 : 0) | (wantGain ? 4 : 0);
        if (cachedDrugLactationEffectStamp != stamp)
        {
            if (cachedWasLactatingWithDrugInduced && !nowLactatingWithDrug && lactating)
                wantWithdraw = true;
            cachedDrugLactationEffectStamp = stamp;
            cachedWasLactatingWithDrugInduced = nowLactatingWithDrug;
        }
        if (wantWithdraw)
            NotifyDrugLactationWithdrawal();

        BodyPartRecord part = Pawn.GetBreastOrChestPart();
        SyncDrugLactationHediff(BodyFluidDefOf.BodyFluid_DrugLactationBurden, wantBurden, part);
        SyncDrugLactationHediff(BodyFluidDefOf.BodyFluid_LactatingGain, wantGain, part);
    }

    static bool HasActiveMammariesHediff(Pawn pawn)
    {
        if (pawn?.health?.hediffSet == null) return false;
        HediffDef def = DefDatabase<HediffDef>.GetNamedSilentFail("Cumpilation_ActiveMammaries");
        return def != null && pawn.health.hediffSet.HasHediff(def);
    }

    /// <summary>停药后：容量已撑大、喷乳立刻压低、淤积开闸、炎症脉冲；窗口内排不净/易堵。</summary>
    void NotifyDrugLactationWithdrawal()
    {
        if (Find.TickManager == null) return;
        var entries = OpBreastPoolEntries();
        AddCapacityAdaptation(GetAdaptationCapacityCap(SumEntryCapacity(entries, maxFullness)) * 0.35f);
        postDrugWithdrawalUntilTick = Find.TickManager.TicksGame + 60000; // ~1 日
        Pawn.LactatingHediffComp()?.ScaleAllLetdownReflex(0.45f);
        if (entries != null)
        {
            for (int i = 0; i < entries.Count; i++)
            {
                string key = entries[i].Key;
                if (string.IsNullOrEmpty(key)) continue;
                SetSideUndrained(key, GetSideUndrained(key) + 0.6f);
            }
            RefreshAverageWeaning(entries);
        }
        if (BodyFluidSettings.enableInflammationModel)
            Pawn.LactatingHediffComp()?.AddInflammationPulse(0.08f);
        Messages.Message("BodyFluid.WithdrawalWindowNotice".Translate(Pawn.LabelShort), Pawn, MessageTypeDefOf.NeutralEvent, false);
        // 窗口内：ΔR×0.55、抽吸效率 0.85、排空门槛 0.50、MTB×0.65、炎症压力×1.35
    }

    public bool InPostDrugWithdrawalWindow
        => postDrugWithdrawalUntilTick > 0
           && Find.TickManager != null
           && Find.TickManager.TicksGame < postDrugWithdrawalUntilTick;

    /// <summary>分娩等主动清诱导标志：对齐缓存，不触发停药脉冲。</summary>
    internal void AcknowledgeDrugInducedClearedWithoutWithdrawal()
    {
        cachedWasLactatingWithDrugInduced = false;
        int stamp = cachedDrugLactationEffectStamp;
        // 清 bit0（药物泌乳），保留负担/增益位由下次 Apply 纠正
        cachedDrugLactationEffectStamp = stamp & ~1;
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
