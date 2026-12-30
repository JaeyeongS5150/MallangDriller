using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

/// <summary>KYH : 광물 획득 연출 (초과분은 슬롯에 닿기 전에 사라지며 별도 알림 · 아이콘과 문구는 재사용)</summary>
public class OreGainEffectView : MonoBehaviour
{
    [Header("연출 영역 · 카메라 · 도착 위치")]
    [SerializeField] private RectTransform _effectRoot;
    [SerializeField] private Camera _worldCamera;
    [SerializeField] private OreSlotListView _oreSlotListView;
    [SerializeField] private RectTransform _fuelTarget;

    [Header("프리팹")]
    [SerializeField] private Image _flyingIconPrefab;
    [SerializeField] private TMP_Text _floatingTextPrefab;

    [Header("연출 수치 · 색 · 문구")]
    [SerializeField] private int _maxIconsPerGain = 5;
    [FormerlySerializedAs("_legSeconds")]
    [SerializeField] private float _flySeconds = 0.5f;
    [SerializeField, Range(0f, 1f)] private float _overflowTravelRatio = 0.6f;
    [SerializeField] private float _iconInterval = 0.06f;
    [SerializeField] private float _textSeconds = 1.2f;
    [SerializeField] private float _textRise = 40f;
    [SerializeField] private Color _coalColor = new Color(0.25f, 0.25f, 0.25f);
    [SerializeField] private Color _gainTextColor = Color.white;
    [SerializeField] private Color _overflowTextColor = new Color(1f, 0.4f, 0.35f);
    [SerializeField] private string _gainFormat = "{0} +{1}";
    [SerializeField] private string _overflowFormat = "{0} 창고 가득! 초과 {1}개";

    private readonly Stack<Image> _iconPool = new Stack<Image>();
    private readonly Stack<TMP_Text> _textPool = new Stack<TMP_Text>();
    private readonly List<Image> _activeIcons = new List<Image>();
    private readonly List<TMP_Text> _activeTexts = new List<TMP_Text>();

    private Canvas _canvas;

    private void Awake()
    {
        _canvas = _effectRoot.GetComponentInParent<Canvas>();
    }

    /// <summary>KYH : 꺼질 때 멈춘 연출을 모두 반납 (다시 켰을 때 화면에 남지 않도록)</summary>
    private void OnDisable()
    {
        StopAllCoroutines();

        for (int i = _activeIcons.Count - 1; i >= 0; i--)
        {
            ReturnToPool(_iconPool, _activeIcons, _activeIcons[i]);
        }

        for (int i = _activeTexts.Count - 1; i >= 0; i--)
        {
            ReturnToPool(_textPool, _activeTexts, _activeTexts[i]);
        }
    }

    /// <summary>KYH : 획득 결과로 연출 재생 (드론 위치가 없으면 슬롯 자리에서 문구만 표시)</summary>
    public void Play(OreGainResult gain, Transform drone)
    {
        RectTransform target;
        string oreName;
        Sprite iconSprite;
        Color iconColor;

        if (gain.OreType == OreType.Coal)
        {
            target = _fuelTarget;
            oreName = OreCatalog.GetName(OreType.Coal);
            iconSprite = OreCatalog.GetSprite(OreType.Coal);
            iconColor = iconSprite != null ? Color.white : _coalColor;
        }
        else if (_oreSlotListView.TryGetSlot(gain.OreType, out OreSlotView slot))
        {
            target = slot.IconRect;
            oreName = slot.DisplayName;
            iconSprite = slot.IconSprite;
            iconColor = slot.IconColor;
        }
        else
        {
            return;
        }

        if (target == null)
        {
            return;
        }

        Vector2 end = ToLocal(target);
        Vector2 start = drone != null ? WorldToLocal(drone.position) : end;
        Vector2 overflowEnd = Vector2.Lerp(start, end, _overflowTravelRatio);

        int storedIcons = Mathf.Min(gain.StoredAmount, _maxIconsPerGain);
        int overflowIcons = Mathf.Min(gain.OverflowAmount, _maxIconsPerGain);

        for (int i = 0; i < storedIcons; i++)
        {
            StartCoroutine(FlyIconRoutine(iconSprite, iconColor, start, end, false, i * _iconInterval));
        }

        for (int i = 0; i < overflowIcons; i++)
        {
            StartCoroutine(FlyIconRoutine(iconSprite, iconColor, start, overflowEnd, true, (storedIcons + i) * _iconInterval));
        }

        if (gain.StoredAmount > 0)
        {
            ShowText(string.Format(_gainFormat, oreName, gain.StoredAmount), _gainTextColor, end);
        }

        if (gain.OverflowAmount > 0)
        {
            ShowText(string.Format(_overflowFormat, oreName, gain.OverflowAmount), _overflowTextColor, end + Vector2.down * 30f);
        }
    }

