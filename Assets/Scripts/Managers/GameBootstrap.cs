using UnityEngine;

/// <summary>KYH : 어느 씬에서 플레이를 시작하든 게임 실행 직후 한 번 실행되는 공통 초기화</summary>
public static class GameBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        SettingsPopup.ApplySavedSettings();

        // 각 씬의 시설 · 골드 매니저가 게임 세션을 읽기 전에 저장본 적용
        SaveManager.Instance.ConnectSession();
    }
}
