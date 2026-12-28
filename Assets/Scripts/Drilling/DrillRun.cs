using System;
using System.Collections.Generic;
using UnityEngine;

namespace MallangDriller.Drilling
{
	public enum DrillRunState
	{
		Base,
		Drilling,
		Paused,
		Result,
		Dashing
	}

	/// <summary>LSH : 석탄 보상 한 건의 획득 시각과 연료 변화를 기록</summary>
	[Serializable]
	public struct FuelRecoveryRecord
	{
		[SerializeField] private string _rewardId;
		[SerializeField] private double _elapsed;
		[SerializeField] private double _before;
		[SerializeField] private double _after;

		public Guid RewardId => Guid.TryParse(_rewardId, out Guid id) ? id : Guid.Empty;
		public double Elapsed => _elapsed;
		public double Before => _before;
		public double After => _after;

		/// <summary>LSH : 최대 용량을 적용한 실제 회복 결과를 보관</summary>
		public FuelRecoveryRecord(Guid rewardId, double elapsed, double before, double after)
		{
			_rewardId = rewardId.ToString();
			_elapsed = elapsed;
			_before = before;
			_after = after;
		}
	}

	/// <summary>LSH : 출격 상태와 가동 시간에 따른 굴착 깊이를 관리</summary>
	public sealed class DrillRun
	{
		#region ===== 출격 상태 =====

		// 프레임과 드론 작업 시간을 더하면서 생긴 오차를 비교할 때 사용
		internal const double TimeToleranceSeconds = 0.000001d;
		private const int DepthDecimalPlaces = 6;
		public const double DashDuration = 1.2d;

		private double _speed;
		private double _fuelEndTime;
		private double _targetTime = double.PositiveInfinity;
		private bool _processingDrones;
		private bool _returnRequested;
		private readonly List<MiningDrone> _drones = new List<MiningDrone>();
		private readonly HashSet<Guid> _processedRewards = new HashSet<Guid>();
		private readonly List<FuelRecoveryRecord> _fuelHistory = new List<FuelRecoveryRecord>();

		public DrillRunState State { get; private set; }
		public Guid RunId { get; private set; }
		public string EndReason { get; private set; }
		public IReadOnlyList<MiningDrone> Drones => _drones;
		public MiningDrone Drone => _drones.Count > 0 ? _drones[0] : null;
		public IReadOnlyList<FuelRecoveryRecord> FuelHistory => _fuelHistory;
		public int CompletedCount => _processedRewards.Count;
		public double Elapsed { get; private set; }
		internal double Speed => _speed;
		internal bool CanSave => !_processingDrones && State != DrillRunState.Base;

		public double StartDepth { get; private set; }
		public double DashRemaining { get; private set; }
		internal IEnumerable<Guid> ProcessedRewards => _processedRewards;
		public bool IsMaxDepthReached => Elapsed >= _targetTime;
		public double Depth
		{
			get
			{
				if (State == DrillRunState.Dashing)
				{
					return DashDepth(StartDepth, DashRemaining);
				}
				return IsMaxDepthReached ? DepthController.MaxDepth : StartDepth + CalculateDepth(_speed, Elapsed);
			}
		}

		public double MaxFuel { get; private set; }
		public double Fuel => Math.Max(0d, _fuelEndTime - Elapsed);
		public double RecoveredFuel { get; private set; }
		internal double ExtraFuelSpent { get; private set; }
		internal event Action<double, double> FuelSpent;
		internal event Action<bool> PauseChanged;
		public event Action<Guid> FuelDepleted;
		public event Action<MiningDrone> DroneWorkChanged;
		internal IDroneOreSource OreSource { get; set; }

		#endregion ===== 출격 상태 =====

		#region ===== 굴착 처리 =====

		/// <summary>LSH : 대시 시작과 착지 직전에 이동 속도를 낮춤</summary>
		internal static double DashDepth(double target, double remaining)
		{
			double t = 1d - remaining / DashDuration;
			return target * t * t * (3d - 2d * t);
		}

		/// <summary>LSH : 가동 시간에 따른 굴착 깊이 계산</summary>
		internal static double CalculateDepth(double speed, double elapsed)
		{
			return Math.Round(speed * elapsed, DepthDecimalPlaces);
		}

		/// <summary>LSH : 기지에서 새 출격을 시작하고 시간과 연료를 초기화</summary>
		public bool TryStart(double speed, double fuelCapacity)
		{
			return TryStart(speed, fuelCapacity, 0d);
		}

