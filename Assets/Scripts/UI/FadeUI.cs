using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>KYH : 화면 페이드 · 씬 전환 연출</summary>
public class FadeUI : PersistentSingleton<FadeUI>
{
    public const float DefaultDuration = 0.5f;

    private const int SortingOrder = 1000;

    private CanvasGroup _canvasGroup;
    private Coroutine _fadeRoutine;
    private int _fadeInHoldCount;

    /// <summary>KYH : 씬 전환 진행 중인지</summary>
    public bool IsLoadingScene { get; private set; }

    /// <summary>KYH : 씬 전환 중인지 (FadeUI를 새로 만들지 않고 확인)</summary>
    public static bool IsTransitioning => HasInstance && Instance.IsLoadingScene;

    /// <summary>KYH : 페이드 캔버스 생성 · 투명하게 시작</summary>
    protected override void OnInitialize()
    {
        BuildFadeCanvas();
        SetAlpha(0f);
    }

    #region ==== 페이드 ====

    /// <summary>KYH : 페이드 알파값 즉시 설정</summary>
    public void SetAlpha(float alpha)
    {
        _canvasGroup.alpha = alpha;
        _canvasGroup.blocksRaycasts = alpha > 0f;
    }

    /// <summary>KYH : 페이드 인 재생 (검은 화면 → 투명)</summary>
    public void PlayFadeIn(float duration = DefaultDuration)
    {
        PlayFade(1f, 0f, duration);
    }

    /// <summary>KYH : 진행 중인 페이드를 멈추고 새 페이드 시작</summary>
    private void PlayFade(float from, float to, float duration)
    {
        if (_fadeRoutine != null)
        {
            StopCoroutine(_fadeRoutine);
        }

        _fadeRoutine = StartCoroutine(Fade(from, to, duration));
    }

    /// <summary>KYH : 페이드 진행 (진행 중에는 클릭 차단)</summary>
    private IEnumerator Fade(float from, float to, float duration)
    {
        _canvasGroup.blocksRaycasts = true;

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            _canvasGroup.alpha = Mathf.Lerp(from, to, elapsed / duration);
            yield return null;
        }

        SetAlpha(to);
        _fadeRoutine = null;
    }

    #endregion ==== 페이드 ====

    #region ==== 씬 전환 ====

    /// <summary>KYH : 페이드 아웃 → 씬 로드 → 페이드 인 (시작했으면 true)</summary>
    public bool LoadScene(string sceneName, float duration = DefaultDuration)
    {
        if (IsLoadingScene)
        {
            return false;
        }

        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError($"{sceneName} 씬 없음");
            return false;
        }

        StartCoroutine(LoadSceneRoutine(sceneName, duration));
        return true;
    }

    /// <summary>KYH : 페이드 아웃 → 비동기 씬 로드 → 대기 해제까지 검은 화면 유지 → 페이드 인</summary>
    private IEnumerator LoadSceneRoutine(string sceneName, float duration)
    {
        IsLoadingScene = true;

        if (_fadeRoutine != null)
        {
            StopCoroutine(_fadeRoutine);
            _fadeRoutine = null;
        }

        yield return Fade(_canvasGroup.alpha, 1f, duration);

        _fadeInHoldCount = 0;
        AsyncOperation loadOperation = SceneManager.LoadSceneAsync(sceneName);

        yield return loadOperation;
        yield return new WaitWhile(() => _fadeInHoldCount > 0);

        yield return Fade(1f, 0f, duration);

        IsLoadingScene = false;
    }

    /// <summary>KYH : 씬 전환 페이드 인을 검은 화면에서 대기 (ReleaseFadeIn과 짝 · 새 씬의 Awake에서 호출)</summary>
    public void HoldFadeIn()
    {
        _fadeInHoldCount++;
    }

    /// <summary>KYH : HoldFadeIn 대기 해제</summary>
    public void ReleaseFadeIn()
    {
        _fadeInHoldCount = Mathf.Max(0, _fadeInHoldCount - 1);
    }

    #endregion ==== 씬 전환 ====

    /// <summary>KYH : 화면 전체를 덮는 페이드용 캔버스 생성</summary>
    private void BuildFadeCanvas()
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = SortingOrder;

        gameObject.AddComponent<GraphicRaycaster>();
        _canvasGroup = gameObject.AddComponent<CanvasGroup>();

        GameObject imageObject = new GameObject("FadeImage", typeof(RectTransform), typeof(Image));
        imageObject.transform.SetParent(transform, false);

        RectTransform imageRect = imageObject.GetComponent<RectTransform>();
        imageRect.anchorMin = Vector2.zero;
        imageRect.anchorMax = Vector2.one;
        imageRect.offsetMin = Vector2.zero;
        imageRect.offsetMax = Vector2.zero;

        imageObject.GetComponent<Image>().color = Color.black;
    }
}
