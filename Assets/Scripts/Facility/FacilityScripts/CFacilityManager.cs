using System;
using System.Collections.Generic;
using UnityEngine;

#region 인터페이스

/// <summary>
/// BSU : T1 = 체크용 데이터 T2 = 받을 데이터
/// </summary>
/// <typeparam name="T1"></typeparam>
/// <typeparam name="T2"></typeparam>
public interface IFacilityLevelData<T1, T2>
{
    /// <summary>
    /// BSU : 입력하는 데이터를 기준으로 레벨 데이터를 검증함
    /// </summary>
    /// <param name="data"></param>
    /// <returns></returns>
    public bool CheckFacilityData(T1 data);

    /// <summary>
    /// BSU : 레벨을 기준으로 데이터를 뱉어냄
    /// </summary>
    /// <param name="level"></param>
    /// <returns></returns>
    public T2 ReturnFacilityData(int level);
}

/// <summary>
/// BSU : T = 반환할 데이터
/// </summary>
/// <typeparam name="T"></typeparam>
public interface IFacilityLevelDataSO<T>
{
    /// <summary>
    /// BSU : 레벨을 입력하면 해당하는 레벨의 시설 데이터를 뱉어냄
    /// </summary>
    /// <param name="level"></param>
    /// <returns></returns>
    public T GetFacilityLevelData(int level);
}

#endregion

#region enum

public enum EFacility
{
    None,
    Drill,
    FuelTank,
    Storage,
    Drone,
    Exchange
}

#endregion

public class CFacilityManager : MonoBehaviour
{
    #region 인스펙터

    [Header("기본 정보 : 최대 레벨, 업그레이드 비용 테이블, 골드 관리자")]
    [SerializeField] private int _maxLevel = 15;
    [SerializeField] private CFacility_UpgradeCostTable _costTable;
    [SerializeField] private CGoldManager _goldManager;
    [SerializeField] private CFacilityUIManager _UIManager;

    [Header("시설의 UI 데이터 넣기")]
    [SerializeField] private CRuntimeFacility_Storage _storage;
    [SerializeField] private CRuntimeFacility_Exchange _exchange;

    #endregion

    #region 내부변수

    private CFacilityDataStore _data;

    private CFacility_Drill_LevelDataSO _drillLevelData;
    private CFacility_FuelTank_LevelDataSO _fuelTankLevelData;
    private CFacility_Storage_LevelDataSO _storageLevelData;
    private CFacility_Drone_LevelDataSO _droneLevelData;
    private CFacility_Exchange_LevelDataSO _exchangeLevelData;

    private int _drillLevel = 1;
    private int _fuelTankLevel = 1;
    private int _storageLevel = 1;
    private int _droneLevel = 1;
    private int _exchangeLevel = 1;

    private bool _isInitialized;
    private Dictionary<EFacility, FacilityUpgradeHandler> _upgradeHandlers;

    private sealed class FacilityUpgradeHandler
    {
        public string Label;
        public Func<int> GetLevel;
        public Action<int> SetLevel;
        public Action ApplyLevelDataToStore;
        public Action OnAfterUpgrade;
    }

    #endregion

    #region 이벤트 & 프로퍼티

    public event Action<EFacility> OnFacilityChanged;

    public CFacilityDataStore Data => _data;

    #endregion

    private void Awake()
    {
        EnsureInitialized();
    }

    /// <summary>
    /// BSU : 씬 초기화 매니저 또는 UI 매니저 연동용 진입점
    /// </summary>
    public void EnsureInitialized()
    {
        if (_isInitialized)
        {
            return;
        }

        LoadFacilityLevelData();

        // BSU TODO : 세이브/로드 시스템이 만들어지면 연동해서 초기화 시점이나 구조를 변경해야 함
        Initialize();
    }

