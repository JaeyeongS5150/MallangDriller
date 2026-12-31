using System;
using System.Collections.Generic;
using UnityEngine;

namespace MallangDriller.Drilling
{
	/// <summary>LSH : 같은 가동 시점의 굴착 상태와 드론 작업을 저장</summary>
	[Serializable]
	public sealed class DrillRunSaveData
	{
		#region ===== 저장 항목 =====

		private const double DepthTolerance = 0.000001d;

		[SerializeField] private string _runId;
		[SerializeField] private DrillRunState _state;
		[SerializeField] private double _speed;
		[SerializeField] private double _elapsed;
		[SerializeField] private double _depth;
		[SerializeField] private double _startDepth;
		[SerializeField] private double _dashRemaining;
		[SerializeField] private string _endReason;
		[SerializeField] private DrillProgress _progress;
		[SerializeField] private double _highestDepthAtStart;
		[SerializeField] private DrillRunLog.SaveData _log;
		[SerializeField] private double _fuel;
		[SerializeField] private double _maxFuel;
		[SerializeField] private double _extraFuelSpent;
		[SerializeField] private int _hologramUseCount;
		[SerializeField] private double _hologramRemaining;
		[SerializeField] private double _cooldownRemaining;
		[SerializeField] private List<string> _rewardIds = new List<string>();
		[SerializeField] private List<FuelRecoveryRecord> _fuelHistory;
		[SerializeField] private List<MiningDrone.WorkData> _drones = new List<MiningDrone.WorkData>();
		[SerializeField] private bool _hasStorage;
		[SerializeField] private List<OreAmount> _ores = new List<OreAmount>();

		public string RunId => _runId;
		public DrillRunState State => _state;
		public double Speed => _speed;
		public double Elapsed => _elapsed;
		public double Depth => _depth;
		public double HighestDepth => _progress.HighestDepth;
		public DrillProgress Progress => _progress;
		public double StartDepth => _startDepth;
		public double DashRemaining => _dashRemaining;
		public string EndReason => _endReason;
		internal double HighestDepthAtStart => _highestDepthAtStart;
		internal DrillRunLog.SaveData Log => _log;
		public double Fuel => _fuel;
		public double MaxFuel => _maxFuel;
		internal double ExtraFuelSpent => _extraFuelSpent;
		internal int HologramUseCount => _hologramUseCount;
		internal double HologramRemaining => _hologramRemaining;
		internal double CooldownRemaining => _cooldownRemaining;
		internal IReadOnlyList<MiningDrone.WorkData> Drones => _drones;
		internal IReadOnlyList<FuelRecoveryRecord> FuelHistory => _fuelHistory;

		#endregion ===== 저장 항목 =====

		#region ===== 출격 저장 =====

		private DrillRunSaveData() { }

		/// <summary>LSH : 같은 프레임의 출격 수치와 드론별 작업 상태를 복사</summary>
		internal DrillRunSaveData(DrillRunController controller, CRuntimeFacility_Storage storage)
		{
			DrillRun run = controller.Run;
			_runId = run.RunId.ToString();
			_state = run.State;
			_speed = run.Speed;
			_elapsed = run.Elapsed;
			_depth = run.Depth;
			_progress = controller.CreateProgressData();
			_startDepth = run.StartDepth;
			_dashRemaining = run.DashRemaining;
			_endReason = run.EndReason;
			_highestDepthAtStart = controller.HighestDepthAtStart;
			_log = new DrillRunLog.SaveData(controller.Log);
			_fuel = run.Fuel;
			_maxFuel = run.MaxFuel;
			_extraFuelSpent = run.ExtraFuelSpent;
			_hologramUseCount = run.HologramUseCount;
			_hologramRemaining = run.HologramRemaining;
			_cooldownRemaining = run.HologramCooldownRemaining;
			_fuelHistory = new List<FuelRecoveryRecord>(run.FuelHistory);

			foreach (Guid rewardId in run.ProcessedRewards)
			{
				_rewardIds.Add(rewardId.ToString());
			}

			foreach (MiningDrone drone in run.Drones)
			{
				_drones.Add(new MiningDrone.WorkData(drone, _elapsed));
			}

			SaveOreCounts(controller, storage);
		}

		private void SaveOreCounts(DrillRunController controller, CRuntimeFacility_Storage storage)
		{
			_hasStorage = storage != null;
			foreach (EOre ore in Enum.GetValues(typeof(EOre)))
			{
				if (ore == EOre.None || ore == EOre.Coal)
				{
					continue;
				}
				int inventory = _hasStorage ? storage.GetOreAmount(ore) : 0;
				int stored = controller.GetStoredAmount(ore);
				int overflow = controller.GetOverflowAmount(ore);
				if (_hasStorage || stored > 0 || overflow > 0)
				{
					_ores.Add(new OreAmount(ore, inventory, stored, overflow));
				}
			}
		}

