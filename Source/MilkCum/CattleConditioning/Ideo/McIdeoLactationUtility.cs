using System.Linq;
using RimWorld;
using rjw;
using Verse;

namespace MilkCum.CattleConditioning.Ideo;

/// <summary>与 HC ModStuff.IsChildbearer 同意图：有阴道则视为可妊娠侧；异常时回退性别女。</summary>
internal static class McIdeoLactationUtility
{
    internal static bool IsChildbearer(Pawn p)
    {
        if (p == null)
            return false;
        try
        {
            var bpr = Genital_Helper.get_genitalsBPR(p);
            return Genital_Helper.get_PartsHediffList(p, bpr).Any(Genital_Helper.is_vagina);
        }
        catch
        {
            return p.gender == Gender.Female;
        }
    }
}
