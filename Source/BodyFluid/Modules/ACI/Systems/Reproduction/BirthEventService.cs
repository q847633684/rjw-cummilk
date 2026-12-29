using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BodyFluid.ACI.Core.Constants;
using BodyFluid.ACI.Core.Strings;
using BodyFluid.ACI.Core.Utilities;
using RimWorld;
using Verse;

namespace BodyFluid.ACI.Systems.Reproduction;

public static class BirthEventService
{
    private static int _lastNotificationTick;

    private static readonly BoundedHashSet<int> _notifiedBabies;

    private static readonly List<Pawn> _cachedColonists;

    private static int _lastColonistCacheTick;

    private static int _lastColonistCount;

    static BirthEventService()
    {
        _notifiedBabies = new BoundedHashSet<int>(GameConstants.Cache.MaxNotificationCacheSize);
        _cachedColonists = new List<Pawn>();
        _lastColonistCacheTick = -1;
        _lastColonistCount = -1;
        _lastNotificationTick = -60000;
    }

    public static void HandleSpecialBirth(Pawn baby, Pawn mother, Pawn father, bool shouldShowNotifications, bool shouldApplyMoodEffects)
    {
        if (!PawnHelper.IsValidBaby(baby))
        {
            Log.Warning("[BodyFluid][ACI] BirthEventService: invalid baby " + PawnHelper.GetSafeName(baby) + ". Skipping special birth handling.");
            return;
        }
        bool flag = BloodlineUtility.HasStrongBloodGene(baby);
        bool hasInbred = BloodlineUtility.HasInbredGene(baby);
        bool isMultiGen = flag && PawnHelper.AreBothAlive(mother, father) && MultiGenerationDetector.IsMultiGenerationalStrongBlood(baby, mother, father);
        TrySendNotification(baby, mother, father, flag, hasInbred, isMultiGen, shouldShowNotifications);
        TryApplyMoodThoughts(baby, flag, hasInbred, isMultiGen, shouldApplyMoodEffects);
    }

    public static void InvalidateColonistCacheExternal()
    {
        InvalidateColonistCache();
    }

    /// <summary>新开局 / 读档：重置进程级通知与殖民者缓存，避免旧档 tick 吞掉新档出生通知。</summary>
    public static void ResetSessionState()
    {
        _lastNotificationTick = -60000;
        _notifiedBabies.Clear();
        InvalidateColonistCache();
    }

    private static void TrySendNotification(Pawn baby, Pawn mother, Pawn father, bool hasStrongBlood, bool hasInbred, bool isMultiGen, bool shouldShow)
    {
        if (!shouldShow || _notifiedBabies.Contains(baby.thingIDNumber))
        {
            return;
        }
        int ticksGame = Find.TickManager.TicksGame;
        if (ticksGame - _lastNotificationTick >= 60000)
        {
            NotificationType? notificationType = GetNotificationType(hasStrongBlood, hasInbred, isMultiGen);
            if (notificationType.HasValue)
            {
                ShowThemedNotification(baby, mother, father, notificationType.Value);
                _notifiedBabies.Add(baby.thingIDNumber);
                _lastNotificationTick = ticksGame;
            }
        }
    }

    private static void TryApplyMoodThoughts(Pawn baby, bool hasStrongBlood, bool hasInbred, bool isMultiGen, bool shouldApply)
    {
        if (!shouldApply)
        {
            return;
        }
        ThoughtDef relevantThoughtDef = GetRelevantThoughtDef(isMultiGen, hasStrongBlood, hasInbred);
        if (relevantThoughtDef == null)
        {
            return;
        }
        UpdateColonistCacheIfNeeded();
        foreach (Pawn cachedColonist in _cachedColonists)
        {
            if (FamilyUtility.ShouldReceiveFamilyThought(cachedColonist, baby))
            {
                cachedColonist.needs?.mood?.thoughts?.memories?.TryGainMemory(relevantThoughtDef);
            }
        }
    }

    private static NotificationType? GetNotificationType(bool hasStrongBlood, bool hasInbred, bool isMultiGen)
    {
        if (isMultiGen)
        {
            return NotificationType.Legacy;
        }
        if (hasStrongBlood)
        {
            return NotificationType.StrongBlood;
        }
        if (hasInbred)
        {
            return NotificationType.Inbred;
        }
        return null;
    }

    private static ThoughtDef? GetRelevantThoughtDef(bool isMultiGen, bool isStrongBlood, bool isInbred)
    {
        string text = (isMultiGen ? "ACI_Multi_Generation_Strong_Blood" : (isStrongBlood ? "ACI_Strong_Blood_Child_Born" : (isInbred ? "ACI_Inbred_Child_Born" : null)));
        if (text == null)
        {
            return null;
        }
        return DefUtility.GetThoughtDef(text);
    }

