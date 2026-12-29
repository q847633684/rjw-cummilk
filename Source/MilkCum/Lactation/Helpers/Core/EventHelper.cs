using System;

namespace MilkCum.Milk.Helpers;

public static class EventHelper
{
    public static event Action OnPostLoadLong;

    public static void TriggerPostLoadLong()
    {
        OnPostLoadLong?.Invoke();
    }
    public static event Action OnPostNewGame;

    public static void TriggerPostNewGame()
    {
        OnPostNewGame?.Invoke();
    }
    public static event Action OnPostLoadGame;

    public static void TriggerPostLoadGame()
    {
        OnPostLoadGame?.Invoke();
    }
    public static event Action OnSettingsChanged;

    public static void TriggerSettingsChanged()
    {
        OnSettingsChanged?.Invoke();
    }
}
