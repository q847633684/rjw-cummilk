using System;
using System.Collections.Generic;
using Cumpilation.Common;
using Cumpilation.Cumflation;
using BodyFluid.Core;
using BodyFluid.RJW;
using RimWorld;
using UnityEngine;
using Verse;
using rjw;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Fluids;

/// <summary>三腔室灌注：找部位、加液、吸收、渗漏。</summary>
public static class FluidInfusionUtility
{
    public const float MildMin = 0.15f;
    public const float FullMin = 0.45f;
    public const float ExtremeMin = 0.80f;

    // 每 Tick 吸收份额（约 60 tick/秒游戏内；按日缩放在 TickAbsorption 内乘 delta）
    const float AbsPerDayMilkAnus = 0.35f;
    const float AbsPerDayGirlCumAnus = 0.15f;
    const float AbsPerDayLatexAny = 0.40f;
    const float AbsPerDayLatexFullyAssimilated = 0.55f;
    const float LeakPerDayExtreme = 0.25f;

    /// <summary>Batch 4A：精液/潮吹液累计吸收 mL 触发催化剂 Buff（满 10 mL → 12h/+15%，可刷新不叠层）。</summary>
    static readonly Dictionary<int, float> CatalystMlAccum = new();

    public static void ClearTransientCaches()
    {
        CatalystMlAccum.Clear();
    }

    public static void RecordFluidCatalystAbsorption(Pawn pawn, InfusedFluidKind kind, float absorbedMl)
    {
        if (pawn?.health?.hediffSet == null || absorbedMl <= 0f) return;
        if (kind != InfusedFluidKind.Cum && kind != InfusedFluidKind.GirlCum) return;
        // 五区完全同化：私处完满 → 催化效率 ×2
        float creditMl = absorbedMl;
        if ((BodyFluid.Bond.BioTaijiResonanceSystem.GetOrificeMastery(pawn)
                & BodyFluid.Data.OrificeMasteryFlags.Genitals) != 0)
            creditMl *= 2f;
        int id = pawn.thingIDNumber;
        if (id == 0) return;
        CatalystMlAccum.TryGetValue(id, out float cur);
        cur += creditMl;
        if (cur >= BodyFluid.Data.AnatomyRoutingMath.CatalystThresholdMl)
        {
            cur -= BodyFluid.Data.AnatomyRoutingMath.CatalystThresholdMl;
            var def = BodyFluidDefOf.BodyFluid_FluidCatalystBuff;
            if (def != null)
            {
                Hediff existing = pawn.health.hediffSet.GetFirstHediffOfDef(def);
                if (existing == null)
                    pawn.health.AddHediff(def);
                else
                    existing.TryGetComp<HediffComp_Disappears>()?.ResetElapsedTicks();
            }
        }
        CatalystMlAccum[id] = cur;
    }

    /// <summary>动态三腔室 mL 容量上限：膀胱按体型缩放，子宫/直肠按 RJW 原生静息尺寸与弹性标签动态计算。</summary>
    public static float GetChamberCapacityMl(Pawn pawn, FluidInfusionChamber chamber)
    {
        float bodySize = pawn?.BodySize ?? 1f;
        switch (chamber)
        {
            case FluidInfusionChamber.Bladder:
                return BodyFluid.Data.RjwOrificeMath.ComputeBladderCapacityMl(bodySize)
                    * BodyFluid.Data.RjwOrificeMath.ComputeSlimeChamberCapacityMult(RJWSexPartExtensions.IsSlimePawn(pawn));
            case FluidInfusionChamber.Anus:
                return RJWSexPartExtensions.GetDynamicRectumCapacityMl(pawn)
                    * BodyFluid.Compat.RjwStretchingCompat.GetChamberStretchCapacityMult(pawn, FluidInfusionChamber.Anus);
            case FluidInfusionChamber.Womb:
                return RJWSexPartExtensions.GetDynamicWombCapacityMl(pawn, GetPregnancyProgress01(pawn))
                    * BodyFluid.Compat.RjwStretchingCompat.GetChamberStretchCapacityMult(pawn, FluidInfusionChamber.Womb);
            default:
                return BodyFluid.Data.RjwOrificeMath.ComputeBladderCapacityMl(bodySize);
        }
    }