		#endregion ===== 출격 저장 =====

		#region ===== 출격 상태 검증 =====

		internal bool IsValid(int zone, OreData coal)
		{
			if (_progress == null || _log == null || !_log.IsValid)
			{
				return false;
			}
			if (_drones == null || _ores == null || _rewardIds == null || _fuelHistory == null)
			{
				return false;
			}

			return IsDepthValid(zone) && IsStateValid() && IsFuelValid(coal);
		}

		private bool IsDepthValid(int zone)
		{
			if (zone < 1 || zone > _progress.LastZone || !InRange(_startDepth, 0d, DepthController.MaxDepth))
			{
				return false;
			}
			if (!(_speed > 0d && _speed <= float.MaxValue) || !InRange(_highestDepthAtStart, 0d, HighestDepth))
			{
				return false;
			}

			double targetTime = (DepthController.MaxDepth - _startDepth) / _speed;
			if (!InRange(_elapsed, 0d, targetTime) || !InRange(_depth, 0d, DepthController.MaxDepth))
			{
				return false;
			}

			// 착지 전 화면에 표시되는 깊이는 최고 기록에서 제외
			if (_state == DrillRunState.Dashing)
			{
				return zone > 1 && HighestDepth == _highestDepthAtStart
					&& _dashRemaining > 0d && _dashRemaining <= DrillRun.DashDuration
					&& Math.Abs(_depth - DrillRun.DashDepth(_startDepth, _dashRemaining)) <= DepthTolerance;
			}

			double expected = _startDepth + DrillRun.CalculateDepth(_speed, _elapsed);
			bool reachedGoal = _elapsed == targetTime;
			bool atMaxDepth = _depth == DepthController.MaxDepth;
			return reachedGoal == atMaxDepth && _dashRemaining == 0d && _depth <= HighestDepth
				&& Math.Abs(HighestDepth - Math.Max(_highestDepthAtStart, _depth)) <= DepthTolerance
				&& Math.Abs(_depth - expected) <= DepthTolerance;
		}

		private bool IsStateValid()
		{
			bool ending = _depth == DepthController.MaxDepth;
			if (_state == DrillRunState.Result)
			{
				return _endReason == DrillRun.GetEndReason(ending, _fuel)
					&& _hologramRemaining == 0d && _cooldownRemaining == 0d;
			}
			if (ending || !string.IsNullOrEmpty(_endReason) || _fuel <= 0d)
			{
				return false;
			}
			if (_state == DrillRunState.Dashing)
			{
				return _elapsed == 0d && _fuel == _maxFuel && _rewardIds.Count == 0
					&& _hologramUseCount == 0 && _hologramRemaining == 0d && _cooldownRemaining == 0d;
			}

			return (_state == DrillRunState.Drilling || _state == DrillRunState.Paused) && IsHologramValid();
		}

		private bool IsHologramValid()
		{
			if (!InRange(_cooldownRemaining, 0d, DrillRun.HologramCooldown))
			{
				return false;
			}
			if (_hologramUseCount == 0)
			{
				return _hologramRemaining == 0d && _cooldownRemaining == 0d;
			}

			double sinceActivation = DrillRun.HologramCooldown - _cooldownRemaining;
			double expected = Math.Max(0d, DrillRun.HologramDuration - sinceActivation);
			if (Math.Abs(expected - _hologramRemaining) > DrillRun.TimeToleranceSeconds)
			{
				return false;
			}
			return _hologramRemaining == 0d || (_hologramRemaining > 0d && _drones.Count > 0 && _drones.Count % 2 == 0);
		}

		// 범위 안에 있는지 비교해 NaN과 무한대도 걸러냄
		private static bool InRange(double value, double min, double max)
		{
			return value >= min && value <= max;
		}

		#endregion ===== 출격 상태 검증 =====

		#region ===== 연료 / 보상 검증 =====

