using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>KYH : 광물 슬롯 하나 (아이콘 · 수량)</summary>
public class OreSlotView : MonoBehaviour
{
    [Header("아이콘 · 수량 텍스트")]
    [SerializeField] private Image _iconImage;
    [SerializeField] private TMP_Text _countText;

    private int _currentCount;
    private int _maxCount = -1;

    public OreType OreType { get; private set; }
    public string DisplayName { get; private set; }
    public RectTransform IconRect => _iconImage.rectTransform;
    public Sprite IconSprite => _iconImage.sprite;
    public Color IconColor => _iconImage.color;

    /// <summary>KYH : 슬롯 광물 설정 (이름은 광물 테이블 기준 · 아이콘이 없으면 임시 색으로 표시)</summary>
    public void Setup(OreType oreType, Sprite icon, Color placeholderColor)
    {
        OreType = oreType;
        DisplayName = OreCatalog.GetName(oreType);
        gameObject.name = $"OreSlot_{oreType}";

        if (icon != null)
        {
            _iconImage.sprite = icon;
            _iconImage.color = Color.white;
        }
        else
        {
            _iconImage.sprite = null;
            _iconImage.color = placeholderColor;
        }

        SetCount(0);
    }

    /// <summary>KYH : 수량 표시</summary>
    public void SetCount(int count)
    {
        _currentCount = count;
        RefreshCount();
    }

    /// <summary>SJY : 최대 보관 수량 설정</summary>
	public void SetMaxCount(int maxCount)
    {
        _maxCount = maxCount;
        RefreshCount();
    }

    /// <summary>SJY : 광물 수량 텍스트 갱신</summary>
    private void RefreshCount()
    {
        _countText.text = _maxCount < 0 ? DisplayFormat.Count(_currentCount) : $"{DisplayFormat.Count(_currentCount)}/ {DisplayFormat.Count(_maxCount)}";
    }
}