    static float GetPregnancyProgress01(Pawn pawn)
    {
        if (pawn?.health?.hediffSet?.hediffs == null) return 0f;
        var list = pawn.health.hediffSet.hediffs;
        float max = 0f;
        for (int i = 0; i < list.Count; i++)
        {
            Hediff h = list[i];
            if (h is Hediff_Pregnant hp && hp.Severity > max)
                max = hp.Severity;
            else if (h is Hediff_BasePregnancy rjwPreg && rjwPreg.Severity > max)
                max = rjwPreg.Severity;
            else if (h is Hediff_InsectEgg egg)
            {
                float eggProg = Mathf.Clamp01(egg.GestationProgress * Mathf.Max(0.4f, egg.eggssize * 2f));
                if (eggProg > max) max = eggProg;
            }
        }
        return Mathf.Clamp01(max);
    }

    public static string KindLabel(InfusedFluidKind kind) => kind switch
    {
        InfusedFluidKind.Milk => "BodyFluid.FluidKindMilk".Translate(),
        InfusedFluidKind.Cum => "BodyFluid.FluidKindCum".Translate(),
        InfusedFluidKind.GirlCum => "BodyFluid.FluidKindGirlCum".Translate(),
        InfusedFluidKind.Urine => "BodyFluid.FluidKindUrine".Translate(),
        InfusedFluidKind.LivingLatex => "BodyFluid.FluidKindLivingLatex".Translate(),
        _ => kind.ToString(),
    };

    public static HediffDef HediffDefFor(FluidInfusionChamber chamber) => chamber switch
    {
        FluidInfusionChamber.Womb => BodyFluidDefOf.BodyFluid_FluidWomb,
        FluidInfusionChamber.Bladder => BodyFluidDefOf.BodyFluid_MilkBladder,
        FluidInfusionChamber.Anus => BodyFluidDefOf.BodyFluid_MilkStuffed,
        _ => null,
    };

    public static BodyPartRecord FindPart(Pawn pawn, FluidInfusionChamber chamber)
    {
        if (pawn?.health?.hediffSet == null) return null;
        var parts = pawn.health.hediffSet.GetNotMissingParts();
        switch (chamber)
        {
            case FluidInfusionChamber.Womb:
                try
                {
                    if (!Genital_Helper.has_vagina(pawn)) return null;
                }
                catch { return null; }
                BodyPartDef genitals = RjwBodyPartLookup.Genitals;
                if (genitals != null)
                {
                    foreach (var p in parts)
                        if (p?.def == genitals) return p;
                }
                return null;
            case FluidInfusionChamber.Bladder:
                BodyPartDef bladder = RjwBodyPartLookup.Bladder;
                if (bladder != null && pawn.HasBodyPartDefInRace(bladder))
                {
                    foreach (var p in parts)
                        if (p?.def == bladder) return p;
                    return null;
                }
                BodyPartDef bladderGenitals = RjwBodyPartLookup.Genitals;
                if (bladderGenitals != null)
                {
                    foreach (var p in parts)
                        if (p?.def == bladderGenitals) return p;
                }
                BodyPartDef pelvis = RjwBodyPartLookup.Pelvis;
                if (pelvis != null)
                {
                    foreach (var p in parts)
                        if (p?.def == pelvis) return p;
                }
                return null;
            case FluidInfusionChamber.Anus:
                BodyPartDef rectum = RjwBodyPartLookup.Rectum;
                if (rectum != null && pawn.HasBodyPartDefInRace(rectum))
                {
                    foreach (var p in parts)
                        if (p?.def == rectum) return p;
                    return null;
                }
                BodyPartDef anusDef = RjwBodyPartLookup.Anus;
                if (anusDef != null && pawn.HasBodyPartDefInRace(anusDef))
                {
                    foreach (var p in parts)
                        if (p?.def == anusDef) return p;
                    return null;
                }
                foreach (var p in parts)
                    if (p?.def?.defName != null && p.def.defName.IndexOf("Anus", System.StringComparison.OrdinalIgnoreCase) >= 0)
                        return p;
                BodyPartDef torso = RjwBodyPartLookup.Torso;
                if (torso != null)
                {
                    foreach (var p in parts)
                        if (p?.def == torso) return p;
                }
                return null;
        }
        return null;
    }

