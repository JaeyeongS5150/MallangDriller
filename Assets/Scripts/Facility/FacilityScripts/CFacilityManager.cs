using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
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

    #endregion

    #region 프로퍼티

    public CFacilityDataStore Data => _data;

    #endregion

    private void Awake()
    {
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

    private void Initialize()
    {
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

        // 업그레이드 비용 초기화 및 설정
        _costTable.SetUpgradeCost(EFacility.Drill, _drillLevel);
        _costTable.SetUpgradeCost(EFacility.FuelTank, _fuelTankLevel);
        _costTable.SetUpgradeCost(EFacility.Storage, _storageLevel);
        _costTable.SetUpgradeCost(EFacility.Drone, _droneLevel);
        _costTable.SetUpgradeCost(EFacility.Exchange, _exchangeLevel);

        // 런타임 시설에 데이터 설정
        _storage.Initialize(_data);
        _exchange.Initialize(_data);

        // 시설 UI 설정
        _UIManager.InitializeUIManager();

        Debug.Log("초기화 완료");
    }

    private void OnDisable()
    {
        _UIManager.DisableManager();
    }

    /// <summary>
    /// BSU : 시설 레벨 업 & 변경된 레벨을 기반으로 _data에 시설의 데이터를 반영
    /// </summary>
    /// <param name="facility"></param>
    public void FacilityLevelUp(EFacility facility)
    {
        switch (facility)
        {
            case EFacility.None:

                Debug.Log("시설 변수가 비었음 체크 요망");

                break;

            case EFacility.Drill:

                if (_drillLevel < _maxLevel)
                {
                    if (_goldManager.UseGold(_costTable.GetUpgradeCost(EFacility.Drill)))
                    {
                        Debug.Log("드릴 시설 레벨 업");

                        _drillLevel++;

                        _data.SetFacilityData_Drill(_drillLevelData.GetFacilityLevelData(_drillLevel));
                        _costTable.SetUpgradeCost(EFacility.Drill, _drillLevel);
                    }
                    else
                    {
                        Debug.Log($"드릴 업그레이드 비용 부족 {_costTable.GetUpgradeCost(EFacility.Drill) - _goldManager.GetGold()}");
                    }
                }
                else
                {
                    Debug.Log("드릴 시설 레벨 최대");
                }

                break;

            case EFacility.FuelTank:

                if (_fuelTankLevel < _maxLevel)
                {
                    if (_goldManager.UseGold(_costTable.GetUpgradeCost(EFacility.FuelTank)))
                    {
                        Debug.Log("연료통 시설 레벨 업");

                        _fuelTankLevel++;

                        _data.SetFacilityData_FuelTank(_fuelTankLevelData.GetFacilityLevelData(_fuelTankLevel));
                        _costTable.SetUpgradeCost(EFacility.FuelTank, _fuelTankLevel);
                    }
                    else
                    {
                        Debug.Log($"연료통 업그레이드 비용 부족 {_costTable.GetUpgradeCost(EFacility.FuelTank) - _goldManager.GetGold()}");
                    }
                }
                else
                {
                    Debug.Log("연료통 시설 레벨 최대");
                }

                break;

            case EFacility.Storage:

                if (_storageLevel < _maxLevel)
                {
                    if (_goldManager.UseGold(_costTable.GetUpgradeCost(EFacility.Storage)))
                    {
                        Debug.Log("창고 시설 레벨 업");

                        _storageLevel++;

                        _data.SetFacilityData_Storage(_storageLevelData.GetFacilityLevelData(_storageLevel));
                        _costTable.SetUpgradeCost(EFacility.Storage, _storageLevel);

                        // 창고 시설에 직접 데이터 넣기
                        _storage.Input(_data);
                    }
                    else
                    {
                        Debug.Log($"창고 업그레이드 비용 부족 {_costTable.GetUpgradeCost(EFacility.Storage) - _goldManager.GetGold()}");
                    }
                }
                else
                {
                    Debug.Log("창고 시설 레벨 최대");
                }

                break;

            case EFacility.Drone:

                if (_droneLevel < _maxLevel)
                {
                    if (_goldManager.UseGold(_costTable.GetUpgradeCost(EFacility.Drone)))
                    {
                        Debug.Log("드론 시설 레벨 업");

                        _droneLevel++;

                        _data.SetFacilityData_Drone(_droneLevelData.GetFacilityLevelData(_droneLevel));
                        _costTable.SetUpgradeCost(EFacility.Drone, _droneLevel);
                    }
                    else
                    {
                        Debug.Log($"드론 업그레이드 비용 부족 {_costTable.GetUpgradeCost(EFacility.Drone) - _goldManager.GetGold()}");
                    }
                }
                else
                {
                    Debug.Log("드론 시설 레벨 최대");
                }

                break;

            case EFacility.Exchange:

                if (_exchangeLevel < _maxLevel)
                {
                    if (_goldManager.UseGold(_costTable.GetUpgradeCost(EFacility.Exchange)))
                    {
                        Debug.Log("교환소 시설 레벨 업");

                        _exchangeLevel++;

                        _data.SetFacilityData_Exchange(_exchangeLevelData.GetFacilityLevelData(_exchangeLevel));
                        _costTable.SetUpgradeCost(EFacility.Exchange, _exchangeLevel);
                    }
                    else
                    {
                        Debug.Log($"교환소 업그레이드 비용 부족 {_costTable.GetUpgradeCost(EFacility.Exchange) - _goldManager.GetGold()}");
                    }
                }
                else
                {
                    Debug.Log("교환소 시설 레벨 최대");
                }

                break;

            default:

                break;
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