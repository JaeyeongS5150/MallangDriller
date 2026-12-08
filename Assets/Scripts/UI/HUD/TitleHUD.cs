using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>KYH : 타이틀 화면 메뉴 UI 표시 및 입력 처리</summary>
public class TitleHUD : MonoBehaviour
{
    private const string OverwriteMessage = "기존 데이터를 덮어쓰고 새 게임을 시작할까요?";

    [Header("Menu")]
    [SerializeField] private Button _newGameButton;
    [SerializeField] private Button _continueButton;
    [SerializeField] private Button _settingsButton;
    [SerializeField] private Button _quitButton;
    [SerializeField] private TMP_Text _versionText;

    private bool _isInteractable = true;

    #region ==== 이벤트 ====

    public event Action OnNewGameClicked;
    public event Action OnContinueClicked;
    public event Action OnQuitClicked;
    public event Action OnOverwriteConfirmed;

    #endregion ==== 이벤트 ====

    private void Awake()
    {
        BindButtons();
    }

    /// <summary>KYH : 세이브 유무에 따른 이어하기 버튼 상태 및 버전 표기 초기화</summary>
    public void Initialize(bool hasSaveData)
    {
        if (_continueButton != null)
        {
            _continueButton.interactable = hasSaveData;
        }

        if (_versionText != null)
        {
            _versionText.text = $"v{Application.version}";
        }
    }

    /// <summary>KYH : 메뉴 중복 입력 방지 체크</summary>
    public void SetInteractable(bool isInteractable)
    {
        _isInteractable = isInteractable;
    }

    #region ==== 메뉴 버튼 ====

    /// <summary>KYH : 메뉴 버튼에 클릭 처리 연결</summary>
    private void BindButtons()
    {
        BindButton(_newGameButton, () => InvokeMenuEvent(OnNewGameClicked));
        BindButton(_continueButton, () => InvokeMenuEvent(OnContinueClicked));
        BindButton(_settingsButton, ShowSettingsPopup);
        BindButton(_quitButton, () => InvokeMenuEvent(OnQuitClicked));
    }

    /// <summary>KYH : 버튼이 연결되어 있을 때만 클릭 처리 등록</summary>
    private static void BindButton(Button button, UnityAction action)
    {
        if (button == null)
        {
            return;
        }

        button.onClick.AddListener(action);
    }

    /// <summary>KYH : 입력 허용 상태일 때만 메뉴 이벤트 전달</summary>
    private void InvokeMenuEvent(Action menuEvent)
    {
        if (!_isInteractable)
        {
            return;
        }

        menuEvent?.Invoke();
    }

    #endregion ==== 메뉴 버튼 ====

    #region ==== 팝업 ====

    /// <summary>KYH : 새 게임 덮어쓰기 확인 팝업 표시</summary>
    public void ShowConfirmPopup()
    {
        ComfirmPopup popup = PopupManager.Instance.Open<ComfirmPopup>();

        if (popup != null)
        {
            popup.Setup(OverwriteMessage, () => InvokeMenuEvent(OnOverwriteConfirmed));
        }
    }

    /// <summary>KYH : 설정 팝업 표시</summary>
    private void ShowSettingsPopup()
    {
        if (!_isInteractable)
        {
            return;
        }

        PopupManager.Instance.Open<SettingsPopup>();
    }

    #endregion ==== 팝업 ====
}
