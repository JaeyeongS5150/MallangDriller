using UnityEngine;

/// <summary>KYH : 시설 레벨 단계에 따라 건물 스프라이트 교체 (Lv.1~5 → 1단계 · Lv.6~10 → 2단계 · Lv.11~15 → 3단계)</summary>
public class FacilityTierSpriteView : MonoBehaviour
{
    [Header("시설 매니저 · 건물")]
    [SerializeField] private CFacilityManager _facilityManager;
    [SerializeField] private SpriteRenderer _spriteRenderer;

    [Header("기준 시설")]
    [SerializeField] private EFacility _facility = EFacility.Drill;

    // 켜면 시설 5종 평균 레벨 기준 (본관)
    [SerializeField] private bool _isAverageOfAll;

    [Header("단계별 스프라이트 (1단계부터)")]
    [SerializeField] private Sprite[] _tierSprites = new Sprite[3];
    [SerializeField, Min(1)] private int _levelsPerTier = 5;

    private int _shownTier = -1;

    private void OnEnable()
    {
        _facilityManager.OnFacilityChanged += HandleFacilityChanged;
    }

    private void OnDisable()
    {
        _facilityManager.OnFacilityChanged -= HandleFacilityChanged;
    }

    private void Start()
    {
        _facilityManager.EnsureInitialized();
        Refresh();
    }

    private void HandleFacilityChanged(EFacility facility)
    {
        if (_isAverageOfAll || facility == _facility)
        {
            Refresh();
        }
    }

    /// <summary>KYH : 현재 단계의 스프라이트로 교체 (단계가 바뀔 때만)</summary>
    private void Refresh()
    {
        int tier = GetTier(GetLevel(), _levelsPerTier, _tierSprites.Length);

        if (tier == _shownTier || tier >= _tierSprites.Length || _tierSprites[tier] == null)
        {
            return;
        }

        _shownTier = tier;
        _spriteRenderer.sprite = _tierSprites[tier];
    }

    private int GetLevel()
    {
        if (!_isAverageOfAll)
        {
            return _facilityManager.GetFacilityLevel(_facility);
        }

        int total = 0;
        int count = 0;

        foreach (EFacility facility in FacilityLevelSave.Facilities)
        {
            total += _facilityManager.GetFacilityLevel(facility);
            count++;
        }

        // 평균의 소수점 아래는 버림
        return count > 0 ? total / count : 1;
    }

    /// <summary>KYH : 레벨 → 단계 번호 (0부터 · 마지막 단계를 넘지 않음)</summary>
    public static int GetTier(int level, int levelsPerTier, int tierCount)
    {
        int tier = (Mathf.Max(1, level) - 1) / Mathf.Max(1, levelsPerTier);

        return Mathf.Clamp(tier, 0, tierCount - 1);
    }
}
