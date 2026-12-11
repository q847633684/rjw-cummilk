using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using ACI.Core.Constants;
using ACI.Core.Mod;
using ACI.Core.Utilities;
using RimWorld;
using Verse;

namespace ACI.Systems.Reproduction;

public class BirthProcessorComponent : GameComponent
{
	private ConcurrentQueue<PendingBirthProcessing> _pendingProcessing = new ConcurrentQueue<PendingBirthProcessing>();

	private ConcurrentDictionary<int, bool> _processedBabies = new ConcurrentDictionary<int, bool>();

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
			if (result.IsExpired(currentTick))
			{
				_pendingProcessing.TryDequeue(out var _);
				continue;
			}
			if (!result.IsReady(currentTick))
			{
				break;
			}
			if (_pendingProcessing.TryDequeue(out var result3) && !_processedBabies.ContainsKey(result3.babyId))
			{
				ProcessSingleBirth(result3);
				_processedBabies.TryAdd(result3.babyId, value: true);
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

	private void ProcessSingleBirth(PendingBirthProcessing pending)
	{
		Pawn pawn = FindPawnById(pending.babyId);
		if (pawn != null && !pawn.Dead)
		{
			Pawn mother = FindPawnById(pending.motherId);
			Pawn father = FindPawnById(pending.fatherId);
			BirthManager birthManager = ACIMod.BirthManager;
			ACIModSettings settings = ACIMod.Settings;
			birthManager.ProcessBabyGenes(pawn, mother, father, settings.enableBirthNotifications, settings.enableMoodThoughts);
		}
	}

	public void ScheduleBabyProcessing(int babyId, int motherId = -1, int fatherId = -1)
	{
		if (!_processedBabies.ContainsKey(babyId))
		{
			Pawn pawn = FindPawnById(babyId);
			if (pawn == null || !VatDetectionUtility.ShouldSkipBloodlineProcessing(pawn))
			{
				int scheduledTick = Find.TickManager.TicksGame + 2500;
				_pendingProcessing.Enqueue(new PendingBirthProcessing(babyId, motherId, fatherId, scheduledTick));
			}
		}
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
		Scribe_Collections.Look(ref list, "pendingProcessing", LookMode.Deep);
		Scribe_Collections.Look(ref list2, "processedBabies", LookMode.Value);
		if (Scribe.mode == LoadSaveMode.LoadingVars)
		{
			_pendingProcessing = new ConcurrentQueue<PendingBirthProcessing>(list ?? new List<PendingBirthProcessing>());
			_processedBabies = new ConcurrentDictionary<int, bool>((list2 ?? new List<int>()).Take(GameConstants.Cache.MaxBirthCacheSize).ToDictionary((int id) => id, (int _) => true));
		}
	}

	private static Pawn? FindPawnById(int id)
	{
		if (id <= 0)
		{
			return null;
		}
		return PawnsFinder.AllMapsWorldAndTemporary_AliveOrDead.FirstOrDefault((Pawn p) => p != null && p.thingIDNumber == id);
	}

	public void Reset()
	{
		_pendingProcessing = new ConcurrentQueue<PendingBirthProcessing>();
		_processedBabies.Clear();
		_lastProcessingTick = 0;
	}
}
