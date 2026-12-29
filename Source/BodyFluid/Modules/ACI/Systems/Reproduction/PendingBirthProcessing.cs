using Verse;

namespace BodyFluid.ACI.Systems.Reproduction;

public sealed class PendingBirthProcessing : IExposable
{
    public int babyId;

    public int motherId;

    public int fatherId;

    public int scheduledTick;

    /// <summary>首次入队时固定，重试只改 <see cref="scheduledTick"/>，避免过期窗口被推移。</summary>
    public int expireTick;

    public PendingBirthProcessing() { }

    public PendingBirthProcessing(int babyId, int motherId, int fatherId, int scheduledTick)
    {
        this.babyId = babyId;
        this.motherId = motherId;
        this.fatherId = fatherId;
        this.scheduledTick = scheduledTick;
        expireTick = scheduledTick + 60000;
    }

    public void ExposeData()
    {
        Scribe_Values.Look(ref babyId, "babyId", 0);
        Scribe_Values.Look(ref motherId, "motherId", 0);
        Scribe_Values.Look(ref fatherId, "fatherId", 0);
        Scribe_Values.Look(ref scheduledTick, "scheduledTick", 0);
        Scribe_Values.Look(ref expireTick, "expireTick", 0);
        if (Scribe.mode == LoadSaveMode.PostLoadInit && expireTick <= 0 && scheduledTick > 0)
            expireTick = scheduledTick + 60000;
    }

    public bool IsReady(int currentTick)
    {
        return currentTick >= scheduledTick;
    }

    public bool IsExpired(int currentTick) => currentTick > expireTick;
}
