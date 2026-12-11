using System;
using UnityEngine;

namespace MallangDriller.Drilling
{
	/// <summary>LSH : 출격 수치를 적용하고 프레임마다 굴착을 진행</summary>
	[DisallowMultipleComponent]
	public sealed class DrillRunController : MonoBehaviour
	{
		[SerializeField] private CFacilityManager _facilities;
		[SerializeField] private DepthController _depth;
		[SerializeField] private float _drillSpeed = 20f;
		[SerializeField] private float _fuelCapacity = 60f;
		[SerializeField] private StratumController _strata;
		[SerializeField, Min(0.01f)] private float _searchSeconds = 2f;
		[SerializeField, Min(0.01f)] private float _miningSeconds = 3f;
		private OreSelector _oreSelector;

		public DrillRun Run { get; } = new DrillRun();
		public DrillRunResult LastResult { get; private set; }
		public event Action<DrillRunResult> RunEnded;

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
			UpdateDrilling(Time.deltaTime);
		}

		/// <summary>LSH : 실제 굴착한 시간만 지층 깊이에 반영하고 소진 결과를 전달</summary>
		private void UpdateDrilling(double seconds)
		{
			if (Run.State != DrillRunState.Drilling)
			{
				return;
			}

			double previousTime = Run.Elapsed;
			Run.Advance(seconds);
			_depth?.AdvanceDrilling(Run.Elapsed - previousTime);
			if (Run.State == DrillRunState.Result)
			{
				_depth?.StopDrilling();
				double previousBest = _depth != null ? _depth.HighestDepth : LastResult?.HighestDepth ?? 0d;
				LastResult = new DrillRunResult(Run.RunId, "연료 소진", Run.Elapsed, Run.Depth, Math.Max(previousBest, Run.Depth));
				RunEnded?.Invoke(LastResult);
			}
		}

		/// <summary>LSH : 설정된 드릴 속도와 연료통 용량으로 출격 요청</summary>
		public bool TryStartRun()
		{
			if (Run.State != DrillRunState.Base)
			{
				return false;
			}

			float speed = _drillSpeed;
			float capacity = _fuelCapacity;
			if (_facilities != null)
			{
				CFacilityDataStore drill = _facilities.GetFacilityData(EFacility.Drill);
				CFacilityDataStore tank = _facilities.GetFacilityData(EFacility.FuelTank);
				if (drill == null || tank == null)
				{
					return false;
				}
				speed = drill.DrillData;
				capacity = tank.FuelTankData;
				if (Run.Drone != null)
				{
					var timing = _facilities.GetFacilityData(EFacility.Drone).DroneData;
					Run.Drone.SetWorkTimes(timing.cooldown, timing.miningTime);
				}
			}
			if (!Run.TryStart(speed, capacity))
			{
				return false;
			}
			_depth?.StartExpedition(speed);
			return true;
		}
	}

	/// <summary>LSH : 출격 종료 시점의 굴착 기록</summary>
	public sealed class DrillRunResult
	{
		public Guid RunId { get; }
		public string EndReason { get; }
		public double Elapsed { get; }
		public double Depth { get; }
		public double HighestDepth { get; }

		/// <summary>LSH : 결과 화면에 전달할 종료 사유와 굴착 수치를 보관</summary>
		public DrillRunResult(Guid runId, string endReason, double elapsed, double depth, double highestDepth)
		{
			RunId = runId;
			EndReason = endReason;
			Elapsed = elapsed;
			Depth = depth;
			HighestDepth = highestDepth;
		}
	}
}
