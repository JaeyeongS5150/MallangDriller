using System.Collections;
using UnityEngine;

/// <summary>KYH : 타이틀 씬 흐름 관리 (세이브 유무 확인, 게임 씬 전환, 게임 종료)</summary>
public class TitleScene : MonoBehaviour
{
    [Header("참조")]
    [SerializeField] private TitleHUD _titleHUD;

    [Header("연결(전환)할 씬")]
    [SerializeField] private string _gameSceneName = "GroundScene";
    [SerializeField] private float _fadeDuration = 0.5f;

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

        // 저장본은 SaveManager 생성 시 이미 불러옴 (손상 시 직전 정상본)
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

    /// <summary>KYH : 새 게임 데이터로 저장본을 교체한 뒤 게임 씬 진입 (기존 저장이 있으면 덮어쓰기 확인 후에만 호출)</summary>
    private void StartNewGame()
    {
        SaveManager.Instance.StartNewGame();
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

    /// <summary>KYH : 이어할 저장본이 있는지 확인 (최신본 · 정상본이 모두 없거나 손상되면 false)</summary>
    private bool CheckSaveData()
    {
        return SaveManager.Instance.HasSave;
    }
}
