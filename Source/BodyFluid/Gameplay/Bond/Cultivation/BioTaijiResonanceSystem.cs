using System;
using System.Collections.Generic;
using BodyFluid.KCD;
using BodyFluid.Core;
using RimWorld;
using rjw;
using UnityEngine;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Gear;

namespace BodyFluid.Bond;

/// <summary>
/// 路线 A：生物太极 · 活体谐振运行时中枢。
/// 将「活体衣同化（五区完全同化）」「导尿管对连」「双人乳胶床」「KCD 穿孔连链」与「同胞双生契约」合流为统一循环。
/// </summary>
public static class BioTaijiResonanceSystem
{
    public const int RetreatDurationTicks = 15000; // 6 游戏小时
    public const int OverloadCooldownTicks = 60000; // 1 游戏日

    public static bool IsEnabled => BodyFluidSettings.enableBioTaijiResonance;

    public static YinYangZone ClassifyZoneForPawn(Pawn pawn, float yinYang)
    {
        if (!float.IsFinite(yinYang)) return YinYangZone.Equilibrium;
        float bonus = 0f;
        if (pawn != null)
        {
            try { bonus = Mathf.Clamp(PiercingEffectRules.GetBioTaijiEquilibriumToleranceBonus(pawn), 0f, 15f); }
            catch { bonus = 0f; }
        }
        float halfWidth = DualCultivationMath.EquilibriumHalfWidth + bonus;
        if (yinYang <= -DualCultivationMath.OverloadThreshold) return YinYangZone.YinStasis;
        if (yinYang < -halfWidth) return YinYangZone.MildYin;
        if (yinYang <= halfWidth) return YinYangZone.Equilibrium;
        if (yinYang < DualCultivationMath.OverloadThreshold) return YinYangZone.MildYang;
        return YinYangZone.YangOverload;
    }

    public static float GetAssimilationRateMult(Pawn pawn)
    {
        if (!IsEnabled || pawn == null) return 1f;
        DualContractKind contract = ResolveContract(pawn, out _);
        YinYangZone zone = TryGetRecord(pawn, out var rec) && rec != null
            ? ClassifyZoneForPawn(pawn, rec.yinYang)
            : YinYangZone.Equilibrium;
        int healed = CountPiercings(pawn, out bool hasUnhealed);
        return DualCultivationMath.ComputeResonanceRateMult(
            zone, contract == DualContractKind.TwinOrigin, IsInNursingSuite(pawn), healed, hasUnhealed);
    }

    public static bool TryGetRecord(Pawn pawn, out BioTaijiRecord rec)
    {
        rec = null;
        if (pawn == null || GameComponent_BioTaijiResonance.Instance == null) return false;
        return GameComponent_BioTaijiResonance.Instance.TryGetRecord(pawn.thingIDNumber, out rec);
    }

    public static BioTaijiRecord GetOrCreateRecord(Pawn pawn)
    {
        var gc = GameComponent_BioTaijiResonance.Instance;
        return gc?.GetOrCreate(pawn.thingIDNumber);
    }

    public static DualContractKind ResolveContract(Pawn pawn, out Pawn partner)
    {
        partner = null;
        if (!IsEnabled || pawn == null || pawn.Dead || pawn.RaceProps?.Humanlike != true)
            return DualContractKind.None;

        var tier = LatexDualResonanceHelper.GetMutualTier(pawn, out Pawn mp, out _);
        if (tier != LatexMutualTier.None && mp != null)
        {
            partner = mp;
            if (SiblingBondUtility.IsAdultSiblingRomancePair(pawn, mp))
                return DualContractKind.TwinOrigin;
            return DualContractKind.MutualResonance;
        }

        if ((pawn.IsPrisonerOfColony || pawn.IsSlaveOfColony)
            && AccessGate.HasRelevantLock(pawn)
            && HasActiveLatexEngagement(pawn))
            return DualContractKind.UnilateralExtract;

        return DualContractKind.None;
    }

    /// <summary>仅当穿戴活体乳胶衣/纳米衣或存在活跃乳胶同化控制器时，囚犯/奴隶锁具才构成单向谐振契约。</summary>
    static bool HasActiveLatexEngagement(Pawn pawn)
    {
        if (pawn == null) return false;
        if (LatexAssimilationSystem.GetController(pawn) != null) return true;
        List<Apparel> worn = pawn.apparel?.WornApparel;
        if (worn == null) return false;
        for (int i = 0; i < worn.Count; i++)
        {
            Apparel ap = worn[i];
            if (ap == null) continue;
            if (ap.TryGetComp<Comp_LivingLatexSuit>() != null || ap.TryGetComp<Comp_NanoBodysuit>() != null)
                return true;
        }
        return false;
    }

