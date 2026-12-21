using UnityEngine;

/// <summary>SJY : 굴착 상태에 따른 드릴 프레임 애니메이션 관리</summary>
[RequireComponent(typeof(SpriteRenderer))]
public class DrillAnimationController : MonoBehaviour
{
    [SerializeField] private DepthController _depthController;
    [SerializeField] private Sprite[] _drillSprites;
    [SerializeField, Min(0.01f)] private float _frameInterval = 0.08f;

    private SpriteRenderer _spriteRenderer;
    private int _currentFrameIndex;
    private float _elapsedTime;

    /// <summary>SJY : 컴포넌트 초기화</summary>
    private void Awake()
    {
        InitializeComponents();
        ResetAnimation();
    }

    /// <summary>SJY : 드릴 애니메이션 갱신</summary>
    private void Update()
    {
        UpdateDrillAnimation();
    }

    /// <summary>SJY : SpriteRenderer 참조 초기화</summary>
    private void InitializeComponents()
    {
        _spriteRenderer = GetComponent<SpriteRenderer>();
    }

    /// <summary>SJY : 굴착 중 드릴 프레임 반복 재생</summary>
    private void UpdateDrillAnimation()
    {
        if (_depthController == null || _drillSprites == null || _drillSprites.Length == 0)
        {
            return;
        }

        if (!_depthController.IsDrilling)
        {
            return;
        }

        _elapsedTime += Time.deltaTime;

        while (_elapsedTime >= _frameInterval)
        {
            _elapsedTime -= _frameInterval;
            _currentFrameIndex = (_currentFrameIndex + 1) % _drillSprites.Length;

            _spriteRenderer.sprite = _drillSprites[_currentFrameIndex];
        }
    }

    /// <summary>SJY : 드릴 애니메이션 초기화</summary>
    private void ResetAnimation()
    {
        _currentFrameIndex = 0;
        _elapsedTime = 0f;

        if (_drillSprites != null && _drillSprites.Length > 0)
        {
            _spriteRenderer.sprite = _drillSprites[0];
        }
    }
}