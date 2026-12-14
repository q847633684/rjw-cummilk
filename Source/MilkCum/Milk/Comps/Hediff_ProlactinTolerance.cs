using RimWorld;
using Verse;

namespace MilkCum.Milk.Comps;

/// <summary>催乳素耐受：接管健康页悬停附加行，避免原版 DrugEffectFactor 类 Comp 的 CompTipStringExtra 抛错。
/// 标题与描述由原版 tooltip 统一输出，这里只补「恢复天数」附加行。</summary>
public class Hediff_ProlactinTolerance : HediffWithComps
{
    /// <summary>RISK-03 残余复核：仅返回附加行，避免与 tooltip 自带的标题/描述重复。</summary>
    public override string TipStringExtra
    {
        get
        {
            try
            {
                float days = SeverityChangePerDay;
                if (days < 0f)
                    return "DaysToRecover".Translate((Severity / System.Math.Abs(days)).ToString("0.0")).Resolve();
                return null;
            }
            catch
            {
                return null;
            }
        }
    }

    private float SeverityChangePerDay
    {
        get
        {
            var comp = this.TryGetComp<HediffComp_SeverityPerDay>();
            return comp != null ? comp.SeverityChangePerDay() : -0.015f;
        }
    }
}
