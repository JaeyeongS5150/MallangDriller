using System;
using System.Collections.Generic;
using MallangDriller.Drilling;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>KYH : 출격 시 출발 구역 선택 팝업 (스타트 대시로 열린 구역만 선택 가능)</summary>
public class SortieZonePopup : MonoBehaviour
{
    [Header("팝업")]
    [SerializeField] private GameObject _popupRoot;
    [SerializeField] private Button _dimButton;

    [Header("구역 버튼 · 문구 (1구역부터)")]
    [SerializeField] private List<Button> _zoneButtons = new List<Button>();
    [SerializeField] private List<TMP_Text> _zoneLabels = new List<TMP_Text>();

    private readonly List<UnityEngine.Events.UnityAction> _zoneListeners = new List<UnityEngine.Events.UnityAction>();
    private Action<int> _onSelected;

    /// <summary>KYH : 출발 구역 선택 팝업이 열려 있는지</summary>
    public bool IsOpen => _popupRoot.activeSelf;

    private void Awake()
    {
        _popupRoot.SetActive(false);

        for (int i = 0; i < _zoneButtons.Count; i++)
        {
            int zone = i + 1;
            _zoneListeners.Add(() => HandleZoneClicked(zone));
        }
    }

    private void OnEnable()
    {
        _dimButton.onClick.AddListener(Close);
        PopupManager.Instance.OnEscapeWithoutPopup += HandleEscape;

        for (int i = 0; i < _zoneButtons.Count; i++)
        {
            _zoneButtons[i].onClick.AddListener(_zoneListeners[i]);
        }
    }

    private void OnDisable()
    {
        _dimButton.onClick.RemoveListener(Close);

        if (PopupManager.HasInstance)
        {
            PopupManager.Instance.OnEscapeWithoutPopup -= HandleEscape;
        }

        for (int i = 0; i < _zoneButtons.Count; i++)
        {
            _zoneButtons[i].onClick.RemoveListener(_zoneListeners[i]);
        }
    }

    /// <summary>KYH : 열린 구역 수만큼 버튼을 활성화하고 팝업 열기 (선택하면 구역 번호 전달)</summary>
    public void Open(int unlockedZones, Action<int> onSelected)
    {
        _onSelected = onSelected;

        for (int i = 0; i < _zoneButtons.Count; i++)
        {
            int zone = i + 1;
            bool isUnlocked = zone <= unlockedZones;

            _zoneButtons[i].interactable = isUnlocked;
            _zoneLabels[i].text = isUnlocked ? $"{zone}구역\n{GetStartText(zone)}" : $"{zone}구역\n잠김";
        }

        _popupRoot.SetActive(true);
    }

    public void Close()
    {
        _popupRoot.SetActive(false);
        _onSelected = null;
    }

    private void HandleZoneClicked(int zone)
    {
        Action<int> onSelected = _onSelected;

        Close();
        onSelected?.Invoke(zone);
    }

    private void HandleEscape()
    {
        if (IsOpen)
        {
            Close();
        }
    }

    private static string GetStartText(int zone)
    {
        return zone == SortieRequest.DefaultZone ? "처음부터" : $"{DisplayFormat.Meter(DrillStartZones.GetDepth(zone))}m부터";
    }
}