    public static HediffComp_FluidInfusion Ensure(Pawn pawn, FluidInfusionChamber chamber)
    {
        HediffDef def = HediffDefFor(chamber);
        if (pawn?.health == null || def == null) return null;

        Hediff existing = pawn.health.hediffSet.GetFirstHediffOfDef(def);
        if (existing == null)
        {
            BodyPartRecord part = FindPart(pawn, chamber);
            if (part == null && chamber != FluidInfusionChamber.Bladder) return null;
            existing = HediffMaker.MakeHediff(def, pawn, part);
            existing.Severity = 0.001f;
            pawn.health.AddHediff(existing, part);
        }
        return existing.TryGetComp<HediffComp_FluidInfusion>();
    }

    public static HediffComp_FluidInfusion TryGet(Pawn pawn, FluidInfusionChamber chamber)
    {
        HediffDef def = HediffDefFor(chamber);
        if (pawn?.health?.hediffSet == null || def == null) return null;
        return pawn.health.hediffSet.GetFirstHediffOfDef(def)?.TryGetComp<HediffComp_FluidInfusion>();
    }

    /// <summary>只读查询指定腔室对给定液种的剩余可容纳量（共享 XML mL 上限：精液/潮吹/奶/尿共用同一腔室容量）。</summary>
    public static float GetChamberRoom(Pawn pawn, FluidInfusionChamber chamber, InfusedFluidKind kind)
    {
        if (pawn?.health?.hediffSet == null || kind == InfusedFluidKind.None) return 0f;
        var infComp = TryGet(pawn, chamber);
        float infusionOcc = infComp?.TotalAmount ?? 0f;
        if (kind == InfusedFluidKind.Cum && chamber == FluidInfusionChamber.Womb)
        {
            try
            {
                if (!Genital_Helper.has_vagina(pawn) || !CumflationUtility.CanBeCumflated(pawn))
                    return 0f;
                HediffDef def = Cumpilation.DefOfs.Cumpilation_Cumflation;
                Hediff cumf = def != null ? pawn.health.hediffSet.GetFirstHediffOfDef(def) : null;
                float maxCapMl = GetChamberCapacityMl(pawn, chamber);
                float remMl = BodyFluid.Data.AnatomyRoutingMath.ComputeSharedChamberRemainingMl(
                    maxCapMl, infusionOcc * maxCapMl, (cumf?.Severity ?? 0f) / 1.05f * maxCapMl);
                return maxCapMl > 0.01f ? (remMl / maxCapMl) * 1.05f : 0f;
            }
            catch (Exception ex)
            {
                Log.WarningOnce($"[BodyFluid] GetChamberRoom(Womb, Cum) failed: {ex.Message}", 0x5A1C03);
                return 0f;
            }
        }
        if (kind == InfusedFluidKind.Cum && chamber == FluidInfusionChamber.Anus)
        {
            try
            {
                if (!StuffingUtility.CanBeStuffed(pawn))
                    return 0f;
                HediffDef def = DefDatabase<HediffDef>.GetNamedSilentFail("Cumpilation_Cumstuffed");
                Hediff hed = def != null ? pawn.health.hediffSet.GetFirstHediffOfDef(def) : null;
                float maxCapMl = GetChamberCapacityMl(pawn, chamber);
                float remMl = BodyFluid.Data.AnatomyRoutingMath.ComputeSharedChamberRemainingMl(
                    maxCapMl, infusionOcc * maxCapMl, (hed?.Severity ?? 0f) * maxCapMl);
                return maxCapMl > 0.01f ? remMl / maxCapMl : 0f;
            }
            catch (Exception ex)
            {
                Log.WarningOnce($"[BodyFluid] GetChamberRoom(Anus, Cum) failed: {ex.Message}", 0x5A1C04);
                return 0f;
            }
        }
        if (chamber == FluidInfusionChamber.Womb)
        {
            HediffDef cumfDef = Cumpilation.DefOfs.Cumpilation_Cumflation;
            Hediff cumf = cumfDef != null ? pawn.health.hediffSet.GetFirstHediffOfDef(cumfDef) : null;
            float maxCapMl = GetChamberCapacityMl(pawn, chamber);
            float remMl = BodyFluid.Data.AnatomyRoutingMath.ComputeSharedChamberRemainingMl(
                maxCapMl, infusionOcc * maxCapMl, (cumf?.Severity ?? 0f) / 1.05f * maxCapMl);
            return maxCapMl > 0.01f ? remMl / maxCapMl : 0f;
        }
        if (chamber == FluidInfusionChamber.Anus)
        {
            HediffDef stuffDef = DefDatabase<HediffDef>.GetNamedSilentFail("Cumpilation_Cumstuffed");
            Hediff stuff = stuffDef != null ? pawn.health.hediffSet.GetFirstHediffOfDef(stuffDef) : null;
            float maxCapMl = GetChamberCapacityMl(pawn, chamber);
            float remMl = BodyFluid.Data.AnatomyRoutingMath.ComputeSharedChamberRemainingMl(
                maxCapMl, infusionOcc * maxCapMl, (stuff?.Severity ?? 0f) * maxCapMl);
            return maxCapMl > 0.01f ? remMl / maxCapMl : 0f;
        }
        if (infComp == null)
            return (chamber == FluidInfusionChamber.Bladder || FindPart(pawn, chamber) != null) ? 1f : 0f;
        return Mathf.Max(0f, 1f - infusionOcc);
    }

