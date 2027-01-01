using UnityEngine;

/// <summary>SJY : 지상 씬 설정 팝업 열기 및 닫기 관리</summary>
public class GroundSettingsController : MonoBehaviour, IEscapeLayer
{
    [SerializeField] private SettingsPopup _settingsPopup;

    private void OnEnable()
    {
        if (PopupManager.HasInstance)
        {
            PopupManager.Instance.OnEscapeWithoutPopup += OpenSettings;
        }

        if (_settingsPopup != null)
        {
            _settingsPopup.OnClosed += HandleSettingsClosed;
        }
    }

    private void OnDisable()
    {
        if (PopupManager.HasInstance)
        {
            PopupManager.Instance.OnEscapeWithoutPopup -= OpenSettings;
            PopupManager.Instance.RemoveSceneLayer(this);
        }

        if (_settingsPopup != null)
        {
            _settingsPopup.OnClosed -= HandleSettingsClosed;
        }
    }

    /// <summary>SJY : 지상 씬 설정 팝업 열기</summary>
	public void OpenSettings()
    {
        if (!PopupManager.HasInstance || _settingsPopup == null || FadeUI.IsTransitioning || _settingsPopup.IsOpen)
        {
            return;
        }

        _settingsPopup.Show();
        PopupManager.Instance.PushSceneLayer(this);
    }

    /// <summary>SJY : ESC 입력 시 설정 팝업 닫기</summary>
    public void HandleEscape()
    {
        if (_settingsPopup != null)
        {
            _settingsPopup.Close();
        }
    }

    /// <summary>SJY : 설정 팝업이 닫히면 씬 팝업 등록 해제</summary>
    private void HandleSettingsClosed(PopupBase popup)
    {
        if (PopupManager.HasInstance)
        {
            PopupManager.Instance.RemoveSceneLayer(this);
        }
    }
}