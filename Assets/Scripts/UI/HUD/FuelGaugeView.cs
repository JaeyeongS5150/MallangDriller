using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>KYH : 연료통 표시 (채움 비율 · 남은 양 · 부족 경고 색)</summary>
public class FuelGaugeView : MonoBehaviour
{
    [Header("게이지 · 연료 텍스트")]
    [SerializeField] private Image _fillImage;
    [SerializeField] private TMP_Text _fuelText;

    [Header("잔량 부족 경고")]
    [SerializeField, Range(0f, 1f)] private float _warningRatio = 0.2f;
    [SerializeField] private Color _warningColor = new Color(0.9f, 0.25f, 0.2f);

    private Color _normalColor;
    private int _shownFuel = -1;
    private int _shownMaxFuel = -1;

    private void Awake()
    {
        _normalColor = _fillImage.color;
    }

    /// <summary>KYH : 현재 연료와 최대 연료로 게이지 갱신</summary>
    public void SetFuel(double currentFuel, double maxFuel)
    {
        float ratio = maxFuel > 0d ? Mathf.Clamp01((float)(currentFuel / maxFuel)) : 0f;

        _fillImage.fillAmount = ratio;
        _fillImage.color = ratio <= _warningRatio ? _warningColor : _normalColor;

        UpdateFuelText(currentFuel, maxFuel);
    }

    /// <summary>KYH : 표시되는 정수 값이 바뀔 때만 글자 갱신</summary>
    private void UpdateFuelText(double currentFuel, double maxFuel)
    {
        if (_fuelText == null)
        {
            return;
        }

        int fuel = Mathf.CeilToInt((float)currentFuel);
        int max = Mathf.RoundToInt((float)maxFuel);

        if (fuel == _shownFuel && max == _shownMaxFuel)
        {
            return;
        }

        _shownFuel = fuel;
        _shownMaxFuel = max;
        _fuelText.text = $"{fuel} / {max}";
    }
}