    public static OrificeMasteryFlags GetOrificeMastery(Pawn pawn)
    {
        OrificeMasteryFlags flags = OrificeMasteryFlags.None;
        if (pawn == null) return flags;
        if (FluidInfusionUtility.IsPartFullyAssimilated(pawn, UnifiedBodyPort.Breasts))
            flags |= OrificeMasteryFlags.Breasts;
        if (FluidInfusionUtility.IsPartFullyAssimilated(pawn, UnifiedBodyPort.Genitals))
            flags |= OrificeMasteryFlags.Genitals;
        if (FluidInfusionUtility.IsPartFullyAssimilated(pawn, UnifiedBodyPort.Urethra))
            flags |= OrificeMasteryFlags.Urethra;
        if (FluidInfusionUtility.IsPartFullyAssimilated(pawn, UnifiedBodyPort.Head))
            flags |= OrificeMasteryFlags.Mouth;
        if (FluidInfusionUtility.IsPartFullyAssimilated(pawn, UnifiedBodyPort.Anus))
            flags |= OrificeMasteryFlags.Anus;
        return flags;
    }

    public static bool IsInNursingSuite(Pawn pawn)
    {
        Room room = pawn?.GetRoom();
        if (room == null || room.PsychologicallyOutdoors) return false;
        if (room.GetStat(RoomStatDefOf.Cleanliness) < -0.5f) return false;
        if (room.GetStat(RoomStatDefOf.Impressiveness) < 25f) return false;

        bool hasLatexBed = false;
        bool hasSupport = false;
        var things = room.ContainedAndAdjacentThings;
        for (int i = 0; i < things.Count; i++)
        {
            Thing t = things[i];
            if (t == null) continue;
            if (t is Building_LatexBed) hasLatexBed = true;
            else if (t is Building_FluidFeedMachine || t.TryGetComp<Comp_BedsideStationStorage>() != null) hasSupport = true;
            if (hasLatexBed && hasSupport) return true;
        }
        return false;
    }

    public static int CountPiercings(Pawn pawn, out bool hasUnhealed)
    {
        hasUnhealed = false;
        int healedCount = 0;
        var hediffs = pawn?.health?.hediffSet?.hediffs;
        if (hediffs == null) return 0;
        for (int i = 0; i < hediffs.Count; i++)
        {
            if (hediffs[i] is not Hediff_Piercing p) continue;
            if (PiercingEffectRules.IsHealedForJewelryEffects(p))
            {
                if (p.HasJewelry) healedCount++;
            }
            else
            {
                hasUnhealed = true;
            }
        }
        return healedCount;
    }

    public static void NotifyFluidAbsorbed(Pawn pawn, InfusedFluidKind kind, float absorbedMl, Pawn source)
    {
        if (!IsEnabled || pawn == null || pawn.Dead || absorbedMl <= 0f) return;
        if (pawn.RaceProps?.Humanlike != true) return;
        DualContractKind contract = ResolveContract(pawn, out Pawn partner);
        if (contract == DualContractKind.None && !TryGetRecord(pawn, out _)) return;

        BioTaijiRecord rec = GetOrCreateRecord(pawn);
        if (rec == null) return;

        if (kind == InfusedFluidKind.LivingLatex)
        {
            rec.yinYang = DualCultivationMath.PullTowardZero(rec.yinYang, Mathf.Min(15f, absorbedMl * 0.25f));
        }
        else
        {
            int code = kind switch
            {
                InfusedFluidKind.Cum => 1,
                InfusedFluidKind.Milk => 2,
                InfusedFluidKind.GirlCum => 3,
                _ => 0,
            };
            if (code == 0) return;

            bool isTwinSource = source != null && SiblingBondUtility.IsAdultSiblingRomancePair(pawn, source);
            float quality = 1f;
            if (source != null && kind == InfusedFluidKind.Milk)
            {
                try { quality = Mathf.Clamp(MilkQualityHelper.QualityForGather(source, null), 0.7f, 1.5f); }
                catch { quality = 1f; }
            }
            float delta = DualCultivationMath.ComputeFluidYinYangDelta(rec.yinYang, code, absorbedMl, quality, isTwinSource);
            rec.yinYang = DualCultivationMath.ClampYinYang(rec.yinYang + delta);
        }

        if (contract != DualContractKind.None)
        {
            YinYangZone zone = ClassifyZoneForPawn(pawn, rec.yinYang);
            if (zone == YinYangZone.Equilibrium)
            {
                int healed = CountPiercings(pawn, out bool hasUnhealed);
                float mult = DualCultivationMath.ComputeResonanceRateMult(
                    zone, contract == DualContractKind.TwinOrigin, IsInNursingSuite(pawn), healed, hasUnhealed);
                mult *= RjwOrificeMath.ComputeRaceSexDriveMult(BodyFluid.RJW.RJWSexPartExtensions.GetRaceSexDrive(pawn));
                AwardXp(pawn, rec, Mathf.Clamp(absorbedMl * 0.4f, 0.5f, 18f) * mult);
            }
        }
    }

