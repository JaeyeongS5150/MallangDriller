using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class CFacilityPopupUIBase : MonoBehaviour
{
    [SerializeField] private Button _closeButton;

    protected CFacilityUIManager _uiManager;

    public virtual void Initialize(CFacilityUIManager uiManager)
    {
        _uiManager = uiManager;

        if (_closeButton != null)
        {
            _closeButton.onClick.RemoveAllListeners();
            _closeButton.onClick.AddListener(RequestClose);
        }

        gameObject.SetActive(false);
    }

    public virtual void Open()
    {
        gameObject.SetActive(true);
        Refresh();
    }

    public virtual void Close()
    {
        OnBeforeClose();
        gameObject.SetActive(false);
    }

    protected virtual void RequestClose()
    {
        if (_uiManager != null)
        {
            _uiManager.ClosePopup(this);
        }

        else
        {
            Close();
        }
    }

    public virtual void Refresh()
    {
        // BSU : UI 갱신
    }

    protected virtual void OnBeforeClose()
    {

    }

    protected virtual void OnDestroy()
    {
        if (_closeButton != null)
            _closeButton.onClick.RemoveAllListeners();
    }
}
