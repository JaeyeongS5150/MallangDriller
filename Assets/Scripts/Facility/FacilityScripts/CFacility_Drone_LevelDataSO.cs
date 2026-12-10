using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "Facility_Drone_LevelDataSO", menuName = "SO/Facility/LevelData/Drone")]
public class CFacility_Drone_LevelDataSO : ScriptableObject, IFacilityLevelDataSO<(int droneAmount, float cooldown, float miningTime)>
{
    #region 인스펙터

    [SerializeField] private List<CFacility_Drone_LevelData> _droneLevelData;

    #endregion

    public (int droneAmount, float cooldown, float miningTime) GetFacilityLevelData(int level)
    {
        for (int i = 0; i < _droneLevelData.Count; i++)
        {
            if (_droneLevelData[i].CheckFacilityData(level))
            {
                return _droneLevelData[i].ReturnFacilityData(level);
            }
        }

        Debug.Log($"유효하지 않은 레벨입니다 : {level}");

        return (0, 0f, 0f);
    }
}
