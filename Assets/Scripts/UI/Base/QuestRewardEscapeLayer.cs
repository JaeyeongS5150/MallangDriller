using UnityEngine;

/// <summary>KYH : 퀘스트 보상 수령 창을 ESC 순서에 넣음 (켜지면 맨 위로 등록 → ESC로 보상 창만 닫힘)</summary>
public class QuestRewardEscapeLayer : MonoBehaviour, IEscapeLayer
{
    [Header("보상 수령 창")]
    [SerializeField] private CQuestRewardPopupUI _rewardPopup;

    private void OnEnable()
    {
        PopupManager.Instance.PushSceneLayer(this);
    }

    private void OnDisable()
    {
        if (PopupManager.HasInstance)
        {
            PopupManager.Instance.RemoveSceneLayer(this);
        }
    }

    public void HandleEscape()
    {
        _rewardPopup.Hide();
    }
}
