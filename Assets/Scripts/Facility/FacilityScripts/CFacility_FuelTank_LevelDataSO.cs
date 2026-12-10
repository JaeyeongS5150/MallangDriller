using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "Facility_FuelTank_LevelDataSO", menuName = "SO/Facility/LevelData/FuelTank")]
public class CFacility_FuelTank_LevelDataSO : ScriptableObject, IFacilityLevelDataSO<int>
{
    #region 인스펙터

    [SerializeField] private List<CFacility_FuelTank_LevelData> _fuelTankLevelData;

    #endregion

    public int GetFacilityLevelData(int level)
    {
        for (int i = 0; i < _fuelTankLevelData.Count; i++)
        {
            if (_fuelTankLevelData[i].CheckFacilityData(level))
            {
                return _fuelTankLevelData[i].ReturnFacilityData(level);
            }
        }

        Debug.Log($"유효하지 않은 레벨입니다 : {level}");

        return 0;
    }
}
