using UnityEngine;

/// <summary>KYH : 어느 씬에서 플레이를 시작하든 게임 실행 직후 한 번 실행되는 공통 초기화</summary>
public static class GameBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        SettingsPopup.ApplySavedSettings();

        // TODO KYH : 저장 시스템 구현 후 세이브 데이터 로드 등 공통 초기화 추가
    }
}
