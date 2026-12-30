using UnityEngine;

/// <summary>KYH : 지상에서 퀘스트 보상으로 해금 ID를 받는 즉시 유물 해금</summary>
public class QuestRewardRelay : MonoBehaviour
{
    [Header("퀘스트 매니저")]
    [SerializeField] private CQuestManager _questManager;

    private void OnEnable()
    {
        _questManager.OnSkillUnlocked += QuestRewardLink.UnlockRelic;
        _questManager.OnPassiveUnlocked += QuestRewardLink.UnlockRelic;
    }

    private void OnDisable()
    {
        _questManager.OnSkillUnlocked -= QuestRewardLink.UnlockRelic;
        _questManager.OnPassiveUnlocked -= QuestRewardLink.UnlockRelic;
    }
}
