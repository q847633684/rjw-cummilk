using System;
using RimWorld;
using Verse;

namespace MilkCum.Milk.SiblingBond;

/// <summary>与原版关系追踪器同步：不覆盖血缘，记录伴侣变动并更新可逆状态。</summary>
public static class RelationSyncGuard
{
    [ThreadStatic] static int _syncDepth;

    public static bool InSync => _syncDepth > 0;

    public static void RunGuarded(System.Action action)
    {
        _syncDepth++;
        try { action(); }
        finally { _syncDepth--; }
    }

    public static void OnDirectRelationAdded(Pawn pawn, Pawn other, PawnRelationDef def)
    {
        if (InSync || pawn == null || other == null || def == null) return;
        if (!SiblingBondUtility.IsSiblingRelation(pawn, other)) return;
        if (def != PawnRelationDefOf.Lover && def != PawnRelationDefOf.Spouse && def != PawnRelationDefOf.Fiance) return;
        if (!SiblingBondUtility.IsAdultHumanlike(pawn) || !SiblingBondUtility.IsAdultHumanlike(other)) return;
        var gc = GameComponent_SiblingBond.Ensure();
        if (gc == null) return;
        GameComponent_SiblingBond.PairRecord rec = gc.GetOrCreate(pawn, other);
        rec.pairStatus = SiblingBondStatus.Normal;
        if (rec.romanceStartDay < 0) rec.romanceStartDay = GenDate.DaysPassed;
        SiblingBondState.NudgeEmotion(pawn, other, 8f, 10f, -4f);
        SiblingBondState.NudgeEmotion(other, pawn, 8f, 10f, -4f);
        gc.EnqueueEvent(ArchiveCodes.RomanceLinked, pawn, other, 0);
    }

    public static void OnDirectRelationRemoved(Pawn pawn, Pawn other, PawnRelationDef def)
    {
        if (InSync || pawn == null || other == null) return;
        if (!SiblingBondUtility.IsSiblingRelation(pawn, other)) return;
        if (def != PawnRelationDefOf.Lover && def != PawnRelationDefOf.Spouse && def != PawnRelationDefOf.Fiance) return;
        var gc = GameComponent_SiblingBond.Ensure();
        if (gc == null) return;
        GameComponent_SiblingBond.PairRecord rec = gc.GetOrCreate(pawn, other);
        rec.pairStatus = SiblingBondStatus.Separated;
        rec.deepEmpathy = false;
        SiblingBondState.NudgeEmotion(pawn, other, -10f, 0f, 12f);
        SiblingBondState.NudgeEmotion(other, pawn, -10f, 0f, 12f);
    }

    public static void OnPawnDied(Pawn dead)
    {
        if (dead?.relations?.DirectRelations == null) return;
        var gc = GameComponent_SiblingBond.Ensure();
        if (gc == null) return;
        foreach (DirectPawnRelation rel in dead.relations.DirectRelations)
        {
            if (rel?.otherPawn == null) continue;
            Pawn survivor = rel.otherPawn;
            if (survivor == dead || survivor.Dead) continue;
            if (rel.def != PawnRelationDefOf.Lover && rel.def != PawnRelationDefOf.Spouse
                && rel.def != PawnRelationDefOf.Fiance) continue;
            if (!SiblingBondUtility.IsSiblingRelation(dead, survivor)) continue;
            if (!SiblingBondUtility.IsAdultHumanlike(survivor)) continue;
            gc.GetOrCreate(survivor, dead).pairStatus = SiblingBondStatus.Memorial;
            TwinBondUtility.OnPartnerDeath(survivor, dead);
        }
    }
}