using System;

namespace MallangDriller.Drilling
{
	public enum DrillRunState
	{
		Base,
		Drilling,
		Paused,
		Result
	}

	/// <summary>LSH : 출격 상태와 가동 시간에 따른 굴착 깊이를 관리</summary>
	public sealed class DrillRun
	{
		#region ===== 출격 상태 =====

		// 프레임 시간 합산 오차를 고려해 소진 판정에 1마이크로초 여유를 둠
		private const double FuelTimeToleranceSeconds = 0.000001d;

		private double _speed;
		public DrillRunState State { get; private set; }
		public Guid RunId { get; private set; }
		public MiningDrone Drone { get; internal set; }
		public double Elapsed { get; private set; }
		public double Depth => _speed * Elapsed;
		public double MaxFuel { get; private set; }
		public double Fuel => Math.Max(0d, MaxFuel - Elapsed);
		public event Action<Guid> FuelDepleted;

		#endregion ===== 출격 상태 =====

		#region ===== 굴착 처리 =====

		/// <summary>LSH : 기지에서 새 출격을 시작하고 시간과 연료를 초기화</summary>
		public bool TryStart(double speed, double fuelCapacity)
		{
			if (State != DrillRunState.Base || !(speed > 0d) || double.IsInfinity(speed)
				|| !(fuelCapacity > 0d) || double.IsInfinity(fuelCapacity))
			{
				return false;
			}

			RunId = Guid.NewGuid();
			_speed = speed;
			MaxFuel = fuelCapacity;
			Elapsed = 0d;
			Drone?.StartSearch();
			State = DrillRunState.Drilling;
			return true;
		}

		/// <summary>LSH : 굴착 중 실제 가동한 시간을 반영</summary>
		public void Advance(double seconds)
		{
			if (State != DrillRunState.Drilling || !(seconds > 0d) || double.IsInfinity(seconds))
			{
				return;
			}

			double nextTime = Elapsed + seconds;
			double remainingSeconds = MaxFuel - nextTime;
			bool depleted = remainingSeconds <= FuelTimeToleranceSeconds;
			Elapsed = depleted ? MaxFuel : nextTime;
			Drone?.Advance(RunId, Elapsed, _speed);
			if (depleted)
			{
				Drone?.Stop();
				State = DrillRunState.Result;
				FuelDepleted?.Invoke(RunId);
			}
		}

		/// <summary>LSH : 현재 출격의 굴착을 일시정지하거나 재개</summary>
		public void SetPaused(bool paused)
		{
			if (paused && State == DrillRunState.Drilling)
			{
				State = DrillRunState.Paused;
			}
			else if (!paused && State == DrillRunState.Paused)
			{
				State = DrillRunState.Drilling;
			}
		}

		/// <summary>LSH : 종료한 출격에서 기지로 복귀</summary>
		public void ReturnToBase()
		{
			if (State == DrillRunState.Result)
			{
				State = DrillRunState.Base;
			}
		}

		#endregion ===== 굴착 처리 =====
	}
}
