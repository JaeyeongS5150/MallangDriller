using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>KYH : 예 / 아니오 확인 팝업</summary>
public class ComfirmPopup : PopupBase
{
    [Header("문구 · 예 / 아니오 버튼")]
    [SerializeField] private TMP_Text _messageText;
    [SerializeField] private Button _yesButton;
    [SerializeField] private Button _noButton;

    private Action _onComfirmed;

    private void Awake()
    {
        if (_yesButton != null)
        {
            _yesButton.onClick.AddListener(HandleYesClicked);
        }

        if (_noButton != null)
        {
            _noButton.onClick.AddListener(Close);
        }
    }

    /// <summary>KYH : 문구 · 확인 시 실행할 동작 설정</summary>
    public void Setup(string message, Action onComfirmed)
    {
        if (_messageText != null && !string.IsNullOrEmpty(message))
        {
            _messageText.text = message;
        }

        _onComfirmed = onComfirmed;
    }

    protected override void OnClose()
    {
        _onComfirmed = null;
    }

    /// <summary>KYH : 확인 선택 시 팝업 닫고 설정된 동작 실행</summary>
    private void HandleYesClicked()
    {
        Action onComfirmed = _onComfirmed;

        Close();
        onComfirmed?.Invoke();
    }
}
