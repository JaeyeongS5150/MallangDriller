using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>KYH : 정산 팝업 한 줄 (아이콘 · 이름 · 값 · 값 아래 작은 설명 / 버려진 광물은 흐린 아이콘에 빨간 X 표시)</summary>
public class SettlementRow : MonoBehaviour
{
    private const float BaseHeight = 44f;
    private const float SubHeight = 22f;
    private const float NameLeftWithoutIcon = 0f;
    private const float NameLeftWithIcon = 48f;

    [Header("줄 · 아이콘 · 버려짐 표시")]
    [SerializeField] private RectTransform _rect;
    [SerializeField] private Image _icon;
    [SerializeField] private GameObject _discardMark;

    [Header("이름 · 값 · 값 아래 설명")]
    [SerializeField] private TMP_Text _nameText;
    [SerializeField] private TMP_Text _valueText;
    [SerializeField] private TMP_Text _subText;

    [Header("버려진 광물 아이콘 색")]
    [SerializeField] private Color _discardedIconColor = new Color(0.5f, 0.5f, 0.5f, 0.8f);

    /// <summary>KYH : 줄 내용 설정 후 줄 높이 반환 (아이콘이 없으면 이름을 왼쪽 끝으로 · 설명이 있으면 한 줄 더 높아짐)</summary>
    public float Setup(Sprite icon, bool isDiscarded, string label, string value, Color valueColor, string sub = null)
    {
        bool hasIcon = icon != null;
        bool hasSub = !string.IsNullOrEmpty(sub);

        _icon.gameObject.SetActive(hasIcon);
        _icon.sprite = icon;
        _icon.color = isDiscarded ? _discardedIconColor : Color.white;
        _discardMark.SetActive(hasIcon && isDiscarded);

        RectTransform nameRect = _nameText.rectTransform;
        nameRect.offsetMin = new Vector2(hasIcon ? NameLeftWithIcon : NameLeftWithoutIcon, nameRect.offsetMin.y);

        _nameText.text = label;
        _valueText.text = value;
        _valueText.color = valueColor;

        _subText.gameObject.SetActive(hasSub);
        _subText.text = hasSub ? sub : string.Empty;

        float height = BaseHeight + (hasSub ? SubHeight : 0f);
        _rect.sizeDelta = new Vector2(_rect.sizeDelta.x, height);

        return height;
    }

    /// <summary>KYH : 창 위쪽 기준 y 위치에 배치</summary>
    public void PlaceAt(float top)
    {
        _rect.anchoredPosition = new Vector2(_rect.anchoredPosition.x, -top);
    }
}
