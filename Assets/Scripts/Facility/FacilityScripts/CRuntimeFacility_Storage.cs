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

// CStorage => CRuntimeFacility_Storage로 변경
[System.Serializable]
public class CRuntimeFacility_Storage : CRuntimeFacility
{
    #region 인스펙터

    [SerializeField] private CFacilityUI_Storage _storageUI;

    #endregion

    #region 내부변수

    private Dictionary<EOre, CStorage_Data> _runtimeData = new Dictionary<EOre, CStorage_Data>();

    #endregion

    protected override void InitializeRuntimeData()
    {
        Dictionary<EOre, int> maximum = _data.StorageData;

        EOre[] ores = (EOre[])Enum.GetValues(typeof(EOre));

        for (int i = 0; i < ores.Length; i++)
        {
            EOre ore = ores[i];

            if (ore == EOre.None)
            {
                continue;
            }

            if (maximum != null && maximum.TryGetValue(ore, out int maxCount))
            {
                CStorage_Data newData = new CStorage_Data(ore, maxCount);
                _runtimeData[ore] = newData;
            }

            else
            {
                Debug.LogWarning($"StorageData에 {ore} 키가 없습니다. 기본값 0으로 초기화합니다.");
                _runtimeData[ore] = new CStorage_Data(ore, 0);
            }
        }
    }

    protected override void InputRuntimeData()
    {
        Dictionary<EOre, int> maximum = _data.StorageData;

        EOre[] ores = (EOre[])Enum.GetValues(typeof(EOre));

        for (int i = 0; i < ores.Length; i++)
        {
            EOre ore = ores[i];

            if (ore == EOre.None)
            {
                continue;
            }

            if (maximum.TryGetValue(ore, out int maxCount) && _runtimeData.TryGetValue(ore, out CStorage_Data runtimeOreData))
            {
                runtimeOreData.SetMaximum(maxCount);
            }
        }
    }

    /// <summary>
    /// BSU : 참조 공유 (UI용), 최초 한 번만 하면 됨
    /// </summary>
    /// <returns></returns>
    public Dictionary<EOre, CStorage_Data> GetStorageRuntimeData()
    {
        return _runtimeData;
    }

    /// <summary>
    /// BSU : 외부에서 광물 획득했을 때 호출
    /// </summary>
    /// <param name="ore"></param>
    public void AddOre(EOre ore)
    {
        if (ore == EOre.None)
        {
            Debug.Log("AddOre : 잘못된 광물 추가 입니다");

            return;
        }

        _runtimeData[ore].IncreaseCount();
    }
}

/// <summary>
/// BSU : 창고 전용 데이터 클래스
/// </summary>
public class CStorage_Data
{
    private EOre _ore;
    private int _count;
    private int _max;

    public CStorage_Data(EOre ore, int max)
    {
        _ore = ore;
        _count = 0;
        _max = max;
    }

    public void SetMaximum(int max)
    {
        _max = max;
    }


    public int GetCount()
    {
        return _count;
    }

    public void IncreaseCount(int amount = 1)
    {
        int n = _count;

        n += amount;

        if (n > _max)
        {
            Debug.Log($"광물의 획득 수량이 최대치를 넘겼습니다 : {_ore}");

            n = _max;
        }

        _count = n;
    }
}
