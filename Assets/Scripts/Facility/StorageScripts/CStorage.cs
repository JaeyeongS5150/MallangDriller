using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum EOre
{
    None,
    Coal,
    Copper,
    Iron,
    Gold,
    Diamond,
    Abyssite
}

public class CStorage : MonoBehaviour
{
    #region 내부변수

    private Dictionary<EOre, (int amount, int maximum)> _storage;

    #endregion

    /// <summary>
    /// BSU : 각 광물의 최대치 설정 최대치 변경 시에만 호출
    /// </summary>
    /// <param name="maximum"></param>
    public void SetFacilityData(CFacilityDataStore dataStore)
    {
        Dictionary<EOre, int> maximum = dataStore.StorageData;

        EOre[] ores = (EOre[])Enum.GetValues(typeof(EOre));

        for (int i = 0; i < ores.Length; i++)
        {
            EOre ore = ores[i];

            int currentAmount = _storage.TryGetValue(ore, out var current) ? current.amount : 0;
            int newMaximum = maximum.TryGetValue(ore, out int maxValue) ? maxValue : (current.maximum);

            _storage[ore] = (currentAmount, newMaximum);
        }
    }

    public void AddOre(EOre ore)
    {
        if (_storage[ore].amount >= _storage[ore].maximum)
        {
            Debug.Log($"창고 용량 초과 : {ore}");

            return;
        }

        (int amount, int maximum) newamount = _storage[ore];

        newamount.amount++;

        _storage[ore] = newamount;
    }
}
