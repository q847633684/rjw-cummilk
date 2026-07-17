using System.Collections.Generic;
using MilkCum.Core.Settings;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Fluids.Shared.Comps;

/// <summary>奶瓶品质（0~1）：由产奶时泌乳者状态决定。有乳腺炎时降低，L 高时提高。</summary>
public class CompProperties_MilkQuality : CompProperties
{
    public CompProperties_MilkQuality()
    {
        compClass = typeof(CompMilkQuality);
    }
}

/// <summary>奶瓶品质 Comp：quality 0~1；读端：检查信息、市价因子（需 enableMilkQuality）。</summary>
public class CompMilkQuality : ThingComp
{
    public float quality = 0.7f;

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref quality, "quality", 0.7f);
    }

    public override string CompInspectStringExtra()
    {
        if (!MilkCumSettings.enableMilkQuality)
            return null;
        return "EM.MilkQuality.Inspect".Translate(quality.ToStringPercent());
    }

    public override float GetStatFactor(StatDef stat)
    {
        if (stat != StatDefOf.MarketValue || !MilkCumSettings.enableMilkQuality)
            return 1f;
        // 0.7 基准 ≈ 1.0；下限约 0.55、上限约 1.35
        return Mathf.Clamp(0.55f + quality * 0.8f, 0.5f, 1.4f);
    }

    public override IEnumerable<StatDrawEntry> SpecialDisplayStats()
    {
        if (!MilkCumSettings.enableMilkQuality)
            yield break;
        yield return new StatDrawEntry(
            StatCategoryDefOf.Basics,
            "EM.MilkQuality.StatLabel".Translate(),
            quality.ToStringPercent(),
            "EM.MilkQuality.StatDesc".Translate(),
            1001);
    }
}
