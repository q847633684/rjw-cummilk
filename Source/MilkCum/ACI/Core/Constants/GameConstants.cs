using System;
using Verse;

namespace MilkCum.ACI.Core.Constants;

public static class GameConstants
{
    public static class Ages
    {
        public const int NewbornMaxHours = 1;

        public const int VeryYoungMaxTicks = 1200;

        public const int BabyMaxYears = 1;
        //恋爱年龄和基线
        public const float AdultMinYears = 18f;
    }

    [Flags]
    public enum RelationshipCategory
    {
        None = 0,
        ParentChild = 1,
        Sibling = 2,
        Grandparent = 4,
        UncleNiece = 8
    }

    public static class Timing
    {
        public const int TicksPerDay = 60000;

        public const int TicksPerHour = 2500;

        public const int NotificationCooldownTicks = 60000;

        public const int BirthProcessDelayTicks = 2500;

        public const int GenerationRecalculationIntervalTicks = 60000;

        public const int DeepCleanupIntervalTicks = 420000;

        public const int StaleDataThreshold = 1800000;

        public const int BirthProcessIntervalTicks = 60;

        public const int BirthProcessExpiryTicks = 60000;
    }

    public static class Cache
    {
        private static int? _maxRelationshipCacheSize;

        private static int? _maxPreceptCacheSize;

        private static int? _maxBirthCacheSize;

        private static int? _maxNotificationCacheSize;

        private static readonly object _initLock = new object();

        private static bool _isInitialized = false;

        public const int DefaultCollectionCapacity = 32;

        public const float PruneRatio = 0.2f;

        public static int MaxRelationshipCacheSize => _maxRelationshipCacheSize ?? 512;

        public static int MaxPreceptCacheSize => _maxPreceptCacheSize ?? 64;

        public static int MaxBirthCacheSize => _maxBirthCacheSize ?? 128;

        public static int MaxNotificationCacheSize => _maxNotificationCacheSize ?? 64;

        public static void Initialize()
        {
            if (_isInitialized)
            {
                return;
            }
            lock (_initLock)
            {
                if (_isInitialized || _maxRelationshipCacheSize.HasValue)
                {
                    return;
                }
                int valueOrDefault = (Current.Game?.World?.worldPawns?.AllPawnsAliveOrDead.Count).GetValueOrDefault();
                if (valueOrDefault > 1500)
                {
                    _maxRelationshipCacheSize = 2048;
                }
                else if (valueOrDefault > 500)
                {
                    _maxRelationshipCacheSize = 1024;
                }
                else
                {
                    _maxRelationshipCacheSize = 512;
                }
                _maxPreceptCacheSize = (ModsConfig.IdeologyActive ? 256 : 64);
                _maxBirthCacheSize = ((valueOrDefault > 1000) ? 256 : 128);
                _maxNotificationCacheSize = ((valueOrDefault > 1000) ? 128 : 64);
            }
            _isInitialized = true;
        }
    }

    public static class Bloodline
    {
        public const int MaxGeneration = 3;

        public const int MinGeneration = 0;

        public const float DefaultInbredChance = 0.1f; // Unused, kept for legacy

        public const float DefaultStrongBloodChance = 0.1f; // Unused, kept for legacy

        public static readonly float[] InbredGenerationChances = new float[3] { 0f, 0.3f, 0.5f };

        public static readonly float[] StrongBloodGenerationChances = new float[3] { 0f, 0.3f, 0.5f };
    }

    public static class Meditation
    {
        public const float StrongBloodMultiplier = 1.2f;

        public const float StrongBloodGen2Multiplier = 1.35f;

        public const float StrongBloodGen3Multiplier = 1.5f;

        public const float InbredPenalty = 0.85f;

        public const float InbredGen2Penalty = 0.75f;

        public const float InbredGen3Penalty = 0.65f;

        public const float FamilyProximityBonus = 1.15f;

        public const float ThemeBonusMultiplier = 1.1f;

        public const int ProximityRange = 20;

        public const float ThoughtChance = 0.3f;

        public const int ThoughtCooldownDays = 3;

        public const float ThroneDetectionRange = 20f;

        public const float ArtDetectionRange = 10f;

        public const float PlantDetectionRange = 8f;

        public const float TechDetectionRange = 12f;
    }

    // Note: only used by vanilla, ignored by RJW
    public static class Romance
    {
        public const float RareFactor = 0.25f;

        public const float UncommonFactor = 0.5f;

        public const float CommonFactor = 1f;

        public const float FavoredFactor = 1f;

        public const float NonFamilyPenaltyFactor = 0.25f;
    }

    public const string ModId = "ACI";
}