    static InfusedFluidKind ResolveIngestedFluidKind(Thing food)
    {
        ThingDef def = food?.def;
        if (def == null) return InfusedFluidKind.None;
        if (def == BodyFluidDefOf.BodyFluid_HumanMilk) return InfusedFluidKind.Milk;
        if (def == FluidRecipeExtender.GirlCumDef()) return InfusedFluidKind.GirlCum;
        if (def == FluidRecipeExtender.CumDef()) return InfusedFluidKind.Cum;

        FluidMealKind mealKind = FluidRecipeExtender.KindOf(food);
        if (mealKind == FluidMealKind.GirlCum) return InfusedFluidKind.GirlCum;
        if (mealKind == FluidMealKind.Cum) return InfusedFluidKind.Cum;
        if (mealKind == FluidMealKind.HumanMilk) return InfusedFluidKind.Milk;

        // 第三方体液物品回退匹配
        string defName = def.defName ?? "";
        if (defName.IndexOf("GirlCum", StringComparison.OrdinalIgnoreCase) >= 0)
            return InfusedFluidKind.GirlCum;
        if (defName.IndexOf("Cum", StringComparison.OrdinalIgnoreCase) >= 0 || defName.IndexOf("Semen", StringComparison.OrdinalIgnoreCase) >= 0)
            return InfusedFluidKind.Cum;
        if (defName.IndexOf("Milk", StringComparison.OrdinalIgnoreCase) >= 0)
            return InfusedFluidKind.Milk;
        return InfusedFluidKind.None;
    }

    public static void NotifyIngestedFluid(Pawn ingester, Thing food, Pawn producer)
    {
        if (!IsEnabled || ingester == null || food == null || ingester.Dead) return;
        InfusedFluidKind kind = ResolveIngestedFluidKind(food);

        if (kind == InfusedFluidKind.None) return;

        float ml;
        if (kind == InfusedFluidKind.Milk)
        {
            float nut = food.def?.ingestible?.CachedNutrition ?? 0f;
            ml = nut > 0.001f ? (nut / 0.85f) * 500f : 500f;
        }
        else
        {
            ml = kind == InfusedFluidKind.GirlCum ? 5f : 10f;
        }
        NotifyFluidAbsorbed(ingester, kind, ml, producer);

        // 兄妹合流 #3：深阶同胞伴侣体液安心 + 外人体液轻排斥
        if (SiblingBondUtility.TryGetAdultSiblingPartner(ingester, out Pawn sib)
            && sib != null
            && SiblingBondState.GetStage(ingester, sib) >= SiblingBondStage.Bonded)
        {
            var memories = ingester.needs?.mood?.thoughts?.memories;
            if (memories != null)
            {
                if (producer == sib && BodyFluidDefOf.BodyFluid_SiblingPartnerFluidComfort != null)
                {
                    memories.TryGainMemory(BodyFluidDefOf.BodyFluid_SiblingPartnerFluidComfort, sib);
                    BioTaijiRecord rec = GetOrCreateRecord(ingester);
                    if (rec != null)
                        rec.yinYang = DualCultivationMath.PullTowardZero(rec.yinYang, 10f);
                }
                else if (producer != null && producer != ingester && BodyFluidDefOf.BodyFluid_SiblingOutsiderFluidAversion != null)
                {
                    memories.TryGainMemory(BodyFluidDefOf.BodyFluid_SiblingOutsiderFluidAversion, producer);
                }
            }
        }
    }

