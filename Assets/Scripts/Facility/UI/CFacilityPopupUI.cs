using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class CFacilityPopupUI : MonoBehaviour
{
	#region 인스펙터

	[Header("팝업 UI")]
	[SerializeField] protected Canvas _canvas;
	[SerializeField] protected Button _open;
	[SerializeField] protected Button _close;

    #endregion


    public virtual void EnablePopup()
    {
        _canvas.enabled = false;

        _open.onClick.AddListener(OpenCanvas);
        _close.onClick.AddListener(CloseCanvas);
    }

    public virtual void DisablePopup()
    {
        if (_canvas.enabled)
        {
            _canvas.enabled = false;
        }

        _open.onClick.RemoveListener(OpenCanvas);
        _close.onClick.RemoveListener(CloseCanvas);
    }

    protected virtual void OpenCanvas()
    {
        _canvas.enabled = true;
    }

    protected virtual void CloseCanvas()
    {
        _canvas.enabled = false;
    }
}
