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
    Exchnage
}

#endregion

public class CFacilityManager : MonoBehaviour
{
    #region 인스펙터

    [SerializeField] private int _maxLevel = 15;
    [SerializeField] private CFacility_UpgradeCostTable _costTable;
    [SerializeField] private CGoldManager _goldManager;

    [SerializeField] private CStorage _storage;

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

    private bool _drillLevelChanged = false;
    private bool _fuelTankLevelChanged = false;
    private bool _storageLevelChanged = false;
    private bool _droneLevelChanged = false;
    private bool _exchangeLevelChanged = false;

    #endregion

    private void Awake()
    {
        LoadFacilityLevelData();

        // BSU TODO : 세이브/로드 시스템이 만들어지면 연동해서 초기화 시점이나 구조를 변경해야 함
        Initilaize();
    }

    private void LoadFacilityLevelData()
    {
        _drillLevelData = Resources.Load<CFacility_Drill_LevelDataSO>("SO/Facility_LevelDataSO/Facility_Drill_LevelDataSO");
        _fuelTankLevelData = Resources.Load<CFacility_FuelTank_LevelDataSO>("SO/Facility_LevelDataSO/Facility_FuelTank_LevelDataSO");
        _storageLevelData = Resources.Load<CFacility_Storage_LevelDataSO>("SO/Facility_LevelDataSO/Facility_Storage_LevelDataSO");
        _droneLevelData = Resources.Load<CFacility_Drone_LevelDataSO>("SO/Facility_LevelDataSO/Facility_Drone_LevelDataSO");
        _exchangeLevelData = Resources.Load<CFacility_Exchange_LevelDataSO>("SO/Facility_LevelDataSO/Facility_Exchange_LevelDataSO");
    }

    private void Initilaize()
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
        _costTable.SetUpgradeCost(EFacility.Exchnage, _exchangeLevel);

        // 레벨 변경 여부 설정
        _drillLevelChanged = false;
        _fuelTankLevelChanged = false;
        _storageLevelChanged = false;
        _droneLevelChanged = false;
        _exchangeLevelChanged = false;

        Debug.Log("초기화 완료");
    }

    /// <summary>
    /// BSU : 시설 레벨 업 & 레벨 변경을 변수에 반영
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
                    if (_goldManager.GetGold() >= _costTable.GetUpgradeCost(EFacility.Drill))
                    {
                        Debug.Log("드릴 시설 레벨 업");

                        _goldManager.UseGold(_costTable.GetUpgradeCost(EFacility.Drill));

                        _drillLevel++;

                        _drillLevelChanged = true;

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
                    if (_goldManager.GetGold() >= _costTable.GetUpgradeCost(EFacility.FuelTank))
                    {
                        Debug.Log("연료통 시설 레벨 업");

                        _goldManager.UseGold(_costTable.GetUpgradeCost(EFacility.FuelTank));

                        _fuelTankLevel++;

                        _fuelTankLevelChanged = true;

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
                    if (_goldManager.GetGold() >= _costTable.GetUpgradeCost(EFacility.Storage))
                    {
                        Debug.Log("창고 시설 레벨 업");

                        _goldManager.UseGold(_costTable.GetUpgradeCost(EFacility.Storage));

                        _storageLevel++;

                        _storageLevelChanged = true;

                        _costTable.SetUpgradeCost(EFacility.Storage, _storageLevel);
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
                    if (_goldManager.GetGold() >= _costTable.GetUpgradeCost(EFacility.Drone))
                    {
                        Debug.Log("드론 시설 레벨 업");

                        _goldManager.UseGold(_costTable.GetUpgradeCost(EFacility.Drone));

                        _droneLevel++;

                        _droneLevelChanged = true;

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

            case EFacility.Exchnage:

                if (_exchangeLevel < _maxLevel)
                {
                    if (_goldManager.GetGold() >= _costTable.GetUpgradeCost(EFacility.Exchnage))
                    {
                        Debug.Log("교환소 시설 레벨 업");

                        _goldManager.UseGold(_costTable.GetUpgradeCost(EFacility.Exchnage));

                        _exchangeLevel++;

                        _exchangeLevelChanged = true;

                        _costTable.SetUpgradeCost(EFacility.Exchnage, _exchangeLevel);
                    }
                    else
                    {
                        Debug.Log($"교환소 업그레이드 비용 부족 {_costTable.GetUpgradeCost(EFacility.Exchnage) - _goldManager.GetGold()}");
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
    /// BSU : 시설 데이터 가져오기 (레벨 기반) , 이전에 데이터를 가져왔을 때와 동일하다면 굳이 가져오지 않고 넘기기
    /// </summary>
    /// <param name="facility"></param>
    public CFacilityDataStore GetFacilityData(EFacility facility)
    {
        switch (facility)
        {
            case EFacility.None:

                Debug.Log("FacilityManager/GetFacilityData : 올바른 시설을 지정하지 않았습니다");

                return _data;

            case EFacility.Drill:

                if (_drillLevelChanged)
                {
                    _data.SetFacilityData(_drillLevelData.GetFacilityLevelData(_drillLevel));

                    _drillLevelChanged = false;

                    return _data;
                }
                else
                {
                    return _data;
                }

            case EFacility.FuelTank:

                if (_fuelTankLevelChanged)
                {
                    _data.SetFacilityData(_fuelTankLevelData.GetFacilityLevelData(_fuelTankLevel));

                    _fuelTankLevelChanged = false;

                    return _data;
                }
                else
                {
                    return _data;
                }

            case EFacility.Storage:

                if (_storageLevelChanged)
                {
                    _data.SetFacilityData(_storageLevelData.GetFacilityLevelData(_storageLevel));

                    _storageLevelChanged = false;

                    return _data;
                }
                else
                {
                    return _data;
                }

            case EFacility.Drone:

                if (_droneLevelChanged)
                {
                    _data.SetFacilityData(_droneLevelData.GetFacilityLevelData(_droneLevel));

                    _droneLevelChanged = false;

                    return _data;
                }
                else
                {
                    return _data;
                }

            case EFacility.Exchnage:

                if (_exchangeLevelChanged)
                {
                    _data.SetFacilityData(_exchangeLevelData.GetFacilityLevelData(_exchangeLevel));

                    _exchangeLevelChanged = false;

                    return _data;
                }
                else
                {
                    return _data;
                }

            default:

                return _data;
        }
    }
}