using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// BSU : 퀘스트 완료 보상 팝업 (Horizontal 정렬, 골드 우하단 수치, 스킬/동상 아이콘+이름)
/// </summary>
public class CQuestRewardPopupUI : MonoBehaviour
{
    [Header("팝업 UI")]
    [SerializeField] private GameObject _popupRoot;
    [SerializeField] private TMP_Text _headerText;
    [SerializeField] private Transform _rewardHorizontalContainer;
    [SerializeField] private Button _closeButton;

    [Header("보상 데이터 SO")]
    [SerializeField] private CQuestRewardDataSO _rewardData;
    [Tooltip("인스펙터 직접 오버라이드용 (선택)")]
    [SerializeField] private Sprite _goldSpriteOverride;

    [Header("슬롯 프리팹 (Image + 우하단 TMP_Text + 하단/라벨 TMP_Text)")]
    [SerializeField] private GameObject _rewardSlotPrefab;

    private readonly List<GameObject> _spawnedSlots = new();

    private void Awake()
    {
        if (_closeButton != null)
        {
            _closeButton.onClick.AddListener(Hide);
        }

        if (_popupRoot != null)
        {
            _popupRoot.SetActive(false);
        }
    }

    public void ShowRewards(CQuestDataSO quest)
    {
        if (quest == null || _popupRoot == null || _rewardHorizontalContainer == null || _rewardSlotPrefab == null)
            return;

        ClearSlots();

        if (_headerText != null)
        {
            _headerText.text = $"{quest.Title} 완료!";
        }

        IReadOnlyList<QuestRewardEntry> rewards = quest.Rewards;
        for (int i = 0; i < rewards.Count; i++)
        {
            QuestRewardEntry reward = rewards[i];
            GameObject slot = Instantiate(_rewardSlotPrefab, _rewardHorizontalContainer);
            _spawnedSlots.Add(slot);

            // 컨벤션: Icon(Image), AmountText(TMP_Text - 우하단 골드량), NameText(TMP_Text - 스킬/동상명)
            Image iconImg = slot.transform.Find("Icon")?.GetComponent<Image>();
            TMP_Text amountText = slot.transform.Find("AmountText")?.GetComponent<TMP_Text>();
            TMP_Text nameText = slot.transform.Find("NameText")?.GetComponent<TMP_Text>();

            if (reward.rewardType == EQuestRewardType.Gold)
            {
                Sprite goldSprite = _goldSpriteOverride != null
                    ? _goldSpriteOverride
                    : (_rewardData != null ? _rewardData.GoldSprite : null);

                if (iconImg != null) iconImg.sprite = goldSprite;
                if (amountText != null)
                {
                    amountText.gameObject.SetActive(true);
                    amountText.text = $"+{reward.goldAmount}";
                }
                if (nameText != null)
                {
                    nameText.gameObject.SetActive(false);
                }
            }
            else
            {
                Sprite unlockSprite = null;
                string label = reward.unlockId;

                if (_rewardData != null && _rewardData.TryGetUnlockInfo(reward.unlockId, out Sprite mappedIcon, out string mappedLabel))
                {
                    unlockSprite = mappedIcon;
                    label = mappedLabel;
                }

                if (iconImg != null) iconImg.sprite = unlockSprite;
                if (amountText != null)
                {
                    amountText.gameObject.SetActive(false);
                }
                if (nameText != null)
                {
                    nameText.gameObject.SetActive(true);
                    nameText.text = label;
                }
            }
        }

        _popupRoot.SetActive(true);
        _popupRoot.transform.SetAsLastSibling();
    }

    public void Hide()
    {
        if (_popupRoot != null)
        {
            _popupRoot.SetActive(false);
        }
        ClearSlots();
    }

    private void ClearSlots()
    {
        for (int i = 0; i < _spawnedSlots.Count; i++)
        {
            if (_spawnedSlots[i] != null)
            {
                Destroy(_spawnedSlots[i]);
            }
        }
        _spawnedSlots.Clear();
    }
}