    public static float AddFluid(Pawn pawn, FluidInfusionChamber chamber, InfusedFluidKind kind, float amount, Pawn source)
    {
        if (pawn == null || kind == InfusedFluidKind.None || amount <= 0f) return 0f;
        if (!FluidProducerUtility.IsValidProducer(source))
            return 0f; // 所有液体都必须带有效产主；不补记

        // 统一入口分流：精液入子宫/后庭走 Cumpilation_Cumflation / StuffingUtility，兼容自动椅泻精。
        // 受孕只走性交与 RjwInseminationHelper.TryInseminate（注射/供体授精），此处灌注不掷受孕。
        if (kind == InfusedFluidKind.Cum && chamber == FluidInfusionChamber.Womb)
            return RouteCumToWomb(pawn, amount, source);
        if (kind == InfusedFluidKind.Cum && chamber == FluidInfusionChamber.Anus)
            return RouteCumToAnus(pawn, amount, source);

        var comp = Ensure(pawn, chamber);
        if (comp == null) return 0f;
        float added = comp.AddFluid(kind, amount, source);
        if (added > 0f)
        {
            if (kind == InfusedFluidKind.LivingLatex)
                RefreshLatexInfusionBuffs(pawn, source);
            if (chamber == FluidInfusionChamber.Womb)
                RJWSexPartExtensions.DiscoverGenitals(pawn);
            else if (chamber == FluidInfusionChamber.Anus)
                RJWSexPartExtensions.DiscoverAnus(pawn);
            RJWOrificeVisualSync.Sync(pawn);
        }
        return added;
    }

    static float RouteCumToWomb(Pawn recipient, float amount, Pawn source)
    {
        try
        {
            if (!Genital_Helper.has_vagina(recipient)) return 0f;
            if (!CumflationUtility.CanBeCumflated(recipient)) return 0f;
            float room = GetChamberRoom(recipient, FluidInfusionChamber.Womb, InfusedFluidKind.Cum);
            float add = Mathf.Min(room, amount);
            if (add <= 0.0001f) return 0f;
            Hediff cumf = CumflationUtility.GetOrCreateCumflationHediff(recipient);
            if (cumf == null) return 0f;
            const float cap = 1.05f;
            add = Mathf.Min(add, Mathf.Max(0f, cap - cumf.Severity));
            if (add <= 0.0001f) return 0f;
            cumf.Severity = Mathf.Min(cap, cumf.Severity + add);
            SexFluidDef cumDef = DefDatabase<SexFluidDef>.GetNamedSilentFail("Cum");
            if (cumDef != null && source != null)
                FluidUtility.StoreFluidSource(cumf, source, cumDef, add * 25f);
            if (cumf.Severity >= 0.6f)
                CumflationUtility.GiveCumflationThoughts(recipient);
            if (cumf.Severity > 1.01f)
                CumflationUtility.TryQueueOverflowingCumflation(recipient);
            BodyFluid.Compat.RjwGenesCompat.NotifyExternalInflation(recipient);
            RJWSexPartExtensions.DiscoverGenitals(recipient);
            RJWOrificeVisualSync.Sync(recipient);
            return add;
        }
        catch (Exception ex) { Log.WarningOnce($"[BodyFluid] RouteCumToWomb failed: {ex.Message}", 0x5A1C01); return 0f; }
    }

