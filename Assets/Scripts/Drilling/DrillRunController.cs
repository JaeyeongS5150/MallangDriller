using System;
using System.Collections.Generic;
using UnityEngine;

namespace MallangDriller.Drilling
{
	/// <summary>LSH : 출격 수치를 적용하고 프레임마다 굴착을 진행</summary>
	[DisallowMultipleComponent]
	public sealed class DrillRunController : MonoBehaviour
	{
		#region ===== 출격 상태 =====

		[SerializeField] private CFacilityManager _facilities;
		[SerializeField] private DepthController _depth;
		[SerializeField] private float _drillSpeed = 20f;
		[SerializeField] private float _fuelCapacity = 60f;
		[SerializeField] private StratumController _strata;
		[SerializeField, Min(0.01f)] private float _searchSeconds = 2f;
		[SerializeField, Min(0.01f)] private float _miningSeconds = 3f;

		private readonly OreTable _ores = new OreTable();
		private readonly Dictionary<EOre, int> _stored = new Dictionary<EOre, int>();
		private readonly Dictionary<EOre, int> _overflow = new Dictionary<EOre, int>();
		private IReadOnlyDictionary<EOre, int> _storageLimits;
		private OreSelector _oreSelector;

		public DrillRun Run { get; } = new DrillRun();
		internal OreData Coal => _ores.IsLoaded ? _ores.GetOreData(OreType.Coal) : null;
		public DrillRunResult LastResult { get; private set; }
		public double HighestDepth => Math.Max(Run.Depth, _depth?.HighestDepth ?? LastResult?.HighestDepth ?? 0d);
		public StratumType CurrentStratum => _strata != null && _strata.StratumDatas != null
			? _strata.GetStratumAtDepth(Run.Depth)?.StratumType ?? StratumType.Layer1
			: StratumType.Layer1;

		// 출격 ID / 보상 ID / 광물 / 이번 출격에서 한도를 초과했는지 여부
		public event Action<Guid, Guid, EOre, bool> RewardProcessed;
		public event Action<DrillRunResult> RunEnded;

		#endregion ===== 출격 상태 =====

		#region ===== 드론 탐지 / 채굴 보상 =====

		/// <summary>LSH : 씬에 연결된 지층으로 드론 탐지를 준비</summary>
		private void Awake()
		{
			if (_strata != null)
			{
				InitializeOreSelector();
			}
		}

		/// <summary>LSH : 지층별 광물 추첨에 필요한 테이블을 연결</summary>
		private void InitializeOreSelector()
		{
			StratumOreTable weights = new StratumOreTable();
			_ores.Initialize();
			weights.Initialize();
			_oreSelector = new OreSelector(_ores, weights, _strata);
		}

		/// <summary>LSH : 출격 시 드론 수와 작업 시간 및 광물별 한도를 적용</summary>
		private bool InitializeDrones()
		{
			if (_strata.StratumDatas == null || _strata.GetStratumAtDepth(0d) == null)
			{
				return false;
			}

			int count = 1;
			float searchSeconds = _searchSeconds;
			float miningSeconds = _miningSeconds;
			_storageLimits = null;

			if (_facilities != null)
			{
				CFacilityDataStore drone = _facilities.GetFacilityData(EFacility.Drone);
				CFacilityDataStore storage = _facilities.GetFacilityData(EFacility.Storage);
				if (drone == null || storage?.StorageData == null)
				{
					return false;
				}

				(count, searchSeconds, miningSeconds) = drone.DroneData;
				_storageLimits = new Dictionary<EOre, int>(storage.StorageData);
			}

			if (count < 1 || !(searchSeconds > 0f) || float.IsInfinity(searchSeconds)
				|| !(miningSeconds > 0f) || float.IsInfinity(miningSeconds))
			{
				return false;
			}

			Run.InitializeDrones(count, searchSeconds, miningSeconds, SelectOre, OnOreMined);
			return true;
		}

		/// <summary>LSH : 탐지를 마친 깊이의 지층에서 광물 하나를 추첨</summary>
		private OreData SelectOre(double depth)
		{
			return _oreSelector.SelectOre(_strata.GetStratumAtDepth(depth).StratumType);
		}

		/// <summary>LSH : 이번 출격에서 한도 안에 획득한 광물 수량을 조회</summary>
		public int GetStoredAmount(EOre ore)
		{
			return _stored.TryGetValue(ore, out int amount) ? amount : 0;
		}

		/// <summary>LSH : 이번 출격에서 한도를 초과한 광물 수량을 조회</summary>
		public int GetOverflowAmount(EOre ore)
		{
			return _overflow.TryGetValue(ore, out int amount) ? amount : 0;
		}

		/// <summary>LSH : 채굴 보상 한 건을 연료 회복 또는 출격별 광물 집계에 반영</summary>
		private void OnOreMined(Guid runId, Guid rewardId, int oreId, int quantity)
		{
			if (!_ores.Map.TryGetValue(oreId, out OreData ore))
			{
				return;
			}

			EOre storageOre = GetStorageOre(ore.Type);
			if (storageOre == EOre.None || !Run.TryRecordReward(runId, rewardId, ore, quantity))
			{
				return;
			}

			if (storageOre == EOre.Coal)
			{
				RewardProcessed?.Invoke(runId, rewardId, EOre.Coal, false);
				return;
			}

			int stored = GetStoredAmount(storageOre);
			bool overflow = _storageLimits != null &&
				(!_storageLimits.TryGetValue(storageOre, out int limit) || stored >= limit);

			if (overflow)
			{
				_overflow[storageOre] = GetOverflowAmount(storageOre) + 1;
			}
			else
			{
				_stored[storageOre] = stored + 1;
			}

			RewardProcessed?.Invoke(runId, rewardId, storageOre, overflow);
		}

