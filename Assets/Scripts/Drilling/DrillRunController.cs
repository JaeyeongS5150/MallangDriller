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

        [Header("연료 부족 경고")]
        [SerializeField, Range(0.01f, 1f)] private float _fuelLowThreshold = 0.2f;

        private bool _hasFuelLowWarning;

        private readonly OreTable _ores = new OreTable();
		private readonly Dictionary<EOre, int> _stored = new Dictionary<EOre, int>();
		private readonly Dictionary<EOre, int> _overflow = new Dictionary<EOre, int>();
		private CRuntimeFacility_Storage _storage;
		private int _lastDrillingFrame;
		private double _previousBest;
		private readonly DrillStartZones _startZones = new DrillStartZones();
        private readonly Dictionary<MiningDrone, DroneState> _previousDroneStates = new Dictionary<MiningDrone, DroneState>();

        public DrillRun Run { get; } = new DrillRun();
		internal DrillRunLog Log { get; } = new DrillRunLog();
		internal OreData Coal => _ores.IsLoaded ? _ores.GetOreData(OreType.Coal) : null;
		public DrillRunResult LastResult { get; private set; }
		internal double HighestDepthAtStart { get; private set; }
		public double HighestDepth => Math.Max(Math.Max(_previousBest, _depth?.HighestDepth ?? 0d),
			Run.State == DrillRunState.Dashing ? 0d : Run.Depth);
		public bool HologramUnlocked { get; private set; }
		public int SelectedZone { get; private set; } = 1;
		public IReadOnlyList<int> AvailableStartZones => _startZones.Available;
		public string AvailableDashQuest => _startZones.GetNextQuest(HighestDepth);

		public StratumType CurrentStratum => _strata != null && _strata.StratumDatas != null
			? _strata.GetStratumAtDepth(Run.Depth)?.StratumType ?? StratumType.Layer1
			: StratumType.Layer1;

		// 출격 ID / 보상 ID / 광물 / 이번 출격에서 한도를 초과했는지 여부
		public event Action<Guid, Guid, EOre, bool> RewardProcessed;
		public event Action<DrillRunResult> RunEnded;
		public event Action RunRestored;
		public event Action DashFinished;
		public event Action<string> DashQuestAvailable;
		public event Action ProgressChanged;

		#endregion ===== 출격 상태 =====

		#region ===== 기지 해금 기록 =====

		public int GetStartDepth(int zone) => DrillStartZones.GetDepth(zone);

		/// <summary>LSH : 기지에서만 해금된 출발 구역을 선택</summary>
		public bool TrySelectStartZone(int zone)
		{
			if (Run.State != DrillRunState.Base || !_startZones.CanSelect(zone))
			{
				return false;
			}
			SelectedZone = zone;
			return true;
		}

		/// <summary>LSH : 퀘스트 완료 통지 한 건을 해금 상태에 반영</summary>
		public bool TryCompleteQuest(string questId)
		{
			if (questId == "AS02" && !HologramUnlocked)
			{
				SetHologramUnlocked(true);
				return true;
			}
			if (!_startZones.TryUnlock(questId, HighestDepth))
			{
				return false;
			}

			ProgressChanged?.Invoke();
			string next = AvailableDashQuest;
			if (next != null)
			{
				DashQuestAvailable?.Invoke(next);
			}
			return true;
		}

		internal void SetHologramUnlocked(bool unlocked)
		{
			if (HologramUnlocked != unlocked)
			{
				HologramUnlocked = unlocked;
				ProgressChanged?.Invoke();
			}
		}

		public DrillProgress CreateProgressData()
		{
			return new DrillProgress(HighestDepth, AvailableStartZones.Count, HologramUnlocked, Log.Completed);
		}

		public bool TryRestoreProgress(DrillProgress progress)
		{
			if (Run.State != DrillRunState.Base || !DrillStartZones.CanRestore(progress))
			{
				return false;
			}
			MergeProgress(progress);
			Log.RestoreCompleted(progress.CompletedLog);
			_depth?.RestoreHighestDepth(HighestDepth);
			return true;
		}

		private void MergeProgress(DrillProgress progress)
		{
			_previousBest = Math.Max(HighestDepth, progress.HighestDepth);
			HologramUnlocked |= progress.HologramUnlocked;
			_startZones.Restore(progress.LastZone);
		}

		#endregion ===== 기지 해금 기록 =====

		#region ===== 드론 탐지 / 채굴 보상 =====

		/// <summary>LSH : 굴착 일시정지를 화면에 연결하고 광물 보상 테이블을 준비</summary>
		private void Awake()
		{
			if (_depth != null)
			{
				Run.PauseChanged += _depth.SetPaused;
			}

            Run.PauseChanged += HandleDrillSoundPaused;
            Run.DroneWorkChanged += HandleDroneWorkChanged;
            Run.FuelDepleted += HandleFuelDepleted;

            if (_strata != null)
			{
				_ores.Initialize();
			}
		}

		private void OnDestroy()
		{
			if (_depth != null)
			{
				Run.PauseChanged -= _depth.SetPaused;
			}

            Run.PauseChanged -= HandleDrillSoundPaused;
            Run.DroneWorkChanged -= HandleDroneWorkChanged;
            Run.FuelDepleted -= HandleFuelDepleted;
        }

		/// <summary>LSH : 출격 시 드론 수와 탐지 / 채굴 시간을 적용</summary>
		private bool InitializeDrones(CFacilityDataStore facilities, int startDepth, int? previewDroneCount)
		{
			if (_strata.StratumDatas == null || _strata.GetStratumAtDepth(startDepth) == null)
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

			count = previewDroneCount ?? count;
			if (count < 1 || !(searchSeconds > 0f) || float.IsInfinity(searchSeconds)
				|| !(miningSeconds > 0f) || float.IsInfinity(miningSeconds))
			{
				return false;
			}

			// 시설 수치의 오차가 쌓여 마지막 채굴이 늦어지지 않도록 출격 전에 한 번만 반올림
			double searchTime = Math.Round(searchSeconds, WorkTimeDecimalPlaces);
			double miningTime = Math.Round(miningSeconds, WorkTimeDecimalPlaces);
			Run.InitializeDrones(count, searchTime, miningTime, OnOreMined);
			return true;
		}

		/// <summary>LSH : 이번 출격에서 한도 안에 획득한 광물 수량을 조회</summary>
		public int GetStoredAmount(EOre ore)
		{
			return _stored.TryGetValue(ore, out int amount) ? amount : 0;
		}

        /// <summary>SJY : 이번 출격의 광물별 최대 보관 수량을 조회</summary>
        public int GetStoredMaximum(EOre ore)
        {
            if (_storage == null)
            {
                return 0;
            }

            if (_storage.GetStorageRuntimeData().TryGetValue(ore, out CStorage_Data data) && data != null)
            {
                return data.GetMaximum();
            }

            return 0;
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
                if (AudioManager.HasInstance)
                {
                    AudioManager.Instance.PlayOreGain();
                }

                RewardProcessed?.Invoke(runId, rewardId, EOre.Coal, false);
				return;
			}

			bool overflow = !TryStoreOre(storageOre);
			if (overflow)
			{
				_overflow[storageOre] = GetOverflowAmount(storageOre) + 1;

                if (AudioManager.HasInstance)
                {
                    AudioManager.Instance.PlayStorageFull();
                }
            }
			else
			{
				_stored[storageOre] = GetStoredAmount(storageOre) + 1;
				if (storageOre == EOre.Iron && _storage != null)
				{
					Log.RecordIron(Run.Elapsed);
				}

                if (AudioManager.HasInstance)
                {
                    AudioManager.Instance.PlayOreGain();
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
				OreType.Abyssite => EOre.Abyssite,
				_ => EOre.None
			};
		}

        /// <summary>SJY : 드론 상태 변경에 따른 효과음 재생</summary>
        private void HandleDroneWorkChanged(MiningDrone drone)
        {
            if (drone == null)
            {
                return;
            }

            DroneState currentState = drone.State;

            if (!_previousDroneStates.TryGetValue(drone, out DroneState previousState))
            {
                previousState = DroneState.Stopped;
            }

            if (currentState == DroneState.Stopped)
            {
                _previousDroneStates.Remove(drone);
                return;
            }

            _previousDroneStates[drone] = currentState;

            if (previousState == currentState || Run.State != DrillRunState.Drilling || !AudioManager.HasInstance)
            {
                return;
            }

            if (previousState == DroneState.Stopped && currentState == DroneState.Searching)
            {
                AudioManager.Instance.PlayDroneLaunch();
            }
            else if (previousState == DroneState.Searching && currentState == DroneState.Mining)
            {
                AudioManager.Instance.PlayDroneMining();
            }
        }

        #endregion ===== 드론 탐지 / 채굴 보상 =====

        #region ===== 출격 저장 / 이어하기 =====

        /// <summary>LSH : 같은 시각에 완료된 드론 보상을 모두 처리한 뒤 저장 가능</summary>
        public DrillRunSaveData CreateSaveData()
		{
			if (!Run.CanSave || (Run.State == DrillRunState.Result && LastResult?.RunId != Run.RunId))
			{
				return null;
			}
			return new DrillRunSaveData(this, _storage);
		}

		/// <summary>LSH : 기지에서 새 출격을 만들지 않고 저장된 출격을 이어서 진행</summary>
		public bool TryRestoreRun(DrillRunSaveData data)
		{
			return TryRestoreRun(data, _baseStorage);
		}

		/// <summary>LSH : 같은 시점에 복원된 지하 창고를 연결하고 저장된 깊이로 지층을 갱신</summary>
		public bool TryRestoreRun(DrillRunSaveData data, CRuntimeFacility_Storage storage)
		{
			if (data == null || Run.State != DrillRunState.Base)
			{
				return false;
			}

			int zone = DrillStartZones.FindZone(data.StartDepth);
			if (!DrillStartZones.CanRestore(data.Progress) || !data.IsValid(zone, Coal))
			{
				return false;
			}

			if ((storage != null || _facilities != null || _baseStorage != null) && !IsStorageReady(storage))
			{
				return false;
			}

			if (_strata != null && data.Drones.Count == 0)
			{
				return false;
			}

			if (data.Drones.Count > 0 && (_strata == null || _strata.StratumDatas == null
				|| _strata.GetStratumAtDepth(data.Depth) == null))
			{
				return false;
			}

			if (!data.MatchesStorage(storage) || !Run.TryRestore(data, _ores.Map, OnOreMined))
			{
				return false;
			}

			_storage = storage;
			_lastDrillingFrame = Time.frameCount;
			HighestDepthAtStart = data.HighestDepthAtStart;
			data.RestoreStorage(storage);
			data.RestoreOreCounts(_stored, _overflow);
			Log.RestoreRun(data);
			MergeProgress(data.Progress);
			SelectedZone = zone;
			bool result = Run.State == DrillRunState.Result;
			LastResult = result ? new DrillRunResult(Run, data.HighestDepth, _stored, _overflow) : null;
			_depth?.RestoreExpedition((float)Run.Speed, Run.Depth, HighestDepth,
				active: !result, dashing: Run.State == DrillRunState.Dashing, paused: Run.State == DrillRunState.Paused);
            _hasFuelLowWarning = Run.MaxFuel > 0d && Run.Fuel / Run.MaxFuel <= _fuelLowThreshold;
            RestoreDroneSoundStates();
            Run.NotifyDroneStates();

            if (AudioManager.HasInstance)
            {
                if (Run.State == DrillRunState.Drilling)
                {
                    AudioManager.Instance.PlayDrillLoop();
                }
                else if (Run.State == DrillRunState.Paused)
                {
                    AudioManager.Instance.PlayDrillLoop();
                    AudioManager.Instance.PauseLoopSFX();
                }
            }

            RunRestored?.Invoke();
			return true;
		}

		#endregion ===== 출격 저장 / 이어하기 =====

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
			bool dashing = Run.State == DrillRunState.Dashing;
			if (!dashing && Run.State != DrillRunState.Drilling)
			{
				return;
			}

			_lastDrillingFrame = Time.frameCount;
			bool belowDashThreshold = HighestDepth < DrillStartZones.DashQuestDepth;
			Run.Advance(seconds);
			if (dashing)
			{
				_depth?.UpdateDash(Run.Depth, Run.State == DrillRunState.Drilling);
				if (Run.State == DrillRunState.Dashing)
				{
					return;
				}

                if (Run.State == DrillRunState.Drilling && AudioManager.HasInstance)
                {
                    AudioManager.Instance.PlayDrillStart();
                }

                Run.NotifyDroneStates();
				DashFinished?.Invoke();
			}
			else
			{
				UpdateDepth();
			}

			Log.RecordDepth(Run.Depth, _strata?.StratumDatas);
			if (belowDashThreshold && HighestDepth >= DrillStartZones.DashQuestDepth)
			{
				ProgressChanged?.Invoke();
				DashQuestAvailable?.Invoke(AvailableDashQuest);
			}

            CheckFuelLow();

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

			_previousBest = HighestDepth;
			LastResult = new DrillRunResult(Run, HighestDepth, _stored, _overflow);
			Log.FinishRun(LastResult);
			_depth?.StopDrilling();

            if (AudioManager.HasInstance)
            {
                AudioManager.Instance.PlayDrillStop();
            }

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

		/// <summary>LSH : 시설에 반영하지 않고 검수 출격 동안만 굴착 속도나 드론 수 변경</summary>
		internal bool TryStartPreview(float? speed = null, int? droneCount = null)
		{
			return IsStorageReady(_baseStorage) && StartRun(_baseStorage, speed, droneCount);
		}

		/// <summary>LSH : 시설 강화 수치를 적용하고 이번 출격의 입고 / 초과 기록을 초기화</summary>
		private bool StartRun(CRuntimeFacility_Storage storage, float? previewSpeed = null, int? previewDroneCount = null)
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

			int startDepth = GetStartDepth(SelectedZone);
			if (startDepth < 0 || startDepth >= DepthController.MaxDepth)
			{
				return false;
			}
			if (_strata != null && !InitializeDrones(facilities, startDepth, previewDroneCount))
			{
				return false;
			}

			float speed = previewSpeed ?? facilities?.DrillData ?? _drillSpeed;
			float capacity = facilities?.FuelTankData ?? _fuelCapacity;
			_previousBest = HighestDepth;
			HighestDepthAtStart = _previousBest;
			if (!Run.TryStart(speed, capacity, startDepth))
			{
				return false;
			}

			_storage = storage;
			_lastDrillingFrame = Time.frameCount;
			_stored.Clear();
			_overflow.Clear();
			_previousDroneStates.Clear();
            _hasFuelLowWarning = false;
            LastResult = null;
			Log.StartRun(speed, Run.StartDepth);
			if (Run.State == DrillRunState.Drilling)
			{
				Log.RecordDepth(0d, _strata?.StratumDatas);
			}
			_depth?.StartExpedition(speed, Run.State == DrillRunState.Dashing);

            if (Run.State == DrillRunState.Drilling && AudioManager.HasInstance)
            {
                AudioManager.Instance.PlayDrillStart();
            }

            Run.NotifyDroneStates();
			return true;
		}

        #endregion ===== 출격 / 굴착 처리 =====

        /// <summary>SJY : 굴착 일시정지 상태에 따른 반복 효과음 제어</summary>
        private void HandleDrillSoundPaused(bool isPaused)
        {
            if (!AudioManager.HasInstance)
            {
                return;
            }

            if (isPaused)
            {
                AudioManager.Instance.PauseLoopSFX();
            }
            else if (Run.State == DrillRunState.Drilling)
            {
                AudioManager.Instance.ResumeLoopSFX();
            }
        }

        /// <summary>SJY : 복원된 드론의 현재 상태를 효과음 기록에 반영</summary>
        private void RestoreDroneSoundStates()
        {
            _previousDroneStates.Clear();

            foreach (MiningDrone drone in Run.Drones)
            {
                if (drone.State != DroneState.Stopped)
                {
                    _previousDroneStates[drone] = drone.State;
                }
            }
        }

        /// <summary>SJY : 잔여 연료 비율에 따른 연료 부족 경고</summary>
        private void CheckFuelLow()
        {
            if (Run.State != DrillRunState.Drilling || Run.MaxFuel <= 0d || Run.Fuel <= 0d)
            {
                return;
            }

            double fuelRatio = Run.Fuel / Run.MaxFuel;

            if (fuelRatio > _fuelLowThreshold)
            {
                _hasFuelLowWarning = false;
                return;
            }

            if (_hasFuelLowWarning)
            {
                return;
            }

            _hasFuelLowWarning = true;

            if (AudioManager.HasInstance)
            {
                AudioManager.Instance.PlayFuelLow();
            }
        }

        /// <summary>SJY : 연료 소진 시 효과음 재생</summary>
        private void HandleFuelDepleted(Guid runId)
        {
            if (AudioManager.HasInstance)
            {
                AudioManager.Instance.PlayFuelEmpty();
            }
        }
    }
}
