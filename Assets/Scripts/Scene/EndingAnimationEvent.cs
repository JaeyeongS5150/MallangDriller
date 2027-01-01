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

    #region ===== 엔딩 효과음 =====

    /// <summary>SJY : 지하 진동 효과음 재생</summary>
    public void PlayRumble()
    {
        if (AudioManager.HasInstance)
        {
            AudioManager.Instance.PlayEndingRumble();
        }
    }

    /// <summary>SJY : 벽 균열 효과음 재생</summary>
    public void PlayCrack()
    {
        if (AudioManager.HasInstance)
        {
            AudioManager.Instance.PlayEndingCrack();
        }
    }

    /// <summary>SJY : 벽 파괴 효과음 재생</summary>
    public void PlayBreak()
    {
        if (AudioManager.HasInstance)
        {
            AudioManager.Instance.PlayEndingBreak();
        }
    }

    /// <summary>SJY : 온천 발견 효과음 재생</summary>
    public void PlayReveal()
    {
        if (AudioManager.HasInstance)
        {
            AudioManager.Instance.PlayEndingReveal();
        }
    }

    /// <summary>SJY : 온천 물소리 반복 재생</summary>
    public void PlayWater()
    {
        if (AudioManager.HasInstance)
        {
            AudioManager.Instance.PlayEndingWater();
        }
    }

    /// <summary>SJY : 온천 물소리 종료</summary>
    public void StopWater()
    {
        if (AudioManager.HasInstance)
        {
            AudioManager.Instance.StopLoopSFX();
        }
    }

    #endregion
}