		/// <summary>LSH : 광물 테이블의 종류를 창고에서 사용하는 광물로 변환</summary>
		private static EOre GetStorageOre(OreType type)
		{
			return type switch
			{
				OreType.Coal => EOre.Coal,
				OreType.Copper => EOre.Copper,
				OreType.Iron => EOre.Iron,
				OreType.Gold => EOre.Gold,
				OreType.Diamond => EOre.Diamond,
				OreType.AbyssStone => EOre.Abyssite,
				_ => EOre.None
			};
		}

		#endregion ===== 드론 탐지 / 채굴 보상 =====

		#region ===== 출격 / 굴착 처리 =====

		/// <summary>LSH : 현재 프레임의 가동 시간을 전달</summary>
		private void Update()
		{
			UpdateDrilling(Time.deltaTime);
		}

		/// <summary>LSH : 실제 굴착한 시간만 지층 깊이에 반영하고 출격 결과를 전달</summary>
		private void UpdateDrilling(double seconds)
		{
			if (Run.State != DrillRunState.Drilling)
			{
				return;
			}

			double previousTime = Run.Elapsed;
			Run.Advance(seconds);
			UpdateDepth(Run.Elapsed - previousTime);

			if (Run.State == DrillRunState.Result)
			{
				FinishRun();
			}
		}

		/// <summary>LSH : 마지막 프레임에는 지층에 남은 거리까지만 굴착</summary>
		private void UpdateDepth(double activeTime)
		{
			if (_depth == null)
			{
				return;
			}

			if (Run.IsMaxDepthReached && _depth.DrillSpeed > 0f)
			{
				activeTime = (DepthController.MaxDepth - _depth.CurrentDepth) / _depth.DrillSpeed;
			}

			_depth.AdvanceDrilling(activeTime);
		}

		/// <summary>LSH : HUD에서 받은 출격 ID로 수동 귀환을 요청</summary>
		public bool TryReturn(Guid runId)
		{
			if (!Run.TryReturn(runId))
			{
				return false;
			}

			if (Run.State == DrillRunState.Result)
			{
				FinishRun();
			}

			return true;
		}

		/// <summary>LSH : 출격별 굴착 기록과 광물 정산을 한 번만 확정해 결과 화면에 전달</summary>
		private void FinishRun()
		{
			if (LastResult?.RunId == Run.RunId)
			{
				return;
			}

			LastResult = new DrillRunResult(Run, HighestDepth, _stored, _overflow);
			_depth?.StopDrilling();
			RunEnded?.Invoke(LastResult);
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
			}

			if (_oreSelector != null && !InitializeDrones())
			{
				return false;
			}

			if (!Run.TryStart(speed, capacity))
			{
				return false;
			}

			_stored.Clear();
			_overflow.Clear();
			_depth?.StartExpedition(speed);
			Run.NotifyDroneStates();
			return true;
		}

		#endregion ===== 출격 / 굴착 처리 =====
	}

	/// <summary>LSH : 출격 종료 시점의 굴착 기록</summary>
	public sealed class DrillRunResult
	{
		private readonly Dictionary<EOre, int> _stored;
		private readonly Dictionary<EOre, int> _overflow;

		public Guid RunId { get; }
		public string EndReason { get; }
		public bool IsEnding { get; }
		public double Elapsed { get; }
		public double Depth { get; }
		public double HighestDepth { get; }
		public int CoalCount { get; }

		/// <summary>LSH : 결과 화면에 전달할 종료 사유와 굴착 수치를 보관</summary>
		public DrillRunResult(Guid runId, string endReason, double elapsed, double depth, double highestDepth)
		{
			RunId = runId;
			EndReason = endReason;
			IsEnding = depth >= DepthController.MaxDepth;
			Elapsed = elapsed;
			Depth = depth;
			HighestDepth = highestDepth;
		}

		/// <summary>LSH : 다음 출격과 분리해 종료 시점의 기록과 광물별 수량을 보관</summary>
		internal DrillRunResult(DrillRun run, double highestDepth,
			Dictionary<EOre, int> stored, Dictionary<EOre, int> overflow)
			: this(run.RunId, run.EndReason, run.Elapsed, run.Depth, highestDepth)
		{
			CoalCount = run.FuelHistory.Count;
			_stored = new Dictionary<EOre, int>(stored);
			_overflow = new Dictionary<EOre, int>(overflow);
		}

		/// <summary>LSH : 출격 종료 시 확정한 광물별 획득량 조회</summary>
		public int GetStoredAmount(EOre ore)
		{
			return _stored != null && _stored.TryGetValue(ore, out int amount) ? amount : 0;
		}

		/// <summary>LSH : 해당 출격에서 창고 한도를 초과한 수량 조회</summary>
		public int GetOverflowAmount(EOre ore)
		{
			return _overflow != null && _overflow.TryGetValue(ore, out int amount) ? amount : 0;
		}
	}
}
