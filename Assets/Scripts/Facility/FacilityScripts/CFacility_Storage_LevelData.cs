using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class CFacility_Storage_LevelData : IFacilityLevelData<EOre, int>
{
    #region 인스펙터

    [Header("창고 : 광물 / 1레벨 수치 / 레벨당 증가치")]
    [SerializeField] private EOre _ore;
    [SerializeField] private int _baseAmount;
    [SerializeField] private int _increase;

    #endregion

    public bool CheckFacilityData(EOre ore)
    {
        if (ore == _ore)
        {
            Debug.Log("창고 : 레벨 데이터 체크 성공");

            return true;
        }

        Debug.Log("창고 : 레벨 데이터 체크 실패");

        return false;
    }

    public int ReturnFacilityData(int level)
    {
        int result = _baseAmount + ((level - 1) * _increase);

        return result;
    }
}
