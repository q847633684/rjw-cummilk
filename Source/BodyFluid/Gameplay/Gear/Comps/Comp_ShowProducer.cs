using BodyFluid.Core;
using RimWorld;
using Verse;
using System.Linq;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;

namespace BodyFluid.Gear;

/// <summary>异种奶风味起源；盖章到 Comp_ShowProducer。见 记忆库/逻辑.md §12.16。</summary>
public enum MilkFlavorOrigin : byte
{
    None = 0,
    Fungoid = 1,
    Phytokin = 2,
    Alien = 3
}

public class CompProperties_ShowProducer : CompProperties
{
    public CompProperties_ShowProducer()
    {
        this.compClass = typeof(Comp_ShowProducer);
    }
}

public class Comp_ShowProducer : ThingComp
{
    public CompProperties_ShowProducer Props => (CompProperties_ShowProducer)props;
    public Pawn producer;
    public PawnKindDef producerKind;
    /// <summary>挤出时奶质量 0~1；&lt;0 表示未启用/未记录。</summary>
    public float milkQuality = -1f;
    /// <summary>双池玩法 1：前奶/后奶比例（-1 未记录；0 纯前奶清淡补水 .. 1 纯后奶高脂营养）。</summary>
    public float hindmilkRatio = -1f;
    /// <summary>产后初乳窗内盖章。</summary>
    public bool isColostrum;
    /// <summary>异种风味起源。</summary>
    public MilkFlavorOrigin flavorOrigin;
    /// <summary>生成/拆分时的 TicksGame；冻存失败销毁只动「本 tick 新件」，避免误删同格旧无盖章袋。</summary>
    public int craftedAtTick = -1;
    /// <summary>料理用了多名产主的特殊体液时为真，不把成品错标给其中一人。</summary>
    public bool mixedProducer;
    /// <summary>料理用过的特殊体液种类。合堆裁掉原料名单后仍靠这个字段认种类。</summary>
    public FluidMealKind fluidMealKind;
    /// <summary>料理实际用过的体液：1 人乳，2 精液，4 潮吹液。特调也靠这个区分具体用了哪几种。</summary>
    public byte fluidMealMask;

