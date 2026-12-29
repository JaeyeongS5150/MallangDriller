using UnityEngine;

/// <summary>KYH : 지상 유물 잠금 표시 (해금 전에는 어둡게 · 클릭 불가)</summary>
public class RelicLockView : MonoBehaviour
{
    [Header("유물 · 표시 대상")]
    [SerializeField] private ERelic _relic;
    [SerializeField] private SpriteRenderer _spriteRenderer;
    [SerializeField] private Collider2D _clickCollider;

    [Header("잠금 색")]
    [SerializeField] private Color _lockedTint = new Color(0.3f, 0.3f, 0.3f, 1f);

    private Color _normalColor;
    private bool? _shownUnlocked;

    private void Awake()
    {
        _normalColor = _spriteRenderer.color;
        RelicUnlocks.OnChanged += Refresh;
    }

    private void Start()
    {
        Refresh();
    }

    private void OnDestroy()
    {
        RelicUnlocks.OnChanged -= Refresh;
    }

    /// <summary>KYH : 해금 여부에 따라 색 · 클릭 전환 (바뀔 때만)</summary>
    private void Refresh()
    {
        bool isUnlocked = RelicUnlocks.IsUnlocked(_relic);

        if (_shownUnlocked == isUnlocked)
        {
            return;
        }

        _shownUnlocked = isUnlocked;
        _spriteRenderer.color = isUnlocked ? _normalColor : _normalColor * _lockedTint;

        // 콜라이더가 꺼지면 클릭 · 마우스 오버가 모두 막힘
        _clickCollider.enabled = isUnlocked;
    }
}
