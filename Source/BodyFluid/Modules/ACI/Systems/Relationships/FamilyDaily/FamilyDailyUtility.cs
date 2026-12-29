using BodyFluid.ACI.Core.Utilities;
using RimWorld;
using Verse;

namespace BodyFluid.ACI.Systems.Relationships.FamilyDaily;

public static class FamilyDailyUtility
{
    public const int ReunionAwayDays = 2;
    public const int MemoryCap = 5;

    public static long MakePairKey(Pawn a, Pawn b)
    {
        if (a == null || b == null) return 0;
        return MakePairKey(a.thingIDNumber, b.thingIDNumber);
    }

    public static long MakePairKey(int idA, int idB)
    {
        int lo = idA < idB ? idA : idB;
        int hi = idA < idB ? idB : idA;
        return ((long)lo << 32) | (uint)hi;
    }

    public static bool Qualifies(Pawn a, Pawn b)
    {
        if (!PawnHelper.AreBothAlive(a, b) || a == b) return false;
        if (!FamilyUtility.AreRelatedByBlood(a, b)) return false;
        return true;
    }

    public static bool SameRoom(Pawn a, Pawn b)
    {
        if (a?.Map == null || b?.Map == null || a.Map != b.Map) return false;
        Room ra = a.GetRoom();
        Room rb = b.GetRoom();
        return ra != null && ra == rb;
    }
}