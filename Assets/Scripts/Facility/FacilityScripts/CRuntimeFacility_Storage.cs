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
public class CRuntimeFacility_Storage : CRuntimeFacility
{
    #region 인스펙터

    // BSU : 나중에 UI 추가
    // [SerializeField] private CFacilityUI_Storage _storageUI; 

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

            if (ore == EOre.None || ore == EOre.Coal)
            {
                continue;
            }

            int maxCount = 0;
            bool hasMax = false;
            if (maximum != null)
            {
                hasMax = maximum.TryGetValue(ore, out maxCount);
            }

            // KYH : 이미 있는 광물은 보유량을 유지하고 최대치만 갱신
            if (hasMax && _runtimeData.TryGetValue(ore, out CStorage_Data existingData) && existingData != null)
            {
                existingData.SetMaximum(maxCount);
            }
            else if (hasMax)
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

            if (ore == EOre.None || ore == EOre.Coal)
            {
                continue;
            }

            int maxCount = 0;
            bool hasMax = false;
            if (maximum != null)
            {
                hasMax = maximum.TryGetValue(ore, out maxCount);
            }

            CStorage_Data runtimeOreData;
            if (hasMax && _runtimeData.TryGetValue(ore, out runtimeOreData) && runtimeOreData != null)
            {
                runtimeOreData.SetMaximum(maxCount);
            }
        }

        RefreshStorageUI();
    }

    private void RefreshStorageUI()
    {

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
    /// BSU : 광물의 현재 보유량만 표시
    /// </summary>
    /// <returns></returns>
    public int GetOreAmount(EOre ore)
    {
        if (ore == EOre.None || ore == EOre.Coal)
        {
            return 0;
        }

        CStorage_Data data;
        if (_runtimeData.TryGetValue(ore, out data) && data != null)
        {
            return data.GetCount();
        }

        return 0;
    }

    /// <summary>
    /// BSU : 외부에서 광물 획득했을 때 호출
    /// </summary>
    /// <param name="ore"></param>
    public bool AddOre(EOre ore)
    {
        if (ore == EOre.None || ore == EOre.Coal)
        {
            Debug.Log("AddOre : 잘못된 광물 추가 입니다");
            return false;
        }

        CStorage_Data targetData;
        if (!_runtimeData.TryGetValue(ore, out targetData) || targetData == null)
        {
            Debug.LogWarning($"AddOre : _runtimeData에 {ore} 키가 없습니다.");
            return false;
        }

        if (targetData.IncreaseCount())
        {
            RefreshStorageUI();
            return true;
        }

        return false;
    }

    public bool RemoveOre(EOre ore, int amount = 1)
    {
        if (ore == EOre.None || ore == EOre.Coal)
        {
            Debug.Log("RemoveOre : 잘못된 광물 감소 입니다");
            return false;
        }

        CStorage_Data targetData;
        if (!_runtimeData.TryGetValue(ore, out targetData) || targetData == null)
        {
            Debug.LogWarning($"RemoveOre : _runtimeData에 {ore} 키가 없습니다.");
            return false;
        }

        if (targetData.DecreaseCount(amount))
        {
            RefreshStorageUI();
            return true;
        }

        return false;
    }

    /// <summary>
    /// BSU : everything => true일 때 모든 광물을 0으로 false면 해당 광물만
    /// </summary>
    /// <param name="ore"></param>
    /// <param name="everything"></param>
    public void RemoveEveryOre(EOre ore, bool everything = false)
    {
        if (everything)
        {
            foreach (KeyValuePair<EOre, CStorage_Data> pair in _runtimeData)
            {
                if (pair.Value != null)
                {
                    pair.Value.MakeZero();
                }
            }
            RefreshStorageUI();
            return;
        }

        if (ore == EOre.None || ore == EOre.Coal)
        {
            return;
        }

        CStorage_Data targetData;
        if (_runtimeData.TryGetValue(ore, out targetData) && targetData != null)
        {
            targetData.MakeZero();
            RefreshStorageUI();
        }
        else
        {
            Debug.LogWarning($"RemoveEveryOre : _runtimeData에 {ore} 키가 없습니다.");
        }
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

    public int GetMaximum()
    {
        return _max;
    }

    public bool IncreaseCount(int amount = 1)
    {
        int n = _count;
        n += amount;

        if (n > _max)
        {
            Debug.Log($"광물의 획득 수량이 최대치를 넘겼습니다 : {_ore}");
            n = _max;
            _count = n;
            return false;
        }
        else
        {
            Debug.Log($"광물 갯수 증가 : {_ore} => +{amount}");
            _count = n;
            return true;
        }
    }

    public bool DecreaseCount(int amount = 1)
    {
        int n = _count;
        n -= amount;

        if (n < 0)
        {
            Debug.Log("Storage_Data : decreaseCount => 보유량이 감소량보다 적습니다");
            return false;
        }

        _count = n;
        Debug.Log($"갯수 감소 : {_ore} => -{amount}");
        return true;
    }

    public void MakeZero()
    {
        _count = 0;
    }
}