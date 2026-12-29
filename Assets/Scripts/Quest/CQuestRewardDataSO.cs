using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public struct RewardSpriteEntry
{
    public EQuestRewardType rewardType;
    [Tooltip("UnlockSkill / UnlockPassive일 때 매칭할 ID (Gold는 비워도 됨)")]
    public string unlockId;
    public Sprite icon;
    [Tooltip("팝업에 표시할 이름 (비워두면 unlockId 사용)")]
    public string displayName;
}

/// <summary>
/// BSU : 퀘스트 보상 아이콘 및 표시 이름 매핑 SO
/// </summary>
[CreateAssetMenu(fileName = "CQuestRewardData_", menuName = "SO/Quest/QuestRewardData")]
public class CQuestRewardDataSO : ScriptableObject
{
    [SerializeField] private Sprite _goldSprite;
    [SerializeField] private List<RewardSpriteEntry> _unlockEntries = new();

    public Sprite GoldSprite => _goldSprite;

    public bool TryGetUnlockInfo(string unlockId, out Sprite icon, out string label)
    {
        icon = null;
        label = unlockId;

        for (int i = 0; i < _unlockEntries.Count; i++)
        {
            RewardSpriteEntry entry = _unlockEntries[i];
            if (string.Equals(entry.unlockId, unlockId, StringComparison.Ordinal))
            {
                icon = entry.icon;
                label = string.IsNullOrWhiteSpace(entry.displayName) ? unlockId : entry.displayName;
                return true;
            }
        }

        return false;
    }
}