    public static bool IsRetreatingOnBed(Pawn a, Pawn b)
    {
        if (!IsEnabled || a == null || b == null) return false;
        if (!CatheterLinkUtility.BothOnLatexBed(a, b)) return false;
        if (!TryGetRecord(a, out var ra) || !TryGetRecord(b, out var rb)) return false;
        return ClassifyZoneForPawn(a, ra.yinYang) == YinYangZone.Equilibrium
            && ClassifyZoneForPawn(b, rb.yinYang) == YinYangZone.Equilibrium;
    }

    /// <summary>O(1) 预筛：排除完全无活体衣、无锁具、无同化控制器的普通路人/殖民者，避免 250 tick 全图 O(N²) 互绑扫描。</summary>
    static bool HasQuickCultivationCandidate(Pawn p)
    {
        if (LatexAssimilationSystem.GetController(p) != null) return true;
        List<Apparel> worn = p.apparel?.WornApparel;
        if (worn != null)
        {
            for (int i = 0; i < worn.Count; i++)
            {
                Apparel ap = worn[i];
                if (ap == null) continue;
                if (Comp_LockableApparel.IsLockedApparel(ap)
                    || ap.TryGetComp<Comp_LivingLatexSuit>() != null
                    || ap.TryGetComp<Comp_NanoBodysuit>() != null)
                    return true;
            }
        }
        return false;
    }

