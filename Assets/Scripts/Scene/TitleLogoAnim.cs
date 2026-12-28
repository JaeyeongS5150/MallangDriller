using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class TitleLogoAnimation : MonoBehaviour
{
    [SerializeField] private Sprite[] _frames;
    [SerializeField, Min(0.01f)] private float _frameInterval = 0.15f;

    private SpriteRenderer _spriteRenderer;
    private int _currentFrame;
    private float _timer;

    private void Awake()
    {
        _spriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void OnEnable()
    {
        _currentFrame = 0;
        _timer = 0f;

        if (_frames != null && _frames.Length > 0)
        {
            _spriteRenderer.sprite = _frames[0];
        }
    }

    private void Update()
    {
        PlayAnimation();
    }

    // <summary>SJY : 타이틀 로고 애니메이션 반복 재생</summary>
    private void PlayAnimation()
    {
        if (_frames == null || _frames.Length == 0)
        {
            return;
        }

        _timer += Time.unscaledDeltaTime;

        while (_timer >= _frameInterval)
        {
            _timer -= _frameInterval;
            _currentFrame = (_currentFrame + 1) % _frames.Length;
            _spriteRenderer.sprite = _frames[_currentFrame];
        }
    }
}