    #region ==== 연출 ====

    /// <summary>KYH : 아이콘 이동 (초과분은 슬롯 쪽으로 가다가 흐려지며 사라짐)</summary>
    private IEnumerator FlyIconRoutine(Sprite sprite, Color color, Vector2 start, Vector2 end, bool isOverflow, float delay)
    {
        if (delay > 0f)
        {
            yield return new WaitForSecondsRealtime(delay);
        }

        Image icon = GetFromPool(_iconPool, _activeIcons, _flyingIconPrefab);
        icon.sprite = sprite;
        icon.color = color;
        icon.raycastTarget = false;

        RectTransform rect = icon.rectTransform;
        rect.localPosition = start;

        float elapsed = 0f;

        while (elapsed < _flySeconds)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / _flySeconds);

            rect.localPosition = Vector2.Lerp(start, end, Mathf.SmoothStep(0f, 1f, t));

            if (isOverflow)
            {
                color.a = 1f - t;
                icon.color = color;
            }

            yield return null;
        }

        ReturnToPool(_iconPool, _activeIcons, icon);
    }

    /// <summary>KYH : 떠오르며 사라지는 문구</summary>
    private void ShowText(string message, Color color, Vector2 position)
    {
        TMP_Text text = GetFromPool(_textPool, _activeTexts, _floatingTextPrefab);
        text.text = message;
        text.color = color;
        text.raycastTarget = false;
        text.rectTransform.localPosition = position;

        StartCoroutine(FloatTextRoutine(text, position));
    }

    /// <summary>KYH : 위로 떠오르며 흐려진 뒤 반납</summary>
    private IEnumerator FloatTextRoutine(TMP_Text text, Vector2 position)
    {
        RectTransform rect = text.rectTransform;
        Color color = text.color;
        float elapsed = 0f;

        while (elapsed < _textSeconds)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = elapsed / _textSeconds;

            rect.localPosition = position + Vector2.up * (_textRise * t);
            color.a = 1f - t * t;
            text.color = color;

            yield return null;
        }

        ReturnToPool(_textPool, _activeTexts, text);
    }

    #endregion ==== 연출 ====

    #region ==== 재사용 ====

    /// <summary>KYH : 쉬고 있는 연출 오브젝트를 꺼내 쓰고 / 없으면 새로 생성</summary>
    private T GetFromPool<T>(Stack<T> pool, List<T> active, T prefab) where T : Component
    {
        T item = pool.Count > 0 ? pool.Pop() : Instantiate(prefab, _effectRoot);

        item.transform.SetAsLastSibling();
        item.gameObject.SetActive(true);
        active.Add(item);

        return item;
    }

    /// <summary>KYH : 연출 오브젝트를 꺼서 보관</summary>
    private static void ReturnToPool<T>(Stack<T> pool, List<T> active, T item) where T : Component
    {
        active.Remove(item);

        // 씬 종료 중 이미 파괴된 오브젝트는 보관하지 않음
        if (item == null)
        {
            return;
        }

        item.gameObject.SetActive(false);
        pool.Push(item);
    }

    #endregion ==== 재사용 ====

    #region ==== 좌표 변환 ====

    /// <summary>KYH : UI 요소 위치를 연출 영역 좌표로</summary>
    private Vector2 ToLocal(RectTransform target)
    {
        Vector2 screenPoint = RectTransformUtility.WorldToScreenPoint(GetUICamera(), target.position);
        return ScreenToLocal(screenPoint);
    }

    /// <summary>KYH : 월드 위치 (드론 · 드릴)를 연출 영역 좌표로</summary>
    private Vector2 WorldToLocal(Vector3 worldPosition)
    {
        Camera worldCamera = _worldCamera != null ? _worldCamera : Camera.main;
        Vector2 screenPoint = RectTransformUtility.WorldToScreenPoint(worldCamera, worldPosition);
        return ScreenToLocal(screenPoint);
    }

    /// <summary>KYH : 화면 좌표를 연출 영역 좌표로</summary>
    private Vector2 ScreenToLocal(Vector2 screenPoint)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(_effectRoot, screenPoint, GetUICamera(), out Vector2 localPoint);
        return localPoint;
    }

    /// <summary>KYH : Screen Space - Overlay 캔버스는 카메라 없음 (null)</summary>
    private Camera GetUICamera()
    {
        return _canvas == null || _canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _canvas.worldCamera;
    }

    #endregion ==== 좌표 변환 ====
}