    public static void Tick()
    {
        if (!IsEnabled || Current.Game == null || Find.TickManager == null || Find.Maps == null) return;
        int now = Find.TickManager.TicksGame;

        for (int m = 0; m < Find.Maps.Count; m++)
        {
            var spawned = Find.Maps[m]?.mapPawns?.AllPawnsSpawned;
            if (spawned == null) continue;
            for (int i = 0; i < spawned.Count; i++)
            {
                Pawn p = spawned[i];
                if (p == null || p.Dead || p.RaceProps?.Humanlike != true) continue;
                if (!TryGetRecord(p, out _) && !HasQuickCultivationCandidate(p)) continue;
                DualContractKind contract = ResolveContract(p, out Pawn partner);
                if (contract == DualContractKind.None && !TryGetRecord(p, out _)) continue;
                if (contract != DualContractKind.None && BodyFluidDefOf.BodyFluid_Concept_MutualLock != null)
                    LessonAutoActivator.TeachOpportunity(BodyFluidDefOf.BodyFluid_Concept_MutualLock, OpportunityType.GoodToKnow);

                BioTaijiRecord rec = GetOrCreateRecord(p);
                if (rec == null) continue;

                // 解锁/解契后不再产生生理漂移与过载，自然将阴阳拉回 0
                if (contract == DualContractKind.None)
                {
                    rec.yinYang = DualCultivationMath.PullTowardZero(rec.yinYang, 1.5f);
                    if (rec.retreatTicks > 0)
                        rec.retreatTicks = Math.Max(0, rec.retreatTicks - 250);
                    YinYangZone idleZone = DualCultivationMath.ClassifyZone(rec.yinYang);
                    SyncHediffs(p, rec, DualContractKind.None, idleZone);
                    continue;
                }

                // 1. 生理自然漂移（极缓）与向 0 点回中
                float drift = 0f;
                var milk = p.Comp_BodyFluidMilkable();
                if (p.IsLactating() && milk != null && milk.maxFullness > 0.05f && milk.Fullness / milk.maxFullness > 0.6f)
                    drift -= 0.10f;
                bool hasPenis = false;
                try { hasPenis = Genital_Helper.has_penis_fertile(p) || Genital_Helper.has_penis_infertile(p); } catch { }
                if (hasPenis)
                    drift += 0.06f;

                if (p.IsLactating() && hasPenis) drift *= 0.5f; // 双性小周天自调

                rec.yinYang = DualCultivationMath.ClampYinYang(rec.yinYang + drift);
                rec.yinYang = DualCultivationMath.PullTowardZero(rec.yinYang, 0.04f);

                // 2. 同源双生远距稳态同步（同图跨房仍按 30% 拉平）
                if (contract == DualContractKind.TwinOrigin && partner != null && partner.Spawned && partner.Map == p.Map
                    && p.thingIDNumber < partner.thingIDNumber && TryGetRecord(partner, out var pRec))
                {
                    float mid = (rec.yinYang + pRec.yinYang) * 0.5f;
                    rec.yinYang = Mathf.Lerp(rec.yinYang, mid, 0.03f);
                    pRec.yinYang = Mathf.Lerp(pRec.yinYang, mid, 0.03f);
                }

                // 2b. 互绑软管物理阴阳平衡桥：高阳方经导管向高阴方自动输液平衡
                if (contract != DualContractKind.None && partner != null
                    && p.thingIDNumber < partner.thingIDNumber
                    && CatheterLinkUtility.TryGetActiveLink(p, out Pawn linkedPartner)
                    && linkedPartner == partner
                    && TryGetRecord(partner, out var linkRec))
                {
                    DualCultivationMath.ComputeHoseBalanceTransfer(rec.yinYang, linkRec.yinYang, out float dA, out float dB);
                    if (Math.Abs(dA) > 0.01f)
                    {
                        rec.yinYang = DualCultivationMath.ClampYinYang(rec.yinYang + dA);
                        linkRec.yinYang = DualCultivationMath.ClampYinYang(linkRec.yinYang + dB);
                        AwardXp(p, rec, 0.35f);
                        AwardXp(partner, linkRec, 0.35f);
                    }
                }

                // 3. 五区完全同化：口区完满 = 活体膜低代谢维生（封口不饿死）
                OrificeMasteryFlags orifices = GetOrificeMastery(p);
                if ((orifices & OrificeMasteryFlags.Mouth) != 0
                    && BodyPortResolver.IsMouthBlocked(p, out _)
                    && p.needs?.food != null && p.needs.food.CurLevelPercentage < 0.45f)
                {
                    p.needs.food.CurLevel = Mathf.Min(p.needs.food.MaxLevel, p.needs.food.CurLevel + 0.004f);
                }

                // 4. 双人乳胶床闭关 + 瘢痕修复 + 同化跃迁 + Royalty 灵液共鸣
                YinYangZone zone = ClassifyZoneForPawn(p, rec.yinYang);
                if (zone != YinYangZone.Equilibrium && BodyFluidDefOf.BodyFluid_Concept_BioTaiji != null)
                    LessonAutoActivator.TeachOpportunity(BodyFluidDefOf.BodyFluid_Concept_BioTaiji, OpportunityType.GoodToKnow);

                bool linkedNow = partner != null && CatheterLinkUtility.TryGetActiveLink(p, out Pawn curLink) && curLink == partner;
                bool sameBedNow = partner != null && CatheterLinkUtility.BothOnLatexBed(p, partner);
                if (ModsConfig.RoyaltyActive && (linkedNow || sameBedNow))
                    TickRoyaltyPsyResonance(p, zone, sameBedNow, contract == DualContractKind.TwinOrigin);

                if (contract != DualContractKind.None && partner != null && sameBedNow
                    && zone == YinYangZone.Equilibrium
                    && TryGetRecord(partner, out var bedPartnerRec)
                    && ClassifyZoneForPawn(partner, bedPartnerRec.yinYang) == YinYangZone.Equilibrium)
                {
                    int healed = CountPiercings(p, out bool hasUnhealed);
                    float mult = DualCultivationMath.ComputeResonanceRateMult(
                        zone, contract == DualContractKind.TwinOrigin, IsInNursingSuite(p), healed, hasUnhealed);
                    AwardXp(p, rec, 2.2f * mult);
                    TryRepairMinorInjury(p);

                    if (rec.transitionReady && rec.tier < ResonanceTier.FullUnion)
                    {
                        rec.retreatTicks += 250;
                        if (rec.retreatTicks >= RetreatDurationTicks)
                            CompleteTransition(p, partner, rec, contract == DualContractKind.TwinOrigin);
                    }
                }
                else if (rec.retreatTicks > 0)
                {
                    rec.retreatTicks = Math.Max(0, rec.retreatTicks - 125);
                }

                // 5. 极端失衡保护性停机（绝不致命）
                if (DualCultivationMath.ShouldTriggerOverload(rec.yinYang) && now - rec.lastOverloadTick >= OverloadCooldownTicks)
                {
                    rec.lastOverloadTick = now;
                    TriggerOverload(p);
                }

                // 6. 同步 Hediff 状态
                SyncHediffs(p, rec, contract, zone);
            }
        }
    }

