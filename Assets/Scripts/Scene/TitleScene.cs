using System.Collections;
using UnityEngine;

/// <summary>KYH : 타이틀 씬 흐름 관리 (세이브 유무 확인 · 게임 씬 / 엔딩 씬 전환 · 게임 종료)</summary>
public class TitleScene : MonoBehaviour
{
    [Header("타이틀 HUD · 안내 토스트")]
    [SerializeField] private TitleHUD _titleHUD;
    [SerializeField] private ToastView _toast;

    [Header("전환할 씬")]
    [SerializeField] private string _gameSceneName = "GroundScene";
    [SerializeField] private string _endingSceneName = "EndingScene";
    [SerializeField] private string _undergroundSceneName = "UndergroundScene";
    [SerializeField] private float _fadeDuration = 0.5f;

    private bool _hasSaveData;

    /// <summary>KYH : 이어할 저장본이 있는지 확인 (최신본 · 정상본이 모두 없거나 손상되면 false)</summary>
    private void Awake()
    {
        _hasSaveData = SaveManager.Instance.HasSave;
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
        StartCoroutine(ShowFallbackMessage());
    }

    /// <summary>KYH : 다른 씬에서 실패해 돌아왔으면 페이드가 끝난 뒤 실패 안내 표시</summary>
    private IEnumerator ShowFallbackMessage()
    {
        if (!SceneFallback.TryConsumeMessage(out string message))
        {
            yield break;
        }

        yield return new WaitWhile(() => FadeUI.IsTransitioning);

        _toast.Show(message);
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

    /// <summary>KYH : 새 게임 선택 시 세이브가 있으면 덮어쓰기 확인 / 없으면 바로 시작</summary>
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

        // 저장본은 게임 실행 직후 이미 불러와 게임 세션에 적용됨 (손상 시 직전 정상본)
        // 엔딩을 확인하지 못하고 꺼졌으면 엔딩부터 · 굴착 중에 꺼졌으면 그 출격부터 · 아니면 기지
        GameSaveData save = SaveManager.Instance.Current;
        LoadScene(save.HasPendingEnding ? _endingSceneName : save.HasActiveRun ? _undergroundSceneName : _gameSceneName);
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

    /// <summary>KYH : 새 게임 데이터로 저장본을 교체한 뒤 게임 씬 진입</summary>
    private void StartNewGame()
    {
        SaveManager.Instance.StartNewGame();
        LoadScene(_gameSceneName);
    }

    #endregion ==== 메뉴 처리 ====

    #region ==== 씬 전환 ====

    /// <summary>KYH : 게임 시작 직후 (첫 실행)에만 타이틀 페이드 인</summary>
    private void PlayStartFadeIn()
    {
        if (FadeUI.Instance.IsLoadingScene)
        {
            return;
        }

        FadeUI.Instance.SetAlpha(1f);
        FadeUI.Instance.PlayFadeIn(_fadeDuration);
    }

    /// <summary>KYH : 페이드와 함께 씬 전환 (전환이 시작된 경우에만 메뉴 입력 잠금 · 씬을 불러올 수 없으면 안내)</summary>
    private void LoadScene(string sceneName)
    {
        if (!FadeUI.Instance.LoadScene(sceneName, _fadeDuration))
        {
            if (!FadeUI.Instance.IsLoadingScene)
            {
                _toast.Show("화면을 불러오지 못했어요");
            }

            return;
        }

        _titleHUD.SetInteractable(false);
    }

    #endregion ==== 씬 전환 ====
}
