using MilkCum.Milk.Helpers;
using RimWorld;
using Verse;

namespace MilkCum.Milk.World;

/// <summary>
/// 原生生命周期：新开局/读档事件由 GameComponent 回调承接（StartedNewGame / LoadedGame），
/// 替换原 Game.InitNewGame/LoadGame 全局补丁。Def 解析期（PreResolve）仍由 EventTrigger.DefGenerator_Patch 触发。
/// </summary>
public class GameComponent_MilkCumLifecycle : GameComponent
{
    public GameComponent_MilkCumLifecycle(Game game) { }

    public override void StartedNewGame() => EventHelper.TriggerPostNewGame();

    public override void LoadedGame() => EventHelper.TriggerPostLoadGame();
}
