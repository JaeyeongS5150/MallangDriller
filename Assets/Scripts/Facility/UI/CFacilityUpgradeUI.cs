using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class CFacilityUpgradeUI : CFacilityPopupUIBase
{
    #region 인스펙터

    [Header("Upgrade")]
    [SerializeField] private Button _upgradeButton;

    [Header("텍스트")]
    [SerializeField] private TMP_Text _upgradeCostText;
    [SerializeField] private TMP_Text _facilityInformation;

    [Header("연동 데이터")]
    [SerializeField] private CFacilityManager _facilityManager;
    [SerializeField] private CFacility_UpgradeCostTable _upgradeCostTable;
    [SerializeField] private List<CFacilityDisplaySO> _displayDataList = new();

    #endregion

    #region 내부변수

    private EFacility _currentFacility = EFacility.None;
    private readonly Dictionary<EFacility, CFacilityDisplaySO> _displayMap = new(); // 초기에 이니셜라이즈 하고 변경 없음
    private Dictionary<EFacility, Func<CFacilityManager, string>> _statFormatters;

    #endregion

    /// <summary>
    /// BSU : UI 이니셜라이저
    /// </summary>
    /// <param name="uiManager"></param>
    public override void Initialize(CFacilityUIManager uiManager)
    {
        base.Initialize(uiManager);

        BuildDisplayMap();
        BuildStatFormatters();

        if (_upgradeButton != null)
        {
            _upgradeButton.onClick.RemoveAllListeners();
            _upgradeButton.onClick.AddListener(OnClickUpgrade);
        }
    }

    /// <summary>
    /// BSU : 팝업 UI 오픈 시 호출
    /// </summary>
    /// <param name="facility"></param>
    public void OpenFacility(EFacility facility)
    {
        if (facility == EFacility.None)
        {
            return;
        }

        _currentFacility = facility;
        _uiManager.OpenPopup(this);
    }

    /// <summary>
    /// BSU : UI의 데이터를 갱신함
    /// </summary>
    public override void Refresh()
    {
        if (_currentFacility == EFacility.None)
        {
            return;
        }

        if (_upgradeCostTable == null || _facilityManager == null)
        {
            return;
        }

        if (_upgradeCostTable.GetUpgradeCost(_currentFacility, out int cost))
        {
            _upgradeCostText.text = $"{cost}G";

            if (_upgradeButton != null)
            {
                _upgradeButton.interactable = true;
            }
        }
        else
        {
            _upgradeCostText.text = "Lv Max";

            if (_upgradeButton != null)
            {
                _upgradeButton.interactable = false;
            }
        }

        if (!_displayMap.TryGetValue(_currentFacility, out var meta))
        {
            _facilityInformation.text = $"{_currentFacility} 정보 없음";
            return;
        }

        int level = _facilityManager.GetFacilityLevel(_currentFacility);
        string statSummary = string.Empty;

        if (_statFormatters.TryGetValue(_currentFacility, out var formatter))
        {
            statSummary = formatter(_facilityManager);
        }

        _facilityInformation.text = $"{meta.displayName}\n" + string.Format(meta.descriptionFormat, level, statSummary);
    }

    /// <summary>
    /// BSU : 버튼 연동 => 업그레이드
    /// </summary>
    private void OnClickUpgrade()
    {
        if (_currentFacility == EFacility.None)
        {
            return;
        }

        _facilityManager.FacilityLevelUp(_currentFacility);
        Refresh();
        CGoldUI.Instance?.Refresh();
    }

    /// <summary>
    /// BSU : 디스플레이 SO 데이터를 시설 enum과 묶어서 내부변수화
    /// </summary>
    private void BuildDisplayMap()
    {
        _displayMap.Clear();

        foreach (var data in _displayDataList)
        {
            if (data != null && data.facility != EFacility.None)
            {
                _displayMap[data.facility] = data;
            }
        }
    }

    /// <summary>
    /// BSU : 디스플레이 SO 를 기반으로 람다식을 활용해서 
    /// </summary>
    private void BuildStatFormatters()
    {
        _statFormatters = new Dictionary<EFacility, Func<CFacilityManager, string>>
        {
            [EFacility.Drill] = m => $"현재 속도 : {m.Data.DrillData}m/s",
            [EFacility.FuelTank] = m => $"현재 용량 : {m.Data.FuelTankData}",
            [EFacility.Exchange] = m => $"현재 판매율 : {m.Data.ExchangeData}%",
            [EFacility.Drone] = m =>
            {
                var d = m.Data.DroneData;
                return $"현재 갯수 : {d.droneAmount}개, 탐지 시간 {d.cooldown}초, 채굴 시간 {d.miningTime}초";
            },
            [EFacility.Storage] = m => BuildStorageSummary(m.Data.StorageData),
        };
    }

    private string BuildStorageSummary(IDictionary<EOre, int> storageData)
    {
        var parts = new List<string>();

        foreach (EOre ore in Enum.GetValues(typeof(EOre)))
        {
            if (ore == EOre.None || ore == EOre.Coal)
            {
                continue;
            }

            if (storageData.TryGetValue(ore, out int count))
            {
                parts.Add($"{GetOreLabel(ore)} : {count}개");
            }
        }

        return string.Join(", ", parts);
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