    static float RouteCumToAnus(Pawn recipient, float amount, Pawn source)
    {
        try
        {
            if (!StuffingUtility.CanBeStuffed(recipient)) return 0f;
            float room = GetChamberRoom(recipient, FluidInfusionChamber.Anus, InfusedFluidKind.Cum);
            float add = Mathf.Min(room, amount);
            if (add <= 0.0001f) return 0f;
            SexFluidDef cumDef = DefDatabase<SexFluidDef>.GetNamedSilentFail("Cum");
            if (cumDef == null) return 0f;
            Hediff hed = StuffingUtility.GetOrCreateStuffHediff(recipient, cumDef);
            if (hed == null) return 0f;
            add = Mathf.Min(add, Mathf.Max(0f, 1f - hed.Severity));
            if (add <= 0.0001f) return 0f;
            hed.Severity = Mathf.Min(1f, hed.Severity + add);
            if (source != null)
                FluidUtility.StoreFluidSource(hed, source, cumDef, add * 25f);
            BodyFluid.Compat.RjwGenesCompat.NotifyExternalInflation(recipient);
            RJWSexPartExtensions.DiscoverAnus(recipient);
            RJWOrificeVisualSync.Sync(recipient);
            return add;
        }
        catch (Exception ex) { Log.WarningOnce($"[BodyFluid] RouteCumToAnus failed: {ex.Message}", 0x5A1C02); return 0f; }
    }

    public static void RefreshLatexInfusionBuffs(Pawn pawn, Pawn producer)
    {
        if (pawn?.health == null || producer == null) return;
        // 仅按产主实际乳胶血统刷新对应浸润增益，不再无条件刷满三档
        var prodCtrl = LatexAssimilationSystem.GetController(producer);
        var targetCtrl = LatexAssimilationSystem.GetController(pawn);
        LivingLatexLineage lineage = prodCtrl != null ? prodCtrl.lineage
            : targetCtrl != null ? targetCtrl.lineage
            : LivingLatexLineage.None;
        if (lineage != LivingLatexLineage.None)
            LatexAssimilationSystem.ApplyLineageInfusion(pawn, lineage);
    }

    public static bool IsChamberSealed(Pawn pawn, FluidInfusionChamber chamber)
    {
        if (pawn == null) return false;
        try
        {
            if (chamber == FluidInfusionChamber.Anus)
                return Genital_Helper.anus_blocked(pawn);
        }
        catch { /* RJW optional */ }

        if (chamber == FluidInfusionChamber.Womb)
        {
            // 阴道塞封堵子宫腔室渗漏（与肛塞分孔，不共享）
            if (HasVaginalPlug(pawn)) return true;
            try
            {
                // vagina_blocked optional; HasVaginalPlug above
            }
            catch { /* RJW optional / method may not exist */ }
            return false;
        }

        if (chamber == FluidInfusionChamber.Bladder)
        {
            if (CatheterUtility.IsBuiltInHiddenByOpenUrethra(pawn))
                return false; // 尿道已开口，不被隐藏的内置导尿管判定为封堵
            if (CatheterUtility.TryGetActiveCatheter(pawn, out bool valveOpen, out _, out _, out var hang))
            {
                if (!valveOpen) return true;
                if (hang == BagHangPosition.HighInfuse) return true; // 高挂时引流口不排
            }
            else
            {
                // 无导尿管时：统一权限层判定尿道或下体是否被物理封堵（含外部锁具）
                if (BodyFluid.Lactation.BodyPortResolver.IsPortBlocked(pawn, BodyFluid.Data.UnifiedBodyPort.Urethra)
                    || BodyFluid.Lactation.BodyPortResolver.IsPortBlocked(pawn, BodyFluid.Data.UnifiedBodyPort.Genitals))
                    return true;
            }
        }
        return false;
    }

    static ThingDef vaginalPlugDef;

    static ThingDef VaginalPlugDef =>
        vaginalPlugDef ??= DefDatabase<ThingDef>.GetNamedSilentFail("Cumpilation_Apparel_Plug");

    public static bool HasVaginalPlug(Pawn pawn)
    {
        if (pawn?.apparel?.WornApparel == null) return false;
        ThingDef plugDef = VaginalPlugDef;
        for (int i = 0; i < pawn.apparel.WornApparel.Count; i++)
        {
            Apparel ap = pawn.apparel.WornApparel[i];
            if (ap?.def == null) continue;
            if (plugDef != null && ap.def == plugDef) return true;
            // 兼容带 SealCum 组件的阴道塞
            if (ap.AllComps != null)
            {
                for (int c = 0; c < ap.AllComps.Count; c++)
                {
                    var comp = ap.AllComps[c];
                    if (comp == null) continue;
                    string cn = comp.GetType().Name;
                    if (cn.IndexOf("SealCum", System.StringComparison.OrdinalIgnoreCase) >= 0)
                        return true;
                }
            }
        }
        return false;
    }

