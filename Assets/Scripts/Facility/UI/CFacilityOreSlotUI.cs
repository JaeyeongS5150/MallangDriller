using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// BSU: 창고/교환소 공용 광물 슬롯 UI
/// </summary>
public class CFacilityUI_OreSlot : MonoBehaviour
{
    #region 인스펙터

    [SerializeField] private Button _button;
    [SerializeField] private Image _icon;
    [SerializeField] private TMP_Text _nameText;
    [SerializeField] private TMP_Text _countText;
    [SerializeField] private GameObject _emptyOverlay;

    #endregion

    private EOre _ore;
    private Action<EOre> _onClick;

    public void Bind(
        EOre ore,
        Sprite icon,
        string displayName,
        int currentCount,
        int maxCount,
        bool showMaxCount,
        bool clickable,
        Action<EOre> onClick)
    {
        _ore = ore;
        _onClick = onClick;

        if (_icon != null)
        {
            _icon.sprite = icon;
            _icon.enabled = icon != null;
        }

        if (_nameText != null)
        {
            _nameText.text = displayName;
        }

        if (_countText != null)
        {
            if (showMaxCount)
            {
                _countText.text = $"{currentCount} / {maxCount}";
            }
            else
            {
                _countText.text = $"{currentCount}개";
            }
        }

        if (_emptyOverlay != null)
        {
            _emptyOverlay.SetActive(currentCount <= 0);
        }

        if (_button != null)
        {
            _button.interactable = clickable && currentCount > 0;
            _button.onClick.RemoveAllListeners();
            _button.onClick.AddListener(() =>
            {
                Debug.Log($"[OreSlot Click] ore={_ore}, interactable={_button.interactable}, hasCallback={_onClick != null}");

                if (_onClick != null)
                {
                    _onClick.Invoke(_ore);
                }
            });
        }
    }
}
