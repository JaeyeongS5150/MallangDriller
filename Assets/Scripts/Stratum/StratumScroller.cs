using System;
using UnityEngine;

/// <summary>SJY : 굴착 상태에 따른 지층 배경 이동 및 무한 스크롤 관리</summary>
public class StratumScroller : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private DepthController _depthController;
    [SerializeField] private StratumController _stratumController;
    [SerializeField] private Camera _mainCamera;
    [SerializeField] private Transform _drillTip;
    [SerializeField] private StratumBackground[] _backgrounds;
    [SerializeField] private Sprite _maskSprite;

    [Header("Scroll Settings")]
    [SerializeField] private float _minScrollSpeed = 0.5f;
    [SerializeField] private float _maxScrollSpeeed = 2.7f;
    [SerializeField] private float _minDrillSpeed = 20f;
    [SerializeField] private float _maxDrillSpeed = 4800f;

    [Header("Display Settings")]
    [SerializeField, Min(0f)] private float _verticalPadding = 5f;
    [SerializeField, Min(0f)] private float _horizontalPadding = 1f;
    [SerializeField, Min(0f)] private float _backgroundOverlap = 0.001f;

    private StratumData[] _stratumDatas;
    private StratumBackground[][] _layerBackgrounds;
    private SpriteMask[] _layerMasks;

    private double _previousDepth;
    private double _totalScrollDistance;

    private float _scrollSpeed;
    private float _scrollDelta;
    private float _backgroundHeight;
    private float _backgroundWidth;

    private bool _isInitialized;

    #region ==== 프로퍼티 ====

    private float BackgroundSpacing => Mathf.Max(0.0001f, _backgroundHeight - _backgroundOverlap);

    public float ScrollSpeed => _scrollSpeed;
    public float ScrollDelta => _scrollDelta;

    public float DisplayTop => _mainCamera.transform.position.y + _mainCamera.orthographicSize + _verticalPadding;
    public float DisplayBottom => _mainCamera.transform.position.y - _mainCamera.orthographicSize - _verticalPadding;
    public float DisplayWidth => _mainCamera.orthographicSize * 2f * _mainCamera.aspect + _horizontalPadding * 2f;

    public bool IsInitialized => _isInitialized;
    public float ActualDisplayWidth => Mathf.Min(DisplayWidth, _backgroundWidth);

    #endregion ==== 프로퍼티 ====

    private void Start()
    {
        InitializeStratumLayers();
    }

    private void OnEnable()
    {
        SubscribeEvents();
    }

    private void OnDisable()
    {
        UnsubscribeEvents();
    }

    private void LateUpdate()
    {
        if (!_isInitialized)
        {
            return;
        }

        UpdateScroll();
        UpdateBackgroundPositions();
        UpdateLayerMasks();
    }

    /// <summary>SJY : 지층별 배경 및 마스크 생성</summary>
    private void InitializeStratumLayers()
    {
        _stratumDatas = (StratumData[])_stratumController.StratumDatas.Clone();

        Array.Sort(_stratumDatas, (a, b) => a.StartDepth.CompareTo(b.StartDepth));

        int layerCount = _stratumDatas.Length;

        SpriteRenderer spriteRenderer = _backgrounds[0].GetComponent<SpriteRenderer>();

        _backgroundHeight = spriteRenderer.bounds.size.y;
        _backgroundWidth = spriteRenderer.bounds.size.x;

        int backgroundCount = CalculateBackgroundCount();
        int sortingLayerId = spriteRenderer.sortingLayerID;

        _layerBackgrounds = new StratumBackground[layerCount][];
        _layerMasks = new SpriteMask[layerCount];

        for (int i = 0; i < layerCount; i++)
        {
            int sortingOrder = -100 + i * 3;

            _layerBackgrounds[i] = new StratumBackground[backgroundCount];

            for (int j = 0; j < backgroundCount; j++)
            {
                StratumBackground background = CreateLayerBackground(i, j);

                background.ApplyStratumData(_stratumDatas[i]);
                background.SetMaskSettings(sortingLayerId, sortingOrder);

                _layerBackgrounds[i][j] = background;
            }

            _layerMasks[i] = CreateLayerMask(i, sortingLayerId, sortingOrder);
        }

        _previousDepth = _depthController.CurrentDepth;
        _isInitialized = true;

        UpdateBackgroundPositions();
        UpdateLayerMasks();
    }

    /// <summary>SJY : 전체 표시 범위에 필요한 배경 개수 계산</summary>
    private int CalculateBackgroundCount()
    {
        float displayHeight = DisplayTop - DisplayBottom;
        int requiredCount = Mathf.CeilToInt(displayHeight / BackgroundSpacing) + 2;

        return Mathf.Max(_backgrounds.Length, requiredCount);
    }

    /// <summary>SJY : 지층별 배경 오브젝트 생성</summary>
    private StratumBackground CreateLayerBackground(int layerIndex, int backgroundIndex)
    {
        StratumBackground background;

        if (layerIndex == 0 && backgroundIndex < _backgrounds.Length)
        {
            background = _backgrounds[backgroundIndex];
        }

        else
        {
            background = Instantiate(_backgrounds[backgroundIndex % _backgrounds.Length], transform);
        }

        background.name = $"Layer{layerIndex + 1}_Background{backgroundIndex + 1}";

        return background;
    }

    /// <summary>SJY : 지층별 표시 영역을 관리하는 마스크 생성</summary>
    private SpriteMask CreateLayerMask(int layerIndex, int sortingLayerId, int sortingOrder)
    {
        GameObject maskObject = new GameObject($"Layer{layerIndex + 1}_Mask");

        maskObject.transform.SetParent(transform, false);

        SpriteMask spriteMask = maskObject.AddComponent<SpriteMask>();

        spriteMask.sprite = _maskSprite;
        spriteMask.isCustomRangeActive = true;

        spriteMask.frontSortingLayerID = sortingLayerId;
        spriteMask.backSortingLayerID = sortingLayerId;

        spriteMask.frontSortingOrder = sortingOrder + 1;
        spriteMask.backSortingOrder = sortingOrder - 1;

        return spriteMask;
    }

    #region ===== 이벤트 ====

    /// <summary>SJY : 출격 시작 이벤트 구독</summary>
    private void SubscribeEvents()
    {
        _depthController.OnExpeditionStarted += ResetBackgrounds;
        _depthController.OnViewReset += ResetBackgrounds;
    }

    /// <summary>SJY : 출격 시작 이벤트 구독 해제</summary>
    private void UnsubscribeEvents()
    {
        _depthController.OnExpeditionStarted -= ResetBackgrounds;
        _depthController.OnViewReset -= ResetBackgrounds;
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

    /// <summary>SJY : 실제 굴착 거리와 화면 이동 거리의 환산 비율 반환</summary>
    private double GetScrollRatio()
    {
        if (_depthController.DrillSpeed <= 0f)
        {
            return 0d;
        }

        return CalculateScrollSpeed() / (double)_depthController.DrillSpeed;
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

        _scrollSpeed = CalculateScrollSpeed();
        _scrollDelta = (float)(depthDelta * GetScrollRatio());

        _totalScrollDistance += _scrollDelta;
    }

    #endregion ==== 스크롤 ====

    /// <summary>SJY : 누적 이동 거리에 따른 지층 배경 반복 배치</summary>
    private void UpdateBackgroundPositions()
    {
        float spacing = BackgroundSpacing;
        float scrollOffset = (float)(_totalScrollDistance % spacing);

        for (int i = 0; i < _layerBackgrounds.Length; i++)
        {
            for (int j = 0; j < _layerBackgrounds[i].Length; j++)
            {
                StratumBackground background = _layerBackgrounds[i][j];

                float targetTop = DisplayBottom + scrollOffset + j * spacing;

                background.SetTopPosition(targetTop);
            }
        }
    }

    #region ==== 레이어 마스크 ====

    /// <summary>SJY : 지층 시작 깊이에 해당하는 화면상의 경계 위치 반환</summary>
    private double GetBoundaryY(double startDept)
    {
        double depthDifference = _depthController.CurrentDepth - startDept;

        return _drillTip.position.y + depthDifference * GetScrollRatio();
    }

    /// <summary>SJY : 현재 굴착 깊이에 따른 전체 지층 표시 영역 갱신</summary>
    private void UpdateLayerMasks()
    {
        float displayTop = DisplayTop;
        float displayBottom = DisplayBottom;
        float displayWidth = Mathf.Min(DisplayWidth, _backgroundWidth);

        for (int i = 0; i < _stratumDatas.Length; i++)
        {
            double top = i == 0 ? displayTop : GetBoundaryY(_stratumDatas[i].StartDepth);
            double bottom = i == _stratumDatas.Length - 1 ? displayBottom : GetBoundaryY(_stratumDatas[i + 1].StartDepth);

            float visibleTop = (float)Math.Min(top, displayTop);
            float visibleBottom = (float)Math.Max(bottom, displayBottom);

            UpdateMask(_layerMasks[i], visibleTop, visibleBottom, displayWidth);
        }
    }

    /// <summary>SJY : 지정된 지층의 화면 표시 영역 적용</summary>
    private void UpdateMask(SpriteMask spriteMask, float top, float bottom, float width)
    {
        float height = top - bottom;

        if (height <= 0f)
        {
            spriteMask.enabled = false;

            return;
        }

        spriteMask.enabled = true;

        float centerY = (top + bottom) * 0.5f;

        spriteMask.transform.position = new Vector3(_mainCamera.transform.position.x, centerY, 0f);

        Vector2 spriteSize = spriteMask.sprite.bounds.size;

        spriteMask.transform.localScale = new Vector3(width / spriteSize.x, height / spriteSize.y, 1f);
    }

    /// <summary>SJY : 월드 Y 좌표에 해당하는 굴착 깊이 반환</summary>
    public double GetDepthAtWorldY(float worldY)
    {
        double scrollRatio = GetScrollRatio();

        if (scrollRatio <= 0d)
        {
            return _depthController.CurrentDepth;
        }

        double depth = _depthController.CurrentDepth + (_drillTip.position.y - worldY) / scrollRatio;

        return Math.Min(Math.Max(depth, 0d), DepthController.MaxDepth);
    }

    /// <summary>SJY : 월드 Y 좌표에 해당하는 지층 데이터 반환</summary>
    public StratumData GetStratumAtWorldY(float worldY)
    {
        double depth = GetDepthAtWorldY(worldY);

        return _stratumController.GetStratumAtDepth(depth);
    }

    #endregion ==== 레이어 마스크 ====

    /// <summary>SJY : 재출격 시 지층 이동 및 표시 상태 초기화</summary>
    private void ResetBackgrounds()
    {
        _previousDepth = _depthController.CurrentDepth;

        _totalScrollDistance = 0d;
        _scrollSpeed = 0f;
        _scrollDelta = 0f;

        if (!_isInitialized)
        {
            return;
        }

        UpdateBackgroundPositions();
        UpdateLayerMasks();
    }

    /// <summary>SJY : 씬 창에서 지층 배경 표시 범위 확인</summary>
    private void OnDrawGizmos()
    {
        if (_mainCamera == null)
        {
            return;
        }

        float displayHeight = DisplayTop - DisplayBottom;
        float displayWidth = _isInitialized ? MathF.Min(DisplayWidth, _backgroundWidth) : DisplayWidth;
        Vector3 center = new Vector3(_mainCamera.transform.position.x, (DisplayTop + DisplayBottom) * 0.5f, 0f);

        Gizmos.color = Color.green;
        Gizmos.DrawWireCube(center, new Vector3(displayWidth, displayHeight, 0f));
    }
}
