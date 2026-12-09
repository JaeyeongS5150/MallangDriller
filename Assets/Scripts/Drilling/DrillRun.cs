using System;

namespace MallangDriller.Drilling
{
	public enum DrillRunState
	{
		Base,
		Drilling,
		Paused
	}

	/// <summary>LSH : 출격 상태와 가동 시간에 따른 굴착 깊이를 관리</summary>
	public sealed class DrillRun
	{
		#region ===== 출격 상태 =====

		private double _speed;
		public DrillRunState State { get; private set; }
		public Guid RunId { get; private set; }
		public double Elapsed { get; private set; }
		public double Depth => _speed * Elapsed;
		public double MaxFuel { get; private set; }
		public double Fuel => MaxFuel;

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

			Elapsed += seconds;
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

		#endregion ===== 굴착 처리 =====
	}
}
