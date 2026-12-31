using System;
using System.Collections.Generic;
using UnityEngine;

namespace MallangDriller.Drilling
{
	/// <summary>LSH : 화면에 있는 광물을 예약하고 같은 드론의 채굴 완료를 확인</summary>
	internal interface IDroneOreSource
	{
		OreData ReserveOre(int number);
		bool TryCollectOre(int number, OreData expected);
	}

	public enum DroneState
	{
		Stopped,
		Searching,
		Mining
	}

	/// <summary>LSH : 드론 한 대의 탐지와 채굴 완료 시점을 관리</summary>
	public sealed class MiningDrone
	{
		private double _searchSeconds;
		private double _searchSpeed = 1d;
		private double _miningSeconds;
		private double _nextTime;
		private double? _pendingMiningSeconds;

		private double SearchDuration => _searchSeconds / _searchSpeed;
		internal bool IsFirstSearch { get; private set; }
		internal bool WaitingForOre => _pendingMiningSeconds.HasValue;
		internal double NextWorkTime => WaitingForOre ? double.PositiveInfinity : _nextTime;
		internal Guid LastRewardId { get; private set; }
		public int Number { get; }
		public bool IsHologram { get; private set; }
		public DroneState State { get; private set; }
		public OreData Target { get; private set; }
		public OreData LastMined { get; private set; }
		public int CompletedCount { get; private set; }

		// 출격 ID / 보상 ID / 광물 ID / 수량
		public event Action<Guid, Guid, int, int> OreMined;

		#region ===== 작업 저장 / 복원 =====

		/// <summary>LSH : 광물은 테이블 ID로 보관하고 작업 시간은 저장 시점에 남은 초로 계산</summary>
		[Serializable]
		internal sealed class WorkData
		{
			// 석탄 ID가 0이라 대상이 없을 때는 -1로 구분
			private const int NoOre = -1;

			[SerializeField] private DroneState _state;
			[SerializeField] private bool _isFirstSearch;
			[SerializeField] private int _oreId;
			[SerializeField] private int _lastOreId;
			[SerializeField] private int _completedCount;
			[SerializeField] private double _remaining;
			[SerializeField] private double _searchSeconds;
			[SerializeField] private double _miningSeconds;

			private WorkData() { }

			internal WorkData(MiningDrone drone, double elapsed)
			{
				_state = drone.State;
				_isFirstSearch = drone.IsFirstSearch;
				_oreId = drone.Target?.ID ?? NoOre;
				_lastOreId = drone.LastMined?.ID ?? NoOre;
				_completedCount = drone.CompletedCount;
				_remaining = _state == DroneState.Stopped ? 0d : drone.GetRemainingTime(elapsed);
				_searchSeconds = drone._searchSeconds;
				_miningSeconds = drone._miningSeconds;
			}

			/// <summary>LSH : 채굴 중이던 광물 종류를 복원하고 화면에서 다시 예약할 때 사용</summary>
			internal MiningDrone Restore(int number, double elapsed, bool isHologram, double searchSpeed,
				IReadOnlyDictionary<int, OreData> ores)
			{
				if (!(_searchSeconds > 0d && _searchSeconds < double.PositiveInfinity)
					|| !(_miningSeconds > 0d && _miningSeconds < double.PositiveInfinity) || _completedCount < 0)
				{
					return null;
				}

				OreData target = null;
				OreData lastMined = null;
				if (_state == DroneState.Mining)
				{
					if (!ores.TryGetValue(_oreId, out target))
					{
						return null;
					}
				}
				else if ((_state != DroneState.Searching && _state != DroneState.Stopped) || _oreId != NoOre)
				{
					return null;
				}

				if ((_completedCount == 0) != (_lastOreId == NoOre)
					|| (_lastOreId != NoOre && !ores.TryGetValue(_lastOreId, out lastMined)))
				{
					return null;
				}

				double duration = target == null ? _searchSeconds / searchSpeed : _miningSeconds;
				if (_state == DroneState.Stopped && _remaining != 0d)
				{
					return null;
				}
				if (_state != DroneState.Stopped && !(elapsed + _remaining > elapsed
					&& _remaining <= duration + DrillRun.TimeToleranceSeconds))
				{
					return null;
				}

				return new MiningDrone(_searchSeconds, _miningSeconds, number)
				{
					IsHologram = isHologram,
					IsFirstSearch = _state == DroneState.Searching && _isFirstSearch,
					State = _state,
					Target = target,
					LastMined = lastMined,
					CompletedCount = _completedCount,
					_searchSpeed = searchSpeed,
					_nextTime = elapsed + _remaining
				};
			}
		}

