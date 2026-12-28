using System;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>KYH : 지상 건물 스프라이트 클릭 감지</summary>
[RequireComponent(typeof(Collider2D))]
public class FacilityBuildingClickTarget : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
{
    [Header("마우스 오버 색변경")]
    [SerializeField] private SpriteRenderer _spriteRenderer;
    [SerializeField] private Color _highlightColor = new Color(1f, 1f, 0.75f, 1f);

    private Color _normalColor;

    /// <summary>KYH : 왼쪽 버튼으로 클릭됐을 때</summary>
    public event Action OnClicked;

    private void Awake()
    {
        _normalColor = _spriteRenderer.color;
    }

    private void OnDisable()
    {
        _spriteRenderer.color = _normalColor;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left)
        {
            return;
        }

        OnClicked?.Invoke();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        _spriteRenderer.color = _highlightColor;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        _spriteRenderer.color = _normalColor;
    }
}
