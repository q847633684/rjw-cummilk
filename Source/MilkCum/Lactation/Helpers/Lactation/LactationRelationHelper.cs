using RimWorld;
using Verse;
using Verse.AI;

namespace MilkCum.Milk.Helpers;

public static class LactationRelationHelper
{
    /// <summary>恋人 / 订婚 / 配偶（与默认吸奶名单伴侣口径一致）。</summary>
    public static bool IsLovePartnerOf(this Pawn a, Pawn b)
    {
        if (a?.relations == null || b == null) return false;
        return a.relations.DirectRelationExists(PawnRelationDefOf.Lover, b)
            || a.relations.DirectRelationExists(PawnRelationDefOf.Fiance, b)
            || a.relations.DirectRelationExists(PawnRelationDefOf.Spouse, b);
    }

    /// <summary>不宜被随意吸奶/互喂打扰：征召、倒地、战斗、灭火、急救/手术、吃饭、极度饥困、不可随便打断的工作。
    /// <paramref name="checkHungry"/> 为 false 时不因饥饿拒绝（喂成年人时目标本身很饿仍应可喂）。</summary>
    public static bool IsHardBusyForCasualNursing(this Pawn p, bool checkHungry = true)
    {
        if (p == null || p.Dead || p.Downed || p.Drafted) return true;
        if (p.IsFighting()) return true;
        // 用类别而非百分比：扩容后 15% 可能仍半饱；与锚定后的饥饿线对齐
        if (checkHungry && p.needs?.food != null && FeedPatientUtility.IsHungry(p))
            return true;
        if (p.needs?.rest != null && p.needs.rest.CurLevelPercentage < 0.1f)
            return true;
        JobDef def = p.CurJobDef;
        if (def == null) return false;
        if (def == JobDefOf.Ingest)
            return true;
        if (def == JobDefOf.BeatFire || def == JobDefOf.TendPatient || def == JobDefOf.Rescue)
            return true;
        if (def == JobDefOf.DoBill)
        {
            RecipeDef recipe = p.CurJob?.bill?.recipe;
            if (recipe != null && recipe.IsSurgery)
                return true;
        }
        if (!def.casualInterruptible && def != JobDefOf.LayDown)
            return true;
        return false;
    }

    /// <summary>空闲、娱乐或站立闲聊，适合作为主动吸奶加分目标。</summary>
    public static bool IsIdleOrRecreating(this Pawn p)
    {
        if (p == null) return false;
        JobDef def = p.CurJobDef;
        if (def == null) return true;
        if (def.joyKind != null) return true;
        return def == JobDefOf.Wait
            || def == JobDefOf.Wait_Wander
            || def == JobDefOf.GotoWander;
    }
}