using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// BSU : CGameSessionData 기반 퀘스트 매니저
/// </summary>
public class CQuestManager : MonoBehaviour
{
    [Header("퀘스트 데이터 목록")]
    [SerializeField] private List<CQuestDataSO> _questDataList = new();

    [Header("외부 연동")]
    [SerializeField] private CGoldManager _goldManager;

    private CGameSessionData _session;
    private readonly Dictionary<int, CQuestDataSO> _questMap = new();
    private readonly List<CQuestDataSO> _activeQuests = new();
    private bool _isInitialized = false;

    public IReadOnlyList<CQuestDataSO> AllQuests
    {
        get
        {
            return _questDataList;
        }
    }

    public IReadOnlyList<CQuestDataSO> ActiveQuests
    {
        get
        {
            return _activeQuests;
        }
    }

    public event Action<CQuestDataSO> OnQuestUnlocked;
    public event Action<CQuestDataSO> OnQuestAccepted;
    public event Action<CQuestDataSO> OnQuestCompleted;
    public event Action<string> OnSkillUnlocked;
    public event Action<string> OnPassiveUnlocked;

    private void Awake()
    {
        EnsureInitialized();
    }

    /// <summary>
    /// Awake보다 다른 UI의 OnEnable이 먼저 실행되는 것을 방지하기 위한 지연 초기화
    /// </summary>
    private void EnsureInitialized()
    {
        if (_isInitialized && _session != null)
        {
            return;
        }

        if (_goldManager == null)
        {
            _goldManager = FindObjectOfType<CGoldManager>();
        }

        CGameSessionData session;
        if (CGameSessionHolder.Instance != null && CGameSessionHolder.Instance.Session != null)
        {
            session = CGameSessionHolder.Instance.Session;
        }
        else
        {
            session = new CGameSessionData();
        }

        BindSession(session);
        _isInitialized = true;
    }

    public void BindSession(CGameSessionData session)
    {
        if (session != null)
        {
            _session = session;
        }
        else
        {
            _session = new CGameSessionData();
        }

        _isInitialized = true;
        RebuildQuestMap();
        RebuildActiveQuestsFromSession();
        EvaluateUnlockConditions();
    }

    public void SetGoldManager(CGoldManager goldManager)
    {
        _goldManager = goldManager;
    }

    /// <summary>
    /// BSU : 새 게임/명시적 초기화 전용 (씬 전환 시 호출 금지)
    /// </summary>
    public void ResetSession()
    {
        EnsureInitialized();
        _session.ResetToDefaults();
        RebuildActiveQuestsFromSession();
        EvaluateUnlockConditions();
    }

    private void RebuildQuestMap()
    {
        _questMap.Clear();
        for (int i = 0; i < _questDataList.Count; i++)
        {
            CQuestDataSO quest = _questDataList[i];
            if (quest == null)
            {
                continue;
            }
            _questMap[quest.QuestId] = quest;
        }
    }

    private void RebuildActiveQuestsFromSession()
    {
        _activeQuests.Clear();
        foreach (int questId in _session.ActiveQuestIds)
        {
            CQuestDataSO quest;
            if (_questMap.TryGetValue(questId, out quest) && quest != null)
            {
                _activeQuests.Add(quest);
            }
        }
    }

    public bool TryGetQuest(int questId, out CQuestDataSO quest)
    {
        EnsureInitialized();
        return _questMap.TryGetValue(questId, out quest);
    }

    public EQuestState GetState(int questId)
    {
        EnsureInitialized();

        if (_session.IsQuestCompleted(questId))
        {
            return EQuestState.Completed;
        }

        if (_session.IsQuestActive(questId))
        {
            return EQuestState.Active;
        }

        CQuestDataSO quest;
        if (_questMap.TryGetValue(questId, out quest) && IsUnlockConditionMet(quest))
        {
            return EQuestState.Available;
        }

        return EQuestState.Locked;
    }

    public bool IsActive(int questId)
    {
        EnsureInitialized();
        return _session.IsQuestActive(questId);
    }

    public bool TryGetActiveQuest(int questId, out CQuestDataSO quest)
    {
        EnsureInitialized();
        quest = null;
        if (!IsActive(questId))
        {
            return false;
        }
        return _questMap.TryGetValue(questId, out quest);
    }

    public bool HasReachedLocation(EQuestLocationTrigger zone)
    {
        EnsureInitialized();
        return _session.HasReachedLocation(zone);
    }

    public void NotifyLocationReached(EQuestLocationTrigger zone)
    {
        EnsureInitialized();
        if (zone == EQuestLocationTrigger.None)
        {
            return;
        }

        if (_session.AddReachedLocation(zone))
        {
            EvaluateUnlockConditions();
        }
    }