    private static void ShowThemedNotification(Pawn baby, Pawn mother, Pawn father, NotificationType type)
    {
        if (baby?.Faction != Faction.OfPlayer)
        {
            return;
        }
        try
        {
            NotificationStringKey titleKey = type switch
            {
                NotificationType.StrongBlood => NotificationStringKey.StrongBloodNotificationTitle,
                NotificationType.Inbred => NotificationStringKey.InbredNotificationTitle,
                _ => NotificationStringKey.LegacyNotificationTitle
            };
            NotificationStringKey textKey = type switch
            {
                NotificationType.StrongBlood => NotificationStringKey.StrongBloodNotificationText,
                NotificationType.Inbred => NotificationStringKey.InbredNotificationText,
                _ => NotificationStringKey.LegacyNotificationText
            };
            string themedNotificationTitle = StringRepository.GetString(titleKey);
            string text = string.Format(StringRepository.GetString(textKey), PawnHelper.GetSafeName(baby));
            if (themedNotificationTitle != null && text != null)
            {
                if (mother != null && father != null)
                {
                    text = text + "\n\nParents: " + PawnHelper.GetSafeName(mother) + " and " + PawnHelper.GetSafeName(father);
                }
                else if (mother != null)
                {
                    text = text + "\n\nMother: " + PawnHelper.GetSafeName(mother);
                }
                else if (father != null)
                {
                    text = text + "\n\nFather: " + PawnHelper.GetSafeName(father);
                }
                bool flag = ((type == NotificationType.StrongBlood || type == NotificationType.Legacy) ? true : false);
                LetterDef textLetterDef = (flag ? LetterDefOf.PositiveEvent : LetterDefOf.NeutralEvent);
                Find.LetterStack.ReceiveLetter(themedNotificationTitle, text, textLetterDef, new LookTargets(baby));
            }
        }
        catch (Exception ex)
        {
            LogUtility.LogException($"Error sending {type} notification", ex, LogUtility.LogCategory.Notifications);
        }
    }

    private static void UpdateColonistCacheIfNeeded()
    {
        int ticksGame = Find.TickManager.TicksGame;
        List<Pawn> allMapsCaravansAndTravellingTransporters_Alive_Colonists = PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_Colonists;
        int num = allMapsCaravansAndTravellingTransporters_Alive_Colonists.Count();
        if (ticksGame - _lastColonistCacheTick < 2500 && Math.Abs(num - _lastColonistCount) <= 2)
        {
            return;
        }
        _lastColonistCacheTick = ticksGame;
        _lastColonistCount = num;
        _cachedColonists.Clear();
        try
        {
            foreach (Pawn item in allMapsCaravansAndTravellingTransporters_Alive_Colonists)
            {
                if (PawnHelper.CanReceiveThoughts(item) && IsPawnOnSurfaceLayer(item))
                {
                    _cachedColonists.Add(item);
                }
            }
        }
        catch (Exception ex)
        {
            LogUtility.LogException("Error updating colonist cache", ex, LogUtility.LogCategory.Caching);
            _cachedColonists.Clear();
        }
    }

    private static readonly PropertyInfo? PlanetTileProp = typeof(Map).GetProperty("PlanetTile");
    private static readonly PropertyInfo? LayerProp = PlanetTileProp?.PropertyType.GetProperty("Layer");
    private static readonly PropertyInfo? LayerDefProp = LayerProp?.PropertyType.GetProperty("def");
    private static readonly PropertyInfo? DefNameProp = LayerDefProp?.PropertyType.GetProperty("defName");

    private static bool IsPawnOnSurfaceLayer(Pawn pawn)
    {
        if (pawn?.Map == null) return true;
        try
        {
            object? planetTile = PlanetTileProp?.GetValue(pawn.Map) ?? pawn.Map.Tile;
            if (planetTile == null) return true;
            object obj = LayerProp?.GetValue(planetTile);
            if (obj == null) return true;
            object obj2 = LayerDefProp?.GetValue(obj);
            if (obj2 == null) return true;
            if (DefNameProp?.GetValue(obj2) is not string text) return true;
            return string.IsNullOrEmpty(text) || text.Contains("Surface");
        }
        catch (Exception ex)
        {
            LogUtility.LogException("Checking surface layer for " + pawn.LabelShort, ex);
            return true;
        }
    }

    private static void InvalidateColonistCache()
    {
        _lastColonistCacheTick = -1;
        _cachedColonists.Clear();
    }
}
