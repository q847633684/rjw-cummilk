using System;
using BodyFluid.ACI.Core.Mod;
using BodyFluid.ACI.Core.Utilities;
using BodyFluid.ACI.Systems.Genetics;
using BodyFluid.ACI.Systems.Reproduction;
using RimWorld.Planet;
using Verse;

namespace BodyFluid.ACI.Systems;

public class CleanupManager : WorldComponent
{
    private int lastHourlyTick;

    private int lastDailyTick;

    private int lastWeeklyTick;

    public CleanupManager(World world)
        : base(world)
    {
    }

    public override void WorldComponentTick()
    {
        base.WorldComponentTick();
        int ticksGame = Find.TickManager.TicksGame;
        if (ticksGame - lastHourlyTick >= 2500)
        {
            PerformHourlyCleanup();
            lastHourlyTick = ticksGame;
        }
        if (ticksGame - lastDailyTick >= 60000)
        {
            PerformDailyCleanup();
            lastDailyTick = ticksGame;
        }
        if (ticksGame - lastWeeklyTick >= 420000)
        {
            PerformWeeklyCleanup();
            lastWeeklyTick = ticksGame;
        }
    }

    private void PerformHourlyCleanup()
    {
        try
        {
            BirthEventService.InvalidateColonistCacheExternal();
        }
        catch (Exception ex)
        {
            LogUtility.LogException("Error during hourly cleanup", ex, LogUtility.LogCategory.Caching);
        }
    }

    private void PerformDailyCleanup()
    {
        try
        {
            try
            {
                ACIMod.PreceptHandler?.CleanupStaleEntries();
            }
            catch (Exception ex)
            {
                LogUtility.LogException("Error during precept cleanup", ex, LogUtility.LogCategory.Caching);
            }
            Find.World?.GetComponent<BloodlineTracker>()?.CleanupDeadPawnsExternal();
        }
        catch (Exception ex2)
        {
            LogUtility.LogException("Error during daily cleanup", ex2, LogUtility.LogCategory.Caching);
        }
    }

    private void PerformWeeklyCleanup()
    {
        try
        {
            Find.World?.GetComponent<BloodlineTracker>()?.PerformDeepCleanupExternal();
            ACIMod.RelationshipValidator?.ClearRelationshipCache();
            ACIMod.PreceptHandler?.ClearCache();
        }
        catch (Exception ex)
        {
            LogUtility.LogException("Error during weekly cleanup", ex, LogUtility.LogCategory.Caching);
        }
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref lastHourlyTick, "lastHourlyTick", 0);
        Scribe_Values.Look(ref lastDailyTick, "lastDailyTick", 0);
        Scribe_Values.Look(ref lastWeeklyTick, "lastWeeklyTick", 0);
    }
}
