using MilkCum.Core;
using MilkCum.Milk.Helpers;
using RimWorld;
using Verse;
using System.Linq;

namespace MilkCum.Milk.Comps;

public class CompProperties_ShowProducer : CompProperties
{
    public CompProperties_ShowProducer()
    {
        this.compClass = typeof(CompShowProducer);
    }
}

public class CompShowProducer : ThingComp
{
    public CompProperties_ShowProducer Props => (CompProperties_ShowProducer)props;
    public Pawn producer;
    public PawnKindDef producerKind;
    /// <summary>挤出时奶质量 0~1；&lt;0 表示未启用/未记录。</summary>
    public float milkQuality = -1f;
    /// <summary>产后初乳窗内盖章。</summary>
    public bool isColostrum;
    /// <summary>异种风味起源。</summary>
    public MilkFlavorOrigin flavorOrigin;
    /// <summary>生成/拆分时的 TicksGame；冻存失败销毁只动「本 tick 新件」，避免误删同格旧无盖章袋。</summary>
    public int craftedAtTick = -1;

    public override void PostPostMake()
    {
        base.PostPostMake();
        if (Find.TickManager != null)
            craftedAtTick = Find.TickManager.TicksGame;
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_References.Look(ref producer, "ProducerPawn");
        Scribe_Defs.Look(ref producerKind, "ProducerKind");
        Scribe_Values.Look(ref milkQuality, "MilkCum.MilkQuality", -1f);
        Scribe_Values.Look(ref isColostrum, "MilkCum.IsColostrum", false);
        Scribe_Values.Look(ref flavorOrigin, "MilkCum.FlavorOrigin", MilkFlavorOrigin.None);
        Scribe_Values.Look(ref craftedAtTick, "MilkCum.CraftedAtTick", -1);
    }

    public override void PostSplitOff(Thing piece)
    {
        base.PostSplitOff(piece);
        var other = piece?.TryGetComp<CompShowProducer>();
        if (other == null) return;
        other.producer = producer;
        other.producerKind = producerKind;
        other.milkQuality = milkQuality;
        other.isColostrum = isColostrum;
        other.flavorOrigin = flavorOrigin;
        other.craftedAtTick = craftedAtTick;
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
        if (producerKind != null && MilkCumSettings.HasRaceTag(this.parent))
            label = Lang.Join(producerKind.race.label, label);
        if (producer != null && MilkCumSettings.HasPawnTag(this.parent))
            label = "SomeonesRoom".Translate().Replace("{PAWN_labelShort}", producer.LabelShort).Replace("{1}", label);
        if (isColostrum)
            label = "MilkCum.ColostrumLabel".Translate(label);
        if (flavorOrigin != MilkFlavorOrigin.None)
            label = FlavorLabelKey().Translate(label);
        if (milkQuality >= 0f && MilkCumSettings.enableMilkQuality)
        {
            if (milkQuality >= 0.85f)
                label = "MilkCum.MilkQualityLabelGood".Translate(label);
            else if (milkQuality < 0.5f)
                label = "MilkCum.MilkQualityLabelPoor".Translate(label);
        }
        return label;
    }

    public override bool AllowStackWith(Thing other)
    {
        CompShowProducer otherComp = other.TryGetComp<CompShowProducer>();
        if (otherComp == null)
            return false;
        if (otherComp.producer != producer || otherComp.producerKind != producerKind)
            return false;
        if (isColostrum != otherComp.isColostrum) return false;
        if (flavorOrigin != otherComp.flavorOrigin) return false;
        if (MilkCumSettings.enableMilkQuality)
        {
            if (MilkQualityStackBand(milkQuality) != MilkQualityStackBand(otherComp.milkQuality))
                return false;
        }
        // 无盖章件按 craftedAtTick 隔离，避免新冻袋并入旧堆后逃过本 tick 销毁。
        bool unstamped = producer == null && milkQuality < 0f;
        bool otherUnstamped = otherComp.producer == null && otherComp.milkQuality < 0f;
        if ((unstamped || otherUnstamped) && craftedAtTick != otherComp.craftedAtTick)
            return false;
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
        var other = otherStack?.TryGetComp<CompShowProducer>();
        if (other == null) return;
        if (milkQuality < 0f || other.milkQuality < 0f) return;
        int total = parent.stackCount + count;
        if (total <= 0) return;
        milkQuality = (milkQuality * parent.stackCount + other.milkQuality * count) / total;
    }

    public override string CompInspectStringExtra()
    {
        var parts = new System.Collections.Generic.List<string>();
        if (isColostrum)
            parts.Add("MilkCum.ColostrumInspect".Translate());
        if (flavorOrigin != MilkFlavorOrigin.None)
            parts.Add(FlavorInspectKey().Translate());
        if (milkQuality >= 0f && MilkCumSettings.enableMilkQuality)
            parts.Add("MilkCum.MilkQuality".Translate(milkQuality.ToStringPercent())
                + " · " + "MilkCum.MilkQualityValueFactor".Translate((0.5f + 0.5f * milkQuality).ToStringPercent()));
        if (producer != null)
        {
            parts.Add("MilkCum.ItemProducer".Translate(producer.LabelShort));
            var producerComp = producer.CompMilkCumMilkable();
            if (producerComp?.allowedConsumers == null || producerComp.allowedConsumers.Count == 0)
                parts.Add("MilkCum.ItemAllowedConsumersOwnerOnly".Translate());
            else
                parts.Add("MilkCum.ItemAllowedConsumers".Translate(string.Join(", ", producerComp.allowedConsumers.Where(p => p != null && !p.Destroyed).Select(p => p.LabelShort))));
        }
        return parts.Count > 0 ? string.Join("\n", parts) : null;
    }

    string FlavorLabelKey() => flavorOrigin switch
    {
        MilkFlavorOrigin.Fungoid => "MilkCum.FlavorFungoidLabel",
        MilkFlavorOrigin.Phytokin => "MilkCum.FlavorPhytokinLabel",
        MilkFlavorOrigin.Alien => "MilkCum.FlavorAlienLabel",
        _ => "MilkCum.FlavorFungoidLabel"
    };

    string FlavorInspectKey() => flavorOrigin switch
    {
        MilkFlavorOrigin.Fungoid => "MilkCum.FlavorFungoidInspect",
        MilkFlavorOrigin.Phytokin => "MilkCum.FlavorPhytokinInspect",
        MilkFlavorOrigin.Alien => "MilkCum.FlavorAlienInspect",
        _ => "MilkCum.FlavorFungoidInspect"
    };

    static ThingDef _fungoidMilk;
    static ThingDef _phytokinMilk;

    public static MilkFlavorOrigin FlavorFromDef(ThingDef def)
    {
        if (def == null) return MilkFlavorOrigin.None;
        if (MilkCumDefOf.MilkCum_AlienMilk != null && def == MilkCumDefOf.MilkCum_AlienMilk)
            return MilkFlavorOrigin.Alien;
        _fungoidMilk ??= DefDatabase<ThingDef>.GetNamedSilentFail("MilkCum_FungoidSporeMilk");
        if (_fungoidMilk != null && def == _fungoidMilk)
            return MilkFlavorOrigin.Fungoid;
        _phytokinMilk ??= DefDatabase<ThingDef>.GetNamedSilentFail("MilkCum_PhytokinSapMilk");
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
