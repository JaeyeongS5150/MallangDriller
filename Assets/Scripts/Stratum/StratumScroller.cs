using Unity.VisualScripting;
using UnityEngine;

/// <summary>SJY : 굴착 상태에 따른 지층 배경 이동 및 무한 스크롤 관리</summary>
public class StratumScroller : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private DepthController _depthController;
    [SerializeField] private StratumController _stratumController;
    [SerializeField] private Camera _mainCamera;
    [SerializeField] private StratumBackground[] _backgrounds;

    [Header("Scroll Settings")]
    [SerializeField] private float _minScrollSpeed = 0.5f;
    [SerializeField] private float _maxScrollSpeeed = 2.7f;
    [SerializeField] private float _minDrillSpeed = 20f;
    [SerializeField] private float _maxDrillSpeed = 4800f;

    private Vector3[] _initialPositions;
    private double _previousDepth;
    private float _scrollSpeed;
    private float _scrollDelta;

    public float ScrollSpeed => _scrollSpeed;
    public float ScrollDelta => _scrollDelta;

    private void Awake()
    {
        InitializeBackgrounds();
    }

    private void Start()
    {
        ApplyInitialStratum();
    }

    private void OnEnable()
    {
        SubscribeEvents();
    }

    private void OnDisable()
    {
        UnsubscribeEvents();

        _scrollSpeed = 0f;
        _scrollDelta = 0f;
    }

    private void LateUpdate()
    {
        UpdateScroll();
        UpdateBackgroundLoop();
    }

    /// <summary>SJY : 배경의 초기 위치 저장</summary>
    private void InitializeBackgrounds()
    {
        _initialPositions = new Vector3[_backgrounds.Length]; 

        for (int i = 0; i < _backgrounds.Length; i++)
        {
            _initialPositions[i] = _backgrounds[i].transform.position;
        }

        _previousDepth = _depthController.CurrentDepth;
    }

    /// <summary>SJY : 현재 깊이에 해당하는 초기 지층 적용</summary>
    private void ApplyInitialStratum()
    {
        StratumData stratumData = _stratumController.GetStratumAtDepth(_depthController.CurrentDepth);

        foreach (StratumBackground background in _backgrounds)
        {
            background.ApplyStratumData(stratumData);
        }
    }

    #region ===== 이벤트 ====

    /// <summary>SJY : 출격 시작 이벤트 구독</summary>
    private void SubscribeEvents()
    {
        _depthController.OnExpeditionStarted += ResetBackgrounds;
    }

    /// <summary>SJY : 출격 시작 이벤트 구독 해제</summary>
    private void UnsubscribeEvents()
    {
        _depthController.OnExpeditionStarted -= ResetBackgrounds;
    }

    #endregion ==== 이벤트 ====

    #region ==== 스크롤 ====

    /// <summary>SJY : 실제 굴착 속도에 따른 화면 이동 속도 계산</summary>
    private float CalculateScrollSpeed()
    {
        float drillSpeed = Mathf.Clamp(_depthController.DrillSpeed, _minDrillSpeed, _maxDrillSpeed);

        float minLog = Mathf.Log(_minDrillSpeed);
        float maxLog = Mathf.Log(_maxDrillSpeed);
        float currentLog = Mathf.Log(drillSpeed);

        float normalizedSpeed = Mathf.InverseLerp(minLog, maxLog, currentLog);

        return Mathf.Lerp(_minScrollSpeed, _maxScrollSpeeed, normalizedSpeed);
    }

    /// <summary>SJY : 굴착 진행량에 따른 지층 배경 이동</summary>
    private void UpdateScroll()
    {
        double currentDepth = _depthController.CurrentDepth;
        double depthDelta = currentDepth - _previousDepth;

        _previousDepth = currentDepth;
        _scrollSpeed = 0f;
        _scrollDelta = 0f;

        if (depthDelta <= 0d || _depthController.DrillSpeed <= 0f)
        {
            return;
        }

        double activeTime = depthDelta / _depthController.DrillSpeed;

        _scrollSpeed = CalculateScrollSpeed();
        _scrollDelta = _scrollSpeed * (float)activeTime;

        foreach (StratumBackground background in _backgrounds)
        {
            background.Move(_scrollDelta);
        }
    }

    #endregion ==== 스크롤 ====

    #region ==== 배경 루프 ====

    /// <summary>SJY : 화면 상단을 벗어난 배경 반복 배치</summary>
    private void UpdateBackgroundLoop()
    {
        float cameraTop = _mainCamera.transform.position.y + _mainCamera.orthographicSize;

        while (true)
        {
            StratumBackground highestBackground = GetHighestBackground();

            if (highestBackground.Bottom < cameraTop)
            {
                break;
            }

            StratumBackground lowestBackground = GetLowestBackground();

            if (highestBackground == lowestBackground)
            {
                break;
            }

            RecycleBackground(highestBackground, lowestBackground.Bottom);

        }
    }

    /// <summary>SJY : 재사용 배경에 현재 지층 적용 및 하단 배치</summary>
    private void RecycleBackground(StratumBackground background, float targetTop)
    {
        background.ApplyStratumData(_stratumController.CurrentStratum);
        background.SetTopPosition(targetTop);
    }

    /// <summary>SJY : 가장 위에 위치한 배경 반환</summary>
    private StratumBackground GetHighestBackground()
    {
        StratumBackground highestBackground = _backgrounds[0];

        foreach (StratumBackground background in _backgrounds)
        {
            if (background.Top > highestBackground.Top)
            {
                highestBackground = background;
            }
        }

        return highestBackground;
    }

    /// <summary>SJY : 가장 아래에 위치한 배경 반환</summary>
    private StratumBackground GetLowestBackground()
    {
        StratumBackground lowestBackground = _backgrounds[0];

        foreach (StratumBackground background in _backgrounds)
        {
            if (background.Bottom < lowestBackground.Bottom)
            {
                lowestBackground = background;
            }
        }

        return lowestBackground;
    }

    /// <summary>SJY : 지층 배경 및 이동 상태 초기화</summary>
    private void ResetBackgrounds()
    {
        ApplyInitialStratum();

        for (int i = 0; i < _backgrounds.Length; i++)
        {
            _backgrounds[i].transform.position = _initialPositions[i];
        }

        _previousDepth = _depthController.CurrentDepth;
        _scrollSpeed = 0f;
        _scrollDelta = 0f;
    }

    #endregion ==== 배경 루프 ====
}
