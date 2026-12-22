using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CFacilityUIManager : MonoBehaviour
{
    [SerializeField] private List<CFacilityPopupUIBase> _popups = new();

    private readonly Stack<CFacilityPopupUIBase> _stack = new();

    public void Initialize()
    {
        foreach (var popup in _popups)
        {
            if (popup != null)
                popup.Initialize(this);
        }
    }

    public void RefreshOpenedPopups()
    {
        if (_stack.Count <= 0)
        {
            return;
        }

        CFacilityPopupUIBase topPopup = _stack.Peek();

        if (topPopup != null)
        {
            topPopup.Refresh();
        }
    }

    public void OpenPopup(CFacilityPopupUIBase popup)
    {
        if (popup == null)
        {
            return;
        }

        popup.transform.SetAsLastSibling();
        popup.Open();

        if (_stack.Count == 0 || _stack.Peek() != popup)
        {
            _stack.Push(popup);
        }
    }

    public void ClosePopup(CFacilityPopupUIBase popup)
    {
        if (popup == null)
        {
            return;
        }

        popup.Close();

        if (_stack.Count > 0 && _stack.Peek() == popup)
        {
            _stack.Pop();
        }
    }

    public void CloseTopPopup()
    {
        if (_stack.Count == 0)
        {
            return;
        }

        ClosePopup(_stack.Peek());
    }
}
