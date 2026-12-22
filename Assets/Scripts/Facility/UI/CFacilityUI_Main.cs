using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class CFacilityUI_Main : MonoBehaviour
{
    #region 클래스 내부 구조체

    [Serializable]
    public struct FacilityButtonEntry
    {
        public EFacility facility;
        public Button openButton;
    }

    #endregion

    #region 인스펙터

    [SerializeField] private CFacilityUpgradeUI _upgradeUI;
    [SerializeField] private List<FacilityButtonEntry> _buttons = new();

    #endregion

    private void Awake()
    {
        foreach (var entry in _buttons)
        {
            if (entry.openButton == null || entry.facility == EFacility.None)
            {
                continue;
            }

            EFacility targetFacility = entry.facility;
            entry.openButton.onClick.RemoveAllListeners();
            entry.openButton.onClick.AddListener(() =>
            {
                if (_upgradeUI != null)
                {
                    _upgradeUI.OpenFacility(targetFacility);
                }
            });
        }
    }
}