    private void LoadFacilityLevelData()
    {
        _drillLevelData = Resources.Load<CFacility_Drill_LevelDataSO>("SO/Facility_LevelDataSO/Facility_Drill_LevelDataSO");
        _fuelTankLevelData = Resources.Load<CFacility_FuelTank_LevelDataSO>("SO/Facility_LevelDataSO/Facility_FuelTank_LevelDataSO");
        _storageLevelData = Resources.Load<CFacility_Storage_LevelDataSO>("SO/Facility_LevelDataSO/Facility_Storage_LevelDataSO");
        _droneLevelData = Resources.Load<CFacility_Drone_LevelDataSO>("SO/Facility_LevelDataSO/Facility_Drone_LevelDataSO");
        _exchangeLevelData = Resources.Load<CFacility_Exchange_LevelDataSO>("SO/Facility_LevelDataSO/Facility_Exchange_LevelDataSO");
    }

    public void Initialize()
    {
        if (_isInitialized)
        {
            return;
        }

        if (_drillLevelData == null || _fuelTankLevelData == null || _storageLevelData == null || _droneLevelData == null || _exchangeLevelData == null)
        {
            Debug.Log("시설 데이터 중 null인 것이 있습니다");
            return;
        }

        // 현재 레벨 설정
        _drillLevel = 1;
        _fuelTankLevel = 1;
        _storageLevel = 1;
        _droneLevel = 1;
        _exchangeLevel = 1;

        // 시설 레벨 데이터 설정
        _data = new CFacilityDataStore(
            _drillLevelData.GetFacilityLevelData(_drillLevel),
            _fuelTankLevelData.GetFacilityLevelData(_fuelTankLevel),
            _storageLevelData.GetFacilityLevelData(_storageLevel),
            _droneLevelData.GetFacilityLevelData(_droneLevel),
            _exchangeLevelData.GetFacilityLevelData(_exchangeLevel)
        );

        BuildUpgradeHandlers();

        // 업그레이드 비용 초기화 및 설정
        if (_costTable != null)
        {
            _costTable.SetUpgradeCost(EFacility.Drill, _drillLevel);
            _costTable.SetUpgradeCost(EFacility.FuelTank, _fuelTankLevel);
            _costTable.SetUpgradeCost(EFacility.Storage, _storageLevel);
            _costTable.SetUpgradeCost(EFacility.Drone, _droneLevel);
            _costTable.SetUpgradeCost(EFacility.Exchange, _exchangeLevel);
        }

        // 런타임 시설에 데이터 설정 (Storage 기존 연동 유지)
        if (_storage != null)
        {
            _storage.Initialize(_data);
        }

        if (_exchange != null)
        {
            _exchange.Initialize(_data);
        }

        _isInitialized = true;
        Debug.Log("초기화 완료");
    }

    private void BuildUpgradeHandlers()
    {
        _upgradeHandlers = new Dictionary<EFacility, FacilityUpgradeHandler>
        {
            [EFacility.Drill] = new FacilityUpgradeHandler
            {
                Label = "드릴",
                GetLevel = () => _drillLevel,
                SetLevel = lv => _drillLevel = lv,
                ApplyLevelDataToStore = () => _data.SetFacilityData_Drill(_drillLevelData.GetFacilityLevelData(_drillLevel))
            },
            [EFacility.FuelTank] = new FacilityUpgradeHandler
            {
                Label = "연료통",
                GetLevel = () => _fuelTankLevel,
                SetLevel = lv => _fuelTankLevel = lv,
                ApplyLevelDataToStore = () => _data.SetFacilityData_FuelTank(_fuelTankLevelData.GetFacilityLevelData(_fuelTankLevel))
            },
            [EFacility.Storage] = new FacilityUpgradeHandler
            {
                Label = "창고",
                GetLevel = () => _storageLevel,
                SetLevel = lv => _storageLevel = lv,
                ApplyLevelDataToStore = () => _data.SetFacilityData_Storage(_storageLevelData.GetFacilityLevelData(_storageLevel)),
                OnAfterUpgrade = () =>
                {
                    if (_storage != null)
                    {
                        _storage.Input(_data);
                    }
                }
            },
            [EFacility.Drone] = new FacilityUpgradeHandler
            {
                Label = "드론",
                GetLevel = () => _droneLevel,
                SetLevel = lv => _droneLevel = lv,
                ApplyLevelDataToStore = () => _data.SetFacilityData_Drone(_droneLevelData.GetFacilityLevelData(_droneLevel))
            },
            [EFacility.Exchange] = new FacilityUpgradeHandler
            {
                Label = "교환소",
                GetLevel = () => _exchangeLevel,
                SetLevel = lv => _exchangeLevel = lv,
                ApplyLevelDataToStore = () => _data.SetFacilityData_Exchange(_exchangeLevelData.GetFacilityLevelData(_exchangeLevel))
            }
        };
    }

