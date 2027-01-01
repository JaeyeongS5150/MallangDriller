using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>KYH : 1층 연구소 팝업 (화면 전체 · 시설 5개 버튼 → 시설 강화 팝업)</summary>
public class FacilityLabPopup : MonoBehaviour, IEscapeLayer
{
    /// <summary>KYH : 시설 하나의 버튼 · 이름표</summary>
    [Serializable]
    public struct FacilityButtonEntry
    {
        public EFacility facility;
        public Button button;
        public TMP_Text label;
    }

    [Header("연구소 건물 · 팝업")]
    [SerializeField] private FacilityBuildingClickTarget _labBuilding;
    [SerializeField] private GameObject _popupRoot;
    [SerializeField] private Button _dimButton;

    [Header("시설 버튼")]
    [SerializeField] private List<FacilityButtonEntry> _buttons = new List<FacilityButtonEntry>();

    [Header("시설 데이터 · 강화 팝업")]
    [SerializeField] private CFacilityManager _facilityManager;
    [SerializeField] private CFacilityUpgradeUI _upgradeUI;
    [SerializeField] private BasePopupGroup _popupGroup;

    private readonly List<UnityAction> _buttonListeners = new List<UnityAction>();

    /// <summary>KYH : 연구소 팝업이 열려 있는지</summary>
    public bool IsOpen => _popupRoot.activeSelf;

    /// <summary>KYH : 시설 버튼을 눌렀을 때</summary>
    public event Action<EFacility> OnFacilitySelected;

    private void Awake()
    {
        _popupRoot.SetActive(false);
    }

    private void OnEnable()
    {
        _labBuilding.OnClicked += Open;
        _dimButton.onClick.AddListener(Close);
        _facilityManager.OnFacilityChanged += HandleFacilityChanged;

        foreach (FacilityButtonEntry entry in _buttons)
        {
            EFacility facility = entry.facility;
            UnityAction listener = () => SelectFacility(facility);

            entry.button.onClick.AddListener(listener);
            _buttonListeners.Add(listener);
        }
    }

    private void OnDisable()
    {
        _labBuilding.OnClicked -= Open;
        _dimButton.onClick.RemoveListener(Close);
        _facilityManager.OnFacilityChanged -= HandleFacilityChanged;

        if (PopupManager.HasInstance)
        {
            PopupManager.Instance.RemoveSceneLayer(this);
        }

        for (int i = 0; i < _buttons.Count && i < _buttonListeners.Count; i++)
        {
            _buttons[i].button.onClick.RemoveListener(_buttonListeners[i]);
        }

        _buttonListeners.Clear();
    }

    #region ==== 열기 · 닫기 ====

    /// <summary>KYH : 연구소 팝업 열기 (다른 시설 팝업은 먼저 닫음)</summary>
    public void Open()
    {
        bool wasOpen = IsOpen;

        _popupGroup.CloseAll();
        _popupRoot.SetActive(true);
        PopupManager.Instance.PushSceneLayer(this);
        RefreshLabels();

        if (!wasOpen && !FadeUI.IsTransitioning && AudioManager.HasInstance)
        {
            AudioManager.Instance.PlayPopupOpen();
        }
    }

    /// <summary>KYH : 연구소 팝업 닫기 (위에 떠 있는 강화 팝업도 함께 닫음)</summary>
    public void Close()
    {
        bool wasOpen = IsOpen;

        _popupGroup.CloseAll();
        _popupRoot.SetActive(false);

        if (PopupManager.HasInstance)
        {
            PopupManager.Instance.RemoveSceneLayer(this);
        }

        if (wasOpen && !FadeUI.IsTransitioning && AudioManager.HasInstance)
        {
            AudioManager.Instance.PlayPopupClose();
        }
    }

    /// <summary>KYH : 시설 선택 알림 후 강화 팝업 열기</summary>
    private void SelectFacility(EFacility facility)
    {
        OnFacilitySelected?.Invoke(facility);
        _upgradeUI.OpenFacility(facility);
    }

    /// <summary>KYH : ESC : 판매 팝업 → 강화 팝업 → 연구소 팝업 순서로 하나씩 닫기</summary>
    public void HandleEscape()
    {
        if (_popupGroup.CloseTopmost())
        {
            return;
        }

        if (IsOpen)
        {
            Close();
        }
    }

    #endregion ==== 열기 · 닫기 ====

    #region ==== 표시 ====

    private void HandleFacilityChanged(EFacility facility)
    {
        if (IsOpen)
        {
            RefreshLabels();
        }
    }

    /// <summary>KYH : 버튼마다 시설 이름 · 현재 레벨 표시</summary>
    private void RefreshLabels()
    {
        foreach (FacilityButtonEntry entry in _buttons)
        {
            entry.label.text = $"{GetFacilityName(entry.facility)}\n\nLv.{_facilityManager.GetFacilityLevel(entry.facility)}";
        }
    }

    /// <summary>KYH : 시설 한글 이름</summary>
    private static string GetFacilityName(EFacility facility)
    {
        switch (facility)
        {
            case EFacility.Drill:
                return "드릴";

            case EFacility.Drone:
                return "드론";

            case EFacility.Storage:
                return "창고";

            case EFacility.FuelTank:
                return "연료";

            case EFacility.Exchange:
                return "교환소";

            default:
                return facility.ToString();
        }
    }

    #endregion ==== 표시 ====
}
