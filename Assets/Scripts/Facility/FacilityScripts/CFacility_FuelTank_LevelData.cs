using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class CFacility_FuelTank_LevelData : IFacilityLevelData<int, int>
{
    #region 인스펙터

    [Header("연료통 : 레벨 / 최대치")]
    [SerializeField] private int _level;
    [SerializeField] private int _max;

    #endregion

    public bool CheckFacilityData(int level)
    {
        if (level == _level)
        {
            Debug.Log("연료통 : 레벨 데이터 체크 성공");

            return true;
        }

        else
        {
            Debug.Log("연료통 : 레벨 데이터 체크 실패");

            return false;
        }
    }

    public int ReturnFacilityData(int level)
    {
        return _max;
    }
}
