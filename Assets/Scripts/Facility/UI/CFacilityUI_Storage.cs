using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

public class CFacilityUI_Storage : MonoBehaviour
{
    #region 인스펙터

    [Header("창고 UI / 각 갯수를 표시할 텍스트 오브젝트")]
    [SerializeField] private Canvas _storageUI;

    [SerializeField] private TMP_Text _copperCount;
    [SerializeField] private TMP_Text _ironCount;
    [SerializeField] private TMP_Text _goldCount;
    [SerializeField] private TMP_Text _diamondCount;
    [SerializeField] private TMP_Text _abyssiteCount;

    [SerializeField] private Button _enableUIButton;
    [SerializeField] private Button _disableUIButton;

    #endregion

    #region 내부변수

    private Dictionary<EOre, CStorage_Data> _runtimeData;
    private Dictionary<EOre, TMP_Text> _UIData = new Dictionary<EOre, TMP_Text>();

    #endregion

    public void SetUIData(Dictionary<EOre, CStorage_Data> runtimeData)
    {
        _runtimeData = runtimeData;

        _enableUIButton.onClick.AddListener(OnClickEnableStorageUI);
        _disableUIButton.onClick.AddListener(OnClickDisableStorageUI);

        EOre[] ores = (EOre[])Enum.GetValues(typeof(EOre));

        for (int i = 0; i < ores.Length; i++)
        {
            EOre ore = ores[i];

            switch (ore)
            {
                case EOre.None:

                    continue;

                case EOre.Coal:

                    continue;

                case EOre.Copper:

                    _UIData[ore] = _copperCount;

                    break;

                case EOre.Iron:

                    _UIData[ore] = _ironCount;

                    break;

                case EOre.Gold:

                    _UIData[ore] = _goldCount;

                    break;

                case EOre.Diamond:

                    _UIData[ore] = _diamondCount;

                    break;

                case EOre.Abyssite:

                    _UIData[ore] = _abyssiteCount;

                    break;

                default:
                    break;
            }
        }

        RefreshUI();

        _storageUI.enabled = false;
    }

    public void RefreshUI()
    {
        EOre[] ores = (EOre[])Enum.GetValues(typeof(EOre));

        int count = 0;
        int max = 0;

        for (int i = 0;  i < ores.Length; i++)
        {
            EOre ore = ores[i];

            if (ore == EOre.None || ore == EOre.Coal)
            {
                continue;
            }

            if (_runtimeData != null && _runtimeData.TryGetValue(ore, out CStorage_Data data))
            {
                count = _runtimeData[ore].GetCount();
                max = _runtimeData[ore].GetMaximum();
            }

            else
            {
                Debug.LogWarning($"StorageData에 {ore} 키가 없습니다. UI를 0/0으로 설정합니다.");
                _runtimeData[ore] = new CStorage_Data(ore, 0);
                count = 0;
                max = 0;
            }

            _UIData[ore].text = $"{count}/{max}";
        }
    }

    private void OnClickEnableStorageUI()
    {
        _storageUI.enabled = true;
    }

    private void OnClickDisableStorageUI()
    {
        _storageUI.enabled = false;
    }
}