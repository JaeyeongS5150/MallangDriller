using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CFacilityUI_Storage : MonoBehaviour
{
    #region 인스펙터

    [Header("창고 UI")]
    [SerializeField] private Sprite _copperObject;

    #endregion

    #region 내부변수

    private Dictionary<EOre, CStorage_Data> _runtimeData;

    #endregion

    public void SetUIData(Dictionary<EOre, CStorage_Data> runtimeData)
    {
        _runtimeData = runtimeData;
    }
}

