using UnityEngine;

[System.Serializable]
public class CFacility_Drone_LevelData : IFacilityLevelData<int, (int, float, float)>
{
    #region 인스펙터

    [Header("드론 : 레벨 / 드론 수 / 탐지 주기 / 채굴 시간")]
    [SerializeField] private int _level;
    [SerializeField] private int _amount;
    [SerializeField] private float _cooldown;
    [SerializeField] private float _miningTime;

    #endregion

    public bool CheckFacilityData(int level)
    {
        if (_level == level)
        {
            Debug.Log("드론 시설 : 레벨 데이터 체크 성공");

            return true;
        }

        else
        {
            Debug.Log("드론 시설 : 레벨 데이터 체크 실패");

            return false;
        }
    }

    public (int, float, float) ReturnFacilityData(int level)
    {
        if (level == _level)
        {
            return (_amount,  _cooldown, _miningTime);
        }

        else
        {
            Debug.Log("레벨 일치하지 않음, 오류 점검 필요");

            return (0, 0f, 0f);
        }
    }
}
