using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>KYH : 다른 컴포넌트가 그린 1단계 프레임을 시설 레벨 단계의 같은 번호 프레임으로 교체 (굴착기 · 드론)</summary>
[DefaultExecutionOrder(300)]
public class FacilityTierFrameSwap : MonoBehaviour
{
    /// <summary>KYH : 한 단계의 프레임 묶음</summary>
    [Serializable]
    private class TierFrames
    {
        public Sprite[] Frames;
    }

    [Header("시설 매니저 · 기준 시설")]
    [SerializeField] private CFacilityManager _facilityManager;
    [SerializeField] private EFacility _facility = EFacility.Drill;

    [Header("교체 대상")]
    // 하위 SpriteRenderer 전체 (실행 중 생성되는 드론 포함)
    [SerializeField] private Transform _root;

    [Header("단계별 프레임 (1단계부터 · 같은 순서)")]
    [SerializeField] private TierFrames[] _tiers = new TierFrames[3];
    [SerializeField, Min(1)] private int _levelsPerTier = 5;

    private readonly Dictionary<Sprite, int> _frameIndices = new Dictionary<Sprite, int>();
    private readonly List<SpriteRenderer> _renderers = new List<SpriteRenderer>();
    private int _tier;

    private void Awake()
    {
        Sprite[] baseFrames = _tiers[0].Frames;

        for (int i = 0; i < baseFrames.Length; i++)
        {
            if (baseFrames[i] != null)
            {
                _frameIndices[baseFrames[i]] = i;
            }
        }
    }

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
        RefreshTier();
    }

    /// <summary>KYH : 1단계 프레임을 찾아 현재 단계의 같은 번호 프레임으로 교체</summary>
    private void LateUpdate()
    {
        if (_tier == 0)
        {
            return;
        }

        Sprite[] frames = _tiers[_tier].Frames;
        _root.GetComponentsInChildren(false, _renderers);

        foreach (SpriteRenderer spriteRenderer in _renderers)
        {
            if (spriteRenderer.sprite != null
                && _frameIndices.TryGetValue(spriteRenderer.sprite, out int index)
                && index < frames.Length && frames[index] != null)
            {
                spriteRenderer.sprite = frames[index];
            }
        }
    }

    private void HandleFacilityChanged(EFacility facility)
    {
        if (facility == _facility)
        {
            RefreshTier();
        }
    }

    private void RefreshTier()
    {
        int level = _facilityManager.GetFacilityLevel(_facility);
        _tier = FacilityTierSpriteView.GetTier(level, _levelsPerTier, _tiers.Length);
    }
}
