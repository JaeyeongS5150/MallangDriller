using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>KYH : 퀘스트 카드 상태 표시 (제출 가능하면 제출 버튼 레드닷 · 완료면 어둡게 하고 목록 맨 아래로)</summary>
public class QuestCardStateView : MonoBehaviour
{
    private static CQuestManager _questManager;

    [Header("카드 · 제출 버튼")]
    [SerializeField] private CanvasGroup _canvasGroup;
    [SerializeField] private TMP_Text _titleText;
    [SerializeField] private Button _submitButton;
    [SerializeField] private GameObject _redDot;

    [Header("완료 표시")]
    [SerializeField, Range(0f, 1f)] private float _completedAlpha = 0.45f;

    /// <summary>KYH : 카드 내용이 채워진 뒤 (생성 직후 Bind 다음) 상태 반영</summary>
    private void Start()
    {
        _redDot.SetActive(_submitButton.interactable);

        if (IsCompleted())
        {
            _canvasGroup.alpha = _completedAlpha;
            transform.SetAsLastSibling();
        }
    }

    /// <summary>KYH : 제목이 같은 퀘스트의 상태로 완료 여부 확인 (카드에 퀘스트 정보가 없어 제목으로 찾음)</summary>
    private bool IsCompleted()
    {
        if (_questManager == null)
        {
            _questManager = FindObjectOfType<CQuestManager>();

            if (_questManager == null)
            {
                return false;
            }
        }

        foreach (CQuestDataSO quest in _questManager.AllQuests)
        {
            if (quest != null && quest.Title == _titleText.text)
            {
                return _questManager.GetState(quest.QuestId) == EQuestState.Completed;
            }
        }

        return false;
    }
}
