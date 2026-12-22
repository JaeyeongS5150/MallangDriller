using System;
using UnityEngine;

/// <summary>SJY : 정밀 탐지 스킬 관리</summary>
public class PrecisionDetection : MonoBehaviour
{
    [SerializeField] private DepthController _depthController;
    [SerializeField] private OreSpawner _oreSpawner;

    [SerializeField, Min(0.01f)] private float _duration = 10f;
    [SerializeField, Min(1f)] private float _spawnRateMultiplier = 3f;

    private bool _isActive;
    private float _remainingTime;

    public bool IsActive => _isActive;
    public float Duration => _duration;
    public float RemainingTime => _remainingTime;

    public event Action OnActivated;
    public event Action OnDeactivated;
    public event Action<float> OnRemainintTimeChanged;

    private void OnEnable()
    {
        SubscribeEvents();
    }

    private void OnDisable()
    {
        Deactivate();
        UnsubscribeEvents();
    }

    private void Update()
    {
        UpdateSkill();
    }

    #region ==== 이벤트 ====

    private void SubscribeEvents()
    {
        _depthController.OnExpeditionStarted += Deactivate;
        _depthController.OnDrillingStopped += Deactivate;
        _depthController.OnMaxDepthReached += Deactivate;
    }

    private void UnsubscribeEvents()
    {
        _depthController.OnExpeditionStarted -= Deactivate;
        _depthController.OnDrillingStopped -= Deactivate;
        _depthController.OnMaxDepthReached -= Deactivate;
    }

    #endregion ==== 이벤트 ====

    #region ==== 스킬 ====

    /// <summary>SJY : 정밀 탐지 활성화</summary>
    public void Activate()
    {
        if (_isActive || !_depthController.IsDrilling)
        {
            return;
        }

        _isActive = true;
        _remainingTime = _duration;

        _oreSpawner.SetSpawnRateMultiplier(_spawnRateMultiplier);

        OnActivated?.Invoke();
        OnRemainintTimeChanged?.Invoke(_remainingTime);
    }

    /// <summary>SJY : 정밀 탐지 지속 시간 갱신</summary>
    private void UpdateSkill()
    {
        if (!_isActive || !_depthController.IsDrilling)
        {
            return;
        }

        _remainingTime = Mathf.Max(0f, _remainingTime - Time.deltaTime);

        if (_remainingTime <= 0f)
        {
            Deactivate();
            return;
        }

        OnRemainintTimeChanged?.Invoke(_remainingTime);
    }

    /// <summary>SJY : 정밀 탐지 비활성화</summary>
    public void Deactivate()
    {
        if (!_isActive)
        {
            return;
        }

        _isActive = false;
        _remainingTime = 0f;

        _oreSpawner.ResetSpawnRateMultiplier();

        OnRemainintTimeChanged?.Invoke(_remainingTime);
        OnDeactivated?.Invoke();
    }

    #endregion ==== 스킬 ====


}
