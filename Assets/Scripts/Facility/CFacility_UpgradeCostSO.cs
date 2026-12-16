using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "Facility_UpgradeCostSO_", menuName = "SO/Facility/UpgradeCost")]
public class CFacility_UpgradeCostSO : ScriptableObject
{
    #region 인스펙터

    [SerializeField] private EFacility _facility;
    [SerializeField] private List<int> _cost;

    #endregion

    public int ReturnCost(int level)
    {
        if (level - 1 < 0)
        {
            Debug.Log("UpgradeCostSO : 잘못된 레벨");

            return 0;
        }

        if (level >= 15)
        {
            Debug.Log("UpgradeCostSO : 레벨 최대");

            return 0;
        }

        return _cost[level - 1];
    }
}
