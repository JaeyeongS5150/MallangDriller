using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// BSU : 교환소 전용 광물 선택/판매 팝업 UI
/// </summary>
public class CFacilityUI_Exchange : CFacilityPopupUIBase
{
    #region 인스펙터

    [Header("텍스트")]
    [SerializeField] private TMP_Text _guideText;

    [Header("광물 슬롯 / 판매 팝업")]
    [SerializeField] private Transform _oreSlotRoot;
    [SerializeField] private CFacilityUI_OreSlot _oreSlotPrefab;
    [SerializeField] private CFacilityUI_ExchangeSell _exchangeSellUI;

    [Header("연동 데이터")]
    [SerializeField] private CRuntimeFacility_Storage _storageRuntime;

    #endregion

    #region 내부변수

    private readonly List<CFacilityUI_OreSlot> _spawnedSlots = new();

    #endregion

    public override void Initialize(CFacilityUIManager uiManager)
    {
        base.Initialize(uiManager);

        if (_exchangeSellUI != null)
        {
            _exchangeSellUI.Close();
        }
    }

    public void OpenExchange()
    {
        if (_exchangeSellUI != null)
        {
            _exchangeSellUI.Close();
        }

        _uiManager.OpenPopup(this);
    }

    public override void Refresh()
    {
        if (_guideText != null)
        {
            _guideText.text = "판매할 광물을 선택하세요";
        }

        RebuildOreSlots();
    }

    private void RebuildOreSlots()
    {
        ClearOreSlots();

        if (_oreSlotRoot == null || _oreSlotPrefab == null || _storageRuntime == null)
        {
            return;
        }

        var runtimeMap = _storageRuntime.GetStorageRuntimeData();

        if (runtimeMap == null)
        {
            return;
        }

        foreach (EOre ore in Enum.GetValues(typeof(EOre)))
        {
            if (ore == EOre.None || ore == EOre.Coal)
            {
                continue;
            }

            runtimeMap.TryGetValue(ore, out CStorage_Data data);

            int currentCount = data != null ? data.GetCount() : 0;
            int maxCount = data != null ? data.GetMaximum() : 0;

            CFacilityUI_OreSlot slot = Instantiate(_oreSlotPrefab, _oreSlotRoot);

            slot.Bind(
                ore,
                null,
                GetOreLabel(ore),
                currentCount,
                maxCount,
                showMaxCount: false,
                clickable: true,
                onClick: OnSelectOreForSell
            );

            _spawnedSlots.Add(slot);
        }
    }

    private void ClearOreSlots()
    {
        for (int i = 0; i < _spawnedSlots.Count; i++)
        {
            if (_spawnedSlots[i] != null)
            {
                Destroy(_spawnedSlots[i].gameObject);
            }
        }

        _spawnedSlots.Clear();
    }

    private void OnSelectOreForSell(EOre ore)
    {
        if (ore == EOre.None || ore == EOre.Coal || _exchangeSellUI == null)
        {
            return;
        }

        _exchangeSellUI.Open(ore, GetOreLabel(ore), () =>
        {
            Refresh();
        });
    }

    private string GetOreLabel(EOre ore)
    {
        switch (ore)
        {
            case EOre.Copper:
                return "구리";
            case EOre.Iron:
                return "철";
            case EOre.Gold:
                return "금";
            case EOre.Diamond:
                return "다이아몬드";
            case EOre.Abyssite:
                return "심연석";
            default:
                return ore.ToString();
        }
    }
}