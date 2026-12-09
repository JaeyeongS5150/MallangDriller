using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "Facility_Drill_LevelDataSO", menuName = "SO/FacilityLevelData/Drill")]
public class CFacility_Drill_LevelDataSO : ScriptableObject, IFacilityLevelDataSO<(int speed, int gasMaximum)>
{
    #region 인스펙터

    [SerializeField] private List<CFacility_Drill_LevelData> _drillLevelData;

    #endregion

    public (int speed, int gasMaximum) GetFacilityLevelData(int level)
    {
        for (int i = 0;  i < _drillLevelData.Count; i++)
        {
            if (_drillLevelData[i].CheckFacilityData(level))
            {
                return _drillLevelData[i].ReturnFacilityData(level);
            }
        }

        Debug.Log($"유효하지 않은 레벨입니다 : {level}");
        
        return (0, 0);
    }
}
