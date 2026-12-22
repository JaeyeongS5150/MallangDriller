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
    private bool _isPaused;

    [Header("Test Setting")]
    [SerializeField] private bool _isTestMode = true;

    #region ==== 프로퍼티 ====

    public double CurrentDepth => _currentDepth;
    public double HighestDepth => _highestDepth;
    public float DrillSpeed => _drillSpeed;
    public bool IsDrilling => _isDrilling && !_isPaused;
    public bool IsDashing { get; private set; }
    public bool IsMaxDepthReached => _currentDepth >= MaxDepth;

    #endregion ==== 프로퍼티 ====

    #region ==== 이벤트 ====

    public event Action<double> OnDepthChanged;
    public event Action<double> OnHighestDepthChanged;
    public event Action OnMaxDepthReached;
    public event Action OnExpeditionStarted;
    public event Action OnViewReset;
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

    /// <summary>LSH : 출격 시작이나 목표 도달을 다시 알리지 않고 저장된 화면 상태만 복원</summary>
    public void RestoreExpedition(float speed, double depth, double highestDepth, bool active, bool dashing, bool paused = false)
    {
        SetDrillSpeed(speed);
        _currentDepth = Math.Min(MaxDepth, Math.Max(0d, depth));
        _isDrilling = active;
        _isPaused = paused;
        IsDashing = dashing;
        // 복원된 기록은 화면 갱신 때 표시하고 기록 경신 이벤트는 실제 굴착 시에만 전송
        SetHighestDepth(Math.Max(_highestDepth, highestDepth));
        OnDepthChanged?.Invoke(_currentDepth);
        OnViewReset?.Invoke();
    }

    /// <summary>SJY : 현재 깊이 초기화 및 새로운 출격 시작</summary>
    public void StartExpedition(float drillSpeed, bool dashing = false)
    {
        if (_isDrilling)
        {
            return;
        }

        SetDrillSpeed(drillSpeed);

        _currentDepth = 0d;
        _isDrilling = true;
        _isPaused = false;
        IsDashing = dashing;

        OnExpeditionStarted?.Invoke();
        OnDepthChanged?.Invoke(_currentDepth);
    }

    /// <summary>LSH : 대시 중에는 표시 깊이만 변경하고 착지 시점에만 기록과 광맥을 갱신</summary>
    public void UpdateDash(double depth, bool finished)
    {
        if (!IsDashing)
        {
            return;
        }
        _currentDepth = depth;
        IsDashing = !finished;
        OnDepthChanged?.Invoke(depth);
        if (finished)
        {
            UpdateHighestDepth();
            OnViewReset?.Invoke();
        }
    }

    /// <summary>LSH : 출격 종료 신호 없이 현재 깊이와 드릴 프레임을 유지</summary>
    internal void SetPaused(bool paused)
    {
        _isPaused = paused;
    }

    /// <summary>SJY : 굴착 중지 및 도달 깊이 유지</summary>
    public void StopDrilling()
    {
        if (!_isDrilling)
        {
            return;
        }

        _isDrilling = false;
        _isPaused = false;
        IsDashing = false;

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
        if (!IsDrilling || IsDashing || activeTime <= 0d || _drillSpeed <= 0f)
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
        SetHighestDepth(highestDepth);
        OnHighestDepthChanged?.Invoke(_highestDepth);
    }

    private void SetHighestDepth(double highestDepth)
    {
        double minimum = IsDashing ? 0d : _currentDepth;
        _highestDepth = Math.Min(Math.Max(highestDepth, minimum), MaxDepth);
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
