using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>KYH : 잠깐 떴다가 흐려지며 사라지는 알림 문구 (커지며 등장 → 유지 → 흐려짐)</summary>
public class ToastView : MonoBehaviour
{
    [Header("알림 패널 · 문구 텍스트")]
    [SerializeField] private CanvasGroup _canvasGroup;
    [SerializeField] private TMP_Text _messageText;

    [Header("표시 시간")]
    [SerializeField] private float _showSeconds = 2f;
    [SerializeField] private float _fadeSeconds = 0.5f;

    [Header("등장 연출")]
    [SerializeField] private float _popSeconds = 0.2f;
    [SerializeField] private float _popStartScale = 1.3f;

    private Coroutine _showRoutine;

    private void Awake()
    {
        _canvasGroup.alpha = 0f;
        _canvasGroup.blocksRaycasts = false;
        _canvasGroup.interactable = false;
    }

    /// <summary>KYH : 문구를 바꿔 처음부터 다시 표시</summary>
    public void Show(string message)
    {
        _messageText.text = message;

        if (_showRoutine != null)
        {
            StopCoroutine(_showRoutine);
        }

        _showRoutine = StartCoroutine(ShowRoutine());
    }

    /// <summary>KYH : 커지며 등장 → 잠시 유지 → 흐려지며 사라짐</summary>
    private IEnumerator ShowRoutine()
    {
        Transform panel = _canvasGroup.transform;
        _canvasGroup.alpha = 1f;

        float elapsed = 0f;

        while (elapsed < _popSeconds)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / _popSeconds);
            panel.localScale = Vector3.one * Mathf.Lerp(_popStartScale, 1f, 1f - (1f - t) * (1f - t));
            yield return null;
        }

        panel.localScale = Vector3.one;

        yield return new WaitForSecondsRealtime(_showSeconds);

        elapsed = 0f;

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