		internal bool TryStart(double speed, double fuelCapacity, double startDepth)
		{
			if (State != DrillRunState.Base || !(speed > 0d) || double.IsInfinity(speed)
				|| !(fuelCapacity > 0d) || double.IsInfinity(fuelCapacity))
			{
				return false;
			}

			StartDepth = startDepth;
			DashRemaining = startDepth > 0d ? DashDuration : 0d;
			RunId = Guid.NewGuid();
			EndReason = null;
			_returnRequested = false;
			_speed = speed;
			_targetTime = (DepthController.MaxDepth - StartDepth) / _speed;
			MaxFuel = fuelCapacity;
			_fuelEndTime = MaxFuel;
			RecoveredFuel = 0d;
			ExtraFuelSpent = 0d;
			Elapsed = 0d;
			_hologramEndTime = 0d;
			_hologramReadyTime = 0d;
			HologramUseCount = 0;
			_processedRewards.Clear();
			_fuelHistory.Clear();

			if (DashRemaining > 0d)
			{
				State = DrillRunState.Dashing;
			}
			else
			{
				BeginDrilling();
			}
			return true;
		}

		private void BeginDrilling()
		{
			State = DrillRunState.Drilling;
			foreach (MiningDrone drone in _drones)
			{
				drone.StartSearch();
			}
		}

		/// <summary>LSH : 굴착 중 실제 가동한 시간을 반영</summary>
		public void Advance(double seconds)
		{
			if (!(seconds > 0d) || double.IsInfinity(seconds))
			{
				return;
			}

			// 대시가 끝나는 프레임까지는 연료와 드론 작업 시간을 소비하지 않음
			if (State == DrillRunState.Dashing)
			{
				DashRemaining = Math.Max(0d, DashRemaining - seconds);
				if (DashRemaining <= TimeToleranceSeconds)
				{
					DashRemaining = 0d;
					BeginDrilling();
				}
				return;
			}

			if (State != DrillRunState.Drilling)
			{
				return;
			}

			double frameEnd = Elapsed + seconds;
			while (Elapsed < frameEnd && State == DrillRunState.Drilling)
			{
				double nextTime = Math.Min(_fuelEndTime, _targetTime);
				if (IsHologramActive)
				{
					nextTime = Math.Min(nextTime, _hologramEndTime);
				}

				foreach (MiningDrone drone in _drones)
				{
					nextTime = Math.Min(nextTime, drone.NextWorkTime);
				}

				if (nextTime - frameEnd > TimeToleranceSeconds)
				{
					Elapsed = frameEnd;
					return;
				}

				Elapsed = nextTime;

				UpdateDrones();
				if (IsMaxDepthReached || Fuel <= 0d || _returnRequested)
				{
					EndRun();
					return;
				}

				// 작업 시각과 같은 프레임 끝에 남은 부동소수점 오차는 다시 소비하지 않음
				if (frameEnd - Elapsed <= TimeToleranceSeconds)
				{
					return;
				}
			}
		}

		#endregion ===== 굴착 처리 =====

		#region ===== 이어하기 =====

		/// <summary>LSH : 저장된 출격과 드론을 모두 확인한 뒤 기존 출격 ID로 이어서 굴착</summary>
		internal bool TryRestore(DrillRunSaveData data, IReadOnlyDictionary<int, OreData> ores,
			Action<Guid, Guid, int, int> onOreMined)
		{
			// 방금 귀환한 출격을 기지에서 다시 열지 않음
			if (State != DrillRunState.Base || !Guid.TryParse(data.RunId, out Guid id)
				|| id == Guid.Empty || id == RunId)
			{
				return false;
			}

			HashSet<Guid> rewards = new HashSet<Guid>();
			if (!data.TryReadRewards(rewards))
			{
				return false;
			}

			bool stopped = data.State == DrillRunState.Result || data.State == DrillRunState.Dashing;
			bool active = data.HologramRemaining > 0d;
			int count = active ? data.Drones.Count / 2 : data.Drones.Count;
			double searchSpeed = active ? HologramSearchSpeed : 1d;
			List<MiningDrone> drones = new List<MiningDrone>();
			for (int i = 0; i < data.Drones.Count; i++)
			{
				MiningDrone drone = data.Drones[i]?.Restore(i + 1, data.Elapsed, i >= count, searchSpeed, ores);
				if (drone == null || (drone.State == DroneState.Stopped) != stopped)
				{
					return false;
				}

				drone.OreMined += onOreMined;
				drones.Add(drone);
			}

			RunId = id;
			State = data.State;
			StartDepth = data.StartDepth;
			DashRemaining = data.DashRemaining;
			EndReason = State == DrillRunState.Result ? data.EndReason : null;
			_returnRequested = false;
			_speed = data.Speed;
			_targetTime = (DepthController.MaxDepth - StartDepth) / _speed;
			Elapsed = data.Elapsed;
			MaxFuel = data.MaxFuel;
			_fuelEndTime = Elapsed + data.Fuel;
			ExtraFuelSpent = data.ExtraFuelSpent;
			_processedRewards.Clear();
			_processedRewards.UnionWith(rewards);
			_fuelHistory.Clear();
			_fuelHistory.AddRange(data.FuelHistory);
			RecoveredFuel = 0d;
			foreach (FuelRecoveryRecord record in _fuelHistory)
			{
				RecoveredFuel += record.After - record.Before;
			}

			_baseDroneCount = count;
			_onOreMined = onOreMined;
			_drones.Clear();
			_drones.AddRange(drones);
			_hologramEndTime = active ? Elapsed + data.HologramRemaining : 0d;
			_hologramReadyTime = data.CooldownRemaining > 0d ? Elapsed + data.CooldownRemaining : 0d;
			HologramUseCount = data.HologramUseCount;
			return true;
		}

