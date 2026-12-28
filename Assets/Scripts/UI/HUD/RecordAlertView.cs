using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>KYH : 최고 기록 갱신 알림</summary>
public class RecordAlertView : MonoBehaviour
{
    [Header("알림 패널 · 문구 텍스트")]
    [SerializeField] private CanvasGroup _canvasGroup;
    [SerializeField] private TMP_Text _messageText;

    [Header("문구 · 표시 시간")]
    [SerializeField] private string _messageFormat = "최고 기록 갱신! {0} m";
    [SerializeField] private float _showSeconds = 2f;
    [SerializeField] private float _fadeSeconds = 0.5f;

    private Coroutine _showRoutine;

    private void Awake()
    {
        _canvasGroup.alpha = 0f;
        _canvasGroup.blocksRaycasts = false;
        _canvasGroup.interactable = false;
    }

    /// <summary>KYH : 갱신된 기록으로 알림 표시</summary>
    public void Show(double depth)
    {
        _messageText.text = string.Format(_messageFormat, DisplayFormat.Meter(depth));

        if (_showRoutine != null)
        {
            StopCoroutine(_showRoutine);
        }

        _showRoutine = StartCoroutine(ShowRoutine());
    }

    /// <summary>KYH : 잠시 표시한 뒤 흐려지며 사라짐</summary>
    private IEnumerator ShowRoutine()
    {
        _canvasGroup.alpha = 1f;

        yield return new WaitForSecondsRealtime(_showSeconds);

        float elapsed = 0f;

        while (elapsed < _fadeSeconds)
        {
            elapsed += Time.unscaledDeltaTime;
            _canvasGroup.alpha = 1f - elapsed / _fadeSeconds;
            yield return null;
        }

        _canvasGroup.alpha = 0f;
        _showRoutine = null;
    }
}
