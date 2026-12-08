using UnityEngine;

/// <summary>SJY : 개별 지층 배경의 이동 및 위치 관리</summary>
[RequireComponent(typeof(SpriteRenderer))]
public class StratumBackground : MonoBehaviour
{
    private SpriteRenderer _spriteRenderer;

    [SerializeField] private StratumData _stratumData;

    public float Height => _spriteRenderer.bounds.size.y;
    public float Top => _spriteRenderer.bounds.max.y;
    public float Bottom => _spriteRenderer.bounds.min.y;
    public StratumData StratumData => _stratumData;

    private void Awake()
    {
        InitializeComponents();
    }

    /// <summary> SJY : 배경 스프라이트 렌더러 초기화</summary>
    private void InitializeComponents()
    {
        _spriteRenderer = GetComponent<SpriteRenderer>();
    }

    /// <summary>SJY : 지층 배경 상승 이동</summary>
    public void Move(float distance)
    {
        transform.position += Vector3.up * distance;
    }

    /// <summary> SJY : 배경 상단을 지정한 위치에 배치</summary>
    public void SetTopPosition(float topPosition)
    {
        float offset = topPosition - Top;

        transform.position += Vector3.up * offset;
    }

    /// <summary> SJY : 지층 배경 스프라이트 변경</summary>
    public void SetSprite(Sprite sprite)
    {
        _spriteRenderer.sprite = sprite;
    }


    public void ApplyStratumData(StratumData stratumData)
    {
        if (stratumData == null)
        {
            return;
        }

        _stratumData = stratumData;

        if (_stratumData.BackgroundSprite != null)
        {
            SetSprite(_stratumData.BackgroundSprite);
        }

        // 추후 제거 필요
        _spriteRenderer.color = _stratumData.BackgroundColor;
    }

    /// <summary>SJY : 지층 배경의 마스크 및 렌더링 순서 결정</summary>
    public void SetMaskSettings(int sortingLayerId, int sortingOrder)
    {
        _spriteRenderer.sortingLayerID = sortingLayerId;
        _spriteRenderer.sortingOrder = sortingOrder;
        _spriteRenderer.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
    }
}
