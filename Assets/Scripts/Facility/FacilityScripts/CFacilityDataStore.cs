using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CFacilityDataStore
{
    #region 내부변수

    private int _drillData;
    private int _fuelTankData;
    private Dictionary<EOre, int> _storageData;
    private (int droneAmount, float cooldown, float miningTime) _droneData;
    private float _exchangeData;

    #endregion

    #region 프로퍼티

    public int DrillData => _drillData;
    public int FuelTankData => _fuelTankData;
    public Dictionary<EOre, int> StorageData => _storageData;
    public (int droneAmount, float cooldown, float miningTime) DroneData => _droneData;
    public float ExchangeData => _exchangeData;

    #endregion

    #region 생성자

    public CFacilityDataStore(int drillData, int maxFuel, Dictionary<EOre, int> storageData, (int droneAmount, float cooldown, float minigTime) droneData, float exchangeData)
    {
        _drillData = drillData;
        _fuelTankData = maxFuel;
        _storageData = storageData;
        _exchangeData = exchangeData;
        _droneData = droneData;
    }

    #endregion

    #region SetFacilityData

    public void SetFacilityData_Drill(int drillData)
    {
        _drillData = drillData;
    }
    public void SetFacilityData_FuelTank(int maxfuel)
    {
        _fuelTankData = maxfuel;
    }

    public void SetFacilityData_Storage(Dictionary<EOre, int> storageData)
    {
        _storageData = storageData;
    }

    public void SetFacilityData_Drone((int droneAmount, float cooldown, float miningTime) droneData)
    {
        _droneData = droneData;
    }

    public void SetFacilityData_Exchange(float exchangeData)
    {
        _exchangeData = exchangeData;
    }

    #endregion
}
