using System.Collections;
using System.Globalization;
using TMPro;
using UnityEngine;

/// <summary>KYH : 최고 기록 갱신 알림</summary>
public class RecordAlertView : MonoBehaviour
{
    [SerializeField] private CanvasGroup _canvasGroup;
    [SerializeField] private TMP_Text _messageText;

    [Header("설정")]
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
        _messageText.text = string.Format(_messageFormat, ((long)depth).ToString("N0", CultureInfo.InvariantCulture));

        if (_showRoutine != null)
        {
            StopCoroutine(_showRoutine);
        }

        _showRoutine = StartCoroutine(ShowRoutine());
    }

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