    public static float GetNutritionPerBottle(InfusedFluidKind kind, Pawn source)
    {
        if (kind == InfusedFluidKind.Milk)
        {
            ThingDef md = source?.MilkDef() ?? BodyFluidDefOf.BodyFluid_HumanMilk;
            return md?.ingestible?.CachedNutrition ?? 0.85f;
        }
        if (kind == InfusedFluidKind.Cum)
        {
            ThingDef cd = DefDatabase<ThingDef>.GetNamedSilentFail("Cumpilation_Cum");
            return cd?.ingestible?.CachedNutrition ?? 0.002f;
        }
        if (kind == InfusedFluidKind.GirlCum)
        {
            ThingDef gd = DefDatabase<ThingDef>.GetNamedSilentFail("BodyFluid_GirlCum");
            return gd?.ingestible?.CachedNutrition ?? 0.002f;
        }
        if (kind == InfusedFluidKind.LivingLatex)
            return BodyFluidDefOf.BodyFluid_LivingLatex?.ingestible?.CachedNutrition ?? 0.85f;
        return 0f;
    }

    public static float ComputeFluidNutrition(InfusedFluidKind kind, float absorbedMl, Pawn source)
    {
        int code = kind switch
        {
            InfusedFluidKind.Cum => 1,
            InfusedFluidKind.Milk => 2,
            InfusedFluidKind.GirlCum => 3,
            InfusedFluidKind.LivingLatex => 4,
            InfusedFluidKind.Urine => 5,
            _ => 0,
        };
        if (code == 0 || code == 5) return 0f;
        float mlPerBottle = BodyFluid.Data.AnatomyRoutingMath.MlPerBottledItem(code);
        return BodyFluid.Data.AnatomyRoutingMath.ComputeNutritionForMl(
            absorbedMl, mlPerBottle, GetNutritionPerBottle(kind, source));
    }

    /// <summary>1:1:1 同化换算：1 真实营养 = 1 同化 HP。</summary>
    public static float ComputeFluidAssimilationHp(InfusedFluidKind kind, float absorbedMl, Pawn source)
        => ComputeFluidNutrition(kind, absorbedMl, source);

    /// <summary>把「瓶装份额 (0.2/瓶)」按真实 500/10/5/250 mL 换算为目标腔室的填充比例。</summary>
    public static float BottledAmountToChamberFraction(Pawn target, FluidInfusionChamber chamber, InfusedFluidKind kind, float bottledFraction)
    {
        if (target == null || bottledFraction <= 0f) return 0f;
        float capMl = GetChamberCapacityMl(target, chamber);
        if (capMl <= 0.01f) return 0f;
        int code = kind switch
        {
            InfusedFluidKind.Cum => 1,
            InfusedFluidKind.Milk => 2,
            InfusedFluidKind.GirlCum => 3,
            InfusedFluidKind.LivingLatex => 4,
            InfusedFluidKind.Urine => 5,
            _ => 2,
        };
        float bottles = bottledFraction / PortablePumpBedDrainHelper.FluidPerBottledItem;
        float ml = bottles * BodyFluid.Data.AnatomyRoutingMath.MlPerBottledItem(code);
        return ml / capMl;
    }

