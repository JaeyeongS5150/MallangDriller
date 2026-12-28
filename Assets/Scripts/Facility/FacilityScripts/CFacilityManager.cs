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

    private CGameSessionData _session;
    private CFacilityDataStore _data;

    private CFacility_Drill_LevelDataSO _drillLevelData;
    private CFacility_FuelTank_LevelDataSO _fuelTankLevelData;
    private CFacility_Storage_LevelDataSO _storageLevelData;
    private CFacility_Drone_LevelDataSO _droneLevelData;
    private CFacility_Exchange_LevelDataSO _exchangeLevelData;

    private bool _isInitialized;
    private Dictionary<EFacility, FacilityUpgradeHandler> _upgradeHandlers;

    private class FacilityUpgradeHandler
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

    public void BindSession(CGameSessionData session)
    {
        _session = session;
        if (_isInitialized)
        {
            ApplySessionToRuntime();
        }
    }

    public void SetGoldManager(CGoldManager goldManager)
    {
        _goldManager = goldManager;
    }

    /// <summary>
    /// BSU : 씬 초기화 매니저 또는 UI 매니저 연동용 진입점
    /// </summary>
    public void EnsureInitialized()
    {
        if (_isInitialized)
        {
            ApplySessionToRuntime();
            return;
        }

        LoadFacilityLevelData();

        if (_drillLevelData == null || _fuelTankLevelData == null || _storageLevelData == null ||
            _droneLevelData == null || _exchangeLevelData == null)
        {
            Debug.Log("시설 데이터 중 null인 것이 있습니다");
            return;
        }

        if (_session == null)
        {
            _session = CGameSessionHolder.Instance != null
                ? CGameSessionHolder.Instance.Session
                : new CGameSessionData();
        }

        BuildUpgradeHandlers();
        ApplySessionToRuntime();

        _isInitialized = true;
        Debug.Log("시설 매니저 초기화 완료");
    }

    private void LoadFacilityLevelData()
    {
        if (_drillLevelData == null)
            _drillLevelData = Resources.Load<CFacility_Drill_LevelDataSO>("SO/Facility_LevelDataSO/Facility_Drill_LevelDataSO");
        if (_fuelTankLevelData == null)
            _fuelTankLevelData = Resources.Load<CFacility_FuelTank_LevelDataSO>("SO/Facility_LevelDataSO/Facility_FuelTank_LevelDataSO");
        if (_storageLevelData == null)
            _storageLevelData = Resources.Load<CFacility_Storage_LevelDataSO>("SO/Facility_LevelDataSO/Facility_Storage_LevelDataSO");
        if (_droneLevelData == null)
            _droneLevelData = Resources.Load<CFacility_Drone_LevelDataSO>("SO/Facility_LevelDataSO/Facility_Drone_LevelDataSO");
        if (_exchangeLevelData == null)
            _exchangeLevelData = Resources.Load<CFacility_Exchange_LevelDataSO>("SO/Facility_LevelDataSO/Facility_Exchange_LevelDataSO");
    }

    private void ApplySessionToRuntime()
    {
        int drillLv = GetFacilityLevel(EFacility.Drill);
        int fuelLv = GetFacilityLevel(EFacility.FuelTank);
        int storageLv = GetFacilityLevel(EFacility.Storage);
        int droneLv = GetFacilityLevel(EFacility.Drone);
        int exchangeLv = GetFacilityLevel(EFacility.Exchange);

        _data = new CFacilityDataStore(
            _drillLevelData.GetFacilityLevelData(drillLv),
            _fuelTankLevelData.GetFacilityLevelData(fuelLv),
            _storageLevelData.GetFacilityLevelData(storageLv),
            _droneLevelData.GetFacilityLevelData(droneLv),
            _exchangeLevelData.GetFacilityLevelData(exchangeLv)
        );

        if (_costTable != null)
        {
            _costTable.SetUpgradeCost(EFacility.Drill, drillLv);
            _costTable.SetUpgradeCost(EFacility.FuelTank, fuelLv);
            _costTable.SetUpgradeCost(EFacility.Storage, storageLv);
            _costTable.SetUpgradeCost(EFacility.Drone, droneLv);
            _costTable.SetUpgradeCost(EFacility.Exchange, exchangeLv);
        }

        if (_storage != null)
        {
            _storage.Initialize(_data);
        }

        if (_exchange != null)
        {
            _exchange.Initialize(_data);
        }
    }

    private void BuildUpgradeHandlers()
    {
        _upgradeHandlers = new Dictionary<EFacility, FacilityUpgradeHandler>
        {
            [EFacility.Drill] = new FacilityUpgradeHandler
            {
                Label = "드릴",
                GetLevel = () => GetFacilityLevel(EFacility.Drill),
                SetLevel = lv => _session.SetFacilityLevel(EFacility.Drill, lv),
                ApplyLevelDataToStore = () => _data.SetFacilityData_Drill(_drillLevelData.GetFacilityLevelData(GetFacilityLevel(EFacility.Drill)))
            },
            [EFacility.FuelTank] = new FacilityUpgradeHandler
            {
                Label = "연료통",
                GetLevel = () => GetFacilityLevel(EFacility.FuelTank),
                SetLevel = lv => _session.SetFacilityLevel(EFacility.FuelTank, lv),
                ApplyLevelDataToStore = () => _data.SetFacilityData_FuelTank(_fuelTankLevelData.GetFacilityLevelData(GetFacilityLevel(EFacility.FuelTank)))
            },
            [EFacility.Storage] = new FacilityUpgradeHandler
            {
                Label = "창고",
                GetLevel = () => GetFacilityLevel(EFacility.Storage),
                SetLevel = lv => _session.SetFacilityLevel(EFacility.Storage, lv),
                ApplyLevelDataToStore = () => _data.SetFacilityData_Storage(_storageLevelData.GetFacilityLevelData(GetFacilityLevel(EFacility.Storage))),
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
                GetLevel = () => GetFacilityLevel(EFacility.Drone),
                SetLevel = lv => _session.SetFacilityLevel(EFacility.Drone, lv),
                ApplyLevelDataToStore = () => _data.SetFacilityData_Drone(_droneLevelData.GetFacilityLevelData(GetFacilityLevel(EFacility.Drone)))
            },
            [EFacility.Exchange] = new FacilityUpgradeHandler
            {
                Label = "교환소",
                GetLevel = () => GetFacilityLevel(EFacility.Exchange),
                SetLevel = lv => _session.SetFacilityLevel(EFacility.Exchange, lv),
                ApplyLevelDataToStore = () => _data.SetFacilityData_Exchange(_exchangeLevelData.GetFacilityLevelData(GetFacilityLevel(EFacility.Exchange)))
            }
        };
    }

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
            _costTable.GetUpgradeCost(facility, out cost);
        }

        bool paid = _goldManager != null && _goldManager.UseGold(cost);
        if (!paid)
        {
            int currentGold = _goldManager != null ? _goldManager.GetGold() : 0;
            Debug.Log($"{handler.Label} 업그레이드 비용 부족 {cost - currentGold}");
            return;
        }

        int nextLevel = currentLevel + 1;
        handler.SetLevel(nextLevel);
        handler.ApplyLevelDataToStore();

        if (_costTable != null)
        {
            _costTable.SetUpgradeCost(facility, nextLevel);
        }

        handler.OnAfterUpgrade?.Invoke();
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

    public int GetFacilityLevel(EFacility facility)
    {
        if (facility == EFacility.None)
        {
            Debug.Log("GetFacilityLevel : None");
            return 0;
        }

        return _session != null ? _session.GetFacilityLevel(facility) : 1;
    }

    public CFacilityDataStore GetFacilityData()
    {
        return _data;
    }
}