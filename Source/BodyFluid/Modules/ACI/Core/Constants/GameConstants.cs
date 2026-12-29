using System;
using Verse;

namespace BodyFluid.ACI.Core.Constants;

public static class GameConstants
{
    [Flags]
    public enum RelationshipCategory
    {
        None = 0,
        ParentChild = 1,
        Sibling = 2,
        Grandparent = 4,
        UncleNiece = 8
    }

    public static class Cache
    {
        private static int? _maxRelationshipCacheSize;

        private static int? _maxPreceptCacheSize;

        private static int? _maxBirthCacheSize;

        private static int? _maxNotificationCacheSize;

        private static readonly object _initLock = new object();

        private static bool _isInitialized = false;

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
        public static readonly float[] InbredGenerationChances = new float[3] { 0f, 0.3f, 0.5f };

        public static readonly float[] StrongBloodGenerationChances = new float[3] { 0f, 0.3f, 0.5f };
    }
}
