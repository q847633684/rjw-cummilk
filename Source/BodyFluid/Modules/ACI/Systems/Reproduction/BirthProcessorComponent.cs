using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using BodyFluid.ACI.Core.Constants;
using BodyFluid.ACI.Core.Mod;
using BodyFluid.ACI.Core.Utilities;
using RimWorld;
using Verse;

namespace BodyFluid.ACI.Systems.Reproduction;

public class BirthProcessorComponent : GameComponent
{
    private const int BirthRetryDelayTicks = 600;

    private ConcurrentQueue<PendingBirthProcessing> _pendingProcessing = new ConcurrentQueue<PendingBirthProcessing>();

    private ConcurrentDictionary<int, bool> _processedBabies = new ConcurrentDictionary<int, bool>();

    /// <summary>已在队列中、尚未出队处理的婴儿，防止重复入队。</summary>
    private ConcurrentDictionary<int, byte> _pendingBabyIds = new ConcurrentDictionary<int, byte>();

    private int _lastProcessingTick;

    public BirthProcessorComponent(Game game)
    {
    }

    public override void GameComponentTick()
    {
        base.GameComponentTick();
        int ticksGame = Find.TickManager.TicksGame;
        if (ticksGame % 60 == 0 && ticksGame > _lastProcessingTick)
        {
            ProcessPendingBirths(ticksGame);
            _lastProcessingTick = ticksGame;
        }
    }

    private void ProcessPendingBirths(int currentTick)
    {
        int num = 0;
        PendingBirthProcessing result;
        while (num < 3 && _pendingProcessing.TryPeek(out result))
        {
            if (result == null || result.IsExpired(currentTick))
            {
                if (_pendingProcessing.TryDequeue(out var expired) && expired != null)
                    _pendingBabyIds.TryRemove(expired.babyId, out _);
                continue;
            }
            if (!result.IsReady(currentTick))
            {
                break;
            }
            if (_pendingProcessing.TryDequeue(out var result3))
            {
                if (result3 == null)
                {
                    num++;
                    continue;
                }
                if (_processedBabies.ContainsKey(result3.babyId))
                {
                    _pendingBabyIds.TryRemove(result3.babyId, out _);
                    num++;
                    continue;
                }
                FindBirthPawns(result3.babyId, result3.motherId, result3.fatherId,
                    out Pawn baby, out _, out _);
                if (baby != null && baby.Dead)
                {
                    _pendingBabyIds.TryRemove(result3.babyId, out _);
                    num++;
                    continue;
                }
                if (ProcessSingleBirth(result3))
                {
                    _processedBabies.TryAdd(result3.babyId, value: true);
                    _pendingBabyIds.TryRemove(result3.babyId, out _);
                }
                else if (!result3.IsExpired(currentTick))
                {
                    result3.scheduledTick = currentTick + BirthRetryDelayTicks;
                    _pendingProcessing.Enqueue(result3);
                }
                else
                    _pendingBabyIds.TryRemove(result3.babyId, out _);
                num++;
            }
        }
        if (currentTick % 60000 != 0 || _processedBabies.Count <= GameConstants.Cache.MaxBirthCacheSize)
        {
            return;
        }
        foreach (int item in _processedBabies.Keys.Take(_processedBabies.Count - GameConstants.Cache.MaxBirthCacheSize).ToList())
        {
            _processedBabies.TryRemove(item, out var _);
        }
    }

    private bool ProcessSingleBirth(PendingBirthProcessing pending)
    {
        FindBirthPawns(pending.babyId, pending.motherId, pending.fatherId, out Pawn pawn, out Pawn mother, out Pawn father);
        if (pawn == null || pawn.Dead) return false;
        BirthManager birthManager = ACIMod.BirthManager;
        ACIModSettings settings = ACIMod.Settings;
        if (birthManager == null || settings == null) return false; // RISK-06：判空防御。
        birthManager.ProcessBabyGenes(pawn, mother, father, settings.enableBirthNotifications, settings.enableMoodThoughts);
        return true;
    }

    public void ScheduleBabyProcessing(int babyId, int motherId = -1, int fatherId = -1)
    {
        if (_processedBabies.ContainsKey(babyId) || _pendingBabyIds.ContainsKey(babyId)) return;
        Pawn pawn = FindPawnById(babyId);
        if (pawn != null && VatDetectionUtility.ShouldSkipBloodlineProcessing(pawn)) return;
        int scheduledTick = Find.TickManager.TicksGame + 2500;
        if (!_pendingBabyIds.TryAdd(babyId, 0)) return;
        _pendingProcessing.Enqueue(new PendingBirthProcessing(babyId, motherId, fatherId, scheduledTick));
    }

    public override void ExposeData()
    {
        base.ExposeData();
        List<PendingBirthProcessing> list = null;
        List<int> list2 = null;
        if (Scribe.mode == LoadSaveMode.Saving)
        {
            list = _pendingProcessing.ToList();
            list2 = _processedBabies.Keys.ToList();
        }
        Scribe_Values.Look(ref _lastProcessingTick, "lastProcessingTick", 0);
        Scribe_Collections.Look(ref list, "pendingProcessing", LookMode.Deep);
        Scribe_Collections.Look(ref list2, "processedBabies", LookMode.Value);
        if (Scribe.mode == LoadSaveMode.LoadingVars)
        {
            _pendingProcessing = new ConcurrentQueue<PendingBirthProcessing>(list ?? new List<PendingBirthProcessing>());
            _processedBabies = new ConcurrentDictionary<int, bool>();
            _pendingBabyIds = new ConcurrentDictionary<int, byte>();
            if (list2 != null)
            {
                foreach (int id in list2.Distinct().Take(GameConstants.Cache.MaxBirthCacheSize))
                    _processedBabies.TryAdd(id, value: true);
            }
            if (list != null)
            {
                foreach (PendingBirthProcessing item in list)
                {
                    if (item != null)
                        _pendingBabyIds.TryAdd(item.babyId, 0);
                }
            }
        }
    }

    private static Pawn? FindPawnById(int id)
    {
        if (id <= 0) return null;
        foreach (Pawn p in PawnsFinder.AllMapsWorldAndTemporary_AliveOrDead)
        {
            if (p != null && p.thingIDNumber == id)
                return p;
        }
        return null;
    }

    /// <summary>一次遍历同时匹配 baby / mother / father，避免出生处理扫三遍全表。</summary>
    private static void FindBirthPawns(int babyId, int motherId, int fatherId, out Pawn baby, out Pawn mother, out Pawn father)
    {
        baby = null;
        mother = null;
        father = null;
        bool needBaby = babyId > 0;
        bool needMother = motherId > 0;
        bool needFather = fatherId > 0;
        if (!needBaby && !needMother && !needFather) return;
        foreach (Pawn p in PawnsFinder.AllMapsWorldAndTemporary_AliveOrDead)
        {
            if (p == null) continue;
            int id = p.thingIDNumber;
            if (needBaby && id == babyId) { baby = p; needBaby = false; }
            else if (needMother && id == motherId) { mother = p; needMother = false; }
            else if (needFather && id == fatherId) { father = p; needFather = false; }
            if (!needBaby && !needMother && !needFather) break;
        }
    }

    public void Reset()
    {
        _pendingProcessing = new ConcurrentQueue<PendingBirthProcessing>();
        _processedBabies.Clear();
        _pendingBabyIds.Clear();
        _lastProcessingTick = 0;
    }
}