		#endregion ===== 이어하기 =====

		#region ===== 스킬 연료 / 홀로그램 드론 =====

		/// <summary>LSH : 정밀 탐지 등 외부 스킬이 발동했을 때 잔여 연료를 차감하고 HUD 갱신</summary>
		public bool TrySpendFuel(double amount)
		{
			if (State != DrillRunState.Drilling || _processingDrones || !(amount > 0d && amount < Fuel))
			{
				return false;
			}

			_fuelEndTime -= amount;
			ExtraFuelSpent += amount;
			FuelSpent?.Invoke(Fuel, MaxFuel);
			return true;
		}

		public const double HologramFuelCost = 10d;
		internal const double HologramDuration = 10d;
		internal const double HologramCooldown = 30d;
		private const double HologramSearchSpeed = 1.5d;

		private double _hologramEndTime;
		private double _hologramReadyTime;
		private int _baseDroneCount;
		private Action<Guid, Guid, int, int> _onOreMined;

		internal int HologramUseCount { get; private set; }
		public bool IsHologramActive => _hologramEndTime > 0d;
		public double HologramRemaining => Math.Max(0d, _hologramEndTime - Elapsed);
		public double HologramCooldownRemaining => _hologramReadyTime - Elapsed > TimeToleranceSeconds
			? _hologramReadyTime - Elapsed : 0d;

		/// <summary>LSH : 홀로그램 드론 발동 조건 확인</summary>
		public bool CanActivateHologram(bool isUnlocked)
		{
			if (!isUnlocked || State != DrillRunState.Drilling)
			{
				return false;
			}

			if (_processingDrones || _baseDroneCount <= 0)
			{
				return false;
			}

			return !IsHologramActive && HologramCooldownRemaining == 0d && Fuel > HologramFuelCost;
		}

		/// <summary>LSH : 연료를 차감하고 운용 중인 드론 수만큼 홀로그램을 투입</summary>
		public bool TryActivateHologram(bool isUnlocked)
		{
			if (!CanActivateHologram(isUnlocked))
			{
				return false;
			}

			HologramUseCount++;
			_fuelEndTime -= HologramFuelCost;
			_hologramEndTime = Elapsed + HologramDuration;
			_hologramReadyTime = Elapsed + HologramCooldown;

			for (int i = 0; i < _baseDroneCount; i++)
			{
				MiningDrone drone = _drones[i];
				drone.SetSearchSpeed(Elapsed, HologramSearchSpeed);

				MiningDrone hologram = drone.CreateHologram(_drones.Count + 1);
				hologram.OreMined += _onOreMined;
				hologram.SetSearchSpeed(Elapsed, HologramSearchSpeed);
				hologram.StartSearch(Elapsed);
				_drones.Add(hologram);
			}

			NotifyDroneStates(_baseDroneCount);
			FuelSpent?.Invoke(Fuel, MaxFuel);
			return true;
		}

		/// <summary>LSH : 원본의 탐지 속도를 복구하고 홀로그램의 미완료 작업과 광물 예약을 해제</summary>
		private void EndHologram()
		{
			_hologramEndTime = 0d;
			for (int i = 0; i < _baseDroneCount; i++)
			{
				_drones[i].SetSearchSpeed(Elapsed, 1d);
				_drones[_baseDroneCount + i].Stop();
			}

			NotifyDroneStates(_baseDroneCount);
			_drones.RemoveRange(_baseDroneCount, _baseDroneCount);
		}

		#endregion ===== 스킬 연료 / 홀로그램 드론 =====

