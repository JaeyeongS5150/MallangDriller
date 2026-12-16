using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CGoldManager : MonoBehaviour
{
    #region 인스펙터

    [SerializeField] private CTest_UI _testUI;

    #endregion

    #region 내부변수

    private int _gold = 0;

    #endregion

    public void Initialize()
    {
        _gold = 0;
    }

    public void EarnGold(int gold)
    {
        _gold += gold;

        _testUI.RefreshGold();
    }

    public bool UseGold(int gold)
    {
        if (gold <= _gold)
        {
            Debug.Log($"골드 사용 : {gold}");

            _gold -= gold;

            _testUI.RefreshGold();

            return true;
        }

        else
        {
            Debug.Log($"골드 부족, 현재 골드 : {_gold}");

            return false;
        }
    }

    public int GetGold()
    {
        return _gold;
    }
}
