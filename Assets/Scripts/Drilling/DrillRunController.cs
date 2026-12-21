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

		private const int WorkTimeDecimalPlaces = 6;

		[SerializeField] private CFacilityManager _facilities;
		[SerializeField] private CRuntimeFacility_Storage _baseStorage;
		[SerializeField] private DepthController _depth;
		[SerializeField] private float _drillSpeed = 20f;
		[SerializeField] private float _fuelCapacity = 60f;
		[SerializeField] private StratumController _strata;
		[SerializeField, Min(0.01f)] private float _searchSeconds = 2f;
		[SerializeField, Min(0.01f)] private float _miningSeconds = 3f;

		private readonly OreTable _ores = new OreTable();
		private readonly Dictionary<EOre, int> _stored = new Dictionary<EOre, int>();
		private readonly Dictionary<EOre, int> _overflow = new Dictionary<EOre, int>();
		private CRuntimeFacility_Storage _storage;
		private OreSelector _oreSelector;
		private int _lastDrillingFrame;

		public DrillRun Run { get; } = new DrillRun();
		internal DrillRunLog Log { get; } = new DrillRunLog();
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

		/// <summary>LSH : 출격 시 드론 수와 탐지 / 채굴 시간을 적용</summary>
		private bool InitializeDrones(CFacilityDataStore facilities)
		{
			if (_strata.StratumDatas == null || _strata.GetStratumAtDepth(0d) == null)
			{
				return false;
			}

			int count = 1;
			float searchSeconds = _searchSeconds;
			float miningSeconds = _miningSeconds;

			if (facilities != null)
			{
				(count, searchSeconds, miningSeconds) = facilities.DroneData;
			}

			if (count < 1 || !(searchSeconds > 0f) || float.IsInfinity(searchSeconds)
				|| !(miningSeconds > 0f) || float.IsInfinity(miningSeconds))
			{
				return false;
			}

			// 시설 수치의 오차가 쌓여 마지막 채굴이 늦어지지 않도록 출격 전에 한 번만 반올림
			double searchTime = Math.Round(searchSeconds, WorkTimeDecimalPlaces);
			double miningTime = Math.Round(miningSeconds, WorkTimeDecimalPlaces);
			Run.InitializeDrones(count, searchTime, miningTime, SelectOre, OnOreMined);
			return true;
		}

		/// <summary>LSH : 탐지를 마친 깊이의 지층에서 광물 하나를 추첨</summary>
		private OreData SelectOre(double depth)
		{
			return _oreSelector.SelectOre(_strata.GetStratumAtDepth(depth).StratumType);
		}

		/// <summary>LSH : 화면 광물을 대신 표시할 때 채굴 대상과 같은 스프라이트를 조회</summary>
		internal Sprite GetOreSprite(int oreId)
		{
			return _ores.GetSpriteByOreID(oreId);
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

		/// <summary>LSH : 출격 전에 석탄을 제외한 광물별 재고가 준비됐는지 확인</summary>
		private bool IsStorageReady(CRuntimeFacility_Storage storage)
		{
			if (storage == null || !_ores.IsLoaded)
			{
				return false;
			}

			Dictionary<EOre, CStorage_Data> inventory = storage.GetStorageRuntimeData();
			if (inventory == null)
			{
				return false;
			}

			foreach (OreData ore in _ores.Map.Values)
			{
				EOre type = GetStorageOre(ore.Type);
				if (type != EOre.Coal && (!inventory.TryGetValue(type, out CStorage_Data item) || item == null))
				{
					return false;
				}
			}

			return true;
		}

		/// <summary>LSH : 창고에 광물 한 개를 전달하고 실제 수량 증가 여부를 확인</summary>
		private bool TryStoreOre(EOre ore)
		{
			if (_storage == null)
			{
				// 시설 매니저가 없는 단독 테스트에서는 출격 기록만 집계
				return true;
			}

			CStorage_Data item = _storage.GetStorageRuntimeData()[ore];
			int before = item.GetCount();
			_storage.AddOre(ore);
			return item.GetCount() > before;
		}

		/// <summary>LSH : 중복 보상을 제외하고 석탄 회복과 광물 입고 / 초과를 구분</summary>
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

			bool overflow = !TryStoreOre(storageOre);
			if (overflow)
			{
				_overflow[storageOre] = GetOverflowAmount(storageOre) + 1;
			}
			else
			{
				_stored[storageOre] = GetStoredAmount(storageOre) + 1;
				if (storageOre == EOre.Iron && _storage != null)
				{
					Log.RecordIron(Run.Elapsed);
				}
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
			if (_lastDrillingFrame != Time.frameCount)
			{
				UpdateDrilling(Time.deltaTime);
			}
		}

		/// <summary>LSH : 실제 굴착한 시간만 지층 깊이에 반영하고 출격 결과를 전달</summary>
		private void UpdateDrilling(double seconds)
		{
			if (Run.State != DrillRunState.Drilling)
			{
				return;
			}

			_lastDrillingFrame = Time.frameCount;
			Run.Advance(seconds);
			Log.RecordDepth(Run.Depth, _strata?.StratumDatas);
			UpdateDepth();

			if (Run.State == DrillRunState.Result)
			{
				FinishRun();
			}
		}

		/// <summary>LSH : 지층에 아직 반영되지 않은 깊이만큼 굴착</summary>
		private void UpdateDepth()
		{
			if (_depth == null || _depth.DrillSpeed <= 0f)
			{
				return;
			}

			_depth.AdvanceDrilling((Run.Depth - _depth.CurrentDepth) / _depth.DrillSpeed);
		}

		/// <summary>LSH : 귀환 버튼이 굴착 갱신보다 먼저 눌려도 입력 시점까지의 작업을 반영</summary>
		public bool TryReturn(Guid runId)
		{
			if (Run.State != DrillRunState.Drilling || Run.RunId != runId)
			{
				return false;
			}

			if (_lastDrillingFrame != Time.frameCount)
			{
				UpdateDrilling(Time.deltaTime);
			}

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
			Log.FinishRun(LastResult);
			_depth?.StopDrilling();
			RunEnded?.Invoke(LastResult);
		}

		/// <summary>LSH : 연결된 지하 창고로 출격하고 시설과 창고가 모두 없는 단독 테스트만 예외 처리</summary>
		public bool TryStartRun()
		{
			return _facilities == null && _baseStorage == null ? StartRun(null) : TryStartRun(_baseStorage);
		}

		/// <summary>LSH : 기지에서 전달받은 지하 창고와 현재 시설 수치로 출격</summary>
		public bool TryStartRun(CRuntimeFacility_Storage storage)
		{
			return IsStorageReady(storage) && StartRun(storage);
		}

		/// <summary>LSH : 시설 강화 수치를 적용하고 이번 출격의 입고 / 초과 기록을 초기화</summary>
		private bool StartRun(CRuntimeFacility_Storage storage)
		{
			if (Run.State != DrillRunState.Base)
			{
				return false;
			}

			CFacilityDataStore facilities = null;
			if (_facilities != null)
			{
				facilities = _facilities.GetFacilityData();
				if (facilities == null || facilities.StorageData == null)
				{
					return false;
				}
			}

			if (_oreSelector != null && !InitializeDrones(facilities))
			{
				return false;
			}

			float speed = facilities?.DrillData ?? _drillSpeed;
			float capacity = facilities?.FuelTankData ?? _fuelCapacity;
			if (!Run.TryStart(speed, capacity))
			{
				return false;
			}

			_storage = storage;
			_lastDrillingFrame = Time.frameCount;
			_stored.Clear();
			_overflow.Clear();
			Log.StartRun(speed);
			Log.RecordDepth(0d, _strata?.StratumDatas);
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
		public int CompletedCount { get; }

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
			CompletedCount = run.CompletedCount;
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
