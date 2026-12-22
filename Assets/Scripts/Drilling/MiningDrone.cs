using System;
using System.Collections.Generic;
using UnityEngine;

namespace MallangDriller.Drilling
{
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
		private readonly Func<double, OreData> _selectOre;
		private double _nextTime;

		private double SearchDuration => _searchSeconds / _searchSpeed;
		internal double NextWorkTime => _nextTime;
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
			[SerializeField] private int _oreId;
			[SerializeField] private int _lastOreId;
			[SerializeField] private int _completedCount;
			[SerializeField] private double _remaining;
			[SerializeField] private double _searchSeconds;
			[SerializeField] private double _miningSeconds;

			internal WorkData(MiningDrone drone, double elapsed)
			{
				_state = drone.State;
				_oreId = drone.Target?.ID ?? NoOre;
				_lastOreId = drone.LastMined?.ID ?? NoOre;
				_completedCount = drone.CompletedCount;
				_remaining = _state == DroneState.Stopped ? 0d : drone.NextWorkTime - elapsed;
				_searchSeconds = drone._searchSeconds;
				_miningSeconds = drone._miningSeconds;
			}

			/// <summary>LSH : 채굴 중이던 광물은 다시 추첨하지 않고 같은 대상으로 작업을 재개</summary>
			internal MiningDrone Restore(int number, double elapsed, bool isHologram, double searchSpeed,
				IReadOnlyDictionary<int, OreData> ores, Func<double, OreData> selectOre)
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

				return new MiningDrone(_searchSeconds, _miningSeconds, selectOre, number)
				{
					IsHologram = isHologram,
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

		/// <summary>LSH : 드론의 작업 시간과 탐지 깊이별 광물 조회를 연결</summary>
		public MiningDrone(double searchSeconds, double miningSeconds, Func<double, OreData> selectOre, int number = 1)
		{
			Number = number;
			_selectOre = selectOre ?? throw new ArgumentNullException(nameof(selectOre));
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

		/// <summary>LSH : 원본의 작업 시간과 광물 추첨 방식만 복사해 새 드론을 생성</summary>
		internal MiningDrone CreateHologram(int number)
		{
			return new MiningDrone(_searchSeconds, _miningSeconds, _selectOre, number)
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
			State = DroneState.Searching;
			Target = null;
			LastMined = null;
			LastRewardId = Guid.Empty;
			CompletedCount = 0;
			_nextTime = elapsed + SearchDuration;
		}

		/// <summary>LSH : 굴착 가동 시간을 기준으로 현재 탐지 / 채굴 진행률을 계산</summary>
		internal double GetWorkProgress(double elapsed)
		{
			double duration = State == DroneState.Mining ? _miningSeconds : SearchDuration;
			return 1d - (_nextTime - elapsed) / duration;
		}

		/// <summary>LSH : 가동 시간 안에 끝난 탐지와 채굴을 발생 순서대로 처리</summary>
		internal void Advance(Guid runId, double elapsed, double speed, double startDepth)
		{
			while (_nextTime <= elapsed)
			{
				if (Target == null)
				{
					Target = _selectOre(startDepth + DrillRun.CalculateDepth(speed, _nextTime));
					State = DroneState.Mining;
					_nextTime += _miningSeconds;
				}
				else
				{
					LastMined = Target;
					Target = null;
					State = DroneState.Searching;
					CompletedCount++;
					_nextTime += SearchDuration;
					LastRewardId = Guid.NewGuid();
					OreMined?.Invoke(runId, LastRewardId, LastMined.ID, 1);
				}
			}
		}

		/// <summary>LSH : 출격 종료 시 미완료 채굴 대상을 해제</summary>
		internal void Stop()
		{
			State = DroneState.Stopped;
			Target = null;
		}
	}
}
