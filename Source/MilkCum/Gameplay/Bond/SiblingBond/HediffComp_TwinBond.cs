using RimWorld;
using Verse;

namespace MilkCum.Milk.SiblingBond;

/// <summary>深度共鸣 Hediff 低频 tick（13.6 / 13.9）：同房痛感分担、同床恢复拉齐、免疫相似加速。</summary>
public class HediffComp_TwinBond : HediffComp
{
    public override void CompPostTickInterval(ref float severityAdjustment, int delta)
    {
        Pawn p = Pawn;
        if (p == null || p.Dead || !p.Spawned || !p.IsHashIntervalTick(250, delta)) return;
        if (!SiblingBondUtility.TryGetAdultSiblingPartner(p, out Pawn partner) || partner == null || partner.Dead || !partner.Spawned) return;
        if (!SiblingBondEnvironmentHelper.SameRoom(p, partner)) return;

        float kinWeight = ResolveKinWeight(p, partner);

        // 13.6 #1：痛感分担（深度共感开关开启时）
        if (SiblingBondState.DeepEmpathyEnabled(p, partner))
        {
            TwinBondUtility.TickEmpathyPainShare(p, partner);
        }

        // 13.6 #3：同床睡眠恢复拉齐（疲劳较重方小幅加快休息恢复）
        if (!p.Awake() && !partner.Awake() && p.needs?.rest != null && partner.needs?.rest != null
            && p.needs.rest.CurLevel < partner.needs.rest.CurLevel - 0.08f)
        {
            p.needs.rest.CurLevel = UnityEngine.Mathf.Min(p.needs.rest.MaxLevel, p.needs.rest.CurLevel + 0.008f * kinWeight);
        }

        // 13.9 #2：免疫相似（对方已有某疾病抗体时，小幅加速本方免疫）
        if (p.health?.immunity != null && partner.health?.immunity != null && p.health?.hediffSet?.hediffs != null)
        {
            var hediffs = p.health.hediffSet.hediffs;
            for (int i = 0; i < hediffs.Count; i++)
            {
                Hediff h = hediffs[i];
                if (h?.def == null) continue;
                var partnerImm = partner.health.immunity.GetImmunityRecord(h.def);
                if (partnerImm != null && partnerImm.immunity >= 0.99f)
                {
                    var myImm = p.health.immunity.GetImmunityRecord(h.def);
                    if (myImm != null && myImm.immunity < 1f)
                        myImm.immunity = UnityEngine.Mathf.Min(1f, myImm.immunity + 0.004f * kinWeight);
                }
            }
        }
    }

    static float ResolveKinWeight(Pawn a, Pawn b)
    {
        if (a == null || b == null) return 0.35f;
        Pawn momA = a.GetMother();
        Pawn momB = b.GetMother();
        Pawn dadA = a.GetFather();
        Pawn dadB = b.GetFather();
        bool sameMom = momA != null && momA == momB;
        bool sameDad = dadA != null && dadA == dadB;
        if (sameMom && sameDad) return 1.0f;
        if (a.relations?.DirectRelationExists(PawnRelationDefOf.Sibling, b) == true
            || b.relations?.DirectRelationExists(PawnRelationDefOf.Sibling, a) == true)
            return 1.0f;
        if (sameMom || sameDad) return 0.65f;
        if (a.relations?.DirectRelationExists(PawnRelationDefOf.HalfSibling, b) == true
            || b.relations?.DirectRelationExists(PawnRelationDefOf.HalfSibling, a) == true)
            return 0.65f;
        return 0.35f;
    }
}

public class HediffCompProperties_TwinBond : HediffCompProperties
{
    public HediffCompProperties_TwinBond() => compClass = typeof(HediffComp_TwinBond);
}