    public static void TickAbsorption(Pawn pawn, HediffComp_FluidInfusion comp, int delta)
    {
        if (comp?.entries == null || comp.entries.Count == 0) return;
        float dayFrac = delta / 60000f;
        bool fully = IsFullyAssimilated(pawn);
        float partProgress = GetChamberAssimilation(pawn, comp.Chamber);
        bool isMutual = LatexDualResonanceHelper.GetMutualTier(pawn, out Pawn mutualPartner, out _) != LatexMutualTier.None
            && mutualPartner != null;
        // 互绑时膀胱由 CatheterLinkUtility.TickPartnerAbsorption 独占处理，避免双重吸收
        if (isMutual && comp.Chamber == FluidInfusionChamber.Bladder) return;

        for (int i = comp.entries.Count - 1; i >= 0; i--)
        {
            var e = comp.entries[i];
            if (e == null || e.amount <= 0f) continue;

            // 规则：绝不吸收自身产出的液体；互绑状态下仅吸收伴侣的液体
            if (e.sourceProducer == pawn) continue;
            if (isMutual && e.sourceProducer != mutualPartner) continue;

            // 血肉状态：非本人且非互绑伴侣的他人体液（活体乳胶及可经任意腔室吸收的特殊体液除外）不吸收
            bool anyOrifice = RJWSexPartExtensions.CanIngestThroughAnyOrifice(e.sourceProducer, e.kind);
            if (!fully
                && !isMutual
                && e.kind != InfusedFluidKind.LivingLatex
                && !anyOrifice
                && !CatheterLinkUtility.IsMutualPartnerSemen(pawn, e.sourceProducer))
            {
                continue;
            }
            float rate = AbsorptionRatePerDay(comp.Chamber, e.kind, fully, partProgress);
            if (rate <= 0f && anyOrifice)
                rate = 0.25f;
            if (rate <= 0f) continue;
            float metScale = BodyFluid.Data.RjwOrificeMath.ComputeMetabolismScale(RJWSexPartExtensions.GetMetabolismLevel(pawn));
            float abs = Mathf.Min(e.amount, rate * metScale * dayFrac);
            if (abs <= 0f) continue;
            e.amount -= abs;
            ApplyAbsorptionEffects(pawn, comp.Chamber, e.kind, abs, e.sourceProducer, fully);
            if (e.amount <= 0.0001f)
                comp.entries.RemoveAt(i);
        }
    }

    static float AbsorptionRatePerDay(FluidInfusionChamber chamber, InfusedFluidKind kind, bool fully, float partProgress)
    {
        if (kind == InfusedFluidKind.LivingLatex)
            return fully ? AbsPerDayLatexFullyAssimilated : AbsPerDayLatexAny;

        if (fully)
        {
            // 完全乳胶化：营养性液体跨部位转饱腹
            return kind switch
            {
                InfusedFluidKind.Milk => 0.45f,
                InfusedFluidKind.Cum => 0.35f,
                InfusedFluidKind.GirlCum => 0.30f,
                InfusedFluidKind.Urine => 0f,
                _ => 0f,
            };
        }

        // 血肉：按表
        if (chamber == FluidInfusionChamber.Anus)
        {
            return kind switch
            {
                InfusedFluidKind.Milk => AbsPerDayMilkAnus,
                InfusedFluidKind.GirlCum => AbsPerDayGirlCumAnus,
                InfusedFluidKind.Urine => 0f,
                InfusedFluidKind.Cum => 0f, // 后庭精液不经此
                _ => 0f,
            };
        }
        // 膀胱/子宫血肉：乳汁/潮吹液/尿不吸收（尿在膀胱只联动 DBH 压力，不减量于吸收）
        return 0f;
    }

    static void ApplyAbsorptionEffects(Pawn pawn, FluidInfusionChamber chamber, InfusedFluidKind kind, float abs, Pawn source, bool fully)
    {
        if (abs <= 0f || pawn?.needs?.food == null) return;
        float absorbedMl = abs * GetChamberCapacityMl(pawn, chamber);
        bool feed = kind == InfusedFluidKind.LivingLatex
            || (fully && kind is InfusedFluidKind.Milk or InfusedFluidKind.Cum or InfusedFluidKind.GirlCum)
            || (chamber == FluidInfusionChamber.Anus && kind is InfusedFluidKind.Milk or InfusedFluidKind.GirlCum);

        float nutrition = feed ? ComputeFluidNutrition(kind, absorbedMl, source) : 0f;
        if (feed && nutrition > 0f)
        {
            pawn.needs.food.CurLevel = Mathf.Min(pawn.needs.food.MaxLevel, pawn.needs.food.CurLevel + nutrition);
            LatexAssimilationSystem.AddAssimilationHp(pawn, nutrition, FindPart(pawn, chamber)?.def?.defName, source);
            if (kind == InfusedFluidKind.LivingLatex && CatheterLinkUtility.BothHangingPartnerLatexBags(pawn))
                GameComponent_LatexResonancePool.Current?.DepositFluidNutrition(pawn, nutrition * 0.5f);
        }

        if (absorbedMl > 0f && RJWSexPartExtensions.DoesFluidQuenchThirst(source, kind))
            BodyFluid.Compat.DubsBadHygieneCompat.RestoreThirstForReabsorb(pawn, (absorbedMl / 500f) * 0.4f);

        if (absorbedMl > 0f)
            RJWSexPartExtensions.TryTriggerSexFluidIngestionDoers(pawn, kind, absorbedMl, source);

        if (kind == InfusedFluidKind.LivingLatex && source != null)
            RefreshLatexInfusionBuffs(pawn, source);
    }

