using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "Facility_Storage_LevelDataSO", menuName = "SO/FacilityLevelData/Storage")]
public class CFacility_Storage_LevelDataSO : ScriptableObject, IFacilityLevelDataSO<Dictionary<EOre, int>>
{
    #region ¿ŒΩ∫∆Â≈Õ

    [SerializeField] private List<CFacility_Storage_LevelData> _storageLevelData;

    #endregion

    public Dictionary<EOre, int> GetFacilityLevelData(int level)
    {
        var dict = new Dictionary<EOre, int>();
        Array ores = Enum.GetValues(typeof(EOre));

        for (int i = 0; i < ores.Length; i++)
        {
            EOre ore = (EOre)ores.GetValue(i);

            if (ore == EOre.None)
            {
                continue;
            }

            for (int j = 0; j < _storageLevelData.Count; j++)
            {
                if (_storageLevelData[j].CheckFacilityData(ore))
                {
                    dict[ore] = _storageLevelData[j].ReturnFacilityData(level);

                    break;
                }
            }
        }

        return dict;
    }
}
