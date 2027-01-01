using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>SJY : 공통 UI 클릭 효과음 자동 재생</summary>
public class UIAudioController : MonoBehaviour
{
    [Header("UI 효과음")]
    [SerializeField] private AudioClip _buttonClickClip;
    [SerializeField] private AudioClip _toggleClickClip;
    [SerializeField, Range(0f, 1f)] private float _volume = 0.35f;

    private readonly List<RaycastResult> _raycastResults = new List<RaycastResult>();

    private void Update()
    {
        if (Input.GetMouseButtonDown(0))
        {
            HandleUIClick();
        }
    }

    /// <summary>SJY : 클릭한 UI 확인 및 효과음 재생</summary>
    private void HandleUIClick()
    {
        if (EventSystem.current == null || FadeUI.IsTransitioning)
        {
            return;
        }

        PointerEventData pointerData = new PointerEventData(EventSystem.current);
        pointerData.position = Input.mousePosition;

        _raycastResults.Clear();
        EventSystem.current.RaycastAll(pointerData, _raycastResults);

        if (_raycastResults.Count == 0)
        {
            return;
        }

        GameObject target = _raycastResults[0].gameObject;
        Selectable selectable = target.GetComponentInParent<Selectable>();

        if (selectable == null || !selectable.IsInteractable())
        {
            return;
        }

        if (selectable is Button)
        {
            AudioManager.Instance.PlaySFX(_buttonClickClip, _volume);
        }
        else if (selectable is Toggle)
        {
            AudioManager.Instance.PlaySFX(_toggleClickClip, _volume);
        }
    }
}