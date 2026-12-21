using Verse;

namespace MilkCum.Milk.Fluids;

public class GameComponent_CatheterLink : GameComponent
{
    public GameComponent_CatheterLink(Game game) { }

    public override void GameComponentTick()
    {
        CatheterLinkUtility.TickScan();
        // 无产主体液物品：在 tick 中清理（不在读档/解析期间），新生成物品有宽限期，避免删掉尚未盖章的物品
        if (Find.TickManager != null && Find.TickManager.TicksGame % 250 == 0)
            FluidProducerUtility.CleanupProducerlessItems();
        if (Find.TickManager != null && Find.TickManager.TicksGame % 2500 == 0)
            CatheterLinkUtility.TickSeparationLonging();
    }

    public override void LoadedGame()
    {
        base.LoadedGame();
        FluidProducerUtility.CleanupAfterLoad();
    }

    public override void StartedNewGame()
    {
        base.StartedNewGame();
        FluidProducerUtility.CleanupAfterLoad();
    }

    public override void ExposeData()
    {
        base.ExposeData();
        CatheterLinkUtility.ExposeLinkState();
    }
}