    public override void PostIngested(Pawn ingester)
    {
        base.PostIngested(ingester);
        // OPT-03：原 Patch_PostIngested_PartnerAteMyProduct 全局补丁收敛为 Comp_ShowProducer 原生重写。
        if (ingester == null) return;
        // 双池玩法 1：前奶额外解渴（DBH +35%）；后奶满额守恒营养与满足心情
        if (hindmilkRatio >= 0f && !FluidRecipeExtender.IsExtendedMeal(parent))
        {
            if (hindmilkRatio <= 0.20f)
            {
                BodyFluid.Compat.DubsBadHygieneCompat.RestoreThirstForForemilk(ingester, 0.35f);
            }
            else if (hindmilkRatio >= 0.65f)
            {
                // 严格守恒 ≤1:1：不再额外赠送 +20% 营养，后奶特色保留为满额营养 + 满足心情 + 奶酪品质
                if (ingester.RaceProps.Humanlike && ingester.needs?.mood?.thoughts?.memories != null && BodyFluidDefOf.BodyFluid_HindmilkSatisfied != null)
                    ingester.needs.mood.thoughts.memories.TryGainMemory(BodyFluidDefOf.BodyFluid_HindmilkSatisfied);
            }
        }
        // 动物舔食不触发人类产主「陌生人喝了我的奶」社交羞耻
        if (!ingester.RaceProps.Humanlike) return;
        if (FluidRecipeExtender.IsExtendedMeal(parent)) return;
        Pawn p = producer;
        if (p == null || p.Destroyed || p == ingester) return;

        bool isNonMilkBodyFluid = parent?.def?.defName == "Cumpilation_Cum" || parent?.def?.defName == "BodyFluid_GirlCum";
        bool isPartner = p.IsLovePartnerOf(ingester);
        if (isNonMilkBodyFluid)
            BodyFluid.Compat.IdeoCompat.NotifyBodyFluidIngested(ingester, p, isPartner);
        else
            LactationSocialHelper.NotifyMilkConsumed(ingester, p);

        if (!CanHaveSocialFoodThought(p) && !CanHaveSocialFoodThought(ingester)) return;

        // 伴侣（Lover / Fiance / Spouse）
        if (isPartner)
        {
            if (CanHaveSocialFoodThought(p) && BodyFluidDefOf.BodyFluid_PartnerAteMyProduct != null)
                p.needs.mood.thoughts.memories.TryGainMemory(BodyFluidDefOf.BodyFluid_PartnerAteMyProduct);
            if (!isNonMilkBodyFluid)
                LactationSocialHelper.EvaluateKinshipFluidEthics(p, ingester, LactationSocialHelper.FluidEthicsAction.BottledMilk);
            return;
        }

        // 三轴亲属与文化伦理矩阵（含 ACI 血缘覆写、乳母怀念/家的味道、特质反转）；命中则不叠陌生人羞耻
        var ethicsAction = isNonMilkBodyFluid
            ? LactationSocialHelper.FluidEthicsAction.BodyFluid
            : LactationSocialHelper.FluidEthicsAction.BottledMilk;
        if (LactationSocialHelper.EvaluateKinshipFluidEthics(p, ingester, ethicsAction))
            return;

        // 直系血亲/子女/兄弟姐妹：不触发陌生人羞耻（名单只控能不能吃）
        if (IsCloseBloodKin(p, ingester)) return;

        // 实用/放纵体液伦理下饮用非奶体液免除陌生人羞耻
        if (isNonMilkBodyFluid && (BodyFluid.Compat.IdeoCompat.IsFluidHedonistic(ingester) || BodyFluid.Compat.IdeoCompat.IsFluidUtility(ingester)))
            return;

        // 无关系者，或好感度 ≤0 / 敌对（有其它直接关系且好感>0 的熟人放过）
        int opinion = p.relations?.OpinionOf(ingester) ?? 0;
        bool hostile = p.HostileTo(ingester);
        bool unrelated = !HasAnyDirectRelation(p, ingester);
        if (!unrelated && opinion > 0 && !hostile) return;

        if (isNonMilkBodyFluid)
        {
            ThoughtDef tOwner = BodyFluidDefOf.BodyFluid_StrangerAteMyFluid ?? BodyFluidDefOf.BodyFluid_StrangerAteMyProduct;
            ThoughtDef tIngester = BodyFluidDefOf.BodyFluid_AteStrangersFluid ?? BodyFluidDefOf.BodyFluid_AteStrangersMilk;
            if (CanHaveSocialFoodThought(p) && tOwner != null)
                p.needs.mood.thoughts.memories.TryGainMemory(tOwner, ingester);
            if (CanHaveSocialFoodThought(ingester) && tIngester != null)
                ingester.needs.mood.thoughts.memories.TryGainMemory(tIngester, p);
        }
        else
        {
            if (CanHaveSocialFoodThought(p) && BodyFluidDefOf.BodyFluid_StrangerAteMyProduct != null)
                p.needs.mood.thoughts.memories.TryGainMemory(BodyFluidDefOf.BodyFluid_StrangerAteMyProduct, ingester);
            if (CanHaveSocialFoodThought(ingester) && BodyFluidDefOf.BodyFluid_AteStrangersMilk != null)
                ingester.needs.mood.thoughts.memories.TryGainMemory(BodyFluidDefOf.BodyFluid_AteStrangersMilk, p);
        }
    }

    static bool CanHaveSocialFoodThought(Pawn p)
    {
        if (p == null || p.Dead || p.Destroyed) return false;
        if (!p.RaceProps.Humanlike) return false;
        if (p.needs?.mood?.thoughts?.memories == null) return false;
        // 彻底失去自我意识则不产情绪
        if (p.health?.capacities != null && !p.health.capacities.CapableOf(PawnCapacityDefOf.Consciousness))
            return false;
        return true;
    }

