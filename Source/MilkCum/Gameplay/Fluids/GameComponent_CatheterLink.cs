using Verse;

namespace MilkCum.Milk.Fluids;

public class GameComponent_CatheterLink : GameComponent
{
    // 静态字典按 thingIDNumber 记录；新建 Game（新开/读档/切档）时先清空，避免上一个存档的编号串到别的小人
    public GameComponent_CatheterLink(Game game)
    {
        CatheterLinkUtility.ClearAllLinkState();
        MilkCum.Milk.Helpers.LatexDualResonanceHelper.ClearEmergencyState();
    }

    public override void GameComponentTick()
    {
        CatheterLinkUtility.TickScan();
        // 无产主体液物品：在 tick 中清理（不在读档/解析期间），新生成物品有宽限期，避免删掉尚未盖章的物品
        if (Find.TickManager != null && Find.TickManager.TicksGame % 250 == 0)
            FluidProducerUtility.CleanupProducerlessItems();
        if (Find.TickManager != null && Find.TickManager.TicksGame % 2500 == 0)
        {
            CatheterLinkUtility.TickSeparationLonging();
            MilkCum.Milk.Helpers.LatexDualResonanceHelper.TickMutualEmergencyLifeSupport();
        }
    }

    public override void LoadedGame()
    {
        base.LoadedGame();
        FluidProducerUtility.CleanupAfterLoad();
    }

    public override void StartedNewGame()
    {
        base.StartedNewGame();
        CatheterLinkUtility.ClearAllLinkState();
        MilkCum.Milk.Helpers.LatexDualResonanceHelper.ClearEmergencyState();
        FluidProducerUtility.CleanupAfterLoad();
    }

    public override void ExposeData()
    {
        base.ExposeData();
        CatheterLinkUtility.ExposeLinkState();
    }
}
