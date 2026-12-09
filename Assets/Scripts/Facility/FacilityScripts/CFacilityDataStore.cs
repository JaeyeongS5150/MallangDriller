using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CFacilityDataStore
{
    #region 내부변수

    private (int speed, int gasMaximum) _drillData;
    private Dictionary<EOre, int> _storageData;
    private (int droneAmount, float cooldown, float miningTime) _droneData;
    private float _exchangeData;

    #endregion

    #region 생성자

    public CFacilityDataStore((int speed, int gaxMaximum) drillData, Dictionary<EOre, int> storageData, (int droneAmount, float cooldown, float minigTime) droneData, float exchangeData)
    {
        _drillData = drillData;
        _storageData = storageData;
        _exchangeData = exchangeData;
        _droneData = droneData;
    }

    #endregion

    #region SetFacilityData

    public void SetFacilityData((int speed, int gasMaximum) drillData)
    {
        _drillData = drillData;
    }

    public void SetFacilityData(Dictionary<EOre, int> storageData)
    {
        _storageData = storageData;
    }

    public void SetFacilityData((int droneAmount, float cooldown, float miningTime) droneData)
    {
        _droneData = droneData;
    }

    public void SetFacilityData(float exchangeData)
    {
        _exchangeData = exchangeData;
    }

    #endregion

    public (int speed, int gasMaximum) DrillData => _drillData;
    public Dictionary<EOre, int> StorageData => _storageData;
    public (int droneAmount, float cooldown, float miningTime) DroneData => _droneData;
    public float ExchangeData => _exchangeData;
}
