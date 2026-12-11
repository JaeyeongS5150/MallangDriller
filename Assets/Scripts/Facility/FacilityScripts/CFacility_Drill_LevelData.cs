using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class CFacility_Drill_LevelData : IFacilityLevelData<int, int>
{
    #region 인스펙터

    [Header("드릴 : 레벨 / 드릴속도")]
    [SerializeField] private int _level;
    [SerializeField] private int _speed;

    #endregion

    public bool CheckFacilityData(int level)
    {
        if (level == _level)
        {
            Debug.Log("드릴 : 레벨 데이터 체크 성공");

            return true;
        }

        else
        {
            Debug.Log("드릴 : 레벨 데이터 체크 실패");

            return false;
        }
    }

    public int ReturnFacilityData(int level)
    {
        return _speed;
    }
}
