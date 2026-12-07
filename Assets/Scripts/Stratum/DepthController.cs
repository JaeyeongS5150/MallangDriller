using System;
using UnityEngine;

/// <summary>SJY : 출격 중 굴착 깊이와 최고 도달 깊이 관리</summary>
public class DepthController : MonoBehaviour
{
    public const double MaxDepth = 1000000d;

    [Header("Depth")]
    [SerializeField] private double _currentDepth;
    [SerializeField] private double _highestDepth;

    [Header("Drilling")]
    [SerializeField] private float _drillSpeed = 20f;
    [SerializeField] private bool _isDrilling;

    [Header("Test Setting")]
    [SerializeField] private bool _isTestMode = true;

    #region ==== 프로퍼티 ====

    public double CurrentDepth => _currentDepth;
    public double HighestDepth => _highestDepth;
    public float DrillSpeed => _drillSpeed;
    public bool IsDrilling => _isDrilling;
    public bool IsMaxDepthReached => _currentDepth >= MaxDepth;

    #endregion ==== 프로퍼티 ====

    #region ==== 이벤트 ====

    public event Action<double> OnDepthChanged;
    public event Action<double> OnHighestDepthChanged;
    public event Action OnMaxDepthReached;
    public event Action OnExpeditionStarted;
    public event Action OnDrillingStopped;

    #endregion ==== 이벤트====


    private void Start()
    {
        InitializeTestMode();
    }

    private void Update()
    {
        UpdateTestDrilling();
    }

    /// <summary>SJY : 현재 깊이 초기화 및 새로운 출격 시작</summary>
    public void StartExpedition(float drillSpeed)
    {
        if (IsDrilling)
        {
            return;
        }

        SetDrillSpeed(drillSpeed);

        _currentDepth = 0d;
        _isDrilling = true;

        OnExpeditionStarted?.Invoke();
        OnDepthChanged?.Invoke(_currentDepth);
    }

    /// <summary>SJY : 굴착 중지 및 도달 깊이 유지</summary>
    public void StopDrilling()
    {
        if (!_isDrilling)
        {
            return;
        }

        _isDrilling = false;

        OnDrillingStopped?.Invoke();
    }

    /// <summary>SJY : 드릴 굴착 속도 설정</summary>
    public void SetDrillSpeed(float drillSpeed)
    {
        _drillSpeed = Mathf.Max(0f, drillSpeed);
    }

    /// <summary>SJY : 실제 가동 시간에 따른 굴착 깊이 증가</summary>
    public double AdvanceDrilling(double activeTime)
    {
        if (!_isDrilling || activeTime <= 0d || _drillSpeed <= 0f)
        {
            return 0d;
        }

        double remainDepth = MaxDepth - _currentDepth;
        double remainingTime = remainDepth / _drillSpeed;
        double actualTime = Math.Min(activeTime, remainingTime);

        if (activeTime >= remainingTime)
        {
            _currentDepth = MaxDepth;
        }

        else
        {
            _currentDepth += _drillSpeed * actualTime;
        }

        UpdateHighestDepth();

        OnDepthChanged?.Invoke(_currentDepth);

        if (IsMaxDepthReached)
        {
            StopDrilling();
            OnMaxDepthReached?.Invoke();
        }

        return actualTime;
    }

    /// <summary>SJY : 최고 도달 깊이 갱신</summary>
    private void UpdateHighestDepth()
    {
        if (_currentDepth <= _highestDepth)
        {
            return;
        }

        _highestDepth = _currentDepth;

        OnHighestDepthChanged?.Invoke(_highestDepth);
    }

    /// <summary>SJY : 저장된 최고 도달 깊이 복원</summary>
    public void RestoreHighestDepth(double highestDepth)
    {
        _highestDepth = Math.Min(Math.Max(highestDepth, _currentDepth), MaxDepth);

        OnHighestDepthChanged?.Invoke(_highestDepth);
    }

    #region ==== 테스트 모드 ====

    /// <summary>SJY : 테스트 모드 초기화 및 출격 시작</summary>
    private void InitializeTestMode()
    {
        if (!_isTestMode)
        {
            return;
        }

        StartExpedition(_drillSpeed);
    }

    /// <summary>SJY : 테스트 모드 자동 굴착 진행</summary>
    private void UpdateTestDrilling()
    {
        if (!_isTestMode)
        {
            return;
        }

        AdvanceDrilling(Time.deltaTime);
    }

    /// <summary> SJY : 출격 시작 테스트 </summary>
	[ContextMenu("Test/Start Expedition")]
    private void TestStartExpedition()
    {
        if (!Application.isPlaying || !_isTestMode)
        {
            return;
        }

        StartExpedition(_drillSpeed);
    }

    /// <summary> SJY : 굴착 중지 테스트 </summary>
    [ContextMenu("Test/Stop Drilling")]
    private void TestStopDrilling()
    {
        if (!Application.isPlaying || !_isTestMode)
        {
            return;
        }

        StopDrilling();
    }

    #endregion ==== 테스트 모드 ====


}