    public void EvaluateUnlockConditions()
    {
        EnsureInitialized();
        for (int i = 0; i < _questDataList.Count; i++)
        {
            CQuestDataSO quest = _questDataList[i];
            if (quest == null)
            {
                continue;
            }

            int id = quest.QuestId;
            if (_session.IsQuestCompleted(id) || _session.IsQuestActive(id))
            {
                continue;
            }

            if (!IsUnlockConditionMet(quest))
            {
                continue;
            }

            Debug.Log($"[QuestUnlock] ID:{quest.QuestId} / Title:{quest.Title} / UnlockType:{quest.UnlockType} / Zone:{quest.LocationTrigger} / HasReached:{_session.HasReachedLocation(quest.LocationTrigger)}");

            if (OnQuestUnlocked != null)
            {
                OnQuestUnlocked.Invoke(quest);
            }

            if (quest.AutoAcceptOnUnlock)
            {
                AcceptQuest(id);
            }
        }
    }

    public bool AcceptQuest(int questId)
    {
        EnsureInitialized();
        CQuestDataSO quest;
        if (!_questMap.TryGetValue(questId, out quest))
        {
            return false;
        }

        if (_session.IsQuestCompleted(questId) || _session.IsQuestActive(questId))
        {
            return false;
        }

        if (!IsUnlockConditionMet(quest))
        {
            return false;
        }

        if (!_session.ActivateQuest(questId))
        {
            return false;
        }

        _activeQuests.Add(quest);

        if (OnQuestAccepted != null)
        {
            OnQuestAccepted.Invoke(quest);
        }

        return true;
    }

    public void MarkCompleted(int questId)
    {
        EnsureInitialized();
        CQuestDataSO quest;
        if (!_questMap.TryGetValue(questId, out quest))
        {
            return;
        }

        if (_session.IsQuestCompleted(questId))
        {
            return;
        }

        _session.CompleteQuest(questId);

        for (int i = _activeQuests.Count - 1; i >= 0; i--)
        {
            if (_activeQuests[i].QuestId == questId)
            {
                _activeQuests.RemoveAt(i);
            }
        }

        GrantRewards(quest);

        if (OnQuestCompleted != null)
        {
            OnQuestCompleted.Invoke(quest);
        }

        EvaluateUnlockConditions();
    }

    private void GrantRewards(CQuestDataSO quest)
    {
        IReadOnlyList<QuestRewardEntry> rewards = quest.Rewards;
        for (int i = 0; i < rewards.Count; i++)
        {
            QuestRewardEntry reward = rewards[i];
            switch (reward.rewardType)
            {
                case EQuestRewardType.Gold:
                    if (reward.goldAmount > 0)
                    {
                        if (_goldManager != null)
                        {
                            _goldManager.EarnGold(reward.goldAmount);
                        }
                        else
                        {
                            _session.AddGold(reward.goldAmount);
                        }
                    }
                    break;

                case EQuestRewardType.UnlockSkill:
                    if (_session.UnlockSkill(reward.unlockId))
                    {
                        if (OnSkillUnlocked != null)
                        {
                            OnSkillUnlocked.Invoke(reward.unlockId);
                        }
                    }
                    break;

                case EQuestRewardType.UnlockPassive:
                    if (_session.UnlockPassive(reward.unlockId))
                    {
                        if (OnPassiveUnlocked != null)
                        {
                            OnPassiveUnlocked.Invoke(reward.unlockId);
                        }
                    }
                    break;
            }
        }
    }

    private bool IsUnlockConditionMet(CQuestDataSO quest)
    {
        bool prereqOk = ArePrerequisitesCompleted(quest);
        bool hasValidLocation = quest.LocationTrigger != EQuestLocationTrigger.None;
        bool locationOk = hasValidLocation && _session.HasReachedLocation(quest.LocationTrigger);

        switch (quest.UnlockType)
        {
            case EQuestUnlockType.None:
                return true;

            case EQuestUnlockType.PrerequisiteQuest:
                return prereqOk;

            case EQuestUnlockType.ReachLocation:
                return locationOk;

            case EQuestUnlockType.PrerequisiteAndLocation:
                return prereqOk && locationOk;

            default:
                return false;
        }
    }

    private bool ArePrerequisitesCompleted(CQuestDataSO quest)
    {
        IReadOnlyList<int> prereqs = quest.PrerequisiteQuestIds;
        for (int i = 0; i < prereqs.Count; i++)
        {
            if (!_session.IsQuestCompleted(prereqs[i]))
            {
                return false;
            }
        }
        return true;
    }
}