		/// <summary>LSH : 석탄의 실제 회복량과 스킬 사용 비용을 반영해 남은 연료를 대조</summary>
		private bool IsFuelValid(OreData coal)
		{
			const double tolerance = DrillRun.TimeToleranceSeconds;
			if (!(_maxFuel > 0d && _maxFuel <= float.MaxValue) || !InRange(_fuel, 0d, _maxFuel + tolerance))
			{
				return false;
			}
			if (_hologramUseCount < 0 || (_hologramUseCount - 1d) * DrillRun.HologramCooldown > _elapsed + tolerance)
			{
				return false;
			}

			double recovered = 0d;
			double lastTime = 0d;
			foreach (FuelRecoveryRecord record in _fuelHistory)
			{
				if (coal == null || !InRange(record.Elapsed, lastTime, _elapsed)
					|| !InRange(record.Before, 0d, _maxFuel + tolerance))
				{
					return false;
				}

				double expectedAfter = Math.Min(_maxFuel, record.Before + coal.FuelRecovery);
				if (!InRange(record.After, record.Before, _maxFuel + tolerance)
					|| Math.Abs(record.After - expectedAfter) > tolerance)
				{
					return false;
				}
				recovered += record.After - record.Before;
				lastTime = record.Elapsed;
			}

			if (!InRange(_extraFuelSpent, 0d, _maxFuel + recovered))
			{
				return false;
			}

			double spent = _elapsed + _hologramUseCount * DrillRun.HologramFuelCost + _extraFuelSpent;
			return Math.Abs(_fuel - (_maxFuel + recovered - spent)) <= tolerance;
		}

		/// <summary>LSH : 저장된 보상 ID를 확인하고 이미 처리한 석탄은 다시 회복하지 않도록 준비</summary>
		internal bool TryReadRewards(HashSet<Guid> rewards)
		{
			long total = _fuelHistory.Count;
			HashSet<EOre> types = new HashSet<EOre>();
			foreach (OreAmount amount in _ores)
			{
				total += (long)amount.Stored + amount.Overflow;
				if (amount.Ore == EOre.None || amount.Ore == EOre.Coal || !Enum.IsDefined(typeof(EOre), amount.Ore)
					|| (_hasStorage ? amount.Inventory < amount.Stored : amount.Inventory != 0)
					|| amount.Stored < 0 || amount.Overflow < 0 || !types.Add(amount.Ore))
				{
					return false;
				}
			}

			if (total != _rewardIds.Count)
			{
				return false;
			}

			foreach (string id in _rewardIds)
			{
				if (!Guid.TryParse(id, out Guid rewardId) || rewardId == Guid.Empty || !rewards.Add(rewardId))
				{
					return false;
				}
			}

			HashSet<Guid> coalIds = new HashSet<Guid>();
			foreach (FuelRecoveryRecord record in _fuelHistory)
			{
				Guid id = record.RewardId;
				if (!rewards.Contains(id) || !coalIds.Add(id))
				{
					return false;
				}
			}
			return true;
		}

		#endregion ===== 연료 / 보상 검증 =====

		#region ===== 창고 복원 =====

		/// <summary>LSH : 새 창고 또는 같은 시점에 복원된 창고만 허용해 다른 재고를 덮어쓰지 않음</summary>
		internal bool MatchesStorage(CRuntimeFacility_Storage storage)
		{
			if (!_hasStorage || storage == null)
			{
				return !_hasStorage && storage == null;
			}

			Dictionary<EOre, CStorage_Data> inventory = storage.GetStorageRuntimeData();
			if (_ores.Count != inventory.Count)
			{
				return false;
			}

			bool empty = true;
			bool same = true;
			foreach (OreAmount amount in _ores)
			{
				if (!inventory.TryGetValue(amount.Ore, out CStorage_Data item) || item == null
					|| amount.Inventory > item.GetMaximum())
				{
					return false;
				}
				empty &= item.GetCount() == 0;
				same &= item.GetCount() == amount.Inventory;
			}
			return empty || same;
		}

		internal void RestoreStorage(CRuntimeFacility_Storage storage)
		{
			if (!_hasStorage)
			{
				return;
			}

			Dictionary<EOre, CStorage_Data> inventory = storage.GetStorageRuntimeData();
			foreach (OreAmount amount in _ores)
			{
				CStorage_Data item = inventory[amount.Ore];
				if (amount.Inventory > 0 && item.GetCount() == 0)
				{
					item.IncreaseCount(amount.Inventory);
				}
			}
		}

		/// <summary>LSH : 창고 입고를 다시 요청하지 않고 이번 출격의 집계만 복원</summary>
		internal void RestoreOreCounts(Dictionary<EOre, int> stored, Dictionary<EOre, int> overflow)
		{
			stored.Clear();
			overflow.Clear();
			foreach (OreAmount amount in _ores)
			{
				stored[amount.Ore] = amount.Stored;
				overflow[amount.Ore] = amount.Overflow;
			}
		}

		[Serializable]
		private struct OreAmount
		{
			[SerializeField] private EOre _ore;
			[SerializeField] private int _inventory;
			[SerializeField] private int _stored;
			[SerializeField] private int _overflow;

			public EOre Ore => _ore;
			public int Inventory => _inventory;
			public int Stored => _stored;
			public int Overflow => _overflow;

			public OreAmount(EOre ore, int inventory, int stored, int overflow)
			{
				_ore = ore;
				_inventory = inventory;
				_stored = stored;
				_overflow = overflow;
			}
		}

		#endregion ===== 창고 복원 =====
	}
}
