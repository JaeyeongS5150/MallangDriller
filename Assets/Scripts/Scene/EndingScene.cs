using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>KYH : 엔딩 씬 흐름 (연출 재생 → 연출이 끝나면 클릭 대기 → 엔딩 열람 이력 저장 후 기지로 복귀)</summary>
public class EndingScene : MonoBehaviour
{
    [Header("연출")]
    [SerializeField] private GameObject _presentationRoot;
    [SerializeField, Min(0f)] private float _presentationSeconds = 3f;

    // 켜면 시간 대신 NotifyPresentationFinished가 호출될 때 끝남
    [SerializeField] private bool _isWaitForPresentationSignal;

    [Header("계속하기 버튼")]
    [SerializeField] private Button _continueButton;
    [SerializeField] private GameObject _continuePrompt;

    [Header("씬 전환")]
    [SerializeField] private string _groundSceneName = "GroundScene";
    [SerializeField] private float _fadeDuration = 0.5f;

    private bool _isPresentationFinished;
    private bool _isLeaving;

    private void Awake()
    {
        if (_presentationRoot != null)
        {
            _presentationRoot.SetActive(false);
        }

        SetContinueVisible(false);
    }

    private void OnEnable()
    {
        _continueButton.onClick.AddListener(HandleContinueClicked);
    }

    private void OnDisable()
    {
        _continueButton.onClick.RemoveListener(HandleContinueClicked);
    }

    /// <summary>KYH : 씬 전환 페이드가 끝난 뒤 연출 시작</summary>
    private IEnumerator Start()
    {
        yield return new WaitWhile(() => FadeUI.IsTransitioning);

        if (_presentationRoot != null)
        {
            _presentationRoot.SetActive(true);
        }

        if (_isWaitForPresentationSignal)
        {
            yield break;
        }

        yield return new WaitForSecondsRealtime(_presentationSeconds);
        NotifyPresentationFinished();
    }

    #region ==== 연출 종료 ====

    /// <summary>KYH : 연출 종료 알림 : 이후부터 클릭으로 기지 복귀 가능</summary>
    public void NotifyPresentationFinished()
    {
        if (_isPresentationFinished)
        {
            return;
        }

        _isPresentationFinished = true;
        SetContinueVisible(true);
    }

    #endregion ==== 연출 종료 ====

    #region ==== 기지 복귀 ====

    /// <summary>KYH : 연출 종료 후 클릭 : 엔딩 이력 저장 → 기지로 복귀 (한 번만)</summary>
    private void HandleContinueClicked()
    {
        if (!_isPresentationFinished || _isLeaving)
        {
            return;
        }

        RecordEnding();

        if (!SceneFallback.TryLoadScene(_groundSceneName, _fadeDuration, "기지로 이동하지 못해 타이틀로 돌아왔어요"))
        {
            return;
        }

        _isLeaving = true;
        _continueButton.interactable = false;
    }

    /// <summary>KYH : 목표 깊이에 도달한 출격을 엔딩 확인 이력으로 옮기고 저장 (같은 출격은 한 번만 집계)</summary>
    private static void RecordEnding()
    {
        if (SaveManager.Instance.Current.TryClearPendingEnding())
        {
            SaveManager.Instance.Save();
        }
    }

    /// <summary>KYH : 계속하기 버튼 · 안내 문구 표시 여부</summary>
    private void SetContinueVisible(bool isVisible)
    {
        _continueButton.interactable = isVisible;

        if (_continuePrompt != null)
        {
            _continuePrompt.SetActive(isVisible);
        }
    }

    #endregion ==== 기지 복귀 ====
}
