using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>KYH : 화면 페이드 및 씬 전환 연출</summary>
public class FadeUI : PersistentSingleton<FadeUI>
{
    public const float DefaultDuration = 0.5f;

    private const int SortingOrder = 1000;

    private CanvasGroup _canvasGroup;
    private Coroutine _fadeRoutine;

    public bool IsLoadingScene { get; private set; }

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

    /// <summary>KYH : 즉시 페이드 인</summary>
    public void PlayFadeIn(float duration = DefaultDuration)
    {
        PlayFade(1f, 0f, duration);
    }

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

    /// <summary>KYH : 페이드 아웃 → (beforeLoad) → 씬 로드 → 페이드 인 (시작했으면 true)</summary>
    /// <param name="beforeLoad">화면이 완전히 어두워진 뒤, 씬을 불러오기 전에 실행할 코루틴 (예: 세이브 로드)</param>
    public bool LoadScene(string sceneName, float duration = DefaultDuration, IEnumerator beforeLoad = null)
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

        StartCoroutine(LoadSceneRoutine(sceneName, duration, beforeLoad));
        return true;
    }

    private IEnumerator LoadSceneRoutine(string sceneName, float duration, IEnumerator beforeLoad)
    {
        IsLoadingScene = true;

        if (_fadeRoutine != null)
        {
            StopCoroutine(_fadeRoutine);
            _fadeRoutine = null;
        }

        yield return Fade(_canvasGroup.alpha, 1f, duration);

        if (beforeLoad != null)
        {
            yield return beforeLoad;
        }

        AsyncOperation loadOperation = SceneManager.LoadSceneAsync(sceneName);

        while (!loadOperation.isDone)
        {
            yield return null;
        }

        yield return Fade(1f, 0f, duration);

        IsLoadingScene = false;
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
