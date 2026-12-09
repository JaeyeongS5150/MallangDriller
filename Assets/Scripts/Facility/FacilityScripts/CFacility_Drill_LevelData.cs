using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class CFacility_Drill_LevelData : IFacilityLevelData<int, (int speed, int gasMaximum)>
{
    #region 인스펙터

    [Header("드릴 : 레벨 / 드릴속도 / 연료최대치")]
    [SerializeField] private int _level;
    [SerializeField] private int _speed;
    [SerializeField] private int _gasMaximum;

    #endregion

    public bool CheckFacilityData(int level)
    {
        if (level == _level)
        {
            return true;
        }

        else
        {
            return false;
        }
    }

    public (int, int) ReturnFacilityData(int level)
    {
        return (_speed, _gasMaximum);
    }
}
