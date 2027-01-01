using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary> SJY : 개별 광물 정산 보너스 슬라이더 관리 </summary>
public class SettlementBonusSlot : MonoBehaviour
{
    public const int BonusStep = 25;

    [SerializeField] private OreType _oreType;
    [SerializeField] private Slider _slider;

    public OreType OreType => _oreType;
    public int BonusRate => Mathf.RoundToInt(_slider.value) * BonusStep;

    public event Action<SettlementBonusSlot, int> OnBonusChanged;

    private void Awake()
    {
        InitializeSlider();
    }

    private void OnEnable()
    {
        _slider.onValueChanged.AddListener(HandleSliderChanged);
    }

    private void OnDisable()
    {
        _slider.onValueChanged.RemoveListener(HandleSliderChanged);
    }

    /// <summary> SJY : 슬라이더 초기 설정 </summary>
    private void InitializeSlider()
    {
        _slider.minValue = 0;
        _slider.maxValue = OreBonus.MaxTotalBonus / BonusStep;
        _slider.wholeNumbers = true;
        _slider.direction = Slider.Direction.BottomToTop;
    }

    /// <summary> SJY : 이벤트 호출 없이 슬라이더 배율 설정 </summary>
    public void SetBonusRate(int rate)
    {
        rate = Mathf.Clamp(rate, 0, OreBonus.MaxTotalBonus);

        _slider.SetValueWithoutNotify(rate / BonusStep);
    }

    /// <summary> SJY : 슬라이더 값을 실제 보너스 배율로 변환하여 전달 </summary>
    private void HandleSliderChanged(float value)
    {
        int rate = Mathf.RoundToInt(value) * BonusStep;

        OnBonusChanged?.Invoke(this, rate);

        if (AudioManager.HasInstance)
        {
            AudioManager.Instance.PlayBonusAdjust();
        }
    }
}