		#region ===== 드론과 채굴 보상 =====

		/// <summary>LSH : 출격 전에 시설 레벨에 맞는 수의 드론을 준비</summary>
		internal void InitializeDrones(int count, double searchSeconds, double miningSeconds,
			Action<Guid, Guid, int, int> onOreMined)
		{
			_drones.Clear();
			_onOreMined = onOreMined;
			for (int i = 0; i < count; i++)
			{
				MiningDrone drone = new MiningDrone(searchSeconds, miningSeconds, i + 1);
				drone.OreMined += onOreMined;
				_drones.Add(drone);
			}
			_baseDroneCount = _drones.Count;
		}

		/// <summary>LSH : 투입하거나 회수한 드론의 상태를 광맥 연출에 전달</summary>
		internal void NotifyDroneStates(int startIndex = 0)
		{
			for (int i = startIndex; i < _drones.Count; i++)
			{
				DroneWorkChanged?.Invoke(_drones[i]);
			}
		}

		/// <summary>LSH : 같은 시각에 완료된 드론 작업을 모두 반영하고 광맥에 작업 상태를 전달</summary>
		private void UpdateDrones()
		{
			_processingDrones = true;
			try
			{
				foreach (MiningDrone drone in _drones)
				{
					if (drone.NextWorkTime - Elapsed > TimeToleranceSeconds)
					{
						continue;
					}

					drone.Advance(RunId, OreSource);
					DroneWorkChanged?.Invoke(drone);
				}

				// 효과 종료 시각에 끝난 채굴까지 보상을 지급
				if (IsHologramActive && Elapsed >= _hologramEndTime)
				{
					EndHologram();
				}
			}
			finally
			{
				_processingDrones = false;
			}
		}

		/// <summary>LSH : 출격별 중복 보상을 걸러내고 석탄 획득 시 회복 전후 잔량을 기록</summary>
		internal bool TryRecordReward(Guid runId, Guid rewardId, OreData ore, int quantity)
		{
			if (State != DrillRunState.Drilling || RunId != runId || quantity != 1 || ore == null)
			{
				return false;
			}

			if (rewardId == Guid.Empty || !_processedRewards.Add(rewardId))
			{
				return false;
			}

			if (ore.Type == OreType.Coal)
			{
				double before = Fuel;
				_fuelEndTime = Math.Min(_fuelEndTime + ore.FuelRecovery, Elapsed + MaxFuel);
				RecoveredFuel += Fuel - before;
				_fuelHistory.Add(new FuelRecoveryRecord(rewardId, Elapsed, before, Fuel));
			}

			return true;
		}

		#endregion ===== 드론과 채굴 보상 =====

		#region ===== 출격 상태 전환 =====

		/// <summary>LSH : 현재 굴착 중인 출격에 한해 수동 귀환 요청을 처리</summary>
		internal bool TryReturn(Guid runId)
		{
			if (State != DrillRunState.Drilling || RunId != runId || _returnRequested)
			{
				return false;
			}

			_returnRequested = true;
			if (!_processingDrones)
			{
				EndRun();
			}

			return true;
		}

		internal static string GetEndReason(bool reachedGoal, double fuel)
		{
			if (reachedGoal)
			{
				return "엔딩";
			}
			return fuel <= 0d ? "연료 소진" : "수동 귀환";
		}

		/// <summary>LSH : 출격을 종료하고 미완료 드론 작업을 취소</summary>
		private void EndRun()
		{
			State = DrillRunState.Result;
			_hologramReadyTime = 0d;
			if (IsHologramActive)
			{
				EndHologram();
			}

			EndReason = GetEndReason(IsMaxDepthReached, Fuel);

			foreach (MiningDrone drone in _drones)
			{
				drone.Stop();
			}

			NotifyDroneStates();
			if (!IsMaxDepthReached && Fuel <= 0d)
			{
				FuelDepleted?.Invoke(RunId);
			}
		}

		/// <summary>LSH : 현재 출격의 굴착을 일시정지하거나 재개</summary>
		public void SetPaused(bool paused)
		{
			if (State != (paused ? DrillRunState.Drilling : DrillRunState.Paused))
			{
				return;
			}

			State = paused ? DrillRunState.Paused : DrillRunState.Drilling;
			PauseChanged?.Invoke(paused);
		}

		/// <summary>LSH : 종료한 출격에서 기지로 복귀</summary>
		public void ReturnToBase()
		{
			if (State == DrillRunState.Result)
			{
				State = DrillRunState.Base;
			}
		}

		#endregion ===== 출격 상태 전환 =====
	}
}
