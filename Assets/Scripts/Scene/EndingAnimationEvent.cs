using UnityEngine;

/// <summary>SJY : 엔딩 애니메이션 종료 신호 전달</summary>
public class EndingAnimationEvent : MonoBehaviour
{
    [SerializeField] private EndingScene _endingScene;

    /// <summary>SJY : 엔딩 애니메이션 종료 알림</summary>
    public void OnAnimationFinished()
    {
        _endingScene.NotifyPresentationFinished();
    }
}