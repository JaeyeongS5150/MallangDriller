using System;
using UnityEngine;

/// <summary>KYH : 모든 팝업의 공통 기반</summary>
public abstract class PopupBase : MonoBehaviour
{
    public bool IsOpen => gameObject.activeSelf;

    /// <summary>KYH : ESC로 닫을 수 있는지 (막아야 하는 팝업은 false로 재정의)</summary>
    public virtual bool CanCloseWithEscape => true;

    public event Action<PopupBase> OnClosed;

    /// <summary>KYH : 팝업 표시 : PopupManager 전용 (직접 호출하면 열린 순서 관리에서 빠짐)</summary>
    public void Show()
    {
        bool wasOpen = IsOpen;

        transform.SetAsLastSibling();
        gameObject.SetActive(true);
        OnShow();

        if (!wasOpen && !FadeUI.IsTransitioning)
        {
            AudioManager.Instance.PlayPopupOpen();
        }
    }

    /// <summary>KYH : 팝업 닫기 (버튼 · ESC · PopupManager 어디서 닫아도 동일)</summary>
    public void Close()
    {
        if (!IsOpen)
        {
            return;
        }

        gameObject.SetActive(false);
        OnClose();

        if (!FadeUI.IsTransitioning)
        {
            AudioManager.Instance.PlayPopupClose();
        }

        OnClosed?.Invoke(this);
    }

    /// <summary>KYH : 열릴 때 추가 처리</summary>
    protected virtual void OnShow()
    {
    }

    /// <summary>KYH : 닫힐 때 추가 처리</summary>
    protected virtual void OnClose()
    {
    }
}
