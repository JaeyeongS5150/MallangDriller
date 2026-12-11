using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class CFacility_Exchange_LevelData : IFacilityLevelData<int, float>
{
    #region 인스펙터

    [Header("교환소 : 1레벨 수치 / 증가치")]
    [SerializeField] private float _baseAmount = 100f;
    [SerializeField, Range(0f, 100f)] private float _increase;

    #endregion

    public bool CheckFacilityData(int level)
    {
        Debug.Log("연료통 : 레벨 데이터 체크 성공");

        return true;
    }

    public float ReturnFacilityData(int level)
    {
        float result = _baseAmount + ((level - 1) * _increase);

        return result;
    }
}
