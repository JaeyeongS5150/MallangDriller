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
    [SerializeField] private TMP_Text _exchangeGuideText;

    [Header("광물 슬롯 / 판매 팝업")]
    [SerializeField] private Transform _oreSlotRoot;
    [SerializeField] private CFacilityUI_OreSlot _oreSlotPrefab;
    [SerializeField] private CFacilityUI_ExchangeSell _exchangeSellUI;

    [Header("연동 데이터")]
    [SerializeField] private CFacilityManager _facilityManager;
    [SerializeField] private CFacility_UpgradeCostTable _upgradeCostTable;
    [SerializeField] private CRuntimeFacility_Storage _storageRuntime;
    [SerializeField] private List<CFacilityDisplaySO> _displayDataList = new();

    #endregion

    #region 내부변수

    private EFacility _currentFacility = EFacility.None;
    private readonly Dictionary<EFacility, CFacilityDisplaySO> _displayMap = new();
    private readonly List<CFacilityUI_OreSlot> _spawnedSlots = new();
    private Dictionary<EFacility, Func<CFacilityManager, string>> _statFormatters;

    #endregion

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

        if (_exchangeSellUI != null)
        {
            _exchangeSellUI.Close();
        }
    }

    /// <summary>
    /// BSU : 현재 Open 요청받은 시설을 받아와서 => 해당 시설의 데이터로 채운 뒤 팝업 오픈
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
    /// BSU : UI 리프레시
    /// </summary>
    public override void Refresh()
    {
        if (_currentFacility == EFacility.None || _upgradeCostTable == null || _facilityManager == null)
        {
            return;
        }

        int cost = 0;

        if (_upgradeCostTable.GetUpgradeCost(_currentFacility, out cost))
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

        CFacilityDisplaySO meta = null;

        if (!_displayMap.TryGetValue(_currentFacility, out meta))
        {
            _facilityInformation.text = $"{_currentFacility} 정보 없음";
            RefreshOreSection(false, false);
            return;
        }

        int level = _facilityManager.GetFacilityLevel(_currentFacility);
        string statSummary = string.Empty;

        Func<CFacilityManager, string> formatter = null;

        if (_statFormatters.TryGetValue(_currentFacility, out formatter))
        {
            statSummary = formatter(_facilityManager);
        }

        _facilityInformation.text = $"{meta.displayName}\n" + string.Format(meta.descriptionFormat, level, statSummary);

        bool isStorage = _currentFacility == EFacility.Storage;
        bool isExchange = _currentFacility == EFacility.Exchange;

        RefreshOreSection(isStorage, isExchange);
    }

    /// <summary>
    /// BSU : 업그레이드 팝업에서 창고/교환소일 때 광물 정보 띄우기
    /// </summary>
    /// <param name="isStorage"></param>
    /// <param name="isExchange"></param>
    private void RefreshOreSection(bool isStorage, bool isExchange)
    {
        bool showSection = isStorage || isExchange;

        if (_oreSlotRoot != null)
        {
            _oreSlotRoot.gameObject.SetActive(showSection);
        }

        if (_exchangeGuideText != null)
        {
            _exchangeGuideText.gameObject.SetActive(isExchange);

            if (isExchange)
            {
                _exchangeGuideText.text = "판매할 광물을 선택하세요";
            }
        }

        if (_exchangeSellUI != null && !isExchange)
        {
            _exchangeSellUI.Close();
        }

        if (!showSection)
        {
            ClearOreSlots();
            return;
        }

        RebuildOreSlots(isStorage, isExchange);
    }

    /// <summary>
    /// BSU : 광물 슬롯 생성 후 데이터 바인드
    /// </summary>
    /// <param name="showMaxCount"></param>
    /// <param name="clickable"></param>
    private void RebuildOreSlots(bool showMaxCount, bool clickable)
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

            CStorage_Data data = null;
            runtimeMap.TryGetValue(ore, out data);

            int currentCount = 0;
            int maxCount = 0;

            if (data != null)
            {
                currentCount = data.GetCount();
                maxCount = data.GetMaximum();
            }

            CFacilityUI_OreSlot slot = Instantiate(_oreSlotPrefab, _oreSlotRoot);

            slot.Bind(
                ore,
                null,
                GetOreLabel(ore),
                currentCount,
                maxCount,
                showMaxCount,
                clickable,
                OnSelectOreForSell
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
        if (_currentFacility != EFacility.Exchange || _exchangeSellUI == null)
        {
            return;
        }

        Debug.Log("판매 버튼 눌러짐");

        _exchangeSellUI.Open(ore, GetOreLabel(ore), () =>
        {
            Refresh();
            CGoldUI.Instance?.Refresh();
        });
    }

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
    /// BSU : 각 업그레이드 팝업의 표시 데이터를 등록하기 위한 매서드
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
    /// BSU : 시설 업그레이드 설명에서 현재 스탯을 표시하기 위한 formatter 생성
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

    /// <summary>
    /// BSU : 창고 시설 업그레이드 설명용 (최대 보유량 표시)
    /// </summary>
    /// <param name="storageData"></param>
    /// <returns></returns>
    private string BuildStorageSummary(IDictionary<EOre, int> storageData)
    {
        if (storageData == null)
        {
            return string.Empty;
        }

        var parts = new List<string>();

        foreach (EOre ore in Enum.GetValues(typeof(EOre)))
        {
            if (ore == EOre.None || ore == EOre.Coal)
            {
                continue;
            }

            int count = 0;

            if (storageData.TryGetValue(ore, out count))
            {
                parts.Add($"{GetOreLabel(ore)} : {count}개");
            }
        }

        return string.Join(", ", parts);
    }

    /// <summary>
    /// BSU : 광물 string 가져오기
    /// </summary>
    /// <param name="ore"></param>
    /// <returns></returns>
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
