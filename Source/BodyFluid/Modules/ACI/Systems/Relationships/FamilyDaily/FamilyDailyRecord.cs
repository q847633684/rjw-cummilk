using System.Collections.Generic;
using RimWorld;
using Verse;

namespace BodyFluid.ACI.Systems.Relationships.FamilyDaily;

public class FamilyDailySharedMemory : IExposable
{
    public int absDay;
    public int code;

    public void ExposeData()
    {
        Scribe_Values.Look(ref absDay, "absDay", 0);
        Scribe_Values.Look(ref code, "code", 0);
    }
}

public class FamilyDailyRecord : IExposable
{
    public int firstPawnId;
    public int secondPawnId;
    public long pairKey;
    public float warmth = 40f;
    public float friction;
    public int lastInteractTick = -1;
    public int lastSeenSameMapDay = -1;
    public int lastAwayDay = -1;
    public List<FamilyDailySharedMemory> memories = new();

    public void ExposeData()
    {
        Scribe_Values.Look(ref firstPawnId, "firstPawnId", 0);
        Scribe_Values.Look(ref secondPawnId, "secondPawnId", 0);
        Scribe_Values.Look(ref pairKey, "pairKey", 0L);
        Scribe_Values.Look(ref warmth, "warmth", 40f);
        Scribe_Values.Look(ref friction, "friction", 0f);
        Scribe_Values.Look(ref lastInteractTick, "lastInteractTick", -1);
        Scribe_Values.Look(ref lastSeenSameMapDay, "lastSeenSameMapDay", -1);
        Scribe_Values.Look(ref lastAwayDay, "lastAwayDay", -1);
        Scribe_Collections.Look(ref memories, "memories", LookMode.Deep);
        memories ??= new List<FamilyDailySharedMemory>();
    }

    public void PushMemory(int code, int max = 5)
    {
        memories.Add(new FamilyDailySharedMemory { absDay = GenDate.DaysPassed, code = code });
        while (memories.Count > max)
            memories.RemoveAt(0);
    }
}