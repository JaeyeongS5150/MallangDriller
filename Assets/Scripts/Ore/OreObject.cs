using UnityEngine;

/// <summary>SJY : 개별 광물의 데이터 및 스프라이트와 이동 관리</summary>
public class OreObject : MonoBehaviour
{
    [SerializeField] private Sprite _fallbackSprite;

    private SpriteRenderer _spriteRenderer;
    private OreData _oreData;
    private StratumType _stratumType;

    public OreData OreData => _oreData;
    public StratumType StratumType => _stratumType;
    public float Bottom => _spriteRenderer.bounds.min.y;

    #region ==== 초기화 ====

    private void Awake()
    {
        InitializeComponents();
    }

    /// <summary>SJY : 스프라이트 렌더러 초기화</summary>
    private void InitializeComponents()
    {
        if (_spriteRenderer == null)
        {
            _spriteRenderer = GetComponent<SpriteRenderer>();
        }
    }

    /// <summary>SJY : 광물 데이터 및 생성 위치 초기화</summary>
    public void Initialize(OreData oreData, StratumType stratumType, Sprite sprite, Vector3 position)
    {
        InitializeComponents();

        _oreData = oreData;
        _stratumType = stratumType;

        transform.position = position;
        gameObject.name = $"Ore_{oreData.Type}";

        UpdateSprite(sprite);
    }

    #endregion ==== 초기화 ====

    /// <summary>SJY : 광물 스프라이트 및 색상 적용</summary>
    private void UpdateSprite(Sprite sprite)
    {
        if (sprite != null)
        {
            _spriteRenderer.sprite = sprite;
            _spriteRenderer.color = Color.white;

            return;
        }

        _spriteRenderer.sprite = _fallbackSprite;
        // 프리팹없는 상태에서 테스트용
        _spriteRenderer.color = GetFallbackColor(_oreData.Type);
    }

    /// <summary>SJY : 임시 테스트용 광물 종류당 색상 반환</summary>
    private Color GetFallbackColor(OreType oreType)
    {
        switch (oreType)
        {
            case OreType.Coal:
                return new Color32(57, 57, 57, 255);

            case OreType.Copper:
                return new Color32(184, 115, 51, 255);

            case OreType.Iron:
                return new Color32(166, 173, 180, 255);


            case OreType.Gold:
                return new Color32(229, 190, 54, 255);

            case OreType.Diamond:
                return new Color32(83, 210, 237, 255);

            case OreType.AbyssStone:
                return new Color32(137, 84, 196, 255);

            default:
                return Color.white;
        }
    }

    /// <summary>SJY : 배경 이동 거리에 따른 광물 상승 이동</summary>
    public void Move(float distance)
    {
        transform.position += Vector3.up * distance;
    }
}
