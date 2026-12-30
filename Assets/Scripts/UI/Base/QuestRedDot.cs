using System.Collections.Generic;
using UnityEngine;

/// <summary>KYH : 납품 조건을 채운 진행 중 퀘스트가 있으면 레드닷 표시 (교환소 건물 · 교환소 팝업의 퀘스트 버튼)</summary>
public class QuestRedDot : MonoBehaviour
{
    [Header("퀘스트 매니저 · 게시판")]
    [SerializeField] private CQuestManager _questManager;
    [SerializeField] private CQuestBoard _questBoard;

    [Header("레드닷")]
    [SerializeField] private List<GameObject> _dots = new List<GameObject>();
    [SerializeField, Min(0.05f)] private float _checkInterval = 0.25f;

    private float _elapsed;
    private bool _isShown;

    private void Start()
    {
        Refresh();
    }

    /// <summary>KYH : 창고 재고 변화를 정한 간격마다 확인 (재고 변경 이벤트가 없어 주기 확인)</summary>
    private void Update()
    {
        _elapsed += Time.unscaledDeltaTime;

        if (_elapsed < _checkInterval)
        {
            return;
        }

        _elapsed = 0f;
        Refresh();
    }

    /// <summary>KYH : 제출 가능한 퀘스트 유무가 바뀔 때만 레드닷 켜고 끄기</summary>
    private void Refresh()
    {
        bool hasSubmittable = HasSubmittableQuest();

        if (hasSubmittable == _isShown)
        {
            return;
        }

        _isShown = hasSubmittable;

        foreach (GameObject dot in _dots)
        {
            dot.SetActive(hasSubmittable);
        }
    }

    private bool HasSubmittableQuest()
    {
        foreach (CQuestDataSO quest in _questManager.ActiveQuests)
        {
            if (quest != null && _questBoard.CanCompleteQuest(quest.QuestId))
            {
                return true;
            }
        }

        return false;
    }
}
