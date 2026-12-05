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

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_References.Look(ref producer, "ProducerPawn");
        Scribe_Defs.Look(ref producerKind, "ProducerKind");
        Scribe_Values.Look(ref milkQuality, "EM.MilkQuality", -1f);
    }
    public override string TransformLabel(string label)
    {
        label = base.TransformLabel(label);
        if (producerKind != null && EqualMilkingSettings.HasRaceTag(this.parent))
        {
            label = Lang.Join(producerKind.race.label, label);
        }
        else { this.producerKind = null; }
        if (producer != null && EqualMilkingSettings.HasPawnTag(this.parent))
        {
            label = "SomeonesRoom".Translate().Replace("{PAWN_labelShort}", producer.LabelShort).Replace("{1}", label);
        }
        else { this.producer = null; }
        if (milkQuality >= 0f && EqualMilkingSettings.enableMilkQuality)
        {
            if (milkQuality >= 0.85f)
                label = "EM.MilkQualityLabelGood".Translate(label);
            else if (milkQuality < 0.5f)
                label = "EM.MilkQualityLabelPoor".Translate(label);
        }
        return label;
    }
    public override bool AllowStackWith(Thing other)
    {
        CompShowProducer otherComp = other.TryGetComp<CompShowProducer>();
        if (otherComp == null)
        {
            return false;
        }
        else
        {
            if (otherComp.producer != producer || otherComp.producerKind != producerKind)
                return false;
            // 质量档不同不叠堆，避免高低质均价
            if (EqualMilkingSettings.enableMilkQuality)
            {
                int a = milkQuality < 0f ? -1 : milkQuality >= 0.85f ? 2 : milkQuality < 0.5f ? 0 : 1;
                int b = otherComp.milkQuality < 0f ? -1 : otherComp.milkQuality >= 0.85f ? 2 : otherComp.milkQuality < 0.5f ? 0 : 1;
                if (a != b) return false;
            }
            return true;
        }
    }

    /// <summary>物品悬浮/检查面板：显示产主与允许使用名单（只读现有 Comp 数据），减少重复点进设置。</summary>
    public override string CompInspectStringExtra()
    {
        var parts = new System.Collections.Generic.List<string>();
        if (milkQuality >= 0f && EqualMilkingSettings.enableMilkQuality)
            parts.Add("EM.MilkQuality".Translate(milkQuality.ToStringPercent())
                + " · " + "EM.MilkQualityValueFactor".Translate((0.5f + 0.5f * milkQuality).ToStringPercent()));
        if (producer != null)
        {
            parts.Add("EM.ItemProducer".Translate(producer.LabelShort));
            var producerComp = producer.CompEquallyMilkable();
            if (producerComp?.allowedConsumers == null || producerComp.allowedConsumers.Count == 0)
                parts.Add("EM.ItemAllowedConsumersOwnerOnly".Translate());
            else
                parts.Add("EM.ItemAllowedConsumers".Translate(string.Join(", ", producerComp.allowedConsumers.Where(p => p != null && !p.Destroyed).Select(p => p.LabelShort))));
        }
        return parts.Count > 0 ? string.Join("\n", parts) : null;
    }
}