    public static void TickLeakIfNeeded(Pawn pawn, HediffComp_FluidInfusion comp, int delta)
    {
        if (comp == null || comp.parent == null) return;
        float severity = comp.TotalAmount;
        bool sealedNow = IsChamberSealed(pawn, comp.Chamber);
        // 未封堵/阀开：从 80% 渗漏；封堵/阀关：仅 100% 失控渗漏
        if (sealedNow)
        {
            if (severity < 0.999f) return;
        }
        else if (severity < ExtremeMin)
        {
            return;
        }

        float dayFrac = delta / 60000f;
        float leak = LeakPerDayExtreme * dayFrac * RJWSexPartExtensions.GetChamberLeakRateMult(pawn, comp.Chamber);
        if (severity >= 0.999f)
            leak *= sealedNow ? 1.6f : 1.25f; // 失控渗漏略加重
        if (leak <= 0f) return;

        float left = leak;
        while (left > 0.0001f && comp.TotalAmount > 0f)
        {
            float took = comp.TakeFluid(InfusedFluidKind.None, left, out var kind, out Pawn src);
            if (took <= 0f) break;
            left -= took;
            SpawnLeakFilth(pawn, kind, src);
        }
    }

    static void SpawnLeakFilth(Pawn pawn, InfusedFluidKind kind, Pawn source = null)
    {
        if (pawn?.Map == null) return;
        ThingDef filth = RJWSexPartExtensions.ResolveLeakFilthDef(pawn, kind, source);
        try { FilthMaker.TryMakeFilth(pawn.Position, pawn.Map, filth, 1); }
        catch { /* ignore */ }
    }

    public static bool IsFullyAssimilated(Pawn pawn)
    {
        var assim = GetAssim(pawn);
        return assim != null && (assim.cachedIsFullyAssimilated || assim.cachedOverallProgress >= 0.999f);
    }

    public static float GetChamberAssimilation(Pawn pawn, FluidInfusionChamber chamber)
    {
        if (pawn == null) return 0f;
        return chamber switch
        {
            FluidInfusionChamber.Womb => LatexAssimilationSystem.GetPortAssimilationProgress(pawn, BodyFluid.Data.UnifiedBodyPort.Genitals),
            FluidInfusionChamber.Bladder => LatexAssimilationSystem.GetPortAssimilationProgress(pawn, BodyFluid.Data.UnifiedBodyPort.Urethra),
            FluidInfusionChamber.Anus => LatexAssimilationSystem.GetPortAssimilationProgress(pawn, BodyFluid.Data.UnifiedBodyPort.Anus),
            _ => GetOverallAssimilation(pawn),
        };
    }

    public static float GetOverallAssimilation(Pawn pawn)
    {
        var assim = GetAssim(pawn);
        if (assim == null) return 0f;
        return Mathf.Clamp01(assim.cachedOverallProgress);
    }

    public static float GetPartAssimilation(Pawn pawn, BodyFluid.Data.UnifiedBodyPort part)
    {
        if (pawn == null) return 0f;
        return LatexAssimilationSystem.GetPortAssimilationProgress(pawn, part);
    }

    public static bool IsPartFullyAssimilated(Pawn pawn, BodyFluid.Data.UnifiedBodyPort part)
        => GetPartAssimilation(pawn, part) >= 0.999f;

    static HediffComp_LatexAssimilation GetAssim(Pawn pawn)
        => LatexAssimilationSystem.GetController(pawn);

    public static string StageLabel(float severity)
    {
        if (severity < MildMin) return "BodyFluid.FluidAccessBladderDefault".Translate();
        if (severity < FullMin) return "BodyFluid.FluidInfusionStageMild".Translate();
        if (severity < ExtremeMin) return "BodyFluid.FluidInfusionStageFull".Translate();
        return "BodyFluid.FluidInfusionStageExtreme".Translate();
    }
}
