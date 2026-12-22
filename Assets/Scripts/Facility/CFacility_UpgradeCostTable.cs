using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CFacility_UpgradeCostTable : MonoBehaviour
{
    #region 인스펙터

    [Header("시설 최대 레벨")]
    [SerializeField] private int _maxLevel = 15;

    [Header("시설 매니저")]
    [SerializeField] private CFacilityManager _facilityManager;

    [Header("드릴")]
    [SerializeField] private CFacility_UpgradeCostSO _drillUpgradeCost;

    [Header("연료통")]
    [SerializeField] private CFacility_UpgradeCostSO _fuelTankUpgradeCost;

    [Header("창고")]
    [SerializeField] private CFacility_UpgradeCostSO _storageUpgradeCost;

    [Header("드론")]
    [SerializeField] private CFacility_UpgradeCostSO _droneUpgradeCost;

    [Header("교환소")]
    [SerializeField] private CFacility_UpgradeCostSO _exchangeUpgradeCost;

    #endregion

    #region 내부변수

    private int _drillCurrentCost;
    private int _fuelTankCurrentCost;
    private int _storageCurrentCost;
    private int _droneCurrentCost;
    private int _exchangeCurrentCost;

    #endregion

    /// <summary>
    /// BSU : 시설 enum 과 level로 강화에 필요한 비용을 가져옴
    /// </summary>
    /// <param name="facility"></param>
    /// <param name="level"></param>
    /// <returns></returns>
    public bool GetUpgradeCost(EFacility facility, out int cost)
    {
        cost = 0;

        if (_facilityManager == null)
        {
            Debug.Log("GetUpgradeCost : 시설 매니저가 null입니다");

            return false;
        }

        switch (facility)
        {
            case EFacility.None:

                Debug.Log("시설명 지정하지 않음 : cost = 0");

                return false;

            case EFacility.Drill:

                if (_facilityManager.GetFacilityLevel(facility) >= _maxLevel)
                {
                    Debug.Log("GetUpgradeCost : 드릴 최대 레벨");

                    return false;
                }

                cost = _drillCurrentCost;

                return true;

            case EFacility.FuelTank:

                if (_facilityManager.GetFacilityLevel(facility) >= _maxLevel)
                {
                    Debug.Log("GetUpgradeCost : 연료통 최대 레벨");

                    return false;
                }

                cost = _fuelTankCurrentCost;

                return true;

            case EFacility.Storage:

                if (_facilityManager.GetFacilityLevel(facility) >= _maxLevel)
                {
                    Debug.Log("GetUpgradeCost : 창고 최대 레벨");

                    return false;
                }

                cost = _storageCurrentCost;

                return true;

            case EFacility.Drone:

                if (_facilityManager.GetFacilityLevel(facility) >= _maxLevel)
                {
                    Debug.Log("GetUpgradeCost : 드론 최대 레벨");

                    return false;
                }

                cost = _droneCurrentCost;

                return true;

            case EFacility.Exchange:

                if (_facilityManager.GetFacilityLevel(facility) >= _maxLevel)
                {
                    Debug.Log("GetUpgradeCost : 교환소 최대 레벨");

                    return false;
                }

                cost = _exchangeCurrentCost;

                return true;

            default:

                Debug.Log("Facility_UpgradeCost : default 체크 요망");

                return false;
        }
    }

    public bool SetUpgradeCost(EFacility facility, int level)
    {
        switch (facility)
        {
            case EFacility.None:

                Debug.Log("시설명 지정하지 않음");

                return false;

            case EFacility.Drill:

                if (level >= _maxLevel)
                {
                    Debug.Log("드릴 시설 레벨이 만렙입니다");

                    return false;
                }

                _drillCurrentCost = _drillUpgradeCost.ReturnCost(level);

                return true;

            case EFacility.FuelTank:

                if (level >= _maxLevel)
                {
                    Debug.Log("연료통 시설 레벨이 만렙입니다");

                    return false;
                }

                _fuelTankCurrentCost = _fuelTankUpgradeCost.ReturnCost(level);

                return true;

            case EFacility.Storage:

                if (level >= _maxLevel)
                {
                    Debug.Log("창고 시설 레벨이 만렙입니다");

                    return false;
                }

                _storageCurrentCost = _storageUpgradeCost.ReturnCost(level);

                return true;

            case EFacility.Drone:

                if (level >= _maxLevel)
                {
                    Debug.Log("드론 시설 레벨이 만렙입니다");

                    return false;
                }

                _droneCurrentCost = _droneUpgradeCost.ReturnCost(level);

                return true;

            case EFacility.Exchange:

                if (level >= _maxLevel)
                {
                    Debug.Log("교환소 시설 레벨이 만렙입니다");

                    return false;
                }

                _exchangeCurrentCost = _exchangeUpgradeCost.ReturnCost(level);

                return true;

            default:

                Debug.Log("Facility_UpgradeCost : default 체크 요망");

                return false;
        }
    }
}
