using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// BSU : CQuestManager에서 해금된 퀘스트만 골라 스크롤 카드로 표시하는 보드 UI
/// </summary>
public class CQuestBoardUI : MonoBehaviour
{
    [Header("보드 루트")]
    [SerializeField] private GameObject _boardRoot;
    [SerializeField] private Button _closeButton;

    [Header("스크롤 리스트")]
    [SerializeField] private Transform _cardContentRoot;
    [SerializeField] private CQuestBoardCardUI _cardPrefab;

    [Header("연동")]
    [SerializeField] private CQuestManager _questManager;
    [SerializeField] private CQuestBoard _questBoard;
    [SerializeField] private CRuntimeFacility_Storage _storageRuntime;
    [SerializeField] private CQuestRewardPopupUI _rewardPopupUI;

    private readonly List<CQuestBoardCardUI> _spawnedCards = new();

    private void Awake()
    {
        if (_closeButton != null)
        {
            _closeButton.onClick.AddListener(HideBoard);
        }

        if (_boardRoot != null)
        {
            _boardRoot.SetActive(false);
        }
    }

    private void OnDestroy()
    {
        if (_closeButton != null)
        {
            _closeButton.onClick.RemoveListener(HideBoard);
        }
    }

    private void OnEnable()
    {
        if (_questManager != null)
        {
            _questManager.OnQuestUnlocked += HandleQuestEvent;
            _questManager.OnQuestAccepted += HandleQuestEvent;
            _questManager.OnQuestCompleted += HandleQuestEvent;
        }

        RefreshList();
    }

    private void OnDisable()
    {
        if (_questManager != null)
        {
            _questManager.OnQuestUnlocked -= HandleQuestEvent;
            _questManager.OnQuestAccepted -= HandleQuestEvent;
            _questManager.OnQuestCompleted -= HandleQuestEvent;
        }
    }

    private void HandleQuestEvent(CQuestDataSO _)
    {
        if (gameObject.activeInHierarchy)
        {
            RefreshList();
        }
    }

    public void ToggleBoard()
    {
        if (_boardRoot == null)
        {
            return;
        }

        bool next = !_boardRoot.activeSelf;
        _boardRoot.SetActive(next);
        if (next)
        {
            RefreshList();
        }

        if (AudioManager.HasInstance && !FadeUI.IsTransitioning)
        {
            if (next)
            {
                AudioManager.Instance.PlayPopupOpen();
            }
            else
            {
                AudioManager.Instance.PlayPopupClose();
            }
        }
    }

    public void HideBoard()
    {
        if (_boardRoot == null || !_boardRoot.activeSelf)
        {
            return;
        }

        _boardRoot.SetActive(false);

        if (AudioManager.HasInstance && !FadeUI.IsTransitioning)
        {
            AudioManager.Instance.PlayPopupClose();
        }
    }

    public void RefreshList()
    {
        ClearCards();

        if (_cardContentRoot == null || _cardPrefab == null || _questManager == null)
        {
            return;
        }

        IReadOnlyList<CQuestDataSO> quests = _questManager.AllQuests;
        if (quests == null)
        {
            return;
        }

        for (int i = 0; i < quests.Count; i++)
        {
            CQuestDataSO quest = quests[i];
            if (quest == null)
            {
                continue;
            }

            EQuestState state = _questManager.GetState(quest.QuestId);

            // 잠금 상태인 퀘스트는 보드에 노출하지 않음
            if (state == EQuestState.Locked)
            {
                continue;
            }

            int totalRequiredCount = 0;
            int totalCurrentCount = 0;
            bool hasAllRequirements = HasAllRequiredOres(quest, out totalCurrentCount, out totalRequiredCount);

            bool canSubmit = (state == EQuestState.Active) && hasAllRequirements;

            string storageName = "NULL";
            if (_storageRuntime != null)
            {
                storageName = $"{_storageRuntime.gameObject.name}#{_storageRuntime.GetInstanceID()}";
            }

            Debug.Log($"[QuestBoardCheck] ID:{quest.QuestId} | State:{state} | ReqAll:{hasAllRequirements} | Owned/Need:{totalCurrentCount}/{totalRequiredCount} | CanSubmit:{canSubmit} | Storage:{storageName}");

            CQuestBoardCardUI card = Instantiate(_cardPrefab, _cardContentRoot);
            card.Bind(quest, state, canSubmit, totalCurrentCount, totalRequiredCount, OnClickSubmitQuest);
            _spawnedCards.Add(card);
        }
    }

    private bool HasAllRequiredOres(CQuestDataSO quest, out int currentCount, out int requiredCount)
    {
        currentCount = 0;
        requiredCount = 0;

        if (quest == null)
        {
            return true;
        }

        IReadOnlyList<QuestOreRequirement> reqs = quest.RequiredOres;
        if (reqs == null || reqs.Count == 0)
        {
            return true;
        }

        bool allOk = true;
        for (int r = 0; r < reqs.Count; r++)
        {
            QuestOreRequirement req = reqs[r];
            if (req.ore == EOre.None || req.ore == EOre.Coal)
            {
                continue;
            }

            int need = req.requiredCount;
            int owned = GetStorageOreCount(req.ore);

            requiredCount += need;
            currentCount += Mathf.Min(owned, need);

            Debug.Log($"[QuestBoardOre] ID:{quest.QuestId} | Ore:{req.ore} | Owned:{owned} / Need:{need}");

            if (owned < need)
            {
                allOk = false;
            }
        }

        return allOk;
    }

    private int GetStorageOreCount(EOre ore)
    {
        if (_storageRuntime == null)
        {
            return 0;
        }

        return _storageRuntime.GetOreAmount(ore);
    }

    private void OnClickSubmitQuest(CQuestDataSO quest)
    {
        if (quest == null || _questManager == null)
        {
            return;
        }

        int currentCount = 0;
        int requiredCount = 0;
        if (!HasAllRequiredOres(quest, out currentCount, out requiredCount))
        {
            return;
        }

        if (_storageRuntime != null)
        {
            IReadOnlyList<QuestOreRequirement> reqs = quest.RequiredOres;
            if (reqs != null)
            {
                for (int i = 0; i < reqs.Count; i++)
                {
                    QuestOreRequirement req = reqs[i];
                    if (req.ore == EOre.None || req.ore == EOre.Coal || req.requiredCount <= 0)
                    {
                        continue;
                    }

                    if (!_storageRuntime.RemoveOre(req.ore, req.requiredCount))
                    {
                        return;
                    }
                }
            }
        }

        _questManager.MarkCompleted(quest.QuestId);

        if (_questManager.GetState(quest.QuestId) == EQuestState.Completed && AudioManager.HasInstance)
        {
            AudioManager.Instance.PlayQuestComplete();
        }

        if (_rewardPopupUI != null)
        {
            _rewardPopupUI.ShowRewards(quest);
        }

        RefreshList();
    }

    private void ClearCards()
    {
        for (int i = 0; i < _spawnedCards.Count; i++)
        {
            if (_spawnedCards[i] != null)
            {
                Destroy(_spawnedCards[i].gameObject);
            }
        }
        _spawnedCards.Clear();
    }
}