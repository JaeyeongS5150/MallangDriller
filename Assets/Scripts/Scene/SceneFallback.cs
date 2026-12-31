using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>KYH : 씬 이동 · 출격 시작에 실패했을 때 타이틀로 돌아가고 타이틀에서 실패 안내 토스트 표시</summary>
public static class SceneFallback
{
    public const string TitleSceneName = "TitleScene";

    private static string _pendingMessage;

    /// <summary>KYH : 씬 전환 시도 (이미 전환 중이면 무시 · 씬을 불러올 수 없으면 타이틀로 이동하고 false)</summary>
    public static bool TryLoadScene(string sceneName, float duration, string failMessage)
    {
        if (!string.IsNullOrEmpty(sceneName) && FadeUI.Instance.LoadScene(sceneName, duration))
        {
            return true;
        }

        if (!FadeUI.Instance.IsLoadingScene)
        {
            Debug.LogError($"{sceneName} 씬으로 이동 실패 → 타이틀로 이동");
            ReturnToTitle(failMessage);
        }

        return false;
    }

    /// <summary>KYH : 안내 문구를 남기고 타이틀로 이동 (페이드 전환이 막히면 바로 불러옴)</summary>
    public static void ReturnToTitle(string message)
    {
        _pendingMessage = message;

        if (FadeUI.Instance.LoadScene(TitleSceneName))
        {
            return;
        }

        if (Application.CanStreamedLevelBeLoaded(TitleSceneName))
        {
            FadeUI.Instance.SetAlpha(0f);
            SceneManager.LoadScene(TitleSceneName);
        }
    }

    /// <summary>KYH : 다음 씬에서 보여 줄 안내 문구 등록 (타이틀 · 기지가 시작할 때 한 번만 꺼내 표시)</summary>
    public static void SetPendingMessage(string message)
    {
        _pendingMessage = message;
    }

    /// <summary>KYH : 다음 씬에서 보여 줄 안내를 한 번만 꺼냄</summary>
    public static bool TryConsumeMessage(out string message)
    {
        message = _pendingMessage;
        _pendingMessage = null;

        return !string.IsNullOrEmpty(message);
    }
}
