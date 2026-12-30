using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>KYH : 교환소 팝업의 광물 한 줄 (보유량 · 개당 가격 · 판매 수량 조절 · 판매 버튼)</summary>
public class ExchangeOreRow : MonoBehaviour
{
    [Header("광물")]
    [SerializeField] private EOre _ore = EOre.Copper;

    [Header("텍스트")]
    [SerializeField] private TMP_Text _nameText;
    [SerializeField] private TMP_Text _ownedText;
    [SerializeField] private TMP_Text _unitPriceText;
    [SerializeField] private TMP_Text _amountText;
    [SerializeField] private TMP_Text _sellLabel;

    [Header("수량 · 판매 버튼")]
    [SerializeField] private Button _decreaseButton;
    [SerializeField] private Button _increaseButton;
    [SerializeField] private Button _maxButton;
    [SerializeField] private Button _sellButton;

    private Func<EOre, int, int> _calculateEarn;
    private int _owned;
    private int _amount = 1;

    public EOre Ore => _ore;

    /// <summary>KYH : 판매 버튼을 눌렀을 때 (광물 · 수량)</summary>
    public event Action<EOre, int> OnSellRequested;

    private void Awake()
    {
        _nameText.text = GroundOre.GetName(_ore);
    }

    private void OnEnable()
    {
        _decreaseButton.onClick.AddListener(HandleDecreaseClicked);
        _increaseButton.onClick.AddListener(HandleIncreaseClicked);
        _maxButton.onClick.AddListener(HandleMaxClicked);
        _sellButton.onClick.AddListener(HandleSellClicked);
    }

    private void OnDisable()
    {
        _decreaseButton.onClick.RemoveListener(HandleDecreaseClicked);
        _increaseButton.onClick.RemoveListener(HandleIncreaseClicked);
        _maxButton.onClick.RemoveListener(HandleMaxClicked);
        _sellButton.onClick.RemoveListener(HandleSellClicked);
    }

    /// <summary>KYH : 보유량 · 판매 금액 계산식 반영 (판매 수량은 1 ~ 보유량 안으로)</summary>
    public void Bind(int owned, Func<EOre, int, int> calculateEarn)
    {
        _owned = owned;
        _calculateEarn = calculateEarn;
        _amount = Mathf.Clamp(_amount, owned > 0 ? 1 : 0, owned);

        _ownedText.text = $"보유 {DisplayFormat.Count(owned)}개";
        _unitPriceText.text = $"개당 {DisplayFormat.Count(calculateEarn(_ore, 1))}G";
        Refresh();
    }

    #region ==== 입력 ====

    private void HandleDecreaseClicked()
    {
        SetAmount(_amount - 1);
    }

    private void HandleIncreaseClicked()
    {
        SetAmount(_amount + 1);
    }

    private void HandleMaxClicked()
    {
        SetAmount(_owned);
    }

    private void HandleSellClicked()
    {
        if (_amount > 0)
        {
            OnSellRequested?.Invoke(_ore, _amount);
        }
    }

    #endregion ==== 입력 ====

    #region ==== 표시 ====

    private void SetAmount(int amount)
    {
        _amount = Mathf.Clamp(amount, _owned > 0 ? 1 : 0, _owned);
        Refresh();
    }

    /// <summary>KYH : 판매 수량 · 받을 골드 · 버튼 사용 가능 여부 갱신</summary>
    private void Refresh()
    {
        _amountText.text = DisplayFormat.Count(_amount);
        _sellLabel.text = $"판매\n{DisplayFormat.Count(_calculateEarn(_ore, _amount))}G";

        _decreaseButton.interactable = _amount > 1;
        _increaseButton.interactable = _amount < _owned;
        _maxButton.interactable = _amount < _owned;
        _sellButton.interactable = _amount > 0;
    }

    #endregion ==== 표시 ====
}
