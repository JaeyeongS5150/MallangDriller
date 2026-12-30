using System;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>KYH : 지상 건물 스프라이트 클릭 감지 · 마우스 오버 시 색 변경과 외곽선 표시</summary>
[RequireComponent(typeof(Collider2D))]
public class FacilityBuildingClickTarget : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
{
    /// <summary>KYH : 외곽선 모양 (스프라이트 윤곽 / 스프라이트 사각 테두리)</summary>
    private enum EOutlineShape
    {
        Silhouette,
        Box,
    }

    // 윤곽 외곽선을 만드는 8방향
    private static readonly Vector2[] OutlineDirections =
    {
        new Vector2(1f, 0f), new Vector2(-1f, 0f), new Vector2(0f, 1f), new Vector2(0f, -1f),
        new Vector2(1f, 1f), new Vector2(1f, -1f), new Vector2(-1f, 1f), new Vector2(-1f, -1f),
    };

    private static Sprite _whiteSprite;

    [Header("마우스 오버 색변경")]
    [SerializeField] private SpriteRenderer _spriteRenderer;
    [SerializeField] private Color _highlightColor = new Color(1f, 1f, 0.75f, 1f);

    [Header("마우스 오버 외곽선")]
    [SerializeField] private bool _hasOutline = true;
    [SerializeField] private EOutlineShape _outlineShape = EOutlineShape.Silhouette;
    [SerializeField] private Color _outlineColor = new Color(1f, 0.95f, 0.55f, 1f);
    [SerializeField, Min(1)] private int _outlinePixels = 1;

    // 윤곽 외곽선용 단색 재질 (스프라이트 모양만 남기고 색을 칠함)
    [SerializeField] private Material _silhouetteMaterial;

    // 사각 테두리의 정렬 순서 (다른 스프라이트에 가려질 때 위로 올림)
    [SerializeField] private int _boxSortingOrder = 2;

    private Color _normalColor;
    private SpriteRenderer[] _outlineRenderers;
    private Sprite _outlineSprite;
    private bool _isHovered;

    /// <summary>KYH : 왼쪽 버튼으로 클릭됐을 때</summary>
    public event Action OnClicked;

    private void OnDisable()
    {
        SetHovered(false);
    }

    /// <summary>KYH : 마우스 오버 중 스프라이트가 바뀌면 윤곽 외곽선도 같은 프레임으로 맞춤</summary>
    private void LateUpdate()
    {
        if (!_isHovered || _outlineShape != EOutlineShape.Silhouette || _outlineRenderers == null)
        {
            return;
        }

        if (_outlineSprite != _spriteRenderer.sprite)
        {
            SyncSilhouette();
        }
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
        SetHovered(true);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        SetHovered(false);
    }

    #region ==== 마우스 오버 표시 ====

    /// <summary>KYH : 색 변경 · 외곽선 켜고 끄기</summary>
    private void SetHovered(bool isHovered)
    {
        if (isHovered == _isHovered)
        {
            return;
        }

        // 마우스가 올라간 순간의 색을 기억해 두었다가 되돌림 (잠금 색 등 다른 스크립트가 칠한 색 유지)
        if (isHovered)
        {
            _normalColor = _spriteRenderer.color;
        }

        _isHovered = isHovered;
        _spriteRenderer.color = isHovered ? _highlightColor : _normalColor;

        if (!_hasOutline)
        {
            return;
        }

        if (isHovered && _outlineRenderers == null)
        {
            CreateOutline();
        }

        if (_outlineRenderers == null)
        {
            return;
        }

        if (isHovered)
        {
            if (_outlineShape == EOutlineShape.Silhouette)
            {
                SyncSilhouette();
            }
            else
            {
                SyncBox();
            }
        }

        foreach (SpriteRenderer outline in _outlineRenderers)
        {
            outline.enabled = isHovered;
        }
    }