    /// <summary>Royalty 灵液共鸣：平衡态对连/同床双修稳步回复 Psyfocus 并加速神经热散逸；失衡态强行双修施加轻微神经热反噬。</summary>
    static void TickRoyaltyPsyResonance(Pawn p, YinYangZone zone, bool sameBed, bool isTwin)
    {
        if (p == null || !p.HasPsylink || p.psychicEntropy == null) return;
        if (zone == YinYangZone.Equilibrium)
        {
            float psyGain = sameBed ? 0.0045f : 0.0025f;
            if (isTwin) psyGain *= 1.25f;
            p.psychicEntropy.OffsetPsyfocusDirectly(psyGain);
            if (p.psychicEntropy.EntropyValue > 0.05f)
            {
                float cool = sameBed ? 1.6f : 0.9f;
                p.psychicEntropy.TryAddEntropy(-cool, source: null, scale: false, overLimit: false);
            }
        }
        else if (zone is YinYangZone.YinStasis or YinYangZone.YangOverload)
        {
            float backlash = sameBed ? 1.4f : 0.8f;
            p.psychicEntropy.TryAddEntropy(backlash, source: null, scale: false, overLimit: false);
        }
    }

    /// <summary>供意识形态「体液调和仪」调用：按仪式品质校准阴阳向 0 收敛，并大幅推进闭关跃迁进度。</summary>
    public static void ApplyHarmonizationRitualEffect(Pawn pawn, float ritualQuality01)
    {
        if (!IsEnabled || pawn == null || pawn.Dead || pawn.RaceProps?.Humanlike != true) return;
        BioTaijiRecord rec = GetOrCreateRecord(pawn);
        if (rec == null) return;

        float q = Mathf.Clamp01(ritualQuality01);
        float pullStep = Mathf.Lerp(22f, 65f, q);
        rec.yinYang = DualCultivationMath.PullTowardZero(rec.yinYang, pullStep);

        float xpGain = Mathf.Lerp(60f, 260f, q);
        AwardXp(pawn, rec, xpGain);

        if (rec.transitionReady && rec.tier < ResonanceTier.FullUnion)
        {
            int retreatBoost = Mathf.RoundToInt(RetreatDurationTicks * Mathf.Lerp(0.30f, 0.75f, q));
            rec.retreatTicks = Math.Min(RetreatDurationTicks, rec.retreatTicks + retreatBoost);
            if (rec.retreatTicks >= RetreatDurationTicks)
            {
                DualContractKind contract = ResolveContract(pawn, out Pawn partner);
                CompleteTransition(pawn, partner, rec, contract == DualContractKind.TwinOrigin);
            }
        }

        DualContractKind curContract = ResolveContract(pawn, out _);
        YinYangZone zone = ClassifyZoneForPawn(pawn, rec.yinYang);
        SyncHediffs(pawn, rec, curContract, zone);
    }

    static void AwardXp(Pawn pawn, BioTaijiRecord rec, float xp)
    {
        if (rec == null || xp <= 0f || rec.tier >= ResonanceTier.FullUnion) return;
        float req = DualCultivationMath.NextTierXpRequired(rec.tier);
        if (req <= 0f) return;
        rec.tierXp = Mathf.Min(req, rec.tierXp + xp);
        if (rec.tierXp >= req)
        {
            // Ⅲ -> Ⅳ 阶（生物同构）要求至少完全同化或掌握 3 区以上
            if (rec.tier == ResonanceTier.Equilibrium
                && !FluidInfusionUtility.IsFullyAssimilated(pawn)
                && DualCultivationMath.CountMasteredOrifices(GetOrificeMastery(pawn)) < 3)
            {
                return;
            }
            rec.transitionReady = true;
        }
    }

    static void CompleteTransition(Pawn p, Pawn partner, BioTaijiRecord rec, bool isTwin)
    {
        rec.tier = (ResonanceTier)((int)rec.tier + 1);
        rec.tierXp = 0f;
        rec.transitionReady = false;
        rec.retreatTicks = 0;

        LatexDualResonanceHelper.OnPartnerStageTransition(p);
        try
        {
            if (p.Spawned && p.Map != null)
                FleckMaker.ThrowMetaIcon(p.Position, p.Map, FleckDefOf.PsycastAreaEffect);
        }
        catch { }

        string tierName = TierLabel(rec.tier, isTwin);
        Find.LetterStack?.ReceiveLetter(
            "BodyFluid.BioTaiji.TransitionTitle".Translate(p.LabelShort),
            "BodyFluid.BioTaiji.TransitionDesc".Translate(p.LabelShort, partner?.LabelShort ?? "-", tierName),
            LetterDefOf.PositiveEvent,
            p);
    }

