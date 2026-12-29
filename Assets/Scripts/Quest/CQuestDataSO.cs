using System;
using System.Collections.Generic;
using UnityEngine;

public enum EQuestUnlockType
{
    None = 0,
    PrerequisiteQuest = 1,
    ReachLocation = 2,
    PrerequisiteAndLocation = 3
}

public enum EQuestLocationTrigger
{
    None = 0,
    Zone_1 = 1,
    Zone_2 = 2,
    Zone_3 = 3,
    Zone_4 = 4,
    Zone_5 = 5
}

public enum EQuestRewardType
{
    Gold = 0,
    UnlockSkill = 1,
    UnlockPassive = 2
}

public enum EQuestState
{
    Locked = 0,
    Available = 1,
    Active = 2,
    Completed = 3
}

[Serializable]
public struct QuestOreRequirement
{
    public EOre ore;
    [Min(1)] public int requiredCount;
}

[Serializable]
public struct QuestRewardEntry
{
    public EQuestRewardType rewardType;
    [Min(0)] public int goldAmount;
    public string unlockId; // 스킬/패시브 ID (임시 해금 플래그용)
}

/// <summary>
/// BSU : 개별 퀘스트 정의 ScriptableObject
/// </summary>
[CreateAssetMenu(fileName = "CQuestData_", menuName = "SO/Quest/Quest Data")]
public class CQuestDataSO : ScriptableObject
{
    [Header("식별 정보")]
    [SerializeField] private int _questId;
    [SerializeField] private string _questKey;
    [SerializeField] private string _title;
    [TextArea(2, 4)][SerializeField] private string _description;

    [Header("해금 / 호출 조건")]
    [SerializeField] private EQuestUnlockType _unlockType = EQuestUnlockType.None;
    [SerializeField] private List<int> _prerequisiteQuestIds = new();
    [SerializeField] private EQuestLocationTrigger _locationTrigger = EQuestLocationTrigger.None;
    [Tooltip("해금 조건 만족 시 자동으로 진행 중 목록에 등록할지 여부")]
    [SerializeField] private bool _autoAcceptOnUnlock = true;

    [Header("완료 조건 (광물 납품)")]
    [SerializeField] private List<QuestOreRequirement> _requiredOres = new();

    [Header("보상")]
    [SerializeField] private List<QuestRewardEntry> _rewards = new();

    public int QuestId => _questId;
    public string QuestKey => _questKey;
    public string Title => _title;
    public string Description => _description;
    public EQuestUnlockType UnlockType => _unlockType;
    public IReadOnlyList<int> PrerequisiteQuestIds => _prerequisiteQuestIds;
    public EQuestLocationTrigger LocationTrigger => _locationTrigger;
    public bool AutoAcceptOnUnlock => _autoAcceptOnUnlock;
    public IReadOnlyList<QuestOreRequirement> RequiredOres => _requiredOres;
    public IReadOnlyList<QuestRewardEntry> Rewards => _rewards;
}