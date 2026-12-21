using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>KYH : 광물 슬롯 하나 (아이콘 + 수량)</summary>
public class OreSlotView : MonoBehaviour
{
    [SerializeField] private Image _iconImage;
    [SerializeField] private TMP_Text _countText;

    public OreType OreType { get; private set; }
    public string DisplayName { get; private set; }
    public RectTransform IconRect => _iconImage.rectTransform;
    public Sprite IconSprite => _iconImage.sprite;
    public Color IconColor => _iconImage.color;

    /// <summary>KYH : 슬롯 광물 설정 (아이콘이 없으면 임시 색으로 표시)</summary>
    public void Setup(OreType oreType, string displayName, Sprite icon, Color placeholderColor)
    {
        OreType = oreType;
        DisplayName = string.IsNullOrEmpty(displayName) ? oreType.ToString() : displayName;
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
        _countText.text = count.ToString("N0", CultureInfo.InvariantCulture);
    }
}