    static void TryRepairMinorInjury(Pawn p)
    {
        var hediffs = p?.health?.hediffSet?.hediffs;
        if (hediffs == null) return;
        for (int i = 0; i < hediffs.Count; i++)
        {
            if (hediffs[i] is Hediff_Injury inj && inj.CanHealNaturally() && inj.Severity > 0.1f)
            {
                inj.Heal(0.15f);
                return;
            }
        }
    }

    static void TriggerOverload(Pawn p)
    {
        if (BodyFluidDefOf.BodyFluid_YinYang_ResonanceOverload != null && p.health != null)
            p.health.AddHediff(BodyFluidDefOf.BodyFluid_YinYang_ResonanceOverload);
        BodyFluid.Compat.RjwClimaxCompat.NotifyLactationOrLatexClimax(p, isLatexOverload: true);

        Comp_NanoBodysuit nano = NanoBodysuitUtility.GetWornComp(p);
        if (nano != null)
        {
            if (nano.BreastPumpMode == NanoPumpMode.Strong)
                nano.SetBreastPumpMode(NanoPumpMode.Basic, byKeyholder: true);
            if (nano.GenitalPumpMode == NanoPumpMode.Strong)
                nano.SetGenitalPumpMode(NanoPumpMode.Basic, byKeyholder: true);
        }
        if (p.apparel?.WornApparel != null)
        {
            for (int i = 0; i < p.apparel.WornApparel.Count; i++)
            {
                Apparel ap = p.apparel.WornApparel[i];
                if (ap == null || NanoBodysuitUtility.IsNanoSuit(ap)) continue;
                var bp = ap.TryGetComp<Comp_PortableBreastPump>();
                if (bp != null && bp.ForcedMode) bp.SetForcedMode(false, byKeyholder: true);
                var gp = ap.TryGetComp<Comp_PortableGenitalPumpBase>();
                if (gp != null && gp.ForcedMode) gp.SetForcedMode(false, byKeyholder: true);
            }
        }
        Messages.Message("BodyFluid.BioTaiji.OverloadMsg".Translate(p.LabelShort), p, MessageTypeDefOf.CautionInput, false);
    }

    static void SyncHediffs(Pawn p, BioTaijiRecord rec, DualContractKind contract, YinYangZone zone)
    {
        if (p?.health?.hediffSet == null) return;
        bool hasContract = contract != DualContractKind.None;
        bool isMutual = contract == DualContractKind.MutualResonance || contract == DualContractKind.TwinOrigin;
        ToggleHediff(p, BodyFluidDefOf.BodyFluid_YinYang_Equilibrium, isMutual && zone == YinYangZone.Equilibrium);
        ToggleHediff(p, BodyFluidDefOf.BodyFluid_YinYang_YangOverload, hasContract && zone == YinYangZone.YangOverload);
        ToggleHediff(p, BodyFluidDefOf.BodyFluid_YinYang_YinStasis, hasContract && zone == YinYangZone.YinStasis);

        if (BodyFluidDefOf.BodyFluid_BioTaiji_Tier != null)
        {
            Hediff h = p.health.hediffSet.GetFirstHediffOfDef(BodyFluidDefOf.BodyFluid_BioTaiji_Tier);
            if (contract == DualContractKind.None && rec.tier <= ResonanceTier.InitialLink)
            {
                if (h != null) p.health.RemoveHediff(h);
            }
            else
            {
                float targetSev = rec.tier switch
                {
                    ResonanceTier.MeridianSync => 0.30f,
                    ResonanceTier.Equilibrium => 0.50f,
                    ResonanceTier.BioUnity => 0.70f,
                    ResonanceTier.FullUnion => 0.90f,
                    _ => 0.10f,
                };
                if (h == null)
                {
                    h = p.health.AddHediff(BodyFluidDefOf.BodyFluid_BioTaiji_Tier);
                    if (h != null) h.Severity = targetSev;
                }
                else if (Mathf.Abs(h.Severity - targetSev) > 0.01f)
                {
                    h.Severity = targetSev;
                }
            }
        }
    }

