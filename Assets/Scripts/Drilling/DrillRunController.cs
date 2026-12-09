using UnityEngine;

namespace MallangDriller.Drilling
{
	/// <summary>LSH : 출격 수치를 적용하고 프레임마다 굴착을 진행</summary>
	[DisallowMultipleComponent]
	public sealed class DrillRunController : MonoBehaviour
	{
		[SerializeField] private float _drillSpeed = 20f;
		[SerializeField] private float _fuelCapacity = 60f;

		public DrillRun Run { get; } = new DrillRun();

		/// <summary>LSH : 현재 프레임의 가동 시간을 전달</summary>
		private void Update()
		{
			Run.Advance(Time.deltaTime);
		}

		/// <summary>LSH : 설정된 드릴 속도와 연료통 용량으로 출격 요청</summary>
		public bool TryStartRun()
		{
			return Run.TryStart(_drillSpeed, _fuelCapacity);
		}
	}
}