    /// <summary>KYH : 건물 스프라이트 아래에 외곽선 조각 생성 (윤곽 8장 / 테두리 4장)</summary>
    private void CreateOutline()
    {
        bool isSilhouette = _outlineShape == EOutlineShape.Silhouette;

        if (isSilhouette && _silhouetteMaterial == null)
        {
            return;
        }

        int count = isSilhouette ? OutlineDirections.Length : 4;
        _outlineRenderers = new SpriteRenderer[count];

        for (int i = 0; i < count; i++)
        {
            GameObject piece = new GameObject("Outline");
            piece.transform.SetParent(_spriteRenderer.transform, false);

            SpriteRenderer outline = piece.AddComponent<SpriteRenderer>();
            outline.color = _outlineColor;
            outline.sortingLayerID = _spriteRenderer.sortingLayerID;

            if (isSilhouette)
            {
                // 같은 정렬 순서에서 살짝 뒤에 두어 건물 뒤로 비치게 함
                outline.sharedMaterial = _silhouetteMaterial;
                outline.sortingOrder = _spriteRenderer.sortingOrder;
            }
            else
            {
                outline.sprite = GetWhiteSprite();
                outline.sortingOrder = _boxSortingOrder;
            }

            outline.enabled = false;
            _outlineRenderers[i] = outline;
        }
    }

    /// <summary>KYH : 윤곽 조각을 현재 스프라이트로 바꾸고 1픽셀씩 8방향으로 어긋나게 배치</summary>
    private void SyncSilhouette()
    {
        _outlineSprite = _spriteRenderer.sprite;

        if (_outlineSprite == null)
        {
            return;
        }

        float step = _outlinePixels / _outlineSprite.pixelsPerUnit;

        for (int i = 0; i < _outlineRenderers.Length; i++)
        {
            SpriteRenderer outline = _outlineRenderers[i];
            outline.sprite = _outlineSprite;
            outline.flipX = _spriteRenderer.flipX;
            outline.flipY = _spriteRenderer.flipY;

            Vector2 offset = OutlineDirections[i] * step;
            outline.transform.localPosition = new Vector3(offset.x, offset.y, 0.01f);
        }
    }

    /// <summary>KYH : 스프라이트 사각 영역 둘레에 테두리 4개 배치 (위 → 아래 → 왼쪽 → 오른쪽)</summary>
    private void SyncBox()
    {
        Sprite sprite = _spriteRenderer.sprite;

        if (sprite == null)
        {
            return;
        }

        Bounds bounds = sprite.bounds;
        float thickness = _outlinePixels / sprite.pixelsPerUnit;
        float width = bounds.size.x + thickness * 2f;
        float height = bounds.size.y + thickness * 2f;
        Vector3 center = bounds.center;

        PlaceBar(_outlineRenderers[0], center + new Vector3(0f, (bounds.size.y + thickness) * 0.5f), new Vector2(width, thickness));
        PlaceBar(_outlineRenderers[1], center - new Vector3(0f, (bounds.size.y + thickness) * 0.5f), new Vector2(width, thickness));
        PlaceBar(_outlineRenderers[2], center - new Vector3((bounds.size.x + thickness) * 0.5f, 0f), new Vector2(thickness, height));
        PlaceBar(_outlineRenderers[3], center + new Vector3((bounds.size.x + thickness) * 0.5f, 0f), new Vector2(thickness, height));
    }

    private static void PlaceBar(SpriteRenderer bar, Vector3 localCenter, Vector2 size)
    {
        bar.transform.localPosition = localCenter;
        bar.transform.localScale = new Vector3(size.x, size.y, 1f);
    }

    /// <summary>KYH : 1×1 크기 흰색 스프라이트 (테두리 막대용 · 한 번만 생성)</summary>
    private static Sprite GetWhiteSprite()
    {
        if (_whiteSprite == null)
        {
            Texture2D texture = Texture2D.whiteTexture;
            _whiteSprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), texture.width);
        }

        return _whiteSprite;
    }

    #endregion ==== 마우스 오버 표시 ====
}
