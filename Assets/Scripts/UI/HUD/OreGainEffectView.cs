using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

/// <summary>KYH : 광물 획득 연출 (아이콘은 슬롯으로 날아가고 · 획득 문구는 화면 오른쪽 알림 목록에 쌓임 · 같은 광물은 한 줄로 합침 · 초과분은 빨간 줄)</summary>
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
    [SerializeField] private Color _coalColor = new Color(0.25f, 0.25f, 0.25f);
    [SerializeField] private Color _gainTextColor = Color.white;
    [SerializeField] private Color _overflowTextColor = new Color(1f, 0.4f, 0.35f);
    [SerializeField] private string _gainFormat = "{0} +{1}";
    [SerializeField] private string _overflowFormat = "{0} 창고 가득! 초과 {1}개";

    [Header("획득 알림 목록 (기준점 오른쪽 끝에 맞춰 아래로 쌓임)")]
    [SerializeField] private RectTransform _feedAnchor;
    [SerializeField, Min(1)] private int _feedMaxLines = 5;
    [SerializeField] private float _feedLineHeight = 44f;
    [SerializeField] private float _feedFontSize = 28f;
    [SerializeField] private float _feedHoldSeconds = 1.6f;
    [SerializeField] private float _feedFadeSeconds = 0.4f;
    [SerializeField] private float _feedMergeSeconds = 1f;
    [SerializeField] private float _feedSlideSpeed = 12f;
    [SerializeField] private string _feedBackColor = "#000000A0";

    /// <summary>KYH : 날아가는 아이콘 하나의 진행 상태</summary>
    private struct FlyingIcon
    {
        public Image Icon;
        public Color Color;
        public Vector2 Start;
        public Vector2 End;
        public bool IsOverflow;
        public float StartTime;
    }

    /// <summary>KYH : 알림 목록 한 줄 (같은 광물 · 같은 종류는 수량을 합쳐 다시 보여 줌)</summary>
    private class FeedLine
    {
        public TMP_Text Text;
        public OreType Ore;
        public bool IsOverflow;
        public string OreName;
        public int Amount;
        public float ShownTime;
        public float Y;
    }

    private readonly Stack<Image> _iconPool = new Stack<Image>();
    private readonly Stack<TMP_Text> _textPool = new Stack<TMP_Text>();
    private readonly List<FlyingIcon> _flyingIcons = new List<FlyingIcon>();
    // 위에서부터 최신순
    private readonly List<FeedLine> _feedLines = new List<FeedLine>();

    private Canvas _canvas;

    private void Awake()
    {
        _canvas = _effectRoot.GetComponentInParent<Canvas>();
    }

    /// <summary>KYH : 꺼질 때 진행 중인 연출을 모두 반납 (다시 켰을 때 화면에 남지 않도록)</summary>
    private void OnDisable()
    {
        for (int i = _flyingIcons.Count - 1; i >= 0; i--)
        {
            ReturnToPool(_iconPool, _flyingIcons[i].Icon);
        }

        for (int i = _feedLines.Count - 1; i >= 0; i--)
        {
            ReturnToPool(_textPool, _feedLines[i].Text);
        }

        _flyingIcons.Clear();
        _feedLines.Clear();
    }

    /// <summary>KYH : 진행 중인 아이콘 · 문구를 한 번에 갱신하고 끝난 것은 반납</summary>
    private void Update()
    {
        float now = Time.unscaledTime;

        UpdateIcons(now);
        UpdateFeed(now);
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
        float now = Time.unscaledTime;

        for (int i = 0; i < storedIcons; i++)
        {
            AddIcon(iconSprite, iconColor, start, end, false, now + i * _iconInterval);
        }

        for (int i = 0; i < overflowIcons; i++)
        {
            AddIcon(iconSprite, iconColor, start, overflowEnd, true, now + (storedIcons + i) * _iconInterval);
        }

        if (gain.StoredAmount > 0)
        {
            AddFeed(gain.OreType, oreName, gain.StoredAmount, false, now);
        }

        if (gain.OverflowAmount > 0)
        {
            AddFeed(gain.OreType, oreName, gain.OverflowAmount, true, now);
        }
    }

    #region ==== 연출 ====

    /// <summary>KYH : 아이콘을 꺼내 출발 시각까지 숨겨 둔 채 등록</summary>
    private void AddIcon(Sprite sprite, Color color, Vector2 start, Vector2 end, bool isOverflow, float startTime)
    {
        Image icon = GetFromPool(_iconPool, _flyingIconPrefab);
        icon.sprite = sprite;
        icon.color = color;
        icon.raycastTarget = false;
        icon.enabled = false;
        icon.rectTransform.localPosition = start;

        _flyingIcons.Add(new FlyingIcon
        {
            Icon = icon,
            Color = color,
            Start = start,
            End = end,
            IsOverflow = isOverflow,
            StartTime = startTime
        });
    }

    /// <summary>KYH : 아이콘 이동 (초과분은 슬롯 쪽으로 가다가 흐려지며 사라짐)</summary>
    private void UpdateIcons(float now)
    {
        for (int i = _flyingIcons.Count - 1; i >= 0; i--)
        {
            FlyingIcon flying = _flyingIcons[i];

            if (now < flying.StartTime)
            {
                continue;
            }

            float t = Mathf.Clamp01((now - flying.StartTime) / _flySeconds);
            flying.Icon.enabled = true;
            flying.Icon.rectTransform.localPosition = Vector2.Lerp(flying.Start, flying.End, Mathf.SmoothStep(0f, 1f, t));

            if (flying.IsOverflow)
            {
                Color color = flying.Color;
                color.a = 1f - t;
                flying.Icon.color = color;
            }

            if (t >= 1f)
            {
                ReturnToPool(_iconPool, flying.Icon);
                RemoveAtSwapBack(_flyingIcons, i);
            }
        }
    }

    /// <summary>KYH : 알림 한 줄 추가 (같은 광물 · 종류의 줄이 아직 떠 있으면 수량을 더해 맨 위로 · 넘치면 가장 오래된 줄 반납)</summary>
    private void AddFeed(OreType ore, string oreName, int amount, bool isOverflow, float now)
    {
        FeedLine line = null;

        for (int i = 0; i < _feedLines.Count; i++)
        {
            FeedLine candidate = _feedLines[i];

            if (candidate.Ore == ore && candidate.IsOverflow == isOverflow && now - candidate.ShownTime < _feedMergeSeconds)
            {
                line = candidate;
                _feedLines.RemoveAt(i);
                line.Amount += amount;
                break;
            }
        }

        if (line == null)
        {
            TMP_Text text = GetFromPool(_textPool, _floatingTextPrefab);
            text.raycastTarget = false;
            text.alignment = TextAlignmentOptions.Right;
            text.fontSize = _feedFontSize;
            text.rectTransform.pivot = new Vector2(1f, 0.5f);

            line = new FeedLine
            {
                Text = text,
                Ore = ore,
                IsOverflow = isOverflow,
                OreName = oreName,
                Amount = amount,
                Y = 0f
            };
        }

        line.ShownTime = now;
        line.Text.color = isOverflow ? _overflowTextColor : _gainTextColor;
        line.Text.text = $"<mark={_feedBackColor} padding=\"12,12,4,4\">{string.Format(isOverflow ? _overflowFormat : _gainFormat, line.OreName, line.Amount)}</mark>";
        line.Text.rectTransform.localScale = Vector3.one * 1.15f;

        _feedLines.Insert(0, line);

        while (_feedLines.Count > _feedMaxLines)
        {
            int last = _feedLines.Count - 1;
            ReturnToPool(_textPool, _feedLines[last].Text);
            _feedLines.RemoveAt(last);
        }
    }

    /// <summary>KYH : 줄마다 제자리로 미끄러지고 · 잠시 유지한 뒤 흐려지며 반납 (기준점은 화면 안쪽 오른쪽 끝)</summary>
    private void UpdateFeed(float now)
    {
        Vector2 origin = GetFeedOrigin();
        float step = Mathf.Clamp01(Time.unscaledDeltaTime * _feedSlideSpeed);

        for (int i = _feedLines.Count - 1; i >= 0; i--)
        {
            FeedLine line = _feedLines[i];
            float age = now - line.ShownTime;

            if (age >= _feedHoldSeconds + _feedFadeSeconds)
            {
                ReturnToPool(_textPool, line.Text);
                _feedLines.RemoveAt(i);
                continue;
            }

            line.Y = Mathf.Lerp(line.Y, -i * _feedLineHeight, step);

            RectTransform rect = line.Text.rectTransform;
            rect.localPosition = origin + new Vector2(0f, line.Y);
            rect.localScale = Vector3.Lerp(rect.localScale, Vector3.one, step);

            Color color = line.Text.color;
            color.a = age <= _feedHoldSeconds ? 1f : 1f - (age - _feedHoldSeconds) / _feedFadeSeconds;
            line.Text.color = color;
        }
    }

    /// <summary>KYH : 알림 목록 기준점 (지정하지 않으면 연출 영역 오른쪽 위에서 안쪽으로 들어간 곳)</summary>
    private Vector2 GetFeedOrigin()
    {
        if (_feedAnchor != null)
        {
            return ToLocal(_feedAnchor);
        }

        Rect area = _effectRoot.rect;
        return new Vector2(area.xMax - 24f, area.yMax - 330f);
    }

    /// <summary>KYH : 순서 상관없는 목록에서 마지막 항목으로 덮어써 제거 (뒤 항목을 당기지 않음)</summary>
    private static void RemoveAtSwapBack<T>(List<T> list, int index)
    {
        int last = list.Count - 1;
        list[index] = list[last];
        list.RemoveAt(last);
    }

    #endregion ==== 연출 ====

    #region ==== 재사용 ====

    /// <summary>KYH : 쉬고 있는 연출 오브젝트를 꺼내 쓰고 / 없으면 새로 생성</summary>
    private T GetFromPool<T>(Stack<T> pool, T prefab) where T : Component
    {
        T item = pool.Count > 0 ? pool.Pop() : Instantiate(prefab, _effectRoot);

        item.transform.SetAsLastSibling();
        item.gameObject.SetActive(true);

        return item;
    }

    /// <summary>KYH : 연출 오브젝트를 꺼서 보관 (씬 종료 중 이미 파괴된 오브젝트는 제외)</summary>
    private static void ReturnToPool<T>(Stack<T> pool, T item) where T : Component
    {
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
