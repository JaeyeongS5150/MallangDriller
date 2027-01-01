using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CFacilityUI_ExchangeSell : MonoBehaviour
{
    #region 인스펙터

    [Header("루트 패널")]
    [SerializeField] private GameObject _rootPanel;

    [Header("연동")]
    [SerializeField] private CRuntimeFacility_Exchange _exchange;
    [SerializeField] private CRuntimeFacility_Storage _storage;

    [Header("버튼")]
    [SerializeField] private Button _decreaseButton;
    [SerializeField] private Button _increaseButton;
    [SerializeField] private Button _maxButton;
    [SerializeField] private Button _confirmButton;
    [SerializeField] private Button _closeButton;

    [Header("텍스트")]
    [SerializeField] private TMP_Text _titleText;
    [SerializeField] private TMP_Text _ownedText;
    [SerializeField] private TMP_Text _amountText;
    [SerializeField] private TMP_Text _expectedGoldText;
    [SerializeField] private TMP_Text _guideText;

    #endregion

    #region 내부변수

    private EOre _currentOre = EOre.None;
    private int _ownedCount;
    private int _sellAmount;
    private Action _onSoldCallback;

    #endregion

    private void Awake()
    {
        BindButtons();
        Close();
    }

    private void BindButtons()
    {
        if (_decreaseButton != null)
        {
            _decreaseButton.onClick.RemoveAllListeners();
            _decreaseButton.onClick.AddListener(OnClickDecrease);
        }

        if (_increaseButton != null)
        {
            _increaseButton.onClick.RemoveAllListeners();
            _increaseButton.onClick.AddListener(OnClickIncrease);
        }

        if (_maxButton != null)
        {
            _maxButton.onClick.RemoveAllListeners();
            _maxButton.onClick.AddListener(OnClickMax);
        }

        if (_confirmButton != null)
        {
            _confirmButton.onClick.RemoveAllListeners();
            _confirmButton.onClick.AddListener(OnClickConfirm);
        }

        if (_closeButton != null)
        {
            _closeButton.onClick.RemoveAllListeners();
            _closeButton.onClick.AddListener(Close);
        }
    }

    public void Open(EOre ore, string oreLabel, Action onSold = null)
    {
        if (ore == EOre.None || ore == EOre.Coal || _storage == null || _exchange == null)
        {
            return;
        }

        _currentOre = ore;
        _onSoldCallback = onSold;

        var runtimeData = _storage.GetStorageRuntimeData();

        if (runtimeData != null && runtimeData.TryGetValue(ore, out CStorage_Data data) && data != null)
        {
            _ownedCount = data.GetCount();
        }
        else
        {
            _ownedCount = 0;
        }

        if (_ownedCount > 0)
        {
            _sellAmount = 1;
        }
        else
        {
            _sellAmount = 0;
        }

        if (_titleText != null)
        {
            _titleText.text = $"{oreLabel} 판매";
        }

        if (_rootPanel != null)
        {
            _rootPanel.SetActive(true);
        }

        if (_rootPanel != null)
        {
            bool wasOpen = _rootPanel.activeSelf;

            _rootPanel.transform.SetAsLastSibling();
            _rootPanel.SetActive(true);

            if (!wasOpen && !FadeUI.IsTransitioning && AudioManager.HasInstance)
            {
                AudioManager.Instance.PlayPopupOpen();
            }
        }

        RefreshUI();
    }

    public void Close()
    {
        bool wasOpen = _rootPanel != null && _rootPanel.activeSelf && _currentOre != EOre.None;

        _currentOre = EOre.None;
        _sellAmount = 0;
        _onSoldCallback = null;

        if (_rootPanel != null)
        {
            _rootPanel.SetActive(false);
        }

        if (wasOpen && !FadeUI.IsTransitioning && AudioManager.HasInstance)
        {
            AudioManager.Instance.PlayPopupClose();
        }
    }

    private void OnClickDecrease()
    {
        if (_sellAmount <= 1)
        {
            return;
        }

        _sellAmount--;
        RefreshUI();
    }

    private void OnClickIncrease()
    {
        if (_sellAmount >= _ownedCount)
        {
            return;
        }

        _sellAmount++;
        RefreshUI();
    }

    private void OnClickMax()
    {
        if (_ownedCount <= 0)
        {
            return;
        }

        _sellAmount = _ownedCount;
        RefreshUI();
    }

    private void OnClickConfirm()
    {
        if (_currentOre == EOre.None || _sellAmount <= 0 || _sellAmount > _ownedCount)
        {
            return;
        }

        _exchange.SellOre(_currentOre, _sellAmount);

        if (_onSoldCallback != null)
        {
            _onSoldCallback.Invoke();
        }

        Close();
    }

    private void RefreshUI()
    {
        int expectedGold = 0;

        if (_exchange != null)
        {
            expectedGold = _exchange.CalculateEarnGold(_currentOre, _sellAmount);
        }

        if (_ownedText != null)
        {
            _ownedText.text = $"보유량: {_ownedCount}개";
        }

        if (_amountText != null)
        {
            _amountText.text = $"{_sellAmount}개";
        }

        if (_expectedGoldText != null)
        {
            _expectedGoldText.text = $"예상 획득: {expectedGold:N0}G";
        }

        if (_guideText != null)
        {
            if (_ownedCount <= 0)
            {
                _guideText.text = "판매할 광물이 없습니다.";
            }
            else
            {
                _guideText.text = "판매 수량을 조절한 뒤 판매 버튼을 누르세요.";
            }
        }

        if (_decreaseButton != null)
        {
            _decreaseButton.interactable = _sellAmount > 1;
        }

        if (_increaseButton != null)
        {
            _increaseButton.interactable = _sellAmount < _ownedCount;
        }

        if (_maxButton != null)
        {
            _maxButton.interactable = _ownedCount > 0 && _sellAmount < _ownedCount;
        }

        if (_confirmButton != null)
        {
            _confirmButton.interactable = _ownedCount > 0 && _sellAmount > 0;
        }
    }
}
