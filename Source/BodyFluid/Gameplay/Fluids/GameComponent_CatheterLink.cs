using Verse;

namespace BodyFluid.Fluids;

public class GameComponent_CatheterLink : GameComponent
{
    const int ProducerlessSweepIntervalTicks = 15000;

    // 静态字典按 thingIDNumber 记录；新建 Game（新开/读档/切档）时先清空，避免上一个存档的编号串到别的小人
    public GameComponent_CatheterLink(Game game)
    {
        CatheterLinkUtility.ClearAllLinkState();
        Building_CryoSemenBank.ClearTransientCaches();
        BodyFluid.Latex.LatexDualResonanceHelper.ClearEmergencyState();
    }

    public override void GameComponentTick()
    {
        CatheterLinkUtility.TickScan();
        if (Find.TickManager == null) return;
        int ticks = Find.TickManager.TicksGame;
        // 极低频兜底清理无产主失联体液（仅扫已登记储液建筑/活跃床边站，豁免交易品与冷冻样本）
        if (ticks % ProducerlessSweepIntervalTicks == 0)
            FluidProducerUtility.CleanupProducerlessItems();
        if (ticks % 2500 == 0)
        {
            CatheterLinkUtility.TickSeparationLonging();
            BodyFluid.Latex.LatexDualResonanceHelper.TickMutualEmergencyLifeSupport();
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
        Building_CryoSemenBank.ClearTransientCaches();
        BodyFluid.Latex.LatexDualResonanceHelper.ClearEmergencyState();
        FluidProducerUtility.CleanupAfterLoad();
    }

    public override void ExposeData()
    {
        base.ExposeData();
        CatheterLinkUtility.ExposeLinkState();
    }
}