    private void OnDisable()
    {
    }

    /// <summary>
    /// BSU : 시설 레벨 업 & 변경된 레벨을 기반으로 _data 및 UI에 반영
    /// </summary>
    /// <param name="facility"></param>
    public void FacilityLevelUp(EFacility facility)
    {
        EnsureInitialized();

        if (facility == EFacility.None)
        {
            Debug.Log("시설 변수가 비었음 체크 요망");
            return;
        }

        if (_upgradeHandlers == null || !_upgradeHandlers.TryGetValue(facility, out FacilityUpgradeHandler handler))
        {
            Debug.LogWarning($"FacilityLevelUp : 처리되지 않은 시설 타입 ({facility})");
            return;
        }

        int currentLevel = handler.GetLevel();
        if (currentLevel >= _maxLevel)
        {
            Debug.Log($"{handler.Label} 시설 레벨 최대");
            return;
        }

        int cost = 0;
        if (_costTable != null)
        {
            cost = _costTable.GetUpgradeCost(facility);
        }

        bool paid = false;
        if (_goldManager != null)
        {
            paid = _goldManager.UseGold(cost);
        }

        if (!paid)
        {
            int currentGold = _goldManager != null ? _goldManager.GetGold() : 0;
            Debug.Log($"{handler.Label} 업그레이드 비용 부족 {cost - currentGold}");
            return;
        }

        Debug.Log($"{handler.Label} 시설 레벨 업");

        int nextLevel = currentLevel + 1;
        handler.SetLevel(nextLevel);
        handler.ApplyLevelDataToStore();

        if (_costTable != null)
        {
            _costTable.SetUpgradeCost(facility, nextLevel);
        }

        if (handler.OnAfterUpgrade != null)
        {
            handler.OnAfterUpgrade();
        }

        NotifyFacilityChanged(facility);
    }

    private void NotifyFacilityChanged(EFacility facility)
    {
        OnFacilityChanged?.Invoke(facility);

        if (_UIManager != null)
        {
            _UIManager.RefreshOpenedPopups();
        }
    }

    /// <summary>
    /// BSU : 시설의 레벨만 가지고 오기
    /// </summary>
    /// <param name="facility"></param>
    /// <returns></returns>
    public int GetFacilityLevel(EFacility facility)
    {
        switch (facility)
        {
            case EFacility.None:
                Debug.Log("GetFacilityLevel : None");
                return 0;

            case EFacility.Drill:
                return _drillLevel;

            case EFacility.FuelTank:
                return _fuelTankLevel;

            case EFacility.Storage:
                return _storageLevel;

            case EFacility.Drone:
                return _droneLevel;

            case EFacility.Exchange:
                return _exchangeLevel;

            default:
                Debug.LogWarning($"GetFacilityLevel : 처리되지 않은 시설 타입 ({facility})");
                return 0;
        }
    }

    /// <summary>
    /// BSU : 현 시점의 시설 데이터 가져오기
    /// </summary>
    /// <param name="facility"></param>
    public CFacilityDataStore GetFacilityData()
    {
        return _data;
    }
}