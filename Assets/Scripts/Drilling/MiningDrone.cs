using System;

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
		internal void Advance(Guid runId, double elapsed, double speed)
		{
			while (_nextTime <= elapsed)
			{
				if (Target == null)
				{
					Target = _selectOre(DrillRun.CalculateDepth(speed, _nextTime));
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
