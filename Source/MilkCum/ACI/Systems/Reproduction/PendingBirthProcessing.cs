using Verse;

namespace MilkCum.ACI.Systems.Reproduction;

public sealed class PendingBirthProcessing : IExposable
{
    public int babyId;

    public int motherId;

    public int fatherId;

    public int scheduledTick;

    public PendingBirthProcessing() { }

    public PendingBirthProcessing(int babyId, int motherId, int fatherId, int scheduledTick)
    {
        this.babyId = babyId;
        this.motherId = motherId;
        this.fatherId = fatherId;
        this.scheduledTick = scheduledTick;
    }

    public void ExposeData()
    {
        Scribe_Values.Look(ref babyId, "babyId", 0);
        Scribe_Values.Look(ref motherId, "motherId", 0);
        Scribe_Values.Look(ref fatherId, "fatherId", 0);
        Scribe_Values.Look(ref scheduledTick, "scheduledTick", 0);
    }

    public bool IsReady(int currentTick)
    {
        return currentTick >= scheduledTick;
    }

    public bool IsExpired(int currentTick)
    {
        return currentTick > scheduledTick + 60000;
    }
}