    static bool IsCloseBloodKin(Pawn a, Pawn b)
    {
        if (a?.relations == null || b?.relations == null) return false;
        return a.relations.DirectRelationExists(PawnRelationDefOf.Parent, b)
            || a.relations.DirectRelationExists(PawnRelationDefOf.Child, b)
            || a.relations.DirectRelationExists(PawnRelationDefOf.Sibling, b)
            || a.relations.DirectRelationExists(PawnRelationDefOf.HalfSibling, b)
            || b.relations.DirectRelationExists(PawnRelationDefOf.Parent, a)
            || b.relations.DirectRelationExists(PawnRelationDefOf.Child, a)
            || b.relations.DirectRelationExists(PawnRelationDefOf.Sibling, a)
            || b.relations.DirectRelationExists(PawnRelationDefOf.HalfSibling, a);
    }

    static bool HasAnyDirectRelation(Pawn a, Pawn b)
    {
        if (a?.relations == null || b == null) return false;
        var list = a.relations.DirectRelations;
        if (list == null) return false;
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i]?.otherPawn == b) return true;
        }
        return false;
    }

    public override void PostPostMake()
    {
        base.PostPostMake();
        if (Find.TickManager != null)
            craftedAtTick = Find.TickManager.TicksGame;
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        // RISK-04：保留已销毁产主引用（saveDestroyedThings），避免读档时引用解析报错丢盖章。
        Scribe_References.Look(ref producer, "ProducerPawn", saveDestroyedThings: true);
        Scribe_Defs.Look(ref producerKind, "ProducerKind");
        Scribe_Values.Look(ref milkQuality, "BodyFluid.MilkQuality", -1f);
        Scribe_Values.Look(ref hindmilkRatio, "BodyFluid.HindmilkRatio", -1f);
        Scribe_Values.Look(ref isColostrum, "BodyFluid.IsColostrum", false);
        Scribe_Values.Look(ref flavorOrigin, "BodyFluid.FlavorOrigin", MilkFlavorOrigin.None);
        Scribe_Values.Look(ref craftedAtTick, "BodyFluid.CraftedAtTick", -1);
        Scribe_Values.Look(ref mixedProducer, "BodyFluid.MixedProducer", false);
        Scribe_Values.Look(ref fluidMealKind, "BodyFluid.FluidMealKind", FluidMealKind.None);
        Scribe_Values.Look(ref fluidMealMask, "BodyFluid.FluidMealMask", (byte)0);
    }

    public override void PostSplitOff(Thing piece)
    {
        base.PostSplitOff(piece);
        var other = piece?.TryGetComp<Comp_ShowProducer>();
        if (other == null) return;
        other.producer = producer;
        other.producerKind = producerKind;
        other.milkQuality = milkQuality;
        other.hindmilkRatio = hindmilkRatio;
        other.isColostrum = isColostrum;
        other.flavorOrigin = flavorOrigin;
        other.craftedAtTick = craftedAtTick;
        other.mixedProducer = mixedProducer;
        other.fluidMealKind = fluidMealKind;
        other.fluidMealMask = fluidMealMask;
    }

    /// <summary>是否为本 tick（含 +1 容差）新生成的未盖章件。</summary>
    public bool IsFreshUnstampedCraft(int now)
    {
        if (producer != null || milkQuality >= 0f) return false;
        if (craftedAtTick < 0) return false;
        return now >= craftedAtTick && now - craftedAtTick <= 1;
    }

    public override string TransformLabel(string label)
    {
        label = base.TransformLabel(label);
        if (FluidRecipeExtender.IsExtendedMeal(parent))
            label = FluidRecipeExtender.PrefixLabel(FluidRecipeExtender.KindOf(parent), label);
        if (producerKind != null && this.parent != null && BodyFluidSettings.HasRaceTag(this.parent))
            label = Lang.Join(producerKind.race.label, label);
        if (producer != null && BodyFluidSettings.HasPawnTag(this.parent))
            label = "BodyFluid.PossessiveItem".Translate().Replace("{PAWN_labelShort}", producer.LabelShort).Replace("{1}", label);
        if (isColostrum)
            label = "BodyFluid.ColostrumLabel".Translate(label);
        if (hindmilkRatio >= 0f)
        {
            if (hindmilkRatio <= 0.20f)
                label = "BodyFluid.ForemilkLabel".Translate(label);
            else if (hindmilkRatio >= 0.65f)
                label = "BodyFluid.HindmilkLabel".Translate(label);
        }
        if (flavorOrigin != MilkFlavorOrigin.None)
            label = FlavorLabelKey().Translate(label);
        if (milkQuality >= 0f && BodyFluidSettings.enableMilkQuality)
        {
            if (milkQuality >= 0.85f)
                label = "BodyFluid.MilkQualityLabelGood".Translate(label);
            else if (milkQuality < 0.5f)
                label = "BodyFluid.MilkQualityLabelPoor".Translate(label);
        }
        return label;
    }

    public override bool AllowStackWith(Thing other)
    {
        Comp_ShowProducer otherComp = other.TryGetComp<Comp_ShowProducer>();
        if (otherComp == null)
            return false;
        if (otherComp.producer != producer || otherComp.producerKind != producerKind)
            return false;
        byte mask = FluidRecipeExtender.FluidMaskOf(parent);
        byte otherMask = FluidRecipeExtender.FluidMaskOf(other);
        if (mask != 0 || otherMask != 0)
        {
            if (mask != otherMask) return false;
        }
        else if (FluidRecipeExtender.KindOf(parent) != FluidRecipeExtender.KindOf(other))
            return false;
        if (mixedProducer != otherComp.mixedProducer)
            return false;
        if (isColostrum != otherComp.isColostrum) return false;
        if (flavorOrigin != otherComp.flavorOrigin) return false;
        if (BodyFluidSettings.enableMilkQuality)
        {
            if (MilkQualityStackBand(milkQuality) != MilkQualityStackBand(otherComp.milkQuality))
                return false;
        }
        // 无盖章件按 craftedAtTick 隔离，避免新冻袋并入旧堆后逃过本 tick 销毁。料理按流体种类和产主合堆；活体乳胶按产主和基底合堆。
        bool meal = parent?.TryGetComp<CompIngredients>() != null;
        bool isLivingLatex = parent?.TryGetComp<Comp_LivingLatexFluid>() != null
            || parent?.TryGetComp<Comp_LivingLatexSuit>() != null;
        if (!meal && !isLivingLatex)
        {
            bool unstamped = producer == null && !mixedProducer && milkQuality < 0f;
            bool otherUnstamped = otherComp.producer == null && !otherComp.mixedProducer && otherComp.milkQuality < 0f;
            if ((unstamped || otherUnstamped) && craftedAtTick != otherComp.craftedAtTick)
                return false;
        }
        return true;
    }

    /// <summary>&lt;0 / &lt;0.5 / 0.5~0.85 / 0.85~0.95 / ≥0.95，避免普通优质与极优混堆。</summary>
    static int MilkQualityStackBand(float q)
    {
        if (q < 0f) return -1;
        if (q < 0.5f) return 0;
        if (q < 0.85f) return 1;
        if (q < 0.95f) return 2;
        return 3;
    }

    public override void PreAbsorbStack(Thing otherStack, int count)
    {
        base.PreAbsorbStack(otherStack, count);
        var other = otherStack?.TryGetComp<Comp_ShowProducer>();
        if (other == null) return;
        int total = parent.stackCount + count;
        if (total <= 0) return;
        if (milkQuality >= 0f && other.milkQuality >= 0f)
            milkQuality = (milkQuality * parent.stackCount + other.milkQuality * count) / total;
        if (hindmilkRatio >= 0f && other.hindmilkRatio >= 0f)
            hindmilkRatio = (hindmilkRatio * parent.stackCount + other.hindmilkRatio * count) / total;
        else if (hindmilkRatio < 0f && other.hindmilkRatio >= 0f)
            hindmilkRatio = other.hindmilkRatio;
    }

    public override string CompInspectStringExtra()
    {
        var parts = new System.Collections.Generic.List<string>();
        if (isColostrum)
            parts.Add("BodyFluid.ColostrumInspect".Translate());
        if (hindmilkRatio >= 0f)
        {
            if (hindmilkRatio <= 0.20f)
                parts.Add("BodyFluid.ForemilkInspect".Translate());
            else if (hindmilkRatio >= 0.65f)
                parts.Add("BodyFluid.HindmilkInspect".Translate());
        }
        if (flavorOrigin != MilkFlavorOrigin.None)
            parts.Add(FlavorInspectKey().Translate());
        if (milkQuality >= 0f && BodyFluidSettings.enableMilkQuality)
            parts.Add("BodyFluid.MilkQuality".Translate(milkQuality.ToStringPercent())
                + " · " + "BodyFluid.MilkQualityValueFactor".Translate(MilkQualityHelper.QualityValueFactor(milkQuality).ToStringPercent()));
        if (mixedProducer)
            parts.Add("BodyFluid.FluidMealMixedSource".Translate());
        if (producer != null)
        {
            parts.Add("BodyFluid.ItemProducer".Translate(producer.LabelShort));
            if (!FluidRecipeExtender.IsExtendedMeal(parent)
                && parent?.TryGetComp<Comp_LivingLatexFluid>() == null
                && parent?.TryGetComp<Comp_LivingLatexSuit>() == null)
            {
                var producerComp = producer.Comp_BodyFluidMilkable();
                if (producerComp?.allowedConsumers == null || producerComp.allowedConsumers.Count == 0)
                    parts.Add("BodyFluid.ItemAllowedConsumersOwnerOnly".Translate());
                else
                    parts.Add("BodyFluid.ItemAllowedConsumers".Translate(string.Join(", ", producerComp.allowedConsumers.Where(p => p != null && !p.Destroyed).Select(p => p.LabelShort))));
            }
        }
        return parts.Count > 0 ? string.Join("\n", parts) : null;
    }

    /// <summary>与 <see cref="TransformLabel"/> 中风味前缀一致的展示文案（饮用记忆等）。</summary>
    public string FlavorTransformLabel(string baseLabel = null)
    {
        if (flavorOrigin == MilkFlavorOrigin.None) return null;
        baseLabel ??= parent?.def?.label ?? "";
        return FlavorLabelKey().Translate(baseLabel).ToString();
    }

    string FlavorLabelKey() => flavorOrigin switch
    {
        MilkFlavorOrigin.Fungoid => "BodyFluid.FlavorFungoidLabel",
        MilkFlavorOrigin.Phytokin => "BodyFluid.FlavorPhytokinLabel",
        MilkFlavorOrigin.Alien => "BodyFluid.FlavorAlienLabel",
        _ => "BodyFluid.FlavorFungoidLabel"
    };

    string FlavorInspectKey() => flavorOrigin switch
    {
        MilkFlavorOrigin.Fungoid => "BodyFluid.FlavorFungoidInspect",
        MilkFlavorOrigin.Phytokin => "BodyFluid.FlavorPhytokinInspect",
        MilkFlavorOrigin.Alien => "BodyFluid.FlavorAlienInspect",
        _ => "BodyFluid.FlavorFungoidInspect"
    };

    static ThingDef _fungoidMilk;
    static ThingDef _phytokinMilk;

    public static MilkFlavorOrigin FlavorFromDef(ThingDef def)
    {
        if (def == null) return MilkFlavorOrigin.None;
        if (BodyFluidDefOf.BodyFluid_AlienMilk != null && def == BodyFluidDefOf.BodyFluid_AlienMilk)
            return MilkFlavorOrigin.Alien;
        _fungoidMilk ??= DefDatabase<ThingDef>.GetNamedSilentFail("BodyFluid_FungoidSporeMilk");
        if (_fungoidMilk != null && def == _fungoidMilk)
            return MilkFlavorOrigin.Fungoid;
        _phytokinMilk ??= DefDatabase<ThingDef>.GetNamedSilentFail("BodyFluid_PhytokinSapMilk");
        if (_phytokinMilk != null && def == _phytokinMilk)
            return MilkFlavorOrigin.Phytokin;
        return MilkFlavorOrigin.None;
    }

    public void ApplyFlavorStamp(MilkFlavorOrigin origin)
    {
        if (origin == MilkFlavorOrigin.None) return;
        flavorOrigin = origin;
    }
}
