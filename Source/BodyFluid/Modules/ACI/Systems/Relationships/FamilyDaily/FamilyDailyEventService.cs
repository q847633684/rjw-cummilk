using RimWorld;
using UnityEngine;
using Verse;

namespace BodyFluid.ACI.Systems.Relationships.FamilyDaily;

public static class FamilyDailyEventService
{
    const int SeparationMissIntervalDays = 2;

    public static void OnKinInteraction(Pawn a, Pawn b)
    {
        if (!FamilyDailyUtility.Qualifies(a, b)) return;
        var gc = GameComponent_FamilyDaily.Ensure();
        if (gc == null) return;
        FamilyDailyRecord rec = gc.GetOrCreate(a, b);
        rec.lastInteractTick = Find.TickManager.TicksGame;
        rec.warmth = Mathf.Min(100f, rec.warmth + 0.8f);
        if (rec.friction > 0f) rec.friction = Mathf.Max(0f, rec.friction - 0.5f);
        rec.PushMemory(FamilyDailyMemoryCodes.DailyChat, FamilyDailyUtility.MemoryCap);
        FamilyDailyThoughtHelper.MaybeSquabble(a, b, rec);
    }

    public static void OnSharedMeal(Pawn a, Pawn b)
    {
        if (!FamilyDailyUtility.Qualifies(a, b)) return;
        var gc = GameComponent_FamilyDaily.Ensure();
        if (gc == null) return;
        FamilyDailyRecord rec = gc.GetOrCreate(a, b);
        rec.warmth = Mathf.Min(100f, rec.warmth + 1.2f);
        rec.PushMemory(FamilyDailyMemoryCodes.SharedMeal, FamilyDailyUtility.MemoryCap);
    }

    public static void OnCareComplete(Pawn caregiver, Pawn patient)
    {
        if (!FamilyDailyUtility.Qualifies(caregiver, patient)) return;
        var gc = GameComponent_FamilyDaily.Ensure();
        if (gc == null) return;
        FamilyDailyRecord rec = gc.GetOrCreate(caregiver, patient);
        rec.warmth = Mathf.Min(100f, rec.warmth + 3f);
        rec.friction = Mathf.Max(0f, rec.friction - 2f);
        rec.PushMemory(FamilyDailyMemoryCodes.CareGiven, FamilyDailyUtility.MemoryCap);
        FamilyDailyThoughtHelper.TryGainCare(caregiver, patient);
        FamilyDailyThoughtHelper.ClearWorry(caregiver, patient);
        FamilyDailyThoughtHelper.ClearWorry(patient, caregiver);
    }

    public static void OnColonyCrisisEased(Map map)
    {
        if (map?.mapPawns?.SpawnedPawnsInFaction(Faction.OfPlayer) == null) return;
        var gc = GameComponent_FamilyDaily.Ensure();
        if (gc == null) return;
        var colonists = map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer);
        for (int i = 0; i < colonists.Count; i++)
        {
            Pawn a = colonists[i];
            if (a == null || !a.Spawned) continue;
            for (int j = i + 1; j < colonists.Count; j++)
            {
                Pawn b = colonists[j];
                if (!FamilyDailyUtility.Qualifies(a, b) || !FamilyDailyUtility.SameRoom(a, b)) continue;
                FamilyDailyRecord rec = gc.GetOrCreate(a, b);
                rec.warmth = Mathf.Min(100f, rec.warmth + 2.5f);
                rec.PushMemory(FamilyDailyMemoryCodes.CrisisTogether, FamilyDailyUtility.MemoryCap);
            }
        }
    }

    public static void OnSeparationTick(Pawn a, Pawn b, FamilyDailyRecord rec, int day)
    {
        if (rec == null || rec.lastAwayDay < 0) return;
        if (day - rec.lastAwayDay < SeparationMissIntervalDays) return;
        if (day == rec.lastSeenSameMapDay) return;
        FamilyDailyThoughtHelper.TryGainMiss(a, b);
        FamilyDailyThoughtHelper.TryGainMiss(b, a);
        FamilyDailyThoughtHelper.TryGainWorry(a, b);
        FamilyDailyThoughtHelper.TryGainWorry(b, a);
    }

    public static void OnReunion(Pawn a, Pawn b, FamilyDailyRecord rec)
    {
        if (rec == null) return;
        rec.warmth = Mathf.Min(100f, rec.warmth + 4f);
        rec.PushMemory(FamilyDailyMemoryCodes.Reunion, FamilyDailyUtility.MemoryCap);
        FamilyDailyThoughtHelper.TryGainReunion(a, b);
        FamilyDailyThoughtHelper.TryGainReunion(b, a);
        FamilyDailyThoughtHelper.ClearWorry(a, b);
        FamilyDailyThoughtHelper.ClearWorry(b, a);
    }

    public static void OnWoundedNearby(Pawn kin, Pawn injured)
    {
        if (!FamilyDailyUtility.Qualifies(kin, injured)) return;
        if (injured.Downed || injured.health?.hediffSet?.BleedRateTotal > 0.1f)
            FamilyDailyThoughtHelper.TryGainWorry(kin, injured);
    }
}