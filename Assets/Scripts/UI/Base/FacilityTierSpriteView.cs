using System;
using UnityEngine;

/// <summary>KYH : 한 단계의 프레임 묶음</summary>
[Serializable]
public class TierFrames
{
    public Sprite[] Frames;
}

/// <summary>KYH : 시설 레벨 단계에 맞는 건물 프레임을 반복 재생 (Lv.1~5 → 1단계 · Lv.6~10 → 2단계 · Lv.11~15 → 3단계)</summary>
public class FacilityTierSpriteView : MonoBehaviour
{
    [Header("시설 매니저 · 건물")]
    [SerializeField] private CFacilityManager _facilityManager;
    [SerializeField] private SpriteRenderer _spriteRenderer;

    [Header("기준 시설")]
    [SerializeField] private EFacility _facility = EFacility.Drill;

    // 켜면 시설 5종 평균 레벨 기준 (연구소 단계)
    [SerializeField] private bool _isAverageOfAll;

    [Header("단계별 프레임 (1단계부터)")]
    [SerializeField] private TierFrames[] _tiers = new TierFrames[3];
    [SerializeField, Min(1)] private int _levelsPerTier = 5;

    [Header("재생")]
    [SerializeField, Min(0.01f)] private float _frameInterval = 0.15f;

    // 켜면 건물마다 시작 프레임 · 타이밍을 무작위로 어긋나게 함
    [SerializeField] private bool _isRandomStartFrame = true;

    private Sprite[] _frames;
    private int _shownTier = -1;
    private int _frameIndex;
    private float _elapsed;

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

        if (_isRandomStartFrame && _frames != null)
        {
            _frameIndex = UnityEngine.Random.Range(0, _frames.Length);
            _elapsed = UnityEngine.Random.Range(0f, _frameInterval);
            ShowFrame();
        }
    }

    /// <summary>KYH : 정한 간격마다 다음 프레임으로 (프레임이 2장 이상일 때만)</summary>
    private void Update()
    {
        if (_frames == null || _frames.Length < 2)
        {
            return;
        }

        _elapsed += Time.deltaTime;

        if (_elapsed < _frameInterval)
        {
            return;
        }

        while (_elapsed >= _frameInterval)
        {
            _elapsed -= _frameInterval;
            _frameIndex = (_frameIndex + 1) % _frames.Length;
        }

        ShowFrame();
    }

    private void HandleFacilityChanged(EFacility facility)
    {
        if (_isAverageOfAll || facility == _facility)
        {
            Refresh();
        }
    }

    /// <summary>KYH : 단계가 바뀌면 그 단계의 프레임 묶음으로 교체 (재생 위치는 유지)</summary>
    private void Refresh()
    {
        int tier = GetTier(GetLevel(), _levelsPerTier, _tiers.Length);

        if (tier == _shownTier || _tiers[tier] == null || _tiers[tier].Frames == null || _tiers[tier].Frames.Length == 0)
        {
            return;
        }

        _shownTier = tier;
        _frames = _tiers[tier].Frames;
        ShowFrame();
    }

    private void ShowFrame()
    {
        _frameIndex %= _frames.Length;

        if (_frames[_frameIndex] != null)
        {
            _spriteRenderer.sprite = _frames[_frameIndex];
        }
    }

    private int GetLevel()
    {
        if (!_isAverageOfAll)
        {
            return _facilityManager.GetFacilityLevel(_facility);
        }

        int total = 0;
        int count = 0;

        foreach (EFacility facility in FacilityLevels.All)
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
