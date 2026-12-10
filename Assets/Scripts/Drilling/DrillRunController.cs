using UnityEngine;

namespace MallangDriller.Drilling
{
	/// <summary>LSH : 출격 수치를 적용하고 프레임마다 굴착을 진행</summary>
	[DisallowMultipleComponent]
	public sealed class DrillRunController : MonoBehaviour
	{
		[SerializeField] private float _drillSpeed = 20f;
		[SerializeField] private float _fuelCapacity = 60f;
		[SerializeField] private StratumController _strata;
		[SerializeField, Min(0.01f)] private float _searchSeconds = 3f;
		[SerializeField, Min(0.01f)] private float _miningSeconds = 2f;
		private OreSelector _oreSelector;

		public DrillRun Run { get; } = new DrillRun();

		/// <summary>LSH : 씬에 연결된 지층으로 드론 탐지를 준비</summary>
		private void Awake()
		{
			if (_strata != null)
			{
				InitializeDrone();
			}
		}

		/// <summary>LSH : 광물 테이블과 드론 작업 시간을 연결</summary>
		private void InitializeDrone()
		{
			OreTable ores = new OreTable();
			StratumOreTable weights = new StratumOreTable();
			ores.Initialize();
			weights.Initialize();
			_oreSelector = new OreSelector(ores, weights, _strata);
			Run.Drone = new MiningDrone(_searchSeconds, _miningSeconds, SelectOre);
		}

		/// <summary>LSH : 탐지를 마친 깊이의 지층에서 광물 하나를 추첨</summary>
		private OreData SelectOre(double depth)
		{
			return _oreSelector.SelectOre(_strata.GetStratumAtDepth(depth).StratumType);
		}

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
