using System;
using System.Collections.Generic;
using MallangDriller.Drilling;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>KYH : 출격 시 출발 구역 선택 팝업 (스타트 대시로 열린 구역만 선택 가능)</summary>
public class SortieZonePopup : MonoBehaviour, IEscapeLayer
{
    [Header("팝업")]
    [SerializeField] private GameObject _popupRoot;
    [SerializeField] private Button _dimButton;

    [Header("해금 조건 안내용 퀘스트 목록")]
    [SerializeField] private CQuestManager _questManager;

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
            PopupManager.Instance.RemoveSceneLayer(this);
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
            _zoneLabels[i].text = isUnlocked ? $"{zone}구역\n{GetStartText(zone)}" : $"{zone}구역\n{GetLockedText(zone)}";
        }

        _popupRoot.SetActive(true);
        PopupManager.Instance.PushSceneLayer(this);
    }

    public void Close()
    {
        _popupRoot.SetActive(false);
        _onSelected = null;

        if (PopupManager.HasInstance)
        {
            PopupManager.Instance.RemoveSceneLayer(this);
        }
    }

    private void HandleZoneClicked(int zone)
    {
        Action<int> onSelected = _onSelected;

        Close();
        onSelected?.Invoke(zone);
    }

    /// <summary>KYH : ESC로 닫기</summary>
    public void HandleEscape()
    {
        if (IsOpen)
        {
            Close();
        }
    }

    /// <summary>KYH : 잠긴 구역의 해금 조건 (그 구역을 여는 퀘스트 이름 · 찾지 못하면 잠김만)</summary>
    private string GetLockedText(int zone)
    {
        string questTitle = FindUnlockQuestTitle(QuestRewardLink.GetStartZoneUnlockId(zone));

        return string.IsNullOrEmpty(questTitle)
            ? "잠김"
            : $"<size=60%><color=#D9D9D9>잠김\n'{questTitle}'\n퀘스트 완료 시 해금</color></size>";
    }

    /// <summary>KYH : 보상으로 해당 해금 ID를 주는 퀘스트 이름</summary>
    private string FindUnlockQuestTitle(string unlockId)
    {
        if (_questManager == null || string.IsNullOrEmpty(unlockId))
        {
            return null;
        }

        foreach (CQuestDataSO quest in _questManager.AllQuests)
        {
            if (quest == null)
            {
                continue;
            }

            foreach (QuestRewardEntry reward in quest.Rewards)
            {
                if (reward.unlockId == unlockId)
                {
                    return quest.Title;
                }
            }
        }

        return null;
    }

    private static string GetStartText(int zone)
    {
        return zone == SortieRequest.DefaultZone ? "처음부터" : $"{DisplayFormat.Meter(DrillStartZones.GetDepth(zone))}m부터";
    }
}
