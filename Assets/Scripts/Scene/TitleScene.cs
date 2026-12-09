using System.Collections;
using UnityEngine;

/// <summary>KYH : 타이틀 씬 흐름 관리 (세이브 유무 확인, 게임 씬 전환, 게임 종료)</summary>
public class TitleScene : MonoBehaviour
{
    [Header("참조")]
    [SerializeField] private TitleHUD _titleHUD;

    [Header("연결(전환)할 씬")]
    [SerializeField] private string _gameSceneName = "SampleScene";
    [SerializeField] private float _fadeDuration = 0.5f;

    [Header("테스트용 임시 세이브")]
    [SerializeField] private bool _isTestHasSaveData;

    private bool _hasSaveData;

    private void Awake()
    {
        _hasSaveData = CheckSaveData();
    }

    private void OnEnable()
    {
        SubscribeEvents();
    }

    private void OnDisable()
    {
        UnsubscribeEvents();
    }

    private void Start()
    {
        _titleHUD.Initialize(_hasSaveData);
        PlayStartFadeIn();
    }

    #region ==== 이벤트 구독 ====

    /// <summary>KYH : 타이틀 HUD 입력 이벤트 구독</summary>
    private void SubscribeEvents()
    {
        _titleHUD.OnNewGameClicked += HandleNewGameClicked;
        _titleHUD.OnContinueClicked += HandleContinueClicked;
        _titleHUD.OnQuitClicked += HandleQuitClicked;
        _titleHUD.OnOverwriteComfirmed += HandleOverwriteComfirmed;
    }

    /// <summary>KYH : 타이틀 HUD 입력 이벤트 해제</summary>
    private void UnsubscribeEvents()
    {
        _titleHUD.OnNewGameClicked -= HandleNewGameClicked;
        _titleHUD.OnContinueClicked -= HandleContinueClicked;
        _titleHUD.OnQuitClicked -= HandleQuitClicked;
        _titleHUD.OnOverwriteComfirmed -= HandleOverwriteComfirmed;
    }

    #endregion ==== 이벤트 구독 ====

    #region ==== 메뉴 처리 ====

    /// <summary>KYH : 새 게임 선택 시 세이브가 있으면 덮어쓰기 확인, 없으면 바로 시작</summary>
    private void HandleNewGameClicked()
    {
        if (_hasSaveData)
        {
            _titleHUD.ShowComfirmPopup();
            return;
        }

        StartNewGame();
    }

    /// <summary>KYH : 덮어쓰기 확인 후 새 게임 시작</summary>
    private void HandleOverwriteComfirmed()
    {
        StartNewGame();
    }

    /// <summary>KYH : 저장된 게임 이어하기</summary>
    private void HandleContinueClicked()
    {
        if (!_hasSaveData)
        {
            return;
        }

        // TODO KYH : 저장 시스템 구현 후 세이브 로드 코루틴 전달 - 예) LoadGameScene(LoadSaveDataRoutine())
        LoadGameScene();
    }

    /// <summary>KYH : 게임 종료</summary>
    private void HandleQuitClicked()
    {
        if (FadeUI.Instance.IsLoadingScene)
        {
            return;
        }

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    /// <summary>KYH : 새 게임 데이터 준비 후 게임 씬 진입</summary>
    private void StartNewGame()
    {
        // TODO KYH : 저장 시스템 구현 후 기존 세이브 삭제 · 새 데이터 생성 코루틴 전달
        LoadGameScene();
    }

    #endregion ==== 메뉴 처리 ====

    #region ==== 씬 전환 ====

    /// <summary>KYH : 게임 시작 직후(첫 실행)에만 타이틀 페이드 인 - 씬 전환으로 들어온 경우는 FadeUI가 처리</summary>
    private void PlayStartFadeIn()
    {
        if (FadeUI.Instance.IsLoadingScene)
        {
            return;
        }

        FadeUI.Instance.SetAlpha(1f);
        FadeUI.Instance.PlayFadeIn(_fadeDuration);
    }

    /// <summary>KYH : 페이드와 함께 게임 씬 전환 (페이드 이후 씬 로드 전에 작업 코루틴)</summary>
    private void LoadGameScene(IEnumerator beforeLoad = null)
    {
        if (!FadeUI.Instance.LoadScene(_gameSceneName, _fadeDuration, beforeLoad))
        {
            return;
        }

        _titleHUD.SetInteractable(false);
    }

    #endregion ==== 씬 전환 ====

    /// <summary>KYH : 세이브 데이터 존재 여부 확인</summary>
    private bool CheckSaveData()
    {
        // TODO KYH : 저장 시스템 구현 후 실제 세이브 파일 확인으로 교체
        return _isTestHasSaveData;
    }
}