		#endregion ===== 작업 저장 / 복원 =====

		/// <summary>LSH : 드론의 작업 시간과 번호를 설정</summary>
		public MiningDrone(double searchSeconds, double miningSeconds, int number = 1)
		{
			Number = number;
			SetWorkTimes(searchSeconds, miningSeconds);
		}

		/// <summary>LSH : 출격에 사용할 탐지 시간과 채굴 시간을 설정</summary>
		internal void SetWorkTimes(double searchSeconds, double miningSeconds)
		{
			if (!(searchSeconds > 0d) || double.IsInfinity(searchSeconds))
			{
				throw new ArgumentOutOfRangeException(nameof(searchSeconds));
			}
			if (!(miningSeconds > 0d) || double.IsInfinity(miningSeconds))
			{
				throw new ArgumentOutOfRangeException(nameof(miningSeconds));
			}
			_searchSeconds = searchSeconds;
			_miningSeconds = miningSeconds;
		}

		/// <summary>LSH : 원본의 작업 시간으로 홀로그램 드론을 생성</summary>
		internal MiningDrone CreateHologram(int number)
		{
			return new MiningDrone(_searchSeconds, _miningSeconds, number)
			{
				IsHologram = true
			};
		}

		/// <summary>LSH : 현재 탐지 진행률을 유지하면서 탐지 속도만 변경</summary>
		internal void SetSearchSpeed(double elapsed, double speed)
		{
			if (State == DroneState.Searching)
			{
				double remaining = (_nextTime - elapsed) * _searchSpeed;
				_nextTime = elapsed + remaining / speed;
			}

			_searchSpeed = speed;
		}

		/// <summary>LSH : 작업 기록을 비우고 드론 투입 시점부터 첫 탐지를 시작</summary>
		internal void StartSearch(double elapsed = 0d)
		{
			LastMined = null;
			CompletedCount = 0;
			ResumeSearch(elapsed);
			IsFirstSearch = true;
		}

		/// <summary>LSH : 저장한 종류의 광물을 다시 예약할 때까지 해당 드론의 남은 채굴 시간 보존</summary>
		internal void WaitForOre(double elapsed)
		{
			_pendingMiningSeconds ??= _nextTime - elapsed;
		}

		internal void ResumeMining(double elapsed)
		{
			if (_pendingMiningSeconds.HasValue)
			{
				_nextTime = elapsed + _pendingMiningSeconds.Value;
				_pendingMiningSeconds = null;
			}
		}

		internal double GetRemainingTime(double elapsed) => _pendingMiningSeconds ?? (_nextTime - elapsed);

		/// <summary>LSH : 굴착 가동 시간을 기준으로 현재 탐지 / 채굴 진행률을 계산</summary>
		internal double GetWorkProgress(double elapsed)
		{
			double duration = State == DroneState.Mining ? _miningSeconds : SearchDuration;
			return 1d - GetRemainingTime(elapsed) / duration;
		}

		/// <summary>LSH : 누적 기록을 유지하고 다음 탐지 시각을 예약</summary>
		internal void ResumeSearch(double elapsed)
		{
			_pendingMiningSeconds = null;
			Target = null;
			State = DroneState.Searching;
			LastRewardId = Guid.Empty;
			_nextTime = elapsed + SearchDuration;
		}

		/// <summary>LSH : 실물 광물을 예약한 경우에만 채굴하고 회수에 성공해야 보상을 지급</summary>
		internal void Advance(Guid runId, IDroneOreSource source)
		{
			if (State == DroneState.Searching)
			{
				IsFirstSearch = false;
				Target = source?.ReserveOre(Number);
				if (Target == null)
				{
					ResumeSearch(_nextTime);
					return;
				}

				State = DroneState.Mining;
				_nextTime += _miningSeconds;
				return;
			}

			OreData ore = Target;
			bool collected = ore != null && source != null && source.TryCollectOre(Number, ore);
			ResumeSearch(_nextTime);
			if (!collected)
			{
				return;
			}

			LastMined = ore;
			CompletedCount++;
			LastRewardId = Guid.NewGuid();
			OreMined?.Invoke(runId, LastRewardId, ore.ID, 1);
		}

		/// <summary>LSH : 출격 종료 시 미완료 채굴 대상을 해제</summary>
		internal void Stop()
		{
			IsFirstSearch = false;
			_pendingMiningSeconds = null;
			State = DroneState.Stopped;
			Target = null;
		}
	}
}
