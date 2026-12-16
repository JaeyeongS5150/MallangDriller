using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CFacility_UpgradeCostTable : MonoBehaviour
{
    #region 인스펙터

    [Header("드릴")]
    [SerializeField] CFacility_UpgradeCostSO _drillUpgradeCost;

    [Header("연료통")]
    [SerializeField] CFacility_UpgradeCostSO _fuelTankUpgradeCost;

    [Header("창고")]
    [SerializeField] CFacility_UpgradeCostSO _storageUpgradeCost;

    [Header("드론")]
    [SerializeField] CFacility_UpgradeCostSO _droneUpgradeCost;

    [Header("교환소")]
    [SerializeField] CFacility_UpgradeCostSO _exchangeUpgradeCost;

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
    public int GetUpgradeCost(EFacility facility)
    {
        switch (facility)
        {
            case EFacility.None:

                Debug.Log("시설명 지정하지 않음");

                return 0;

            case EFacility.Drill:

                return _drillCurrentCost;

            case EFacility.FuelTank:

                return _fuelTankCurrentCost;

            case EFacility.Storage:

                return _storageCurrentCost;

            case EFacility.Drone:

                return _droneCurrentCost;

            case EFacility.Exchange:

                return _exchangeCurrentCost;

            default:

                Debug.Log("Facility_UpgradeCost : default 체크 요망");

                return 0;
        }
    }

    public int SetUpgradeCost(EFacility facility, int level)
    {
        if (level >= 15)
        {
            Debug.Log("시설 레벨이 만렙입니다");

            return _drillCurrentCost = 0;
        }

        switch (facility)
        {
            case EFacility.None:

                Debug.Log("시설명 지정하지 않음");

                return 0;

            case EFacility.Drill:

                return _drillCurrentCost = _drillUpgradeCost.ReturnCost(level);

            case EFacility.FuelTank:

                return _fuelTankCurrentCost = _fuelTankUpgradeCost.ReturnCost(level);

            case EFacility.Storage:

                return _storageCurrentCost = _storageUpgradeCost.ReturnCost(level);

            case EFacility.Drone:

                return _droneCurrentCost = _droneUpgradeCost.ReturnCost(level);

            case EFacility.Exchange:

                return _exchangeCurrentCost = _exchangeUpgradeCost.ReturnCost(level);

            default:

                Debug.Log("Facility_UpgradeCost : default 체크 요망");

                return 0;
        }
    }
}