    static void ToggleHediff(Pawn p, HediffDef def, bool active)
    {
        if (def == null) return;
        Hediff h = p.health.hediffSet.GetFirstHediffOfDef(def);
        if (active && h == null) p.health.AddHediff(def);
        else if (!active && h != null) p.health.RemoveHediff(h);
    }

    public static string TierLabel(ResonanceTier tier, bool isTwin = false) => tier switch
    {
        ResonanceTier.InitialLink => "BodyFluid.BioTaiji.Tier1".Translate(),
        ResonanceTier.MeridianSync => "BodyFluid.BioTaiji.Tier2".Translate(),
        ResonanceTier.Equilibrium => "BodyFluid.BioTaiji.Tier3".Translate(),
        ResonanceTier.BioUnity => "BodyFluid.BioTaiji.Tier4".Translate(),
        ResonanceTier.FullUnion => isTwin ? "BodyFluid.BioTaiji.Tier5Twin".Translate() : "BodyFluid.BioTaiji.Tier5".Translate(),
        _ => "-",
    };

    public static string ZoneLabel(YinYangZone zone) => zone switch
    {
        YinYangZone.YinStasis => "BodyFluid.BioTaiji.TipZoneYinStasis".Translate(),
        YinYangZone.MildYin => "BodyFluid.BioTaiji.TipZoneMildYin".Translate(),
        YinYangZone.Equilibrium => "BodyFluid.BioTaiji.TipZoneEquilibrium".Translate(),
        YinYangZone.MildYang => "BodyFluid.BioTaiji.TipZoneMildYang".Translate(),
        YinYangZone.YangOverload => "BodyFluid.BioTaiji.TipZoneYangOverload".Translate(),
        _ => "-",
    };
}

public class HediffCompProperties_BioTaijiTip : HediffCompProperties
{
    public HediffCompProperties_BioTaijiTip()
    {
        compClass = typeof(HediffComp_BioTaijiTip);
    }
}

/// <summary>在健康页 BodyFluid_BioTaiji_Tier 悬停展示阴阳区间、阶数经验、五区完满数、闭关进度与套房达标状态。</summary>
public class HediffComp_BioTaijiTip : HediffComp
{
    public override string CompTipStringExtra
    {
        get
        {
            Pawn p = Pawn;
            if (p == null) return null;
            if (!BioTaijiResonanceSystem.TryGetRecord(p, out BioTaijiRecord rec) || rec == null)
                return null;

            var sb = new System.Text.StringBuilder();
            YinYangZone zone = BioTaijiResonanceSystem.ClassifyZoneForPawn(p, rec.yinYang);
            string signVal = rec.yinYang >= 0f ? $"+{rec.yinYang:F1}" : rec.yinYang.ToString("F1");
            sb.Append("BodyFluid.BioTaiji.TipYinYang".Translate(signVal, BioTaijiResonanceSystem.ZoneLabel(zone)));

            float req = DualCultivationMath.NextTierXpRequired(rec.tier);
            sb.AppendLine();
            if (req > 0f)
                sb.Append("BodyFluid.BioTaiji.TipXp".Translate(rec.tierXp.ToString("F0"), req.ToString("F0")));
            else
                sb.Append("BodyFluid.BioTaiji.TipXpMax".Translate());

            int mastered = DualCultivationMath.CountMasteredOrifices(BioTaijiResonanceSystem.GetOrificeMastery(p));
            sb.AppendLine();
            sb.Append("BodyFluid.BioTaiji.TipOrifices".Translate(mastered, 5));

            if (rec.transitionReady && rec.tier < ResonanceTier.FullUnion)
            {
                float pct = Mathf.Clamp01(rec.retreatTicks / (float)BioTaijiResonanceSystem.RetreatDurationTicks);
                sb.AppendLine();
                sb.Append("BodyFluid.BioTaiji.TipRetreat".Translate(pct.ToStringPercent()));
            }

            bool suiteOk = BioTaijiResonanceSystem.IsInNursingSuite(p);
            sb.AppendLine();
            sb.Append((suiteOk ? "BodyFluid.BioTaiji.TipSuiteMet" : "BodyFluid.BioTaiji.TipSuiteUnmet").Translate());
            return sb.ToString();
